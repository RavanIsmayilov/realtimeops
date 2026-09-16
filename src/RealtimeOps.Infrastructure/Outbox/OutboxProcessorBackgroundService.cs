using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RealtimeOps.Application.Common.Interfaces;
using RealtimeOps.Domain.Enums;
using RealtimeOps.Infrastructure.Persistence;

namespace RealtimeOps.Infrastructure.Outbox;

public class OutboxOptions
{
    public int PollingIntervalSeconds { get; set; } = 5;
    public int BatchSize { get; set; } = 50;
    public int MaxAttempts { get; set; } = 8;
    public int LockDurationSeconds { get; set; } = 60;
    public int BaseBackoffSeconds { get; set; } = 2;
}

public class OutboxProcessorBackgroundService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<OutboxProcessorBackgroundService> _logger;
    private readonly OutboxOptions _options;
    private static readonly Random Jitter = new();

    public OutboxProcessorBackgroundService(IServiceScopeFactory scopeFactory, ILogger<OutboxProcessorBackgroundService> logger, IOptions<OutboxOptions> options)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
        _options = options.Value;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await RecoverStaleMessagesAsync(stoppingToken);
                await ProcessBatchAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Outbox processing loop failed.");
            }

            try
            {
                await Task.Delay(TimeSpan.FromSeconds(_options.PollingIntervalSeconds), stoppingToken);
            }
            catch (OperationCanceledException)
            {
            }
        }

        _logger.LogInformation("Outbox processor shutting down gracefully.");
    }

    private async Task RecoverStaleMessagesAsync(CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var stale = await db.OutboxMessages
            .Where(m => m.Status == OutboxMessageStatus.Processing && m.LockedUntilUtc != null && m.LockedUntilUtc < DateTimeOffset.UtcNow)
            .ToListAsync(cancellationToken);

        foreach (var message in stale) message.ResetForRetry();
        if (stale.Count > 0) await db.SaveChangesAsync(cancellationToken);
    }

    private async Task ProcessBatchAsync(CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var realtimeNotifier = scope.ServiceProvider.GetRequiredService<IRealtimeNotifier>();
        var emailSender = scope.ServiceProvider.GetRequiredService<IEmailSender>();

        var claimedIds = await ClaimBatchAsync(db, cancellationToken);
        if (claimedIds.Count == 0) return;

        var messages = await db.OutboxMessages.Where(m => claimedIds.Contains(m.Id)).ToListAsync(cancellationToken);

        foreach (var message in messages)
        {
            try
            {
                await DispatchAsync(message.Type, message.PayloadJson, realtimeNotifier, emailSender, cancellationToken);
                message.MarkProcessed();
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogWarning(ex, "Outbox message {MessageId} of type {Type} failed on attempt {Attempt}.", message.Id, message.Type, message.AttemptCount + 1);
                var backoffSeconds = _options.BaseBackoffSeconds * Math.Pow(2, message.AttemptCount) + Jitter.Next(0, 5);
                message.MarkFailed(ex.Message, _options.MaxAttempts, TimeSpan.FromSeconds(backoffSeconds));
            }
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task<List<Guid>> ClaimBatchAsync(AppDbContext db, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var ids = await db.Database.SqlQueryRaw<Guid>(
                """
                SELECT id FROM outbox_messages
                WHERE status = 0 OR (status = 3 AND (next_attempt_at_utc IS NULL OR next_attempt_at_utc <= now()))
                ORDER BY created_at_utc
                LIMIT {0}
                FOR UPDATE SKIP LOCKED
                """, _options.BatchSize)
            .ToListAsync(cancellationToken);

        if (ids.Count > 0)
        {
            var lockedUntil = DateTimeOffset.UtcNow.AddSeconds(_options.LockDurationSeconds);
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE outbox_messages SET status = 1, locked_until_utc = {lockedUntil} WHERE id = ANY({ids.ToArray()})",
                cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        return ids;
    }

    private async Task DispatchAsync(string type, string payloadJson, IRealtimeNotifier realtimeNotifier, IEmailSender emailSender, CancellationToken cancellationToken)
    {
        using var document = JsonDocument.Parse(payloadJson);
        var root = document.RootElement;

        switch (type)
        {
            case var t when t == RealtimeOps.Application.Common.Interfaces.OutboxMessageTypes.RealtimeEvent:
                var group = root.GetProperty("Group").GetString()!;
                var eventName = root.GetProperty("EventName").GetString()!;
                var payload = root.GetProperty("Payload").GetRawText();
                await DispatchRealtimeAsync(realtimeNotifier, group, eventName, payload, cancellationToken);
                break;

            case var t when t == RealtimeOps.Application.Common.Interfaces.OutboxMessageTypes.EmailDelivery:
                var toEmail = root.GetProperty("Email").GetString()!;
                var kind = root.TryGetProperty("Kind", out var kindProp) ? kindProp.GetString() : "Notification";
                await emailSender.SendAsync(toEmail, $"RealtimeOps: {kind}", payloadJson, cancellationToken);
                break;

            case var t when t == RealtimeOps.Application.Common.Interfaces.OutboxMessageTypes.EscalationEvent:
                break;

            default:
                throw new InvalidOperationException($"Unknown outbox message type '{type}'.");
        }
    }

    private static Task DispatchRealtimeAsync(IRealtimeNotifier notifier, string group, string eventName, string payloadJson, CancellationToken cancellationToken)
    {
        var payload = JsonSerializer.Deserialize<object>(payloadJson) ?? new { };

        if (group.StartsWith("workspace:", StringComparison.Ordinal))
            return notifier.NotifyWorkspaceAsync(Guid.Parse(group["workspace:".Length..]), eventName, payload, cancellationToken);
        if (group.StartsWith("incident:", StringComparison.Ordinal))
            return notifier.NotifyIncidentAsync(Guid.Parse(group["incident:".Length..]), eventName, payload, cancellationToken);
        if (group.StartsWith("user:", StringComparison.Ordinal))
            return notifier.NotifyUserAsync(Guid.Parse(group["user:".Length..]), eventName, payload, cancellationToken);

        return Task.CompletedTask;
    }
}

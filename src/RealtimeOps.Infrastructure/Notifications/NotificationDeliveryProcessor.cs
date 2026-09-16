using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RealtimeOps.Application.Common.Interfaces;
using RealtimeOps.Domain.Entities;
using RealtimeOps.Domain.Enums;
using RealtimeOps.Infrastructure.Persistence;

namespace RealtimeOps.Infrastructure.Notifications;

public class NotificationDeliveryOptions
{
    public int PollingIntervalSeconds { get; set; } = 5;
    public int BatchSize { get; set; } = 50;
    public int MaxAttempts { get; set; } = 6;
    public int BaseBackoffSeconds { get; set; } = 3;
}

public class NotificationDeliveryProcessor : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<NotificationDeliveryProcessor> _logger;
    private readonly NotificationDeliveryOptions _options;
    private static readonly Random Jitter = new();

    public NotificationDeliveryProcessor(IServiceScopeFactory scopeFactory, ILogger<NotificationDeliveryProcessor> logger, IOptions<NotificationDeliveryOptions> options)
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
                await ProcessBatchAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Notification delivery processing failed.");
            }

            try
            {
                await Task.Delay(TimeSpan.FromSeconds(_options.PollingIntervalSeconds), stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    private async Task ProcessBatchAsync(CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var realtimeNotifier = scope.ServiceProvider.GetRequiredService<IRealtimeNotifier>();
        var webhookSender = scope.ServiceProvider.GetRequiredService<IWebhookSender>();
        var secretProtector = scope.ServiceProvider.GetRequiredService<ISecretProtector>();

        var claimedIds = await ClaimBatchAsync(db, cancellationToken);
        if (claimedIds.Count == 0) return;

        var deliveries = await db.NotificationDeliveries.Where(d => claimedIds.Contains(d.Id)).ToListAsync(cancellationToken);

        foreach (var delivery in deliveries)
        {
            try
            {
                await DispatchAsync(delivery, db, realtimeNotifier, webhookSender, secretProtector, cancellationToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                var backoffSeconds = _options.BaseBackoffSeconds * Math.Pow(2, delivery.AttemptCount) + Jitter.Next(0, 5);
                delivery.MarkFailed(ex.Message, DateTimeOffset.UtcNow.AddSeconds(backoffSeconds), _options.MaxAttempts);
            }
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task DispatchAsync(NotificationDelivery delivery, AppDbContext db, IRealtimeNotifier realtimeNotifier,
        IWebhookSender webhookSender, ISecretProtector secretProtector, CancellationToken cancellationToken)
    {
        delivery.MarkSending();

        if (delivery.RecipientUserId.HasValue)
        {
            await realtimeNotifier.NotifyUserAsync(delivery.RecipientUserId.Value, RealtimeEventNames.NotificationDeliveryUpdated,
                new { delivery.Id, delivery.EventType, delivery.PayloadJson }, cancellationToken);
            delivery.MarkDelivered();
            return;
        }

        if (!delivery.NotificationChannelId.HasValue)
        {
            delivery.MarkFailed("Notification delivery has no recipient or channel.", null, _options.MaxAttempts);
            return;
        }

        var channel = await db.NotificationChannels.AsNoTracking().FirstOrDefaultAsync(c => c.Id == delivery.NotificationChannelId.Value, cancellationToken);
        if (channel is null || !channel.IsActive)
        {
            delivery.MarkFailed("Notification channel not found or inactive.", null, _options.MaxAttempts);
            return;
        }

        switch (channel.Type)
        {
            case NotificationChannelType.Webhook when channel.WebhookUrl is not null:
                var secret = channel.EncryptedSecret is not null ? secretProtector.Unprotect(channel.EncryptedSecret) : string.Empty;
                var result = await webhookSender.SendAsync(channel.WebhookUrl, secret, delivery.PayloadJson, delivery.IdempotencyKey, delivery.Id.ToString(), cancellationToken);
                if (result.Success) delivery.MarkDelivered();
                else
                {
                    var backoffSeconds = _options.BaseBackoffSeconds * Math.Pow(2, delivery.AttemptCount) + Jitter.Next(0, 5);
                    delivery.MarkFailed(result.Error ?? "Webhook delivery failed.", DateTimeOffset.UtcNow.AddSeconds(backoffSeconds), _options.MaxAttempts);
                }
                break;

            case NotificationChannelType.InApp:
                await realtimeNotifier.NotifyWorkspaceAsync(delivery.WorkspaceId, RealtimeEventNames.NotificationDeliveryUpdated,
                    new { delivery.Id, delivery.EventType, delivery.PayloadJson }, cancellationToken);
                delivery.MarkDelivered();
                break;

            default:
                delivery.MarkFailed("Unsupported notification channel configuration.", null, _options.MaxAttempts);
                break;
        }
    }

    private async Task<List<Guid>> ClaimBatchAsync(AppDbContext db, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var ids = await db.Database.SqlQueryRaw<Guid>(
                """
                SELECT id FROM notification_deliveries
                WHERE status = 0 OR (status = 3 AND (next_attempt_at_utc IS NULL OR next_attempt_at_utc <= now()))
                ORDER BY created_at_utc
                LIMIT {0}
                FOR UPDATE SKIP LOCKED
                """, _options.BatchSize)
            .ToListAsync(cancellationToken);

        if (ids.Count > 0)
        {
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE notification_deliveries SET status = 1 WHERE id = ANY({ids.ToArray()})", cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        return ids;
    }
}

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RealtimeOps.Application.Escalations;
using RealtimeOps.Infrastructure.Persistence;

namespace RealtimeOps.Infrastructure.Escalations;

public class EscalationOptions
{
    public int PollingIntervalSeconds { get; set; } = 15;
    public int BatchSize { get; set; } = 25;
}

public class EscalationBackgroundService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<EscalationBackgroundService> _logger;
    private readonly EscalationOptions _options;

    public EscalationBackgroundService(IServiceScopeFactory scopeFactory, ILogger<EscalationBackgroundService> logger, IOptions<EscalationOptions> options)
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
                await ProcessDueEscalationsAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Escalation evaluation failed.");
            }

            await Task.Delay(TimeSpan.FromSeconds(_options.PollingIntervalSeconds), stoppingToken);
        }
    }

    private async Task ProcessDueEscalationsAsync(CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var claimer = scope.ServiceProvider.GetRequiredService<IEscalationOccurrenceClaimer>();
        var executor = scope.ServiceProvider.GetRequiredService<IEscalationExecutor>();

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var claimedIds = await claimer.ClaimDueAsync(_options.BatchSize, cancellationToken);
        foreach (var id in claimedIds)
        {
            await executor.ExecuteAsync(id, cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
    }
}

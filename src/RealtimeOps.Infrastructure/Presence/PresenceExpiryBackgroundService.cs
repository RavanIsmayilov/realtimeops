using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace RealtimeOps.Infrastructure.Presence;

public class PresenceExpiryBackgroundService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<PresenceExpiryBackgroundService> _logger;
    private readonly PresenceOptions _options;

    public PresenceExpiryBackgroundService(IServiceScopeFactory scopeFactory, ILogger<PresenceExpiryBackgroundService> logger, IOptions<PresenceOptions> options)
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
                using var scope = _scopeFactory.CreateScope();
                var tracker = scope.ServiceProvider.GetRequiredService<InMemoryPresenceTracker>();
                tracker.PruneExpired(TimeSpan.FromSeconds(_options.TimeoutSeconds * 2));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Presence expiry sweep failed.");
            }

            try
            {
                await Task.Delay(TimeSpan.FromSeconds(_options.TimeoutSeconds), stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }
}

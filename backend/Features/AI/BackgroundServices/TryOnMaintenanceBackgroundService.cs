using ecommerce_platform.Features.AI.Interfaces;
using ecommerce_platform.Features.AI.Services;

namespace ecommerce_platform.Features.AI.BackgroundServices
{
    public class TryOnMaintenanceBackgroundService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;

        private readonly ILogger<TryOnMaintenanceBackgroundService>
            _logger;

        private static readonly TimeSpan ExecutionInterval =
            TimeSpan.FromMinutes(1);

        public TryOnMaintenanceBackgroundService(
            IServiceScopeFactory scopeFactory,
            ILogger<TryOnMaintenanceBackgroundService> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(
            CancellationToken stoppingToken)
        {
            using var timer = new PeriodicTimer(ExecutionInterval);

            try
            {
                do
                {
                    await RecoverExpiredRequestsAsync(stoppingToken);

                    await CleanupExpiredImagesAsync(stoppingToken);
                }
                while (await timer.WaitForNextTickAsync(stoppingToken));
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                // Application is shutting down.
            }
        }

        private async Task RecoverExpiredRequestsAsync(
            CancellationToken cancellationToken)
        {
            try
            {
                await using var scope =
                    _scopeFactory.CreateAsyncScope();

                var quotaService = scope.ServiceProvider
                    .GetRequiredService<IAIQuotaService>();

                var count = await quotaService
                    .RecoverExpiredRequestsAsync(cancellationToken);

                if (count > 0)
                {
                    _logger.LogInformation(
                        "Recovered {Count} expired try-on requests.",
                        count);
                }
            }
            catch (OperationCanceledException)
                when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to recover expired try-on requests.");
            }
        }

        private async Task CleanupExpiredImagesAsync(
            CancellationToken cancellationToken)
        {
            try
            {
                await using var scope =
                    _scopeFactory.CreateAsyncScope();

                var cleanupService = scope.ServiceProvider
                    .GetRequiredService<TryOnImageCleanupService>();

                var count = await cleanupService
                    .CleanupExpiredImagesAsync(cancellationToken);

                if (count > 0)
                {
                    _logger.LogInformation(
                        "Deleted {Count} expired try-on images.",
                        count);
                }
            }
            catch (OperationCanceledException)
                when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to clean up expired try-on images.");
            }
        }
    }
}
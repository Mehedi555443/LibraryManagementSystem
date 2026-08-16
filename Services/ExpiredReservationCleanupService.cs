using LibraryManagementSystem.Data;
using LibraryManagementSystem.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagementSystem.Services
{
    /// <summary>
    /// Background service — runs every 30 minutes and expires any "Ready"
    /// reservations whose 24-hour claim window has passed.
    /// Uses stored procedure for cleanup.
    /// </summary>
    public class ExpiredReservationCleanupService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<ExpiredReservationCleanupService> _logger;
        private static readonly TimeSpan Interval = TimeSpan.FromMinutes(30);

        public ExpiredReservationCleanupService(
            IServiceScopeFactory scopeFactory,
            ILogger<ExpiredReservationCleanupService> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("ExpiredReservationCleanupService started.");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await ProcessAsync();
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error while processing expired reservations.");
                }

                await Task.Delay(Interval, stoppingToken);
            }

            _logger.LogInformation("ExpiredReservationCleanupService stopped.");
        }

        private async Task ProcessAsync()
        {
            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var reservationService = scope.ServiceProvider.GetRequiredService<IReservationService>();

            try
            {
                // Use stored procedure via service
                var cleanedCount = await reservationService.CleanExpiredReservationsAsync();

                if (cleanedCount > 0)
                {
                    _logger.LogInformation("Cleaned {Count} expired reservations.", cleanedCount);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error cleaning expired reservations.");
            }
        }
    }
}
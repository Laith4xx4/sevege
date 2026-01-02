using Microsoft.EntityFrameworkCore;
using WebApplication1.Data;

namespace WebApplication1.Services
{
    /// <summary>
    /// Background service لحذف الجلسات القديمة (التي مضى تاريخها) تلقائياً
    /// يعمل مرة واحدة يومياً في الساعة 3 صباحاً
    /// </summary>
    public class OldSessionCleanupService : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<OldSessionCleanupService> _logger;
        private readonly TimeSpan _interval = TimeSpan.FromDays(1); // كل يوم

        public OldSessionCleanupService(
            IServiceProvider serviceProvider,
            ILogger<OldSessionCleanupService> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Old Session Cleanup Service started.");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await CleanupOldSessionsAsync();
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error occurred while cleaning up old sessions.");
                }

                // Wait until next execution (24 hours)
                await Task.Delay(_interval, stoppingToken);
            }
        }

        private async Task CleanupOldSessionsAsync()
        {
            using var scope = _serviceProvider.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var now = DateTime.UtcNow;

            // حذف الجلسات التي انتهت (EndTime أقدم من الآن)
            var oldSessions = await context.Sessions
                .Where(s => s.EndTime < now)
                .ToListAsync();

            if (oldSessions.Any())
            {
                _logger.LogInformation($"Found {oldSessions.Count} old sessions to delete.");

                // حذف الجلسات (الحجوزات والحضور سيُحذفون تلقائياً بسبب Cascade)
                context.Sessions.RemoveRange(oldSessions);
                await context.SaveChangesAsync();

                _logger.LogInformation($"Successfully deleted {oldSessions.Count} old sessions and their bookings/attendances.");
            }
            else
            {
                _logger.LogInformation("No old sessions found to cleanup.");
            }
        }

        public override async Task StopAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Old Session Cleanup Service is stopping.");
            await base.StopAsync(stoppingToken);
        }
    }
}

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Data;

namespace WebApplication1.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class MaintenanceController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly ILogger<MaintenanceController> _logger;

        public MaintenanceController(AppDbContext context, ILogger<MaintenanceController> logger)
        {
            _context = context;
            _logger = logger;
        }

        /// <summary>
        /// Manually cleanup old sessions (sessions that have ended)
        /// يدوياً حذف الجلسات القديمة - للاختبار أو التشغيل اليدوي
        /// </summary>
        [HttpPost("cleanup-old-sessions")]
        [Authorize] // يتطلب تسجيل دخول
        public async Task<IActionResult> CleanupOldSessions()
        {
            var now = DateTime.UtcNow;

            // حذف الجلسات التي انتهت (EndTime أقدم من الآن)
            var oldSessions = await _context.Sessions
                .Where(s => s.EndTime < now)
                .ToListAsync();

            if (!oldSessions.Any())
            {
                return Ok(new { message = "No old sessions found to cleanup.", count = 0 });
            }

            var count = oldSessions.Count;

            // حذف الجلسات (الحجوزات والحضور سيُحذفون تلقائياً بسبب Cascade)
            _context.Sessions.RemoveRange(oldSessions);
            await _context.SaveChangesAsync();

            _logger.LogInformation($"Manually deleted {count} old sessions and their bookings/attendances.");

            return Ok(new
            {
                message = $"Successfully deleted {count} old sessions and their bookings/attendances.",
                count = count,
                deletedSessionIds = oldSessions.Select(s => s.Id).ToList()
            });
        }

        /// <summary>
        /// Get count of old sessions that can be cleaned up
        /// الحصول على عدد الجلسات القديمة التي يمكن حذفها
        /// </summary>
        [HttpGet("old-sessions-count")]
        public async Task<IActionResult> GetOldSessionsCount()
        {
            var now = DateTime.UtcNow;

            var count = await _context.Sessions
                .Where(s => s.EndTime < now)
                .CountAsync();

            return Ok(new
            {
                count = count,
                message = count > 0
                    ? $"Found {count} old sessions that can be cleaned up."
                    : "No old sessions found."
            });
        }
    }
}

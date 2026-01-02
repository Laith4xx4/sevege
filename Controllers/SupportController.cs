using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Security.Claims;
using System.Threading.Tasks;
using WebApplication1.Data;
using WebApplication1.DTOs;
using WebApplication1.Models;
using Microsoft.EntityFrameworkCore;
using System.Linq;

namespace WebApplication1.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class SupportController : ControllerBase
    {
        private readonly AppDbContext _context;

        public SupportController(AppDbContext context)
        {
            _context = context;
        }

        // POST: api/Support
        [HttpPost]
        [AllowAnonymous] // Allow guests to contact support too
        public async Task<IActionResult> SendMessage([FromBody] CreateSupportMessageDto dto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var message = new SupportMessage
            {
                Subject = dto.Subject,
                Message = dto.Message,
                Email = dto.Email,
                UserName = dto.UserName,
                CreatedAt = DateTime.UtcNow,
                IsResolved = false
            };

            // Try to link to authenticated user if available
            if (User.Identity.IsAuthenticated)
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                var userName = User.FindFirstValue(ClaimTypes.Name);
                if (string.IsNullOrEmpty(message.UserName)) message.UserName = userName;
                message.UserId = userId;
            }

            _context.SupportMessages.Add(message);
            await _context.SaveChangesAsync();

            return Ok(new { Message = "Support message sent successfully", Id = message.Id });
        }
        // GET: api/Support
        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetMessages()
        {
            var messages = await _context.SupportMessages
                .OrderByDescending(m => m.CreatedAt)
                .ToListAsync();
            return Ok(messages);
        }

        // DELETE: api/Support/{id}
        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteMessage(int id)
        {
            var message = await _context.SupportMessages.FindAsync(id);
            if (message == null)
            {
                return NotFound();
            }

            _context.SupportMessages.Remove(message);
            await _context.SaveChangesAsync();

            return Ok(new { Message = "Message deleted successfully" });
        }
    }
}

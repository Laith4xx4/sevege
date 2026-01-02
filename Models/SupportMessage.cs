using System;

namespace WebApplication1.Models
{
    public class SupportMessage
    {
        public int Id { get; set; }
        public string? UserId { get; set; } // Optional: Linked User ID (GUID or Numeric String)
        public string? UserName { get; set; }
        public string? Email { get; set; }
        public string Subject { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public bool IsResolved { get; set; } = false;
    }
}

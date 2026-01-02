using System;
using System.ComponentModel.DataAnnotations;

namespace WebApplication1.DTOs
{
    public class CreateSupportMessageDto
    {
        public string? UserId { get; set; } // Optional
        public string? UserName { get; set; }
        public string? Email { get; set; }

        [Required]
        public string Subject { get; set; } = string.Empty;

        [Required]
        public string Message { get; set; } = string.Empty;
    }
}

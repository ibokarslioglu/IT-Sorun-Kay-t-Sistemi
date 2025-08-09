using Microsoft.AspNetCore.Identity;

namespace HelpDeskApplication.Models
{
    public class ApplicationUser : IdentityUser
    {
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string? Department { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        // Navigation property
        public virtual ICollection<Ticket> Tickets { get; set; } = new List<Ticket>();
    }
} 
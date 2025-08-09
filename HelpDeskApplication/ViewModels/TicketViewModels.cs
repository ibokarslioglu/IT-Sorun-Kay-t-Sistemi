using System.ComponentModel.DataAnnotations;
using HelpDeskApplication.Models;

namespace HelpDeskApplication.ViewModels
{
    public class TicketDetailsViewModel
    {
        public Ticket? Ticket { get; set; }
        public TicketCommentViewModel Comment { get; set; } = new TicketCommentViewModel();
    }

    public class TicketCommentViewModel
    {
        public int TicketId { get; set; }

        [Required]
        [MinLength(2)]
        public string Content { get; set; } = string.Empty;
    }

    public class TicketCreateViewModel
    {
        [Required]
        [StringLength(100, MinimumLength = 5)]
        public string Title { get; set; } = string.Empty;

        [Required]
        [MinLength(10)]
        public string Description { get; set; } = string.Empty;

        [Required]
        public TicketPriority Priority { get; set; } = TicketPriority.Medium;
    }

    public class TicketEditViewModel
    {
        public int Id { get; set; }

        [Required]
        [StringLength(100, MinimumLength = 5)]
        public string Title { get; set; } = string.Empty;

        [Required]
        [MinLength(10)]
        public string Description { get; set; } = string.Empty;

        [Required]
        public TicketStatus Status { get; set; }

        [Required]
        public TicketPriority Priority { get; set; }

        public string? AssignedToId { get; set; }

        public IEnumerable<ApplicationUser> AdminStaff { get; set; } = new List<ApplicationUser>();
    }
} 
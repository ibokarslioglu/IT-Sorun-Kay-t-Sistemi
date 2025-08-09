using HelpDeskApplication.Models;

namespace HelpDeskApplication.ViewModels
{
    public class DashboardViewModel
    {
        public int TotalTickets { get; set; }
        public int OpenTickets { get; set; }
        public int TicketsAwaitingResponse { get; set; }
        public int AssignedToMe { get; set; }
        public List<Ticket> RecentTickets { get; set; } = new List<Ticket>();
    }
} 
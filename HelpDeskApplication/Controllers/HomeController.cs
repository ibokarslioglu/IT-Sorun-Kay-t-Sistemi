using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using HelpDeskApplication.Data;
using HelpDeskApplication.Models;
using HelpDeskApplication.ViewModels;

namespace HelpDeskApplication.Controllers;

public class HomeController : Controller
{
    private readonly ILogger<HomeController> _logger;
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public HomeController(ILogger<HomeController> logger, ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _logger = logger;
        _context = context;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        if (User.Identity != null && User.Identity.IsAuthenticated)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            var isAdmin = await _userManager.IsInRoleAsync(currentUser, "Admin");

            var dashboardViewModel = new DashboardViewModel();

            if (isAdmin)
            {
                // Admin dashboard
                dashboardViewModel.TotalTickets = await _context.Tickets.CountAsync();
                dashboardViewModel.OpenTickets = await _context.Tickets
                    .Where(t => t.Status != TicketStatus.Closed)
                    .CountAsync();
                dashboardViewModel.TicketsAwaitingResponse = await _context.Tickets
                    .Where(t => t.Status == TicketStatus.New)
                    .CountAsync();
                
                // Admin can see tickets assigned to them
                dashboardViewModel.AssignedToMe = await _context.Tickets
                    .Where(t => t.AssignedToId == currentUser.Id && t.Status != TicketStatus.Closed)
                    .CountAsync();
                
                // Recent tickets for admin
                dashboardViewModel.RecentTickets = await _context.Tickets
                    .Include(t => t.User)
                    .OrderByDescending(t => t.CreatedAt)
                    .Take(5)
                    .ToListAsync();
            }
            else
            {
                // Regular user dashboard
                dashboardViewModel.TotalTickets = await _context.Tickets
                    .Where(t => t.UserId == currentUser.Id)
                    .CountAsync();
                dashboardViewModel.OpenTickets = await _context.Tickets
                    .Where(t => t.UserId == currentUser.Id && t.Status != TicketStatus.Closed)
                    .CountAsync();
                dashboardViewModel.TicketsAwaitingResponse = await _context.Tickets
                    .Where(t => t.UserId == currentUser.Id && 
                           (t.Status == TicketStatus.New || t.Status == TicketStatus.InProgress))
                    .CountAsync();
                
                // Recent tickets for user
                dashboardViewModel.RecentTickets = await _context.Tickets
                    .Where(t => t.UserId == currentUser.Id)
                    .Include(t => t.AssignedTo)
                    .OrderByDescending(t => t.CreatedAt)
                    .Take(5)
                    .ToListAsync();
            }

            return View(dashboardViewModel);
        }

        return View();
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using HelpDeskApplication.Data;
using HelpDeskApplication.Models;
using HelpDeskApplication.ViewModels;
using System.Security.Claims;

namespace HelpDeskApplication.Controllers
{
    [Authorize]
    public class TicketController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public TicketController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: Ticket
        public async Task<IActionResult> Index()
        {
            var currentUser = await _userManager.GetUserAsync(User);
            var isAdmin = await _userManager.IsInRoleAsync(currentUser, "Admin");

            // Admin sees all tickets, users see only their own
            IQueryable<Ticket> ticketsQuery;
            if (isAdmin)
            {
                ticketsQuery = _context.Tickets
                    .Include(t => t.User)
                    .Include(t => t.AssignedTo);
            }
            else
            {
                ticketsQuery = _context.Tickets
                    .Include(t => t.User)
                    .Include(t => t.AssignedTo)
                    .Where(t => t.UserId == currentUser.Id);
            }

            return View(await ticketsQuery.OrderByDescending(t => t.CreatedAt).ToListAsync());
        }

        // GET: Ticket/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var ticket = await _context.Tickets
                .Include(t => t.User)
                .Include(t => t.AssignedTo)
                .Include(t => t.Comments)
                    .ThenInclude(c => c.User)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (ticket == null)
            {
                return NotFound();
            }

            // Check if user has access to this ticket
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var isAdmin = await _userManager.IsInRoleAsync(currentUser, "Admin");

            if (!isAdmin && ticket.UserId != currentUser.Id)
            {
                return Forbid();
            }

            var viewModel = new TicketDetailsViewModel
            {
                Ticket = ticket,
                Comment = new TicketCommentViewModel { TicketId = ticket.Id }
            };

            return View(viewModel);
        }

        // POST: Ticket/AddComment
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddComment(TicketCommentViewModel model)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    var errors = string.Join("; ", ModelState.Values
                        .SelectMany(v => v.Errors)
                        .Select(e => e.ErrorMessage));
                        
                    TempData["ErrorMessage"] = $"Validation error: {errors}";
                    return RedirectToAction(nameof(Details), new { id = model.TicketId });
                }
                
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null)
                {
                    TempData["ErrorMessage"] = "You must be logged in to add a comment.";
                    return RedirectToAction("Login", "Account");
                }

                // First, check if the ticket exists
                var ticket = await _context.Tickets
                    .Include(t => t.User)
                    .Include(t => t.AssignedTo)
                    .FirstOrDefaultAsync(t => t.Id == model.TicketId);
                    
                if (ticket == null)
                {
                    TempData["ErrorMessage"] = $"Ticket with ID {model.TicketId} was not found.";
                    return RedirectToAction(nameof(Index));
                }
                
                // Create and save the comment directly - no notifications for now
                var comment = new TicketComment
                {
                    Content = model.Content,
                    TicketId = model.TicketId,
                    UserId = currentUser.Id,
                    CreatedAt = DateTime.UtcNow
                };

                _context.TicketComments.Add(comment);
                
                // Update the ticket's UpdatedAt timestamp
                ticket.UpdatedAt = DateTime.UtcNow;
                _context.Tickets.Update(ticket);
                
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Comment added successfully.";
                return RedirectToAction(nameof(Details), new { id = model.TicketId });
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Error adding comment: {ex.Message}";
                return RedirectToAction(nameof(Details), new { id = model.TicketId });
            }
        }

        // GET: Ticket/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: Ticket/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(TicketCreateViewModel model)
        {
            if (ModelState.IsValid)
            {
                var currentUser = await _userManager.GetUserAsync(User);
                
                // Find an admin user to assign the ticket to
                var adminUsers = await _userManager.GetUsersInRoleAsync("Admin");
                string? adminId = null;
                
                if (adminUsers.Any())
                {
                    // Just assign to the first admin user for simplicity
                    adminId = adminUsers.First().Id;
                }
                
                var ticket = new Ticket
                {
                    Title = model.Title,
                    Description = model.Description,
                    Priority = model.Priority,
                    Status = TicketStatus.New,
                    UserId = currentUser.Id,
                    AssignedToId = adminId, // Automatically assign to admin
                    CreatedAt = DateTime.UtcNow
                };

                _context.Add(ticket);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(model);
        }

        // GET: Ticket/Edit/5
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var ticket = await _context.Tickets
                .Include(t => t.User)
                .FirstOrDefaultAsync(t => t.Id == id);
                
            if (ticket == null)
            {
                return NotFound();
            }

            // Get admin users for dropdown
            var adminUsers = await _userManager.GetUsersInRoleAsync("Admin");
            
            var model = new TicketEditViewModel
            {
                Id = ticket.Id,
                Title = ticket.Title,
                Description = ticket.Description,
                Status = ticket.Status,
                Priority = ticket.Priority,
                AssignedToId = ticket.AssignedToId,
                AdminStaff = adminUsers
            };

            return View(model);
        }

        // POST: Ticket/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int id, TicketEditViewModel model)
        {
            if (id != model.Id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    var ticket = await _context.Tickets.FindAsync(id);
                    if (ticket == null)
                    {
                        return NotFound();
                    }

                    ticket.Title = model.Title;
                    ticket.Description = model.Description;
                    ticket.Status = model.Status;
                    ticket.Priority = model.Priority;
                    ticket.AssignedToId = model.AssignedToId;
                    ticket.UpdatedAt = DateTime.UtcNow;

                    // If the ticket is being closed, set the ClosedAt timestamp
                    if (model.Status == TicketStatus.Closed && ticket.ClosedAt == null)
                    {
                        ticket.ClosedAt = DateTime.UtcNow;
                    }
                    // If the ticket is being reopened, clear the ClosedAt timestamp
                    else if (model.Status != TicketStatus.Closed)
                    {
                        ticket.ClosedAt = null;
                    }

                    _context.Update(ticket);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!TicketExists(model.Id))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(Details), new { id = model.Id });
            }

            // If we got this far, something failed, redisplay form
            var adminUsers = await _userManager.GetUsersInRoleAsync("Admin");
            model.AdminStaff = adminUsers;
            
            return View(model);
        }

        // GET: Ticket/Delete/5
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var ticket = await _context.Tickets
                .Include(t => t.User)
                .FirstOrDefaultAsync(m => m.Id == id);
                
            if (ticket == null)
            {
                return NotFound();
            }

            return View(ticket);
        }

        // POST: Ticket/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var ticket = await _context.Tickets.FindAsync(id);
            _context.Tickets.Remove(ticket);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        // POST: Ticket/MarkAsResolved/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> MarkAsResolvedAndClose(int id)
        {
            var ticket = await _context.Tickets.FindAsync(id);
            if (ticket == null)
            {
                return NotFound();
            }

            ticket.Status = TicketStatus.Closed;
            ticket.UpdatedAt = DateTime.UtcNow;
            ticket.ClosedAt = DateTime.UtcNow;
            
            _context.Update(ticket);
            await _context.SaveChangesAsync();
            
            return RedirectToAction(nameof(Details), new { id });
        }

        private bool TicketExists(int id)
        {
            return _context.Tickets.Any(e => e.Id == id);
        }
    }
} 
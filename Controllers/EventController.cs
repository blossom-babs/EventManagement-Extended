using Microsoft.AspNetCore.Authorization;
using VirtualEventTicketingSystem.Models;
using Microsoft.AspNetCore.Mvc;
using VirtualEventTicketingSystem.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Serilog;

namespace VirtualEventTicketingSystem.Controllers;

public class EventController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public EventController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }




    [AllowAnonymous]
    [HttpGet]
    public IActionResult Index()
    {
        /*var events = new List<Event>()
        {
             new Event { EventId = 1, Name = "Event 1", Description = "First Event"},
            // Feel free to add more events here
        };*/
        var events = _context.Events
            .Include(e => e.Category)
            .ToList();
        
        ViewBag.Categories = _context.Categories
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .ToList();
        
        return View(events);

    }
    [AllowAnonymous]
    [HttpGet]
    public IActionResult Search(string? q, int? categoryId, string? sort)
    {
        var query = _context.Events
            .Include(e => e.Category)
            .AsNoTracking()
            .AsQueryable();

        // Search (name or parsed date)
        if (!string.IsNullOrWhiteSpace(q))
        {
            
            if (DateTime.TryParse(q, out var qDate))
            {
                query = query.Where(e =>
                    e.Name.Contains(q) ||
                    e.StartDate.Date == qDate.Date ||
                    (e.EndDate != null && e.EndDate.Value.Date == qDate.Date));
            }
            else
            {
                q = q.Trim();
                query = query.Where(e =>
                    EF.Functions.ILike(e.Name, $"%{q}%") ||
                    (e.Category != null && EF.Functions.ILike(e.Category.Name, $"%{q}%"))
                );
            }
        }

        // Filter
        if (categoryId is not null)
            query = query.Where(e => e.CategoryId == categoryId);

        // Sort
        query = sort switch
        {
            "name"         => query.OrderBy(e => e.Name),
            "price"        => query.OrderBy(e => e.TicketPrice),
            "availability" => query.OrderByDescending(e => e.AvailableTickets),
            _              => query.OrderBy(e => e.StartDate) // default
        };

        // For the category dropdown in the toolbar
        ViewBag.Categories = _context.Categories
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .ToList();

        var list = query.ToList();
        
        var isAjax = string.Equals(Request.Headers["X-Requested-With"], "XMLHttpRequest", StringComparison.OrdinalIgnoreCase);
        if (!isAjax)
        {
            ViewBag.Categories = _context.Categories.AsNoTracking().OrderBy(c => c.Name).ToList();
            return View("Index", list); // full page when visiting directly
        }
        
        return PartialView("_EventsTable", list);
    }


    [Authorize(Roles = "Admin")]
    [HttpGet]
    public IActionResult SeedData()
    {
        // Clear existing data
        _context.Events.RemoveRange(_context.Events);
        _context.Categories.RemoveRange(_context.Categories);
        _context.SaveChanges();
        
        // Re-seed the database
        DbInitializer.Initialize(_context);
        
        TempData["Success"] = "Database has been re-seeded with sample data!";
        return RedirectToAction("Index");
    }
        
    [AllowAnonymous]
    [HttpGet]
    public IActionResult About()
    {
        return View();
    }

    [Authorize(Roles = "Admin, Organizer")] 
    [HttpGet]
    public IActionResult Create()
    {
        var categories = _context.Categories.ToList();
        Console.WriteLine($"Categories loaded: {categories.Count}");
        ViewBag.Categories = categories;
        return View();
    }
    [Authorize(Roles = "Admin, Organizer")]  
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Event eventItem)
    {
        // ---- Solving category name debug
        Console.WriteLine($"ModelState.IsValid: {ModelState.IsValid}");
        Console.WriteLine($"Event Name: {eventItem?.Name}");
        Console.WriteLine($"Event CategoryId: {eventItem?.CategoryId}");
        Console.WriteLine($"Raw CategoryId from Request: {Request.Form["CategoryId"]}");
        
        //--- validation errors
        if (!ModelState.IsValid)
        {
            Console.WriteLine("Validation Errors:");
            foreach (var error in ModelState.Values.SelectMany(v => v.Errors))
            {
                Console.WriteLine($"- {error.ErrorMessage}");
            }
        }
        
        if (ModelState.IsValid)
        {
            try
            {
                // Ensure dates are in UTC - convert to UTC if not already
                if (eventItem.StartDate.Kind != DateTimeKind.Utc)
                {
                    eventItem.StartDate = eventItem.StartDate.Kind == DateTimeKind.Unspecified 
                        ? DateTime.SpecifyKind(eventItem.StartDate, DateTimeKind.Utc)
                        : eventItem.StartDate.ToUniversalTime();
                }
                
                if (eventItem.EndDate.HasValue)
                {
                    if (eventItem.EndDate.Value.Kind != DateTimeKind.Utc)
                    {
                        eventItem.EndDate = eventItem.EndDate.Value.Kind == DateTimeKind.Unspecified
                            ? DateTime.SpecifyKind(eventItem.EndDate.Value, DateTimeKind.Utc)
                            : eventItem.EndDate.Value.ToUniversalTime();
                    }
                }
                
                // Set OrganizerId if user is an Organizer (not Admin)
                if (User.IsInRole("Organizer") && !User.IsInRole("Admin"))
                {
                    eventItem.OrganizerId = _userManager.GetUserId(User);
                }
                // Admin-created events have OrganizerId = null
                
                _context.Events.Add(eventItem);
                await _context.SaveChangesAsync();
                Serilog.Log.Information("Event {EventName} (ID: {EventId}) created", 
                    eventItem.Name, eventItem.EventId);
                Console.WriteLine("Event saved successfully!");
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                Serilog.Log.Error(ex, "Error creating event {EventName}", eventItem.Name);
                Console.WriteLine($"Database error: {ex.Message}");
                ModelState.AddModelError("", "An error occurred while saving the event.");
            }
        }
        
        ViewBag.Categories = _context.Categories.ToList();
        return View(eventItem);
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult Details(int id)
    {
        var eventItem = _context.Events
            .Include(e => e.Category)
            .FirstOrDefault(e => e.EventId == id);
            
        if (eventItem == null)
        {
            return NotFound();
        }
        
        return View(eventItem);
    }
    [Authorize(Roles = "Admin, Organizer")] 
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var eventItem = await _context.Events.FindAsync(id);
        if (eventItem == null)
        {
            return NotFound();
        }
        
        // Check if organizer is trying to edit someone else's event
        var currentUserId = _userManager.GetUserId(User);
        if (eventItem.OrganizerId != currentUserId && !User.IsInRole("Admin"))
        {
            return Forbid(); // 403 Access Denied
        }
        
        ViewBag.Categories = _context.Categories.ToList();
        return View(eventItem);
    }

  
    [Authorize(Roles = "Admin, Organizer")] 
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Event eventItem)
    {
        // Check if organizer is trying to edit someone else's event
        var existingEvent = await _context.Events.FindAsync(eventItem.EventId);
        if (existingEvent == null)
        {
            return NotFound();
        }
        
        var currentUserId = _userManager.GetUserId(User);
        if (existingEvent.OrganizerId != currentUserId && !User.IsInRole("Admin"))
        {
            return Forbid(); // 403 Access Denied
        }
        
        if (ModelState.IsValid)
        {
            // Ensure dates are in UTC - convert to UTC if not already
            if (eventItem.StartDate.Kind != DateTimeKind.Utc)
            {
                eventItem.StartDate = eventItem.StartDate.Kind == DateTimeKind.Unspecified 
                    ? DateTime.SpecifyKind(eventItem.StartDate, DateTimeKind.Utc)
                    : eventItem.StartDate.ToUniversalTime();
            }
            
            if (eventItem.EndDate.HasValue)
            {
                if (eventItem.EndDate.Value.Kind != DateTimeKind.Utc)
                {
                    eventItem.EndDate = eventItem.EndDate.Value.Kind == DateTimeKind.Unspecified
                        ? DateTime.SpecifyKind(eventItem.EndDate.Value, DateTimeKind.Utc)
                        : eventItem.EndDate.Value.ToUniversalTime();
                }
            }
            
            // Preserve OrganizerId
            eventItem.OrganizerId = existingEvent.OrganizerId;
            
            _context.Events.Update(eventItem);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Event updated successfully.";
            return RedirectToAction("Index");
        }
        
        ViewBag.Categories = _context.Categories.ToList();
        return View(eventItem);
    }
    [Authorize(Roles = "Admin, Organizer")] 
    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var eventItem = await _context.Events
            .Include(e => e.Category)
            .FirstOrDefaultAsync(e => e.EventId == id);
            
        if (eventItem == null)
        {
            return NotFound();
        }
        
        // Check if organizer is trying to delete someone else's event
        var currentUserId = _userManager.GetUserId(User);
        if (eventItem.OrganizerId != currentUserId && !User.IsInRole("Admin"))
        {
            return Forbid(); // 403 Access Denied
        }
        
        return View(eventItem);
    }
    [Authorize(Roles = "Admin, Organizer")]  
    [HttpPost, ActionName("Delete")]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var eventItem = await _context.Events.FindAsync(id);
        if (eventItem == null)
        {
            return NotFound();
        }
        
        // Check if organizer is trying to delete someone else's event
        var currentUserId = _userManager.GetUserId(User);
        if (eventItem.OrganizerId != currentUserId && !User.IsInRole("Admin"))
        {
            return Forbid(); // 403 Access Denied
        }
        
        _context.Events.Remove(eventItem);
        await _context.SaveChangesAsync();
        TempData["Success"] = "Event deleted successfully.";
        return RedirectToAction("Index");
    }

    [Authorize(Roles = "Admin, Organizer")]
    [HttpGet]
    public async Task<IActionResult> MyAnalytics(int? eventId)
    {
        var currentUserId = _userManager.GetUserId(User);
        var eventsQuery = _context.Events
            .Include(e => e.Category)
            .Include(e => e.Purchases)
            .Include(e => e.Organizer)
            .AsQueryable();
        
        // Organizers see only their events, Admins see all events
        if (User.IsInRole("Organizer") && !User.IsInRole("Admin"))
        {
            eventsQuery = eventsQuery.Where(e => e.OrganizerId == currentUserId);
        }
        
        var events = await eventsQuery.ToListAsync();

        ViewBag.Events = events;
        ViewBag.SelectedEventId = eventId;

        return View();
    }

    [Authorize(Roles = "Admin, Organizer")]
    [HttpGet]
    public async Task<IActionResult> GetAnalyticsData(int? eventId)
    {
        var currentUserId = _userManager.GetUserId(User);
        var eventsQuery = _context.Events
            .Include(e => e.Category)
            .Include(e => e.Purchases)
            .Include(e => e.Organizer)
            .AsQueryable();

        // Organizers see only their events, Admins see all events
        if (User.IsInRole("Organizer") && !User.IsInRole("Admin"))
        {
            eventsQuery = eventsQuery.Where(e => e.OrganizerId == currentUserId);
        }

        if (eventId.HasValue)
        {
            eventsQuery = eventsQuery.Where(e => e.EventId == eventId.Value);
        }

        var events = await eventsQuery.ToListAsync();

        // Sales by Category
        var salesByCategory = events
            .GroupBy(e => e.Category?.Name ?? "Uncategorized")
            .Select(g => new
            {
                category = g.Key,
                sales = g.Sum(e => e.Purchases.Sum(p => p.TicketQuantity))
            })
            .ToList();

        // Revenue per Month
        var revenueByMonth = events
            .SelectMany(e => e.Purchases)
            .GroupBy(p => new { Year = p.PurchaseDate.Year, Month = p.PurchaseDate.Month })
            .Select(g => new
            {
                month = $"{g.Key.Year}-{g.Key.Month:D2}",
                revenue = g.Sum(p => p.TotalCost)
            })
            .OrderBy(x => x.month)
            .ToList();

        // Top 5 Best-Selling Events
        var topEvents = events
            .Select(e => new
            {
                eventId = e.EventId,
                eventName = e.Name,
                categoryName = e.Category?.Name,
                eventDate = e.StartDate,
                ticketsSold = e.Purchases.Sum(p => p.TicketQuantity),
                revenue = e.Purchases.Sum(p => p.TotalCost)
            })
            .OrderByDescending(e => e.ticketsSold)
            .Take(5)
            .ToList();

        // Summary Statistics
        var totalRevenue = events.Sum(e => e.Purchases.Sum(p => p.TotalCost));
        var totalTicketsSold = events.Sum(e => e.Purchases.Sum(p => p.TicketQuantity));
        var activeEvents = events.Count(e => e.Status == "Active" || string.IsNullOrEmpty(e.Status));
        var avgTicketPrice = totalTicketsSold > 0 ? totalRevenue / totalTicketsSold : 0;

        return Json(new
        {
            salesByCategory = salesByCategory,
            revenueByMonth = revenueByMonth,
            topEvents = topEvents,
            summaryStats = new
            {
                totalRevenue = totalRevenue,
                ticketsSold = totalTicketsSold,
                activeEvents = activeEvents,
                avgTicketPrice = avgTicketPrice
            }
        });
    }
}
using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VirtualEventTicketingSystem.Data;
using VirtualEventTicketingSystem.Models;

namespace VirtualEventTicketingSystem.Controllers;

public class HomeController : Controller
{
    private readonly ILogger<HomeController> _logger;

    private readonly ApplicationDbContext _context;
    public HomeController(ILogger<HomeController> logger, ApplicationDbContext context)
    {
        _logger = logger;
        _context = context;
    }
    
    [AllowAnonymous]
    public IActionResult Index()
    {
        var featured = _context.Events
            .Include(e => e.Category)
            .Include(e => e.Organizer)
            .OrderByDescending(e => e.StartDate)
            .ToList();

        return View(featured);
    }

    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> Search(string? q)
    {
        var isAjax = string.Equals(Request.Headers["X-Requested-With"], "XMLHttpRequest", StringComparison.OrdinalIgnoreCase);
        
        // If empty query and AJAX request, return all events
        if (string.IsNullOrWhiteSpace(q))
        {
            if (isAjax)
            {
                var allEvents = await _context.Events
                    .Include(e => e.Category)
                    .Include(e => e.Organizer)
                    .OrderByDescending(e => e.StartDate)
                    .ToListAsync();
                return PartialView("_EventPartial", allEvents);
            }
            return RedirectToAction("Index");
        }

        var originalQuery = q.Trim();
        var lowerQuery = originalQuery.ToLowerInvariant();

        // For AJAX requests, skip redirects and just return search results
        if (!isAjax)
        {
            // Special keyword routing (only for non-AJAX requests)
            if (lowerQuery == "event" || lowerQuery == "events")
            {
                return RedirectToAction("Index", "Event");
            }

            if (lowerQuery == "profile")
            {
                if (User.Identity?.IsAuthenticated == true)
                {
                    return RedirectToAction("Index", "Profile");
                }
            }

            // First, try to find exact event name match (case-insensitive)
            var exactEvent = await _context.Events
                .Include(e => e.Category)
                .Include(e => e.Organizer)
                .AsNoTracking()
                .FirstOrDefaultAsync(e => EF.Functions.ILike(e.Name, originalQuery));

            if (exactEvent != null)
            {
                return RedirectToAction("Details", "Event", new { id = exactEvent.EventId });
            }

            // If no exact match, try to find events that start with the query
            var startsWithEvents = await _context.Events
                .Include(e => e.Category)
                .Include(e => e.Organizer)
                .AsNoTracking()
                .Where(e => EF.Functions.ILike(e.Name, $"{originalQuery}%"))
                .ToListAsync();

            if (startsWithEvents.Count == 1)
            {
                return RedirectToAction("Details", "Event", new { id = startsWithEvents.First().EventId });
            }
        }

        // General event search - search by name or category
        var eventsQuery = _context.Events
            .Include(e => e.Category)
            .Include(e => e.Organizer)
            .AsNoTracking()
            .AsQueryable();

        eventsQuery = eventsQuery.Where(e =>
            EF.Functions.ILike(e.Name, $"%{originalQuery}%") ||
            (e.Category != null && EF.Functions.ILike(e.Category.Name, $"%{originalQuery}%"))
        );

        var events = await eventsQuery.OrderByDescending(e => e.StartDate).ToListAsync();

        // For non-AJAX requests, if only one event found, redirect to its details page
        if (!isAjax && events.Count == 1)
        {
            return RedirectToAction("Details", "Event", new { id = events[0].EventId });
        }

        // Return partial view for AJAX requests, full view for regular requests
        if (isAjax)
        {
            return PartialView("_EventPartial", events);
        }

        return View("Index", events);
    }

    [AllowAnonymous]
    public IActionResult Privacy()
    {
        return View();
    }
    [AllowAnonymous]
    public IActionResult About()
    {
        return View();  
    }

    [AllowAnonymous]
    public IActionResult Dashboard()
    {
        return View();
    }

    [AllowAnonymous]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult NotFoundPage()
    {
        Response.StatusCode = 404;
        return View("~/Views/Shared/NotFound.cshtml");
    }
}
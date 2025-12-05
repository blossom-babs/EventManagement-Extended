using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VirtualEventTicketingSystem.Data;
using VirtualEventTicketingSystem.Models;
using VirtualEventTicketingSystem.Models.ViewModels;

namespace VirtualEventTicketingSystem.Controllers
{
    public class PurchaseController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ILogger<PurchaseController> _logger;

        public PurchaseController(ApplicationDbContext context,  UserManager<ApplicationUser> userManager, ILogger<PurchaseController> logger)
        {
            _context = context;
            _userManager = userManager;
            _logger = logger;
        }
        [Authorize(Roles = "Admin")]
        public IActionResult Index()
        {
            var purchases = _context.Purchases
                .Include(p => p.Event)
                .ThenInclude(e => e.Category)
                .OrderByDescending(p => p.PurchaseDate)
                .ToList();
            return View(purchases);
        }
        
        [Authorize] // Any logged-in user can access
        public async Task<IActionResult> MyPurchases()
        {
            var user = await _userManager.GetUserAsync(User);
            
            if (user == null)
            {
                _logger.LogWarning("User not found when accessing MyPurchases");
                return RedirectToAction("Login", "Account");
            }

            var purchases = await _context.Purchases
                .Include(p => p.Event)
                .ThenInclude(e => e.Category)
                .Where(p => p.UserId == user.Id)
                .OrderByDescending(p => p.PurchaseDate)
                .ToListAsync();
                
            _logger.LogInformation("User {UserId} viewed their purchases. Count: {Count}", 
                user.Id, purchases.Count);
            return View(purchases);
        }
       
        [Authorize]
        [HttpGet]
        public async Task<IActionResult> Checkout()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            // This would normally get cart from session, but for now we'll use a simple view
            return View();
        }

        [Authorize] // must be logged in to purchase tickets
        public async Task<IActionResult> Create(int eventId)
        {
            var user = await _userManager.GetUserAsync(User);

            var eventItem = _context.Events
                .Include(e => e.Category)
                .FirstOrDefault(e => e.EventId == eventId);
                
            if (eventItem == null)
            {
                _logger.LogWarning("Event {EventId} not found", eventId);
                return NotFound();
            }

            if (eventItem.AvailableTickets <= 0)
            {
                _logger.LogInformation("User {UserId} attempted to purchase tickets for sold out event {EventId}", 
                    user?.Id, eventId);
                TempData["Error"] = "Sorry, this event is sold out!";
                return RedirectToAction("Index", "Event");
            }

            var purchase = new Purchase
            {
                EventId = eventId,
                Event = eventItem,
                GuestName = string.Empty,
                GuestEmail = string.Empty,
                UserId = user?.Id // Pre-populate with logged-in user
            };

            return View(purchase);
        }
        
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("EventId,TicketQuantity,GuestName,GuestEmail")] Purchase purchase)
        {
            var user = await _userManager.GetUserAsync(User);
            
            // If user is logged in, link purchase to their account
            if (user == null)
            {
                _logger.LogError("User not found despite [Authorize] attribute");
                return RedirectToAction("Login", "Account");
            }
            // Set purchase date
            purchase.UserId = user.Id;
            purchase.PurchaseDate = DateTime.UtcNow;
            
            var eventItem = await _context.Events.FindAsync(purchase.EventId);
            
            if (eventItem == null)
            {
                _logger.LogWarning("Event {EventId} not found during purchase", purchase.EventId);
                return NotFound();
            }

            if (purchase.TicketQuantity > eventItem.AvailableTickets)
            {
                ModelState.AddModelError("TicketQuantity", "Not enough tickets available.");
            }

            if (purchase.TicketQuantity <= 0)
            {
                ModelState.AddModelError("TicketQuantity", "Ticket quantity must be greater than 0.");
            }

            if (ModelState.IsValid)
            {
                // Calculate total cost
                purchase.TotalCost = eventItem.TicketPrice * purchase.TicketQuantity;
                purchase.PurchaseDate = DateTime.UtcNow;

                // Update available tickets
                eventItem.AvailableTickets -= purchase.TicketQuantity;
                
                // Update event status if sold out
                if (eventItem.AvailableTickets == 0)
                {
                    eventItem.Status = "Sold Out";
                }

                _context.Purchases.Add(purchase);
                _context.Events.Update(eventItem);
                await _context.SaveChangesAsync();

                Serilog.Log.Information("Purchase {PurchaseId} created by user {UserId} for event {EventId}. Total: ${Total}", 
                    purchase.PurchaseId, user.Id, purchase.EventId, purchase.TotalCost);

                return RedirectToAction("Confirmation", new { id = purchase.PurchaseId });
            }

            // Reload event data for the view
            purchase.Event = _context.Events
                .Include(e => e.Category)
                .FirstOrDefault(e => e.EventId == purchase.EventId) ?? eventItem;
                
            return View(purchase);
        }

        [Authorize] 
        public IActionResult Confirmation(int id)
        {
            var purchase = _context.Purchases
                .Include(p => p.Event)
                .ThenInclude(e => e.Category)
                .FirstOrDefault(p => p.PurchaseId == id);
                
            if (purchase == null)
            {
                return NotFound();
            }
            
            return View(purchase);
        }

        
        [Authorize]
        public async Task<IActionResult> Details(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            
            var purchase = _context.Purchases
                .Include(p => p.Event)
                .ThenInclude(e => e.Category)
                .FirstOrDefault(p => p.PurchaseId == id);
                
            if (purchase == null)
            {
                return NotFound();
            }
            
            // Only allow user to see their own purchases (unless Admin)
            if (purchase.UserId != user?.Id && !User.IsInRole("Admin"))
            {
                _logger.LogWarning("User {UserId} attempted to access purchase {PurchaseId} belonging to {OwnerId}", 
                    user?.Id, id, purchase.UserId);
                return Forbid();
            }
            
            return View(purchase);
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ProcessCheckout(List<CartItem> Items)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            if (Items == null || !Items.Any())
            {
                TempData["Error"] = "Your cart is empty.";
                return RedirectToAction("Index", "Home");
            }

            var purchases = new List<Purchase>();
            var errors = new List<string>();

            foreach (var item in Items)
            {
                var eventItem = await _context.Events.FindAsync(item.EventId);
                if (eventItem == null)
                {
                    errors.Add($"Event {item.EventId} not found.");
                    continue;
                }

                if (item.Quantity > eventItem.AvailableTickets)
                {
                    errors.Add($"Not enough tickets available for {eventItem.Name}.");
                    continue;
                }

                var purchase = new Purchase
                {
                    EventId = item.EventId,
                    UserId = user.Id,
                    TicketQuantity = item.Quantity,
                    TotalCost = eventItem.TicketPrice * item.Quantity,
                    PurchaseDate = DateTime.UtcNow,
                    GuestName = user.FullName,
                    GuestEmail = user.Email ?? string.Empty
                };

                eventItem.AvailableTickets -= item.Quantity;
                if (eventItem.AvailableTickets == 0)
                {
                    eventItem.Status = "Sold Out";
                }

                purchases.Add(purchase);
                _context.Events.Update(eventItem);
            }

            if (errors.Any())
            {
                foreach (var error in errors)
                {
                    TempData["Error"] = error;
                }
                return RedirectToAction("Checkout");
            }

            _context.Purchases.AddRange(purchases);
            await _context.SaveChangesAsync();

            _logger.LogInformation("User {UserId} completed checkout with {Count} purchases", user.Id, purchases.Count);

            // Clear cart from session
            TempData["ShowConfetti"] = "true";
            TempData["PurchaseCount"] = purchases.Count.ToString();
            
            // Redirect to confirmation with first purchase ID
            return RedirectToAction("Confirmation", new { id = purchases.First().PurchaseId });
        }

        [Authorize(Roles = "Attendee, Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Cancel(int id)
        {
            var purchase = _context.Purchases
                .Include(p => p.Event)
                .FirstOrDefault(p => p.PurchaseId == id);
                
            if (purchase == null)
            {
                return NotFound();
            }

            // Get the related event
            var eventItem = purchase.Event;
            if (eventItem != null)
            {
                // Increase available tickets by the cancelled quantity
                eventItem.AvailableTickets += purchase.TicketQuantity;
                
                // Update event status if it was sold out and now has tickets
                if (eventItem.Status == "Sold Out" && eventItem.AvailableTickets > 0)
                {
                    eventItem.Status = "Active";
                }
                
                _context.Events.Update(eventItem);
            }

            // Remove the purchase
            _context.Purchases.Remove(purchase);
            _context.SaveChanges();

            TempData["Success"] = $"Purchase #{purchase.PurchaseId} has been successfully cancelled. {purchase.TicketQuantity} ticket(s) have been returned to the event.";
            return RedirectToAction("Index");
        }
    }
}

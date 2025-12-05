using System;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QRCoder;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using VirtualEventTicketingSystem.Data;
using VirtualEventTicketingSystem.Models;
using VirtualEventTicketingSystem.Models.ViewModels;

namespace VirtualEventTicketingSystem.Controllers;

[Authorize]
public class DashboardController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public DashboardController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null)
        {
            return RedirectToAction("Login", "Account");
        }

        var viewModel = new EnhancedDashboardViewModel();

        // 1. My Tickets - Upcoming events with QR codes
        var upcomingPurchases = await _context.Purchases
            .Include(p => p.Event)
            .Where(p => p.UserId == user.Id && p.Event != null && p.Event.StartDate >= DateTime.UtcNow)
            .OrderBy(p => p.Event!.StartDate)
            .ToListAsync();

        viewModel.MyTickets = upcomingPurchases.Select(p => new MyTicketViewModel
        {
            PurchaseId = p.PurchaseId,
            EventName = p.Event!.Name,
            EventDate = p.Event.StartDate,
            EventTime = p.Event.Time,
            TicketQuantity = p.TicketQuantity,
            TotalCost = p.TotalCost,
            EventId = p.EventId,
            QRCodeData = GenerateQRCode($"{p.PurchaseId}|{p.EventId}|{user.Id}")
        }).ToList();

        // 2. Purchase History - Past events with ratings (only show events that have already occurred)
        var pastPurchases = await _context.Purchases
            .Include(p => p.Event)
            .Where(p => p.UserId == user.Id && p.Event != null && p.Event.StartDate < DateTime.UtcNow)
            .OrderByDescending(p => p.PurchaseDate)
            .ToListAsync();

        viewModel.PurchaseHistory = pastPurchases.Select(p => new PurchaseHistoryViewModel
        {
            PurchaseId = p.PurchaseId,
            EventName = p.Event!.Name,
            PurchaseDate = p.PurchaseDate,
            EventDate = p.Event.StartDate,
            TicketQuantity = p.TicketQuantity,
            TotalCost = p.TotalCost,
            Rating = p.Rating,
            IsPastEvent = true // All items in this list are past events
        }).ToList();

        // 3. My Events - For Organizers and Admins
        if (User.IsInRole("Organizer") || User.IsInRole("Admin"))
        {
            var eventsQuery = _context.Events
                .Include(e => e.Purchases)
                .Include(e => e.Organizer) // Include organizer for Admins
                .AsQueryable();
            
            // Organizers see only their events, Admins see all events
            var currentUserId = _userManager.GetUserId(User);
            if (User.IsInRole("Organizer") && !User.IsInRole("Admin"))
            {
                eventsQuery = eventsQuery.Where(e => e.OrganizerId == currentUserId);
            }
            
            var myEvents = await eventsQuery.ToListAsync();

            viewModel.MyEvents = myEvents.Select(e => new MyEventViewModel
            {
                EventId = e.EventId,
                EventName = e.Name,
                StartDate = e.StartDate,
                AvailableTickets = e.AvailableTickets,
                TotalTicketsSold = e.Purchases.Sum(p => p.TicketQuantity),
                Revenue = e.Purchases.Sum(p => p.TotalCost),
                Status = e.Status ?? "Active",
                OrganizerName = e.Organizer?.FullName ?? "Admin" // Show organizer name or "Admin" if created by admin
            }).OrderByDescending(e => e.StartDate).ToList();

            viewModel.TotalRevenue = viewModel.MyEvents.Sum(e => e.Revenue);
        }

        // 4. Profile
        viewModel.Profile = new ProfileViewModel
        {
            UserName = user.UserName ?? string.Empty,
            FullName = user.FullName,
            Email = user.Email ?? string.Empty,
            PhoneNumber = user.PhoneNumber,
            DateOfBirth = user.DateOfBirth,
            ProfilePictureUrl = user.ProfilePictureUrl
        };

        return View(viewModel);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateProfile(ProfileViewModel model, IFormFile? profilePicture)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null)
        {
            return RedirectToAction("Login", "Account");
        }

        if (ModelState.IsValid)
        {
            user.FullName = model.FullName;
            user.PhoneNumber = model.PhoneNumber;
            user.DateOfBirth = model.DateOfBirth.Kind == DateTimeKind.Unspecified 
                ? DateTime.SpecifyKind(model.DateOfBirth, DateTimeKind.Utc) 
                : model.DateOfBirth.ToUniversalTime();

            // Handle profile picture upload
            if (profilePicture != null && profilePicture.Length > 0)
            {
                // Validate file size (5MB max)
                if (profilePicture.Length > 5 * 1024 * 1024)
                {
                    ModelState.AddModelError("", "Profile picture must be less than 5MB.");
                    return RedirectToAction("Index");
                }

                // Validate file type
                var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
                var fileExtension = Path.GetExtension(profilePicture.FileName).ToLowerInvariant();
                if (!allowedExtensions.Contains(fileExtension))
                {
                    ModelState.AddModelError("", "Only JPEG, PNG, GIF, and WebP formats are supported.");
                    return RedirectToAction("Index");
                }

                var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");
                if (!Directory.Exists(uploadsFolder))
                {
                    Directory.CreateDirectory(uploadsFolder);
                }

                // Delete old profile picture if exists
                if (!string.IsNullOrEmpty(user.ProfilePictureUrl))
                {
                    var oldFilePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", user.ProfilePictureUrl.TrimStart('/'));
                    if (System.IO.File.Exists(oldFilePath))
                    {
                        System.IO.File.Delete(oldFilePath);
                    }
                }

                var uniqueFileName = $"{user.Id}_{Guid.NewGuid()}{fileExtension}";
                var filePath = Path.Combine(uploadsFolder, uniqueFileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await profilePicture.CopyToAsync(stream);
                }

                user.ProfilePictureUrl = $"/uploads/{uniqueFileName}";
            }

            var result = await _userManager.UpdateAsync(user);
            if (result.Succeeded)
            {
                TempData["Success"] = "Profile updated successfully!";
            }
            else
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError("", error.Description);
                }
            }
        }

        return RedirectToAction("Index");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateRating(int purchaseId, int rating)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null)
        {
            return Json(new { success = false, message = "User not found" });
        }

        var purchase = await _context.Purchases
            .FirstOrDefaultAsync(p => p.PurchaseId == purchaseId && p.UserId == user.Id);

        if (purchase == null)
        {
            return Json(new { success = false, message = "Purchase not found" });
        }

        if (rating < 1 || rating > 5)
        {
            return Json(new { success = false, message = "Rating must be between 1 and 5" });
        }

        purchase.Rating = rating;
        await _context.SaveChangesAsync();

        return Json(new { success = true, message = "Rating updated successfully" });
    }

    [HttpGet]
    public async Task<IActionResult> DownloadTicket(int purchaseId)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null)
        {
            return RedirectToAction("Login", "Account");
        }

        var purchase = await _context.Purchases
            .Include(p => p.Event)
            .FirstOrDefaultAsync(p => p.PurchaseId == purchaseId && p.UserId == user.Id);

        if (purchase == null || purchase.Event == null)
        {
            return NotFound();
        }

        // Generate printable PDF ticket (HTML format optimized for printing/PDF conversion)
        var qrCodeBase64 = GenerateQRCode($"{purchase.PurchaseId}|{purchase.EventId}|{user.Id}");
        var htmlContent = $@"
<!DOCTYPE html>
<html>
<head>
    <meta charset='utf-8'>
    <title>Ticket #{purchase.PurchaseId}</title>
    <style>
        @media print {{
            @page {{ margin: 0.5cm; size: A4; }}
            body {{ margin: 0; }}
        }}
        body {{ 
            font-family: 'Segoe UI', Arial, sans-serif; 
            padding: 20px; 
            max-width: 800px; 
            margin: 0 auto;
            background: #f5f5f5;
        }}
        .ticket {{ 
            background: white;
            border: 3px solid #007bff;
            border-radius: 10px;
            padding: 30px;
            box-shadow: 0 4px 6px rgba(0,0,0,0.1);
        }}
        .header {{ 
            text-align: center; 
            border-bottom: 3px solid #007bff; 
            padding-bottom: 15px; 
            margin-bottom: 25px; 
        }}
        .header h1 {{
            color: #007bff;
            margin: 0;
            font-size: 28px;
        }}
        .header p {{
            color: #666;
            margin: 5px 0 0 0;
        }}
        .qr-code {{ 
            text-align: center; 
            margin: 25px 0;
            padding: 15px;
            background: #f8f9fa;
            border-radius: 8px;
        }}
        .qr-code img {{
            max-width: 250px;
            height: auto;
        }}
        .details {{ 
            margin: 25px 0;
            display: grid;
            grid-template-columns: 1fr 1fr;
            gap: 15px;
        }}
        .detail-item {{
            padding: 10px;
            background: #f8f9fa;
            border-radius: 5px;
        }}
        .detail-item strong {{
            display: block;
            color: #007bff;
            margin-bottom: 5px;
            font-size: 12px;
            text-transform: uppercase;
        }}
        .detail-item span {{
            font-size: 16px;
            color: #333;
        }}
        .footer {{
            text-align: center;
            margin-top: 25px;
            padding-top: 15px;
            border-top: 2px dashed #ccc;
            color: #666;
            font-size: 12px;
        }}
        .purchase-id {{
            background: #007bff;
            color: white;
            padding: 10px 20px;
            border-radius: 5px;
            display: inline-block;
            margin-top: 10px;
            font-weight: bold;
        }}
    </style>
</head>
<body>
    <div class='ticket'>
        <div class='header'>
            <h1>🎫 Virtual Event Ticket</h1>
            <p>Valid Entry Pass</p>
        </div>
        <div class='qr-code'>
            <img src='data:image/png;base64,{qrCodeBase64}' alt='QR Code' />
            <p style='margin-top: 10px; color: #666; font-size: 12px;'>Scan this code for event entry</p>
        </div>
        <div class='details'>
            <div class='detail-item'>
                <strong>Event Name</strong>
                <span>{WebUtility.HtmlEncode(purchase.Event.Name)}</span>
            </div>
            <div class='detail-item'>
                <strong>Event Date</strong>
                <span>{purchase.Event.StartDate:MMMM dd, yyyy 'at' hh:mm tt}</span>
            </div>
            <div class='detail-item'>
                <strong>Ticket Quantity</strong>
                <span>{purchase.TicketQuantity} ticket(s)</span>
            </div>
            <div class='detail-item'>
                <strong>Total Amount</strong>
                <span>${purchase.TotalCost:F2}</span>
            </div>
            <div class='detail-item'>
                <strong>Purchased By</strong>
                <span>{WebUtility.HtmlEncode(user.FullName)}</span>
            </div>
            <div class='detail-item'>
                <strong>Email</strong>
                <span>{WebUtility.HtmlEncode(user.Email ?? "N/A")}</span>
            </div>
        </div>
        <div class='footer'>
            <div class='purchase-id'>Purchase ID: #{purchase.PurchaseId}</div>
            <p style='margin-top: 15px;'>Thank you for your purchase!<br>Please bring this ticket to the event.</p>
        </div>
    </div>
</body>
</html>";

        var bytes = Encoding.UTF8.GetBytes(htmlContent);
        return File(bytes, "text/html", $"Ticket_{purchaseId}.html");
    }

    private string GenerateQRCode(string data)
    {
        using var qrGenerator = new QRCodeGenerator();
        var qrCodeData = qrGenerator.CreateQrCode(data, QRCodeGenerator.ECCLevel.Q);
        using var qrCode = new PngByteQRCode(qrCodeData);
        var byteImage = qrCode.GetGraphic(20);
        return Convert.ToBase64String(byteImage);
    }
}
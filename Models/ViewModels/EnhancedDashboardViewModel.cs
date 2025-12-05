using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace VirtualEventTicketingSystem.Models.ViewModels;

public class EnhancedDashboardViewModel
{
    // My Tickets Section
    public List<MyTicketViewModel> MyTickets { get; set; } = new();
    
    // Purchase History Section
    public List<PurchaseHistoryViewModel> PurchaseHistory { get; set; } = new();
    
    // My Events Section (Organizers only)
    public List<MyEventViewModel> MyEvents { get; set; } = new();
    public decimal TotalRevenue { get; set; }
    
    // Profile Section
    public ProfileViewModel Profile { get; set; } = new();
}

public class MyTicketViewModel
{
    public int PurchaseId { get; set; }
    public string EventName { get; set; } = string.Empty;
    public DateTime EventDate { get; set; }
    public DateTime? EventTime { get; set; }
    public int TicketQuantity { get; set; }
    public decimal TotalCost { get; set; }
    public string QRCodeData { get; set; } = string.Empty; // Base64 QR code
    public int EventId { get; set; }
}

public class PurchaseHistoryViewModel
{
    public int PurchaseId { get; set; }
    public string EventName { get; set; } = string.Empty;
    public DateTime PurchaseDate { get; set; }
    public DateTime EventDate { get; set; }
    public int TicketQuantity { get; set; }
    public decimal TotalCost { get; set; }
    public int? Rating { get; set; }
    public bool IsPastEvent { get; set; }
}

public class MyEventViewModel
{
    public int EventId { get; set; }
    public string EventName { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public int AvailableTickets { get; set; }
    public int TotalTicketsSold { get; set; }
    public decimal Revenue { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? OrganizerName { get; set; } // For Admins to see who created the event
}

public class ProfileViewModel
{
    [Required]
    [StringLength(256, MinimumLength = 3, ErrorMessage = "Username must be between 3 and 256 characters.")]
    [RegularExpression(@"^[a-zA-Z0-9_]+$", ErrorMessage = "Username can only contain letters, numbers, and underscores.")]
    public string UserName { get; set; } = string.Empty;
    
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public DateTime DateOfBirth { get; set; }
    public string? ProfilePictureUrl { get; set; }
}


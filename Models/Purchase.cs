using System;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace VirtualEventTicketingSystem.Models
{
    public class Purchase
    {
        public int PurchaseId { get; set; }
        
    
        [StringLength(100)]
        public required string? GuestName { get; set; } 
        
       
        [EmailAddress]
        [StringLength(100)]
        public required string? GuestEmail { get; set; }
        
        public DateTime PurchaseDate { get; set; } = DateTime.UtcNow;
        
        [Range(0, double.MaxValue)]
        public decimal TotalCost { get; set; }
        
        [Range(1, int.MaxValue)]
        public int TicketQuantity { get; set; }
        
        [Range(1, 5, ErrorMessage = "Rating must be between 1 and 5")]
        public int? Rating { get; set; }
        
        // Foreign key
        public int EventId { get; set; }
        
        public string? UserId { get; set; }
        
        // Navigation 
        [BindNever]
        public virtual Event? Event { get; set; }
        public virtual ApplicationUser? User { get; set; }
    }
}

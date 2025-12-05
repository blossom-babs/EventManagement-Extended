using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace VirtualEventTicketingSystem.Models
{
    public class Event
    {
        public int EventId { get; set; }
        
        [Required]
        public string Name { get; set; } = string.Empty;
        
        public string? Description { get; set; }
        
        [DataType(DataType.Date)]
        public DateTime StartDate { get; set; }
        
        [DataType(DataType.Date)]
        public DateTime? EndDate { get; set; }
        
        [DataType(DataType.Time)]
        public DateTime? Time { get; set; }
        
        [Range(0, double.MaxValue)]
        public decimal TicketPrice { get; set; }
        
        [Range(0, int.MaxValue)]
        public int AvailableTickets { get; set; }
        
        [Required]
        [Range(1, int.MaxValue, ErrorMessage = "Please select a category")]
        public int CategoryId { get; set; }
        public string? Status { get; set; }
        
        // Organizer who created this event (null for admin-created events)
        public string? OrganizerId { get; set; }
        
        [BindNever]
        public virtual Category? Category { get; set; }
        [BindNever]
        public virtual ApplicationUser? Organizer { get; set; }
        public virtual ICollection<Purchase> Purchases { get; set; } = new List<Purchase>();
    }
}
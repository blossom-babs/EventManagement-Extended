using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace VirtualEventTicketingSystem.Models;

public class ApplicationUser : IdentityUser
{
    [Required]
    [MaxLength(200)]
    public string FullName { get; set; } = string.Empty;
    
    [DataType(DataType.Date)]
    public DateTime DateOfBirth { get; set; }

    [MaxLength(500)]
    public string? ProfilePictureUrl { get; set; }
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    // Navigation Property
    public virtual ICollection<Purchase> Purchases { get; set; } = new List<Purchase>();
}
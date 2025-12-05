using System;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VirtualEventTicketingSystem.Models;

namespace VirtualEventTicketingSystem.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
    {

    }
    
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        
        // Configure all DateTime properties to use 'timestamp with time zone'
        // and ensure they are stored as UTC (required by PostgreSQL)
        modelBuilder.Entity<Event>()
            .Property(e => e.StartDate)
            .HasColumnType("timestamp with time zone")
            .HasConversion(
                v => v.Kind == DateTimeKind.Unspecified ? DateTime.SpecifyKind(v, DateTimeKind.Utc) : v.ToUniversalTime(),
                v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
            
        modelBuilder.Entity<Event>()
            .Property(e => e.EndDate)
            .HasColumnType("timestamp with time zone")
            .HasConversion(
                v => v.HasValue ? (v.Value.Kind == DateTimeKind.Unspecified ? DateTime.SpecifyKind(v.Value, DateTimeKind.Utc) : v.Value.ToUniversalTime()) : v,
                v => v.HasValue ? DateTime.SpecifyKind(v.Value, DateTimeKind.Utc) : v);
            
        modelBuilder.Entity<Event>()
            .Property(e => e.Time)
            .HasColumnType("timestamp with time zone")
            .HasConversion(
                v => v.HasValue ? (v.Value.Kind == DateTimeKind.Unspecified ? DateTime.SpecifyKind(v.Value, DateTimeKind.Utc) : v.Value.ToUniversalTime()) : v,
                v => v.HasValue ? DateTime.SpecifyKind(v.Value, DateTimeKind.Utc) : v);
            
        modelBuilder.Entity<Purchase>()
            .Property(p => p.PurchaseDate)
            .HasColumnType("timestamp with time zone")
            .HasConversion(
                v => v.Kind == DateTimeKind.Unspecified ? DateTime.SpecifyKind(v, DateTimeKind.Utc) : v.ToUniversalTime(),
                v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
        
        // Configure ApplicationUser date fields
        modelBuilder.Entity<ApplicationUser>()
            .Property(u => u.CreatedAt)
            .HasColumnType("timestamp with time zone")
            .HasConversion(
                v => v.Kind == DateTimeKind.Unspecified ? DateTime.SpecifyKind(v, DateTimeKind.Utc) : v.ToUniversalTime(),
                v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
        
        modelBuilder.Entity<ApplicationUser>()
            .Property(u => u.DateOfBirth)
            .HasColumnType("timestamp with time zone")
            .HasConversion(
                v => v.Kind == DateTimeKind.Unspecified ? DateTime.SpecifyKind(v, DateTimeKind.Utc) : v.ToUniversalTime(),
                v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
        
        // Configure Event-Category relationship
        modelBuilder.Entity<Event>()
            .HasOne(e => e.Category)
            .WithMany(c => c.Events)
            .HasForeignKey(e => e.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);
            
        // Configure Event-Organizer relationship
        modelBuilder.Entity<Event>()
            .HasOne(e => e.Organizer)
            .WithMany()
            .HasForeignKey(e => e.OrganizerId)
            .OnDelete(DeleteBehavior.SetNull);
            
        // Configure Event-Purchase relationship
        modelBuilder.Entity<Purchase>()
            .HasOne(p => p.Event)
            .WithMany(e => e.Purchases)
            .HasForeignKey(p => p.EventId)
            .OnDelete(DeleteBehavior.Restrict);
            
        // Configure constraints
        modelBuilder.Entity<Event>()
            .Property(e => e.TicketPrice)
            .HasPrecision(10, 2);
            
        modelBuilder.Entity<Purchase>()
            .Property(p => p.TotalCost)
            .HasPrecision(10, 2);
    }
    public DbSet<Event> Events { get; set; }
    public DbSet<Category> Categories { get; set; }
    public DbSet<Purchase> Purchases { get; set; }
}

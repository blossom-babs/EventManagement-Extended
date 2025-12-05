using System.ComponentModel.DataAnnotations;
using VirtualEventTicketingSystem.Models;
using Xunit;

namespace VirtualEventTicketingSystem.Tests.Models;

public class PurchaseTests
{
    [Fact]
    public void Purchase_ShouldHaveValidRating()
    {
        // Arrange
        var purchase = new Purchase
        {
            GuestName = "Test User",
            GuestEmail = "test@example.com",
            TicketQuantity = 2,
            EventId = 1,
            TotalCost = 100,
            Rating = 6 // Invalid - should be 1-5
        };

        // Act
        var validationResults = ValidateModel(purchase);

        // Assert
        Assert.Contains(validationResults, v => v.MemberNames.Contains("Rating"));
    }

    [Fact]
    public void Purchase_ShouldHaveValidTicketQuantity()
    {
        // Arrange
        var purchase = new Purchase
        {
            GuestName = "Test User",
            GuestEmail = "test@example.com",
            TicketQuantity = 0, // Invalid
            EventId = 1,
            TotalCost = 100
        };

        // Act
        var validationResults = ValidateModel(purchase);

        // Assert
        Assert.Contains(validationResults, v => v.MemberNames.Contains("TicketQuantity"));
    }

    [Fact]
    public void Purchase_ShouldHaveValidEmail()
    {
        // Arrange
        var purchase = new Purchase
        {
            GuestName = "Test User",
            GuestEmail = "invalid-email", // Invalid
            TicketQuantity = 2,
            EventId = 1,
            TotalCost = 100
        };

        // Act
        var validationResults = ValidateModel(purchase);

        // Assert
        Assert.Contains(validationResults, v => v.MemberNames.Contains("GuestEmail"));
    }

    private IList<ValidationResult> ValidateModel(object model)
    {
        var validationResults = new List<ValidationResult>();
        var ctx = new ValidationContext(model, null, null);
        Validator.TryValidateObject(model, ctx, validationResults, true);
        return validationResults;
    }
}


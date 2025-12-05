using System.ComponentModel.DataAnnotations;
using VirtualEventTicketingSystem.Models;
using Xunit;

namespace VirtualEventTicketingSystem.Tests.Models;

public class EventTests
{
    [Fact]
    public void Event_ShouldHaveRequiredName()
    {
        // Arrange
        var eventItem = new Event();

        // Act
        var validationResults = ValidateModel(eventItem);

        // Assert
        Assert.Contains(validationResults, v => v.MemberNames.Contains("Name"));
    }

    [Fact]
    public void Event_ShouldHaveValidTicketPrice()
    {
        // Arrange
        var eventItem = new Event
        {
            Name = "Test Event",
            TicketPrice = -10,
            AvailableTickets = 100,
            CategoryId = 1,
            StartDate = DateTime.UtcNow
        };

        // Act
        var validationResults = ValidateModel(eventItem);

        // Assert
        Assert.Contains(validationResults, v => v.MemberNames.Contains("TicketPrice"));
    }

    [Fact]
    public void Event_ShouldHaveValidCategoryId()
    {
        // Arrange
        var eventItem = new Event
        {
            Name = "Test Event",
            TicketPrice = 50,
            AvailableTickets = 100,
            CategoryId = 0, // Invalid
            StartDate = DateTime.UtcNow
        };

        // Act
        var validationResults = ValidateModel(eventItem);

        // Assert
        Assert.Contains(validationResults, v => v.MemberNames.Contains("CategoryId"));
    }

    private IList<ValidationResult> ValidateModel(object model)
    {
        var validationResults = new List<ValidationResult>();
        var ctx = new ValidationContext(model, null, null);
        Validator.TryValidateObject(model, ctx, validationResults, true);
        return validationResults;
    }
}


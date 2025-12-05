using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using VirtualEventTicketingSystem.Controllers;
using VirtualEventTicketingSystem.Data;
using VirtualEventTicketingSystem.Models;
using Xunit;

namespace VirtualEventTicketingSystem.Tests.Controllers;

public class EventControllerTests
{
    private ApplicationDbContext GetInMemoryDbContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        var context = new ApplicationDbContext(options);
        
        // Seed test data
        var category = new Category { CategoryId = 1, Name = "Test Category" };
        context.Categories.Add(category);
        context.Events.Add(new Event
        {
            EventId = 1,
            Name = "Test Event",
            CategoryId = 1,
            TicketPrice = 50,
            AvailableTickets = 100,
            StartDate = DateTime.SpecifyKind(DateTime.UtcNow.AddDays(7), DateTimeKind.Utc)
        });
        context.SaveChanges();

        return context;
    }

    private Mock<UserManager<ApplicationUser>> GetMockUserManager()
    {
        var store = new Mock<IUserStore<ApplicationUser>>();
        var mockUserManager = new Mock<UserManager<ApplicationUser>>(
            store.Object,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null);
        
        return mockUserManager;
    }

    [Fact]
    public void Index_ReturnsViewWithEvents()
    {
        // Arrange
        var context = GetInMemoryDbContext();
        var mockUserManager = GetMockUserManager();
        var controller = new EventController(context, mockUserManager.Object);

        // Act
        var result = controller.Index();

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsAssignableFrom<List<Event>>(viewResult.Model);
        Assert.Single(model);
    }

    [Fact]
    public void Details_ReturnsNotFound_WhenEventDoesNotExist()
    {
        // Arrange
        var context = GetInMemoryDbContext();
        var mockUserManager = GetMockUserManager();
        var controller = new EventController(context, mockUserManager.Object);

        // Act
        var result = controller.Details(999);

        // Assert
        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public void Details_ReturnsView_WhenEventExists()
    {
        // Arrange
        var context = GetInMemoryDbContext();
        var mockUserManager = GetMockUserManager();
        var controller = new EventController(context, mockUserManager.Object);

        // Act
        var result = controller.Details(1);

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<Event>(viewResult.Model);
        Assert.Equal(1, model.EventId);
    }
}
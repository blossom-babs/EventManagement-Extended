using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using VirtualEventTicketingSystem.Controllers;
using VirtualEventTicketingSystem.Data;
using VirtualEventTicketingSystem.Models;
using VirtualEventTicketingSystem.Models.ViewModels;
using Xunit;

namespace VirtualEventTicketingSystem.Tests.Controllers
{
    public class PurchaseControllerTests : IDisposable
    {
        private readonly ApplicationDbContext _context;
        private readonly Mock<UserManager<ApplicationUser>> _mockUserManager;
        private readonly Mock<ILogger<PurchaseController>> _mockLogger;
        private readonly PurchaseController _controller;
        private readonly ApplicationUser _testUser;
        private readonly ApplicationUser _testAdmin;

        public PurchaseControllerTests()
        {
            // Setup in-memory database
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;
            _context = new ApplicationDbContext(options);

            // Setup mock UserManager
            _mockUserManager = GetMockUserManager();
            _mockLogger = new Mock<ILogger<PurchaseController>>();

            // Create test users
            _testUser = new ApplicationUser
            {
                Id = "test-user-id",
                UserName = "testuser",
                Email = "test@example.com",
                FullName = "Test User",
                DateOfBirth = DateTime.UtcNow.AddYears(-25),
                CreatedAt = DateTime.UtcNow
            };

            _testAdmin = new ApplicationUser
            {
                Id = "admin-user-id",
                UserName = "admin",
                Email = "admin@example.com",
                FullName = "Admin User",
                DateOfBirth = DateTime.UtcNow.AddYears(-30),
                CreatedAt = DateTime.UtcNow
            };

            // Setup controller
            _controller = new PurchaseController(_context, _mockUserManager.Object, _mockLogger.Object);
            
            // Setup controller context with TempData
            _controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext()
            };
            _controller.TempData = new TempDataDictionary(_controller.HttpContext, Mock.Of<ITempDataProvider>());

            // Seed test data
            SeedTestData();
        }

        private void SeedTestData()
        {
            var category = new Category
            {
                CategoryId = 1,
                Name = "Technology",
                Description = "Tech events"
            };

            var testEvent = new Event
            {
                EventId = 1,
                Name = "Test Event",
                Description = "Test Description",
                StartDate = DateTime.UtcNow.AddDays(30),
                Time = DateTime.Today.AddHours(10),
                TicketPrice = 50.00m,
                AvailableTickets = 100,
                CategoryId = 1,
                Category = category,
                OrganizerId = _testUser.Id,
                Status = "Active",
            };

            var soldOutEvent = new Event
            {
                EventId = 2,
                Name = "Sold Out Event",
                Description = "No tickets left",
                StartDate = DateTime.UtcNow.AddDays(15),
                Time =  DateTime.Today.AddHours(10),
                TicketPrice = 75.00m,
                AvailableTickets = 0,
                CategoryId = 1,
                Category = category,
                OrganizerId = _testUser.Id,
                Status = "Sold Out",
            };

            var existingPurchase = new Purchase
            {
                PurchaseId = 1,
                EventId = 1,
                Event = testEvent,
                UserId = _testUser.Id,
                TicketQuantity = 2,
                TotalCost = 100.00m,
                PurchaseDate = DateTime.UtcNow.AddDays(-5),
                GuestName = _testUser.FullName,
                GuestEmail = _testUser.Email ?? ""
            };

            _context.Categories.Add(category);
            _context.Events.AddRange(testEvent, soldOutEvent);
            _context.Purchases.Add(existingPurchase);
            _context.SaveChanges();
        }

        private Mock<UserManager<ApplicationUser>> GetMockUserManager()
        {
            var store = new Mock<IUserStore<ApplicationUser>>();
            return new Mock<UserManager<ApplicationUser>>(
                store.Object, null, null, null, null, null, null, null, null);
        }

        private void SetupUserContext(ApplicationUser user, bool isAdmin = false)
        {
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id),
                new Claim(ClaimTypes.Name, user.UserName ?? ""),
                new Claim(ClaimTypes.Email, user.Email ?? "")
            };

            if (isAdmin)
            {
                claims.Add(new Claim(ClaimTypes.Role, "Admin"));
            }
            else
            {
                claims.Add(new Claim(ClaimTypes.Role, "Attendee"));
            }

            var identity = new ClaimsIdentity(claims, "TestAuthType");
            var claimsPrincipal = new ClaimsPrincipal(identity);

            _controller.ControllerContext.HttpContext.User = claimsPrincipal;
            _mockUserManager.Setup(x => x.GetUserAsync(It.IsAny<ClaimsPrincipal>()))
                .ReturnsAsync(user);
        }

        // ==================== INDEX TESTS ====================

        [Fact]
        public void Index_ReturnsViewWithPurchases()
        {
            // Arrange
            SetupUserContext(_testAdmin, isAdmin: true);

            // Act
            var result = _controller.Index();

            // Assert
            var viewResult = Assert.IsType<ViewResult>(result);
            var model = Assert.IsAssignableFrom<List<Purchase>>(viewResult.Model);
            Assert.NotEmpty(model);
        }

        // ==================== MY PURCHASES TESTS ====================

        [Fact]
        public async Task MyPurchases_WithValidUser_ReturnsUserPurchases()
        {
            // Arrange
            SetupUserContext(_testUser);

            // Act
            var result = await _controller.MyPurchases();

            // Assert
            var viewResult = Assert.IsType<ViewResult>(result);
            var model = Assert.IsAssignableFrom<List<Purchase>>(viewResult.Model);
            Assert.All(model, p => Assert.Equal(_testUser.Id, p.UserId));
        }

        [Fact]
        public async Task MyPurchases_WithNoUser_RedirectsToLogin()
        {
            // Arrange
            _mockUserManager.Setup(x => x.GetUserAsync(It.IsAny<ClaimsPrincipal>()))
                .ReturnsAsync((ApplicationUser?)null);

            // Act
            var result = await _controller.MyPurchases();

            // Assert
            var redirectResult = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("Login", redirectResult.ActionName);
            Assert.Equal("Account", redirectResult.ControllerName);
        }

        // ==================== CREATE (GET) TESTS ====================

        [Fact]
        public async Task Create_Get_WithValidEvent_ReturnsViewWithPurchase()
        {
            // Arrange
            SetupUserContext(_testUser);

            // Act
            var result = await _controller.Create(1);

            // Assert
            var viewResult = Assert.IsType<ViewResult>(result);
            var model = Assert.IsType<Purchase>(viewResult.Model);
            Assert.Equal(1, model.EventId);
            Assert.NotNull(model.Event);
        }

        [Fact]
        public async Task Create_Get_WithInvalidEvent_ReturnsNotFound()
        {
            // Arrange
            SetupUserContext(_testUser);

            // Act
            var result = await _controller.Create(999);

            // Assert
            Assert.IsType<NotFoundResult>(result);
        }

        [Fact]
        public async Task Create_Get_WithSoldOutEvent_RedirectsWithError()
        {
            // Arrange
            SetupUserContext(_testUser);

            // Act
            var result = await _controller.Create(2);

            // Assert
            var redirectResult = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("Index", redirectResult.ActionName);
            Assert.Equal("Event", redirectResult.ControllerName);
            Assert.True(_controller.TempData.ContainsKey("Error"));
        }

        // ==================== CREATE (POST) TESTS ====================

        [Fact]
        public async Task Create_Post_WithValidData_CreatesPurchaseAndRedirects()
        {
            // Arrange
            SetupUserContext(_testUser);
            var purchase = new Purchase
            {
                EventId = 1,
                TicketQuantity = 3,
                GuestName = "Guest User",
                GuestEmail = "guest@example.com"
            };
            var initialTicketCount = _context.Events.Find(1)!.AvailableTickets;

            // Act
            var result = await _controller.Create(purchase);

            // Assert
            var redirectResult = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("Confirmation", redirectResult.ActionName);
            
            // Verify purchase was created
            var createdPurchase = _context.Purchases
                .OrderByDescending(p => p.PurchaseId)
                .First();
            Assert.Equal(3, createdPurchase.TicketQuantity);
            Assert.Equal(_testUser.Id, createdPurchase.UserId);
            
            // Verify tickets were decremented
            var eventItem = _context.Events.Find(1);
            Assert.Equal(initialTicketCount - 3, eventItem!.AvailableTickets);
        }

        [Fact]
        public async Task Create_Post_WithTooManyTickets_ReturnsViewWithError()
        {
            // Arrange
            SetupUserContext(_testUser);
            var purchase = new Purchase
            {
                EventId = 1,
                TicketQuantity = 200, // More than available
                GuestName = "Guest User",
                GuestEmail = "guest@example.com"
            };

            // Act
            var result = await _controller.Create(purchase);

            // Assert
            var viewResult = Assert.IsType<ViewResult>(result);
            Assert.False(_controller.ModelState.IsValid);
            Assert.True(_controller.ModelState.ContainsKey("TicketQuantity"));
        }

        [Fact]
        public async Task Create_Post_WithZeroTickets_ReturnsViewWithError()
        {
            // Arrange
            SetupUserContext(_testUser);
            var purchase = new Purchase
            {
                EventId = 1,
                TicketQuantity = 0,
                GuestName = "Guest User",
                GuestEmail = "guest@example.com"
            };

            // Act
            var result = await _controller.Create(purchase);

            // Assert
            var viewResult = Assert.IsType<ViewResult>(result);
            Assert.False(_controller.ModelState.IsValid);
            Assert.True(_controller.ModelState.ContainsKey("TicketQuantity"));
        }

        [Fact]
        public async Task Create_Post_EventBecomesSoldOut_UpdatesStatus()
        {
            // Arrange
            SetupUserContext(_testUser);
            var eventItem = _context.Events.Find(1)!;
            var purchase = new Purchase
            {
                EventId = 1,
                TicketQuantity = eventItem.AvailableTickets, // Buy all remaining tickets
                GuestName = "Guest User",
                GuestEmail = "guest@example.com"
            };

            // Act
            var result = await _controller.Create(purchase);

            // Assert
            var redirectResult = Assert.IsType<RedirectToActionResult>(result);
            var updatedEvent = _context.Events.Find(1);
            Assert.Equal(0, updatedEvent!.AvailableTickets);
            Assert.Equal("Sold Out", updatedEvent.Status);
        }

        // ==================== CONFIRMATION TESTS ====================

        [Fact]
        public void Confirmation_WithValidId_ReturnsView()
        {
            // Arrange
            SetupUserContext(_testUser);

            // Act
            var result = _controller.Confirmation(1);

            // Assert
            var viewResult = Assert.IsType<ViewResult>(result);
            var model = Assert.IsType<Purchase>(viewResult.Model);
            Assert.Equal(1, model.PurchaseId);
        }

        [Fact]
        public void Confirmation_WithInvalidId_ReturnsNotFound()
        {
            // Arrange
            SetupUserContext(_testUser);

            // Act
            var result = _controller.Confirmation(999);

            // Assert
            Assert.IsType<NotFoundResult>(result);
        }

        // ==================== DETAILS TESTS ====================

        [Fact]
        public async Task Details_UserCanViewOwnPurchase_ReturnsView()
        {
            // Arrange
            SetupUserContext(_testUser);

            // Act
            var result = await _controller.Details(1);

            // Assert
            var viewResult = Assert.IsType<ViewResult>(result);
            var model = Assert.IsType<Purchase>(viewResult.Model);
            Assert.Equal(1, model.PurchaseId);
        }

        [Fact]
        public async Task Details_UserCannotViewOthersPurchase_ReturnsForbid()
        {
            // Arrange
            var otherUser = new ApplicationUser
            {
                Id = "other-user-id",
                UserName = "otheruser",
                Email = "other@example.com",
                FullName = "Other User",
                DateOfBirth = DateTime.UtcNow.AddYears(-20),
                CreatedAt = DateTime.UtcNow
            };
            SetupUserContext(otherUser);

            // Act
            var result = await _controller.Details(1);

            // Assert
            Assert.IsType<ForbidResult>(result);
        }

        [Fact]
        public async Task Details_AdminCanViewAnyPurchase_ReturnsView()
        {
            // Arrange
            SetupUserContext(_testAdmin, isAdmin: true);

            // Act
            var result = await _controller.Details(1);

            // Assert
            var viewResult = Assert.IsType<ViewResult>(result);
            var model = Assert.IsType<Purchase>(viewResult.Model);
            Assert.Equal(1, model.PurchaseId);
        }

        // ==================== CANCEL TESTS ====================

        [Fact]
        public void Cancel_WithValidPurchase_DeletesPurchaseAndRestoresTickets()
        {
            // Arrange
            SetupUserContext(_testUser);
            var eventItem = _context.Events.Find(1)!;
            var initialTicketCount = eventItem.AvailableTickets;
            var purchaseToCancel = _context.Purchases.Find(1)!;
            var ticketsToRestore = purchaseToCancel.TicketQuantity;

            // Act
            var result = _controller.Cancel(1);

            // Assert
            var redirectResult = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("Index", redirectResult.ActionName);
            
            // Verify purchase was deleted
            var deletedPurchase = _context.Purchases.Find(1);
            Assert.Null(deletedPurchase);
            
            // Verify tickets were restored
            var updatedEvent = _context.Events.Find(1);
            Assert.Equal(initialTicketCount + ticketsToRestore, updatedEvent!.AvailableTickets);
            
            // Verify success message
            Assert.True(_controller.TempData.ContainsKey("Success"));
        }

        [Fact]
        public void Cancel_WithInvalidPurchase_ReturnsNotFound()
        {
            // Arrange
            SetupUserContext(_testUser);

            // Act
            var result = _controller.Cancel(999);

            // Assert
            Assert.IsType<NotFoundResult>(result);
        }

        [Fact]
        public void Cancel_SoldOutEventGetsTicketsBack_UpdatesStatusToActive()
        {
            // Arrange
            SetupUserContext(_testUser);
            
            // Create a purchase for the sold out event
            var soldOutPurchase = new Purchase
            {
                PurchaseId = 10,
                EventId = 2,
                UserId = _testUser.Id,
                TicketQuantity = 5,
                TotalCost = 375.00m,
                PurchaseDate = DateTime.UtcNow,
                GuestName = _testUser.FullName,
                GuestEmail = _testUser.Email ?? ""
            };
            _context.Purchases.Add(soldOutPurchase);
            _context.SaveChanges();

            // Act
            var result = _controller.Cancel(10);

            // Assert
            var redirectResult = Assert.IsType<RedirectToActionResult>(result);
            var updatedEvent = _context.Events.Find(2);
            Assert.Equal("Active", updatedEvent!.Status);
            Assert.Equal(5, updatedEvent.AvailableTickets);
        }

        // ==================== CHECKOUT TESTS ====================

        [Fact]
        public async Task Checkout_Get_WithValidUser_ReturnsView()
        {
            // Arrange
            SetupUserContext(_testUser);

            // Act
            var result = await _controller.Checkout();

            // Assert
            Assert.IsType<ViewResult>(result);
        }

        [Fact]
        public async Task Checkout_Get_WithNoUser_RedirectsToLogin()
        {
            // Arrange
            _mockUserManager.Setup(x => x.GetUserAsync(It.IsAny<ClaimsPrincipal>()))
                .ReturnsAsync((ApplicationUser?)null);

            // Act
            var result = await _controller.Checkout();

            // Assert
            var redirectResult = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("Login", redirectResult.ActionName);
            Assert.Equal("Account", redirectResult.ControllerName);
        }

        // ==================== PROCESS CHECKOUT TESTS ====================

        [Fact]
        public async Task ProcessCheckout_WithValidCart_CreatesMultiplePurchases()
        {
            // Arrange
            SetupUserContext(_testUser);
            var cartItems = new List<CartItem>
            {
                new CartItem { EventId = 1, Quantity = 2 }
            };
            var initialPurchaseCount = _context.Purchases.Count();

            // Act
            var result = await _controller.ProcessCheckout(cartItems);

            // Assert
            var redirectResult = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("Confirmation", redirectResult.ActionName);
            
            // Verify purchases were created
            var newPurchaseCount = _context.Purchases.Count();
            Assert.Equal(initialPurchaseCount + 1, newPurchaseCount);
        }

        [Fact]
        public async Task ProcessCheckout_WithEmptyCart_RedirectsWithError()
        {
            // Arrange
            SetupUserContext(_testUser);
            var emptyCart = new List<CartItem>();

            // Act
            var result = await _controller.ProcessCheckout(emptyCart);

            // Assert
            var redirectResult = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("Index", redirectResult.ActionName);
            Assert.Equal("Home", redirectResult.ControllerName);
            Assert.True(_controller.TempData.ContainsKey("Error"));
        }

        public void Dispose()
        {
            _context.Database.EnsureDeleted();
            _context.Dispose();
        }
    }
}
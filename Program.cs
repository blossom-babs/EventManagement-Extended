using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Serilog;
using VirtualEventTicketingSystem.Data;
using VirtualEventTicketingSystem.Models;
using VirtualEventTicketingSystem.Services;

// Configure Serilog FIRST before building the app
Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .MinimumLevel.Override("Microsoft", Serilog.Events.LogEventLevel.Warning)
    .MinimumLevel.Override("Microsoft.Hosting.Lifetime", Serilog.Events.LogEventLevel.Information)
    .WriteTo.Console()
    .WriteTo.File(
        path: "Logs/log-.txt",
        rollingInterval: RollingInterval.Day,
        outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff} [{Level:u3}] {Message:lj}{NewLine}{Exception}")
    .CreateLogger();
try
{
    Log.Information("Starting Virtual Event Ticketing System");


var builder = WebApplication.CreateBuilder(args);

// Add Serilog
builder.Host.UseSerilog();

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddRazorPages();

// Get connection string
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");

Console.WriteLine($"===== CONNECTION STRING DEBUG =====");
Console.WriteLine($"Connection String: {(string.IsNullOrEmpty(connectionString) ? "NULL/EMPTY" : "FOUND")}");
Console.WriteLine($"===================================");

// Azure fallback: Check if connection string is in environment variables
if (string.IsNullOrEmpty(connectionString))
{
    // Azure stores connection strings with a prefix
    connectionString = Environment.GetEnvironmentVariable("SQLCONNSTR_DefaultConnection") 
                       ?? Environment.GetEnvironmentVariable("POSTGRESQLCONNSTR_DefaultConnection")
                       ?? Environment.GetEnvironmentVariable("MYSQLCONNSTR_DefaultConnection")
                       ?? Environment.GetEnvironmentVariable("CUSTOMCONNSTR_DefaultConnection");
}

if (string.IsNullOrEmpty(connectionString))
{
    throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
}


//DB connection
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql((connectionString )));

// Add Identity services
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
 // Password settings
 options.Password.RequireDigit = true;
 options.Password.RequireLowercase = true;
 options.Password.RequireUppercase = true;
 options.Password.RequireNonAlphanumeric = true;
 options.Password.RequiredLength = 5;
 
 // Lockout settings
 options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
 options.Lockout.MaxFailedAccessAttempts = 5;
 options.Lockout.AllowedForNewUsers = true;
 
 // User settings
 options.User.RequireUniqueEmail = true;
 
 // Sign-in settings
 options.SignIn.RequireConfirmedEmail = false; // Allow users to browse without email confirmation
 options.SignIn.RequireConfirmedAccount = false; // Allow users to browse without account confirmation
}).AddEntityFrameworkStores<ApplicationDbContext>().AddDefaultTokenProviders();


// configure application cookie
builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.HttpOnly = true;
    options.ExpireTimeSpan = TimeSpan.FromHours(24);
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.SlidingExpiration = true;
});
//  Email Sender Service
builder.Services.AddTransient<IEmailSender, EmailSender>();

// authorization policies
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("RequireAdminRole", policy => policy.RequireRole("Admin"));
    options.AddPolicy("RequireOrganizerRole", policy => policy.RequireRole("Organizer, Admin"));
    options.AddPolicy("RequireAttendeeRole", policy => policy.RequireRole("Organizer, Admin, Attendee"));
});

var app = builder.Build();

// Configure the HTTP request 
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}  else
{
    // Show detailed errors in development
    app.UseDeveloperExceptionPage();
}

// Add Serilog request logging
app.UseSerilogRequestLogging(options =>
{
    options.MessageTemplate = "HTTP {RequestMethod} {RequestPath} responded {StatusCode} in {Elapsed:0.0000} ms";
    options.GetLevel = (httpContext, elapsed, ex) => ex != null || httpContext.Response.StatusCode > 499
        ? Serilog.Events.LogEventLevel.Error
        : Serilog.Events.LogEventLevel.Information;
});

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

// Handle 404 errors
app.UseStatusCodePagesWithReExecute("/Home/NotFoundPage");

app.MapStaticAssets();

app.MapRazorPages(); // Add Razor Pages support for Identity

app.MapControllerRoute(
        name: "default",
        pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


// Only run seeding when actually running the app (not during EF migrations)
    var isEfCommand = Environment.GetCommandLineArgs().Any(arg => 
        arg.Contains("migrations", StringComparison.OrdinalIgnoreCase) || 
        arg.Contains("database", StringComparison.OrdinalIgnoreCase));

    if (!isEfCommand)
    {
    // Seed the database
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {

        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    
    // initialize existing data
    DbInitializer.Initialize(context);
    
    // Initialize roles and admin user
    var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
    var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
    await SeedRolesAndAdminAsync(userManager, roleManager);
    Log.Information("Database seeded successfully");
    }
    catch (Exception ex)
    {
        Log.Error(ex, "An error occurred while seeding the database");
    }

}
        
    }
app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Application terminated unexpectedly"); 
}
finally
{
    Log.CloseAndFlush();
}
// Method to seed roles and create initial admin user

async Task SeedRolesAndAdminAsync(UserManager<ApplicationUser> userManager, RoleManager<IdentityRole> roleManager)
{
    // create roles if they don't exist
    string[] roleNames = { "Admin", "Organizer", "Attendee" };

    foreach (var roleName in roleNames)
    {
        if (!await roleManager.RoleExistsAsync(roleName))
        {
            await roleManager.CreateAsync(new IdentityRole(roleName));
        }
    }
    
    // create default admin user
    var adminEmail = "admin@virtualeventticketing.com";
    var adminUser = await userManager.FindByEmailAsync(adminEmail);

    if (adminUser == null)
    {
        adminUser = new ApplicationUser
        {
            UserName = "System", // Use first name as username
            Email = adminEmail,
            FullName = "System Administrator",
            DateOfBirth = DateTime.SpecifyKind(new DateTime(1990, 1, 1), DateTimeKind.Utc),
            CreatedAt = DateTime.UtcNow,
            EmailConfirmed = true // Auto-confirm admin email
        };
        var result = await userManager.CreateAsync(adminUser, "Admin@123");
        if (result.Succeeded)
        {
            await userManager.AddToRoleAsync(adminUser, "Admin"); Console.WriteLine("Default admin user created successfully!");
            Console.WriteLine($"Email: {adminEmail}");
            Console.WriteLine("Password: Admin@123");
        }
    }
    
    // Create default organizer user
    var organizerEmail = "organizer@virtualeventticketing.com";
    var organizerUser = await userManager.FindByEmailAsync(organizerEmail);

    if (organizerUser == null)
    {
        organizerUser = new ApplicationUser
        {
            UserName = "Organizer", // Use first name as username
            Email = organizerEmail,
            FullName = "Event Organizer",
            DateOfBirth = DateTime.SpecifyKind(new DateTime(1990, 1, 1), DateTimeKind.Utc),
            CreatedAt = DateTime.UtcNow,
            EmailConfirmed = true // Auto-confirm organizer email
        };
        var organizerResult = await userManager.CreateAsync(organizerUser, "Organizer@123");
        if (organizerResult.Succeeded)
        {
            await userManager.AddToRoleAsync(organizerUser, "Organizer");
            Console.WriteLine("Default organizer user created successfully!");
            Console.WriteLine($"Email: {organizerEmail}");
            Console.WriteLine("Password: Organizer@123");
        }
    }
}
using VirtualEventTicketingSystem.Models;

namespace VirtualEventTicketingSystem.Data
{
    public static class DbInitializer
    {
        public static void Initialize(ApplicationDbContext context)
        {
            // Ensure database is created
            context.Database.EnsureCreated();

            // Check if data already exists
            if (context.Categories.Any() && context.Events.Any())
            {
                Console.WriteLine("Database already has data, skipping seeding.");
                return; // Database has been seeded
            }
            
            Console.WriteLine("Starting database seeding...");

            // Clear existing data if categories exist but events don't
            if (context.Categories.Any() && !context.Events.Any())
            {
                context.Events.RemoveRange(context.Events);
                context.SaveChanges();
            }

            // Seed Categories
            var categories = new Category[]
            {
                new Category { Name = "Webinar", Description = "Educational online seminars and workshops" },
                new Category { Name = "Concert", Description = "Live music performances and shows" },
                new Category { Name = "Workshop", Description = "Hands-on learning sessions and training" },
                new Category { Name = "Conference", Description = "Professional conferences and business events" },
                new Category { Name = "Sports", Description = "Sports events and competitions" },
                new Category { Name = "Gaming", Description = "Gaming tournaments and esports events" }
            };

            foreach (var category in categories)
            {
                context.Categories.Add(category);
            }
            context.SaveChanges();

            // Seed Events
            var events = new Event[]
            {
                new Event
                {
                    Name = "Digital Marketing Masterclass",
                    Description = "Learn the latest digital marketing strategies and tools in this comprehensive webinar.",
                    StartDate = DateTime.SpecifyKind(DateTime.UtcNow.AddDays(7), DateTimeKind.Utc),
                    EndDate = DateTime.SpecifyKind(DateTime.UtcNow.AddDays(7), DateTimeKind.Utc),
                    Time = DateTime.SpecifyKind(new DateTime(2026, 1, 1, 14, 0, 0), DateTimeKind.Utc), // 2:00 PM UTC
                    TicketPrice = 50,
                    AvailableTickets = 100,
                    CategoryId = 1,
                    Status = "Active"
                }
                
            };

            foreach (var eventItem in events)
            {
                context.Events.Add(eventItem);
            }
            context.SaveChanges();
            
            Console.WriteLine($"Seeded {events.Length} events successfully!");
        }
    }
}

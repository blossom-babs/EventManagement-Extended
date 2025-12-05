using System;
using System.Collections.Generic;

namespace VirtualEventTicketingSystem.Models.ViewModels;

public class Dashboard
{
 
        public int TotalEvents { get; set; }
        public int TotalCategories { get; set; }
        public int LowTicketEvents { get; set; }
        public int TotalPurchases { get; set; } 

        public List<EventRow> LowInventory { get; set; } = new();
        public List<PurchaseRow> RecentPurchases { get; set; } = new();

        public class EventRow
        {
            public int Id { get; set; }
            public string Name { get; set; } = "";
            public string Category { get; set; } = "";
            public DateTime Date { get; set; }
            public int AvailableTickets { get; set; }
            public decimal TicketPrice { get; set; }
        }

        public class PurchaseRow
        {
            public int Id { get; set; }
            public DateTime PurchaseDate { get; set; }
            public string EventName { get; set; } = "";
            public int Quantity { get; set; }
            public decimal Total { get; set; }
            public string GuestName { get; set; } = "";
        }
    }


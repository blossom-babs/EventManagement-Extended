using System.Collections.Generic;

namespace VirtualEventTicketingSystem.Models.ViewModels
{
    public class UserDetailsViewModel
    {
        public ApplicationUser User { get; set; } = null!;
        public List<string> Roles { get; set; } = new List<string>();
    }
}
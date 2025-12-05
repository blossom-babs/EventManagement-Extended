using System.Collections.Generic;

namespace VirtualEventTicketingSystem.Models.ViewModels
{
    public class ManageUserRolesViewModel
    {
        public string UserId { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public List<RoleSelectionViewModel> UserRoles { get; set; } = new List<RoleSelectionViewModel>();
    }

    public class RoleSelectionViewModel
    {
        public string RoleName { get; set; } = string.Empty;
        public bool IsSelected { get; set; }
    }
}
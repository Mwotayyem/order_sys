using Microsoft.AspNetCore.Identity;
using System.Collections.Generic;

namespace MCE_Electronic_Orders.Models
{
    public class BulkRoleAssignViewModel
    {
        public int SelectedUserType { get; set; }
        public string SelectedRole { get; set; }
        
        // Lists for dropdowns/display
        public List<UserViewModel> Users { get; set; }
        public List<IdentityRole> Roles { get; set; }

        public List<string> SelectedUserIds { get; set; }
    }
}

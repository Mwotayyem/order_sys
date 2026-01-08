using System.Collections.Generic;

namespace MCE_Electronic_Orders.Models
{
    public class UserRolesViewModel
    {
        public string UserId { get; set; }
        public string UserName { get; set; }
        public List<UserRoleItem> UserRoles { get; set; } = new List<UserRoleItem>();
    }

    public class UserRoleItem
    {
        public string RoleName { get; set; }
        public string ScreenName { get; set; }
    }
}

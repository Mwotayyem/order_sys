using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace MCE_Electronic_Orders.Models
{
    public class AppUser: IdentityUser
    {
        
        public int PHONENUM { get; set; }

        public int BRANCHID { get; set; }

        public int USERTYPE { get; set; }
    }
}

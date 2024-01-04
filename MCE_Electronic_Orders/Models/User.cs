using System.ComponentModel.DataAnnotations;

namespace MCE_Electronic_Orders.Models
{
    public partial class User
    {
        [Required]
        public string Name { get; set; }

        [Required]
        public string Email { get; set; }

        [Required]
        public string Password { get; set; }

        public string PHONENUM { get; set; }

        public string BRANCHID { get; set; }

        public int USERTYPE { get; set; }

        public int? STORE_ID { get; set; }

    }
}
 

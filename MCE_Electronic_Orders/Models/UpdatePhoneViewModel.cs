using System.ComponentModel.DataAnnotations;

namespace MCE_Electronic_Orders.Models
{
    public class UpdatePhoneViewModel
    {
        [Required]
        public string UserId { get; set; }

        [Required(ErrorMessage = "رقم الهاتف مطلوب")]
        [Phone(ErrorMessage = "رقم الهاتف غير صحيح")]
        [Display(Name = "رقم الهاتف الجديد")]
        public string PhoneNumber { get; set; }

        public string ReturnUrl { get; set; }
        public bool RememberMe { get; set; }
    }
}

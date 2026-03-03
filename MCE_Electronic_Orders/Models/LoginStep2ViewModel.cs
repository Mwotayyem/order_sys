using System.ComponentModel.DataAnnotations;

namespace MCE_Electronic_Orders.Models
{
    public class LoginStep2ViewModel
    {
        [Required]
        public string UserId { get; set; }

        [Required(ErrorMessage = "رمز التحقق مطلوب")]
        [Display(Name = "رمز التحقق")]
        public string OtpCode { get; set; }

        public string PhoneNumber { get; set; }
        public string ReturnUrl { get; set; }
        public bool RememberMe { get; set; }
    }
}

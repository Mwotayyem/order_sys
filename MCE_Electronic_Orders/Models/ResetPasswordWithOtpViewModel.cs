using System.ComponentModel.DataAnnotations;

namespace MCE_Electronic_Orders.Models
{
    public class ResetPasswordWithOtpViewModel
    {
        [Required]
        public string UserId { get; set; }

        public string PhoneNumber { get; set; }

        [Required(ErrorMessage = "يرجى إدخال رمز التحقق")]
        [Display(Name = "رمز التحقق")]
        public string OtpCode { get; set; }

        [Required(ErrorMessage = "يرجى إدخال كلمة المرور الجديدة")]
        [StringLength(100, ErrorMessage = "يجب أن تكون {0} بطول {2} على الأقل.", MinimumLength = 1)]
        [DataType(DataType.Password)]
        [Display(Name = "كلمة المرور الجديدة")]
        public string NewPassword { get; set; }

        [DataType(DataType.Password)]
        [Display(Name = "تأكيد كلمة المرور")]
        [Compare("NewPassword", ErrorMessage = "كلمة المرور وتأكيدها غير متطابقين.")]
        public string ConfirmPassword { get; set; }
    }
}

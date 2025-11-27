using System.ComponentModel.DataAnnotations;

namespace MCE_Electronic_Orders.Models
{
    public class ChangePasswordWithOtpViewModel
    {
        [Required(ErrorMessage = "كلمة المرور الحالية مطلوبة")]
        [DataType(DataType.Password)]
        [Display(Name = "كلمة المرور الحالية")]
        public string CurrentPassword { get; set; }

        [Required(ErrorMessage = "كلمة المرور الجديدة مطلوبة")]
        [StringLength(100, ErrorMessage = "يجب أن تكون {0} على الأقل {2} أحرف", MinimumLength = 6)]
        [DataType(DataType.Password)]
        [Display(Name = "كلمة المرور الجديدة")]
        public string NewPassword { get; set; }

        [DataType(DataType.Password)]
        [Display(Name = "تأكيد كلمة المرور الجديدة")]
        [Compare("NewPassword", ErrorMessage = "كلمة المرور وتأكيد كلمة المرور غير متطابقتين")]
        public string ConfirmPassword { get; set; }

        [Required(ErrorMessage = "رمز التحقق مطلوب")]
        [StringLength(6, ErrorMessage = "رمز التحقق يجب أن يكون 6 أرقام", MinimumLength = 6)]
        [Display(Name = "رمز التحقق (OTP)")]
        public string OtpCode { get; set; }

        // للعرض فقط
        [Display(Name = "رقم الهاتف")]
        public string PhoneNumber { get; set; }
    }
}

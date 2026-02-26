using System.ComponentModel.DataAnnotations;

namespace MCE_Electronic_Orders.Models
{
    public class ProfileViewModel
    {
        [Display(Name = "اسم المستخدم")]
        public string UserName { get; set; }

        [Display(Name = "الاسم الكامل")]
        public string FullName { get; set; }

        [Display(Name = "البريد الإلكتروني")]
        public string Email { get; set; }

        [Display(Name = "رقم الهاتف")]
        [Required(ErrorMessage = "رقم الهاتف مطلوب")]
        public string PhoneNumber { get; set; }

        [Display(Name = "رمز الفرع")]
        public string BranchId { get; set; }

        [Display(Name = "اسم الفرع")]
        public string BranchName { get; set; }
    }
}

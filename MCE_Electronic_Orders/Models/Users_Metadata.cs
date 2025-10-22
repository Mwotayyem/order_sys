using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;

namespace MCE_Electronic_Orders.Models
{
    [ModelMetadataType(typeof(Users_Metadata))]
    public partial class User
    {

    }
    // في ملف Users_Metadata
    public class Users_Metadata
    {
        [Required]
        public string Name { get; set; }

        [Required]
        [RegularExpression("^[a-zA-Z0-9_\\.-]+@([a-zA-Z0-9-]+\\.)+[a-zA-Z]{2,6}$", ErrorMessage = "E-mail is not valid")]
        public string Email { get; set; }

        [Required]
        public string Password { get; set; }

        [Display(Name = "رقم الهاتف")]
        [Required(ErrorMessage = "رقم الهاتف مطلوب")]
        [RegularExpression("^[0-9]{10,13}$", ErrorMessage = "خطأ في رقم الهاتف")]
        public string PHONENUM { get; set; }

        // ✅ أزلنا [Required] من هنا
        public string BRANCHID { get; set; }

        public int USERTYPE { get; set; }
        public int? STORE_ID { get; set; }
    }
}

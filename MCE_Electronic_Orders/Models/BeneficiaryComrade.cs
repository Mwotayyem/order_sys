using System;
using System.ComponentModel.DataAnnotations;

namespace MCE_Electronic_Orders.Models
{
    public class BeneficiaryComrade
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "الرقم الوطني مطلوب")]
        [StringLength(10, MinimumLength = 10, ErrorMessage = "الرقم الوطني يجب أن يكون 10 خانات")]
        public string NationalId { get; set; }

        [StringLength(20, ErrorMessage = "رقم الهاتف لا يمكن أن يتجاوز 20 خانة")]
        public string Phone { get; set; }

        [Required(ErrorMessage = "الاسم مطلوب")]
        [StringLength(100, ErrorMessage = "الاسم لا يمكن أن يتجاوز 100 خانة")]
        public string Name { get; set; }

        [Required(ErrorMessage = "الفئة مطلوبة")]
        public string Category { get; set; }
        public string DeadPersonNationalId { get; set; }
        public DateTime CreatedDate { get; set; }
        public DateTime ModifiedDate { get; set; }
    }
}
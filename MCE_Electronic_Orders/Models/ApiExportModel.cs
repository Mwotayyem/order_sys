using System;
using System.ComponentModel.DataAnnotations;

namespace MCE_Electronic_Orders.Models
{
    public class ApiExportModel
    {
        [Required(ErrorMessage = "يرجى اختيار تاريخ البدء")]
        [DataType(DataType.DateTime)]
        [Display(Name = "تاريخ  البدء")]
        public DateTime StartDate { get; set; } = DateTime.Now;

        [Required(ErrorMessage = "يرجى اختيار تاريخ النهاية")]
        [DataType(DataType.DateTime)]
        [Display(Name = "تاريخ  النهاية")]
        public DateTime EndDate { get; set; } = DateTime.Now;

        [Required(ErrorMessage = "يرجى إدخال السنة")]
        [Display(Name = "السنة")]
        public int Year { get; set; } = DateTime.Now.Year;

        [Required(ErrorMessage = "يرجى إدخال رقم الفرع")]
        [Display(Name = "رقم الفرع")]
        public int BranchNo { get; set; }
    }
}

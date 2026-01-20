using System;
using System.Collections.Generic;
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

        [Display(Name = "السنة")]
        public int Year { get; set; } = DateTime.Now.Year;

        [Display(Name = "الأسواق المحددة")]
        public List<int> SelectedMarkets { get; set; } = new List<int>();

        [Display(Name = "جميع الأسواق")]
        public bool SendToAllMarkets { get; set; } = false;

        public List<Microsoft.AspNetCore.Mvc.Rendering.SelectListItem> Markets { get; set; } = new List<Microsoft.AspNetCore.Mvc.Rendering.SelectListItem>();
    }
}

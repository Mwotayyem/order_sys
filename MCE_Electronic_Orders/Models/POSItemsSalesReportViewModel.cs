using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace MCE_Electronic_Orders.Models
{
    public class POSItemsSalesReportViewModel
    {
        [Display(Name = "السنة")]
        [Required(ErrorMessage = "الرجاء اختيار السنة")]
        public int? CurrentYear { get; set; }

        [Display(Name = "السوق")]
        [Required(ErrorMessage = "الرجاء اختيار السوق")]
        public int? BranchNo { get; set; }

        [Display(Name = "من تاريخ")]
        [Required(ErrorMessage = "الرجاء إدخال تاريخ البداية")]
        public string FromDate { get; set; }

        [Display(Name = "إلى تاريخ")]
        [Required(ErrorMessage = "الرجاء إدخال تاريخ النهاية")]
        public string ToDate { get; set; }

        public List<Markets> Markets { get; set; }
        public List<POSItemsSalesData> Data { get; set; }

        public POSItemsSalesReportViewModel()
        {
            Markets = new List<Markets>();
            Data = new List<POSItemsSalesData>();
        }
    }

    public class POSItemsSalesData
    {
        [Display(Name = "رقم المادة")]
        public int ItemNo { get; set; }

        [Display(Name = "اسم المادة")]
        public string ItemShortName { get; set; }

        [Display(Name = "الباركود")]
        public string Barcode { get; set; }

        [Display(Name = "إجمالي الكمية المباعة")]
        public decimal TotalQuantitySold { get; set; }

        [Display(Name = "عدد الفواتير")]
        public int NumberOfReceipts { get; set; }

        [Display(Name = "إجمالي المبيعات")]
        public decimal TotalSales { get; set; }
    }
}

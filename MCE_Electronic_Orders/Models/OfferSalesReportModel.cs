using System;
using System.ComponentModel.DataAnnotations;

namespace MCE_Electronic_Orders.Models
{
    /// <summary>
    /// نموذج تقرير مبيعات العروض
    /// </summary>
    public class OfferSalesReportModel
    {
        [Display(Name = "رقم السوق")]
        public int MarketNo { get; set; }

        [Display(Name = "اسم السوق")]
        public string MarketName { get; set; }

        [Display(Name = "رقم العرض")]
        public int OfferId { get; set; }

        [Display(Name = "وصف العرض")]
        public string OfferDesc { get; set; }

        [Display(Name = "رقم المادة")]
        public string ItemNo { get; set; }

        [Display(Name = "اسم المادة")]
        public string ItemName { get; set; }

        [Display(Name = "سعر الأصل")]
        public decimal OriginalPrice { get; set; }

        [Display(Name = "سعر العرض")]
        public decimal OfferPrice { get; set; }

        [Display(Name = "رقم الشركة")]
        public int CompanyNo { get; set; }

        [Display(Name = "اسم الشركة")]
        public string CompanyName { get; set; }

        [Display(Name = "الكمية")]
        public decimal Quantity { get; set; }

        [Display(Name = "قيمة المرتجع")]
        public decimal ReturnValue { get; set; }

        [Display(Name = "نسبة الشركة")]
        public decimal CompanyShare { get; set; }

        [Display(Name = "نسبة المؤسسة")]
        public decimal MceShare { get; set; }

        [Display(Name = "تاريخ بداية العرض")]
        public DateTime OfferStartDate { get; set; }

        [Display(Name = "تاريخ نهاية العرض")]
        public DateTime OfferEndDate { get; set; }

        [Display(Name = "تاريخ أول عملية بيع")]
        public DateTime FirstSaleDate { get; set; }

        [Display(Name = "تاريخ آخر عملية بيع")]
        public DateTime LastSaleDate { get; set; }
    }

    /// <summary>
    /// نموذج معايير البحث
    /// </summary>
    public class OfferSalesSearchCriteria
    {
        [Display(Name = "السنة")]
        [Required(ErrorMessage = "السنة مطلوبة")]
        public int Year { get; set; }

        [Display(Name = "من تاريخ")]
        [Required(ErrorMessage = "تاريخ البداية مطلوب")]
        [DataType(DataType.Date)]
        public DateTime FromDate { get; set; }

        [Display(Name = "إلى تاريخ")]
        [Required(ErrorMessage = "تاريخ النهاية مطلوب")]
        [DataType(DataType.Date)]
        public DateTime ToDate { get; set; }

        [Display(Name = "رقم الفرع")]
        public int? BranchNo { get; set; }

        [Display(Name = "رقم العرض")]
        public int? OfferId { get; set; }
    }
}
using System;
using System.ComponentModel.DataAnnotations;

namespace MCE_Electronic_Orders.Models.CharityCard
{
    /// <summary>
    /// نموذج الفلاتر للبحث والاستعلامات
    /// </summary>
    public class CharityCardFilterModel
    {
        [Display(Name = "رقم الشركة")]
        public int? CompanyId { get; set; }

        [Display(Name = "اسم الشركة")]
        public string CompanyName { get; set; }

        [Display(Name = "رقم الدفعة")]
        public string BatchNo { get; set; }

        [Display(Name = "رقم السوق")]
        public int? MarketId { get; set; }

        [Display(Name = "اسم السوق")]
        public string MarketName { get; set; }

        [Display(Name = "رقم البطاقة")]
        public string CardNo { get; set; }

        [Display(Name = "من تاريخ")]
        [DataType(DataType.Date)]
        public DateTime? FromDate { get; set; }

        [Display(Name = "إلى تاريخ")]
        [DataType(DataType.Date)]
        public DateTime? ToDate { get; set; }

        [Display(Name = "عرض الدفعات بدون مدخلات فقط")]
        public bool ZeroInOnly { get; set; }

        /// <summary>
        /// نوع التقرير المطلوب
        /// </summary>
        public string ReportType { get; set; }

        public System.Collections.Generic.List<Microsoft.AspNetCore.Mvc.Rendering.SelectListItem> Markets { get; set; } = new System.Collections.Generic.List<Microsoft.AspNetCore.Mvc.Rendering.SelectListItem>();
        
        /// <summary>
        /// قائمة الشركات للقائمة المنسدلة
        /// </summary>
        public System.Collections.Generic.List<Microsoft.AspNetCore.Mvc.Rendering.SelectListItem> Companies { get; set; } = new System.Collections.Generic.List<Microsoft.AspNetCore.Mvc.Rendering.SelectListItem>();
    }
}

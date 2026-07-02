using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace MCE_Electronic_Orders.Models
{
    public class MaterialEntryViewModel
    {
        [Display(Name = "رقم المادة")]
        public string ItemCode { get; set; }

        // رقم المادة الأصلي المجلوب في وضع التعديل — يُستخدم لمنع تغيير الرقم وإنشاء مادة جديدة بالخطأ
        public string OriginalItemCode { get; set; }

        [Display(Name = "تصنيف تجاري رئيسي")]
        public decimal? MainGroup { get; set; }

        [Display(Name = "تصنيف تجاري فرعي")]
        public decimal? SubGroup { get; set; }

        [Display(Name = "المستوى الأول")]
        public decimal? Group1 { get; set; }

        [Display(Name = "المستوى الثاني")]
        public decimal? Group2 { get; set; }

        [Display(Name = "المستوى الثالث")]
        public decimal? Group3 { get; set; }

        [Display(Name = "الماركة")]
        public decimal? BrandCode { get; set; }

        [Display(Name = "النكهة")]
        public decimal? FalvorCode { get; set; }

        [Display(Name = "بلد المنشأ")]
        public decimal? CountryCode { get; set; }

        [Display(Name = "وحدة الحجم")]
        public decimal? VolumeCode { get; set; }

        [Display(Name = "الحجم")]
        public decimal? VolumeCapicity { get; set; }

        [Display(Name = "نوع التعبئة")]
        public decimal? PackCode { get; set; }

        [Display(Name = "وحدة الشراء")]
        public decimal? PurchaseUnit { get; set; }

        [Display(Name = "وحدة الصرف")]
        public decimal? IssueUnit { get; set; }

        [Display(Name = "عدد الشرانك")]
        public string ItemDesce { get; set; }

        [Display(Name = "الاسم الكامل")]
        public string FullName { get; set; }

        [Display(Name = "الاسم المختصر")]
        public string ShortName { get; set; }

        [Display(Name = "الحالة")]
        public int Status { get; set; } = 1;

        [Display(Name = "عرض")]
        public int OfferCheck { get; set; } = 2;

        [Display(Name = "مادة استثمار")]
        public int CheckInvest { get; set; } = 0;

        [Display(Name = "تطبيق")]
        public int AppItem { get; set; } = 0;

        [Display(Name = "حد البيع")]
        public decimal? ItemMaxSale { get; set; }

        [Display(Name = "نوع الإدخال")]
        public int Group4 { get; set; } = 2;

        [Display(Name = "كود نكهة المادة")]
        public string FlavCode { get; set; }

        [Display(Name = "وصف نكهة المادة")]
        public string FlavDesc { get; set; }

        [Display(Name = "صورة المادة")]
        public IFormFile ItemImage { get; set; }

        public bool IsEditMode { get; set; }

        public int? Result { get; set; }
        public string Message { get; set; }

        public List<SelectListItem> MainGroups { get; set; } = new();
        public List<SelectListItem> SubGroups { get; set; } = new();
        public List<SelectListItem> Group1List { get; set; } = new();
        public List<SelectListItem> Group2List { get; set; } = new();
        public List<SelectListItem> Group3List { get; set; } = new();
        public List<SelectListItem> BrandCodes { get; set; } = new();
        public List<SelectListItem> FlavorCodes { get; set; } = new();
        public List<SelectListItem> CountryCodes { get; set; } = new();
        public List<SelectListItem> VolumeCodes { get; set; } = new();
        public List<SelectListItem> PackCodes { get; set; } = new();
        public List<SelectListItem> MeasurementCodes { get; set; } = new();
        public List<MaterialEntryRecentItem> RecentItems { get; set; } = new();
    }

    public class MaterialEntryRecentItem
    {
        public string ItemCode { get; set; }
        public string FullName { get; set; }
        public string ShortName { get; set; }
        public decimal? Status { get; set; }
        public bool HasImage { get; set; }
    }
}

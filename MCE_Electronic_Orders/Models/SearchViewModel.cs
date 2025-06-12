using System.Collections.Generic;
using System.Data;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Linq;
namespace MCE_Electronic_Orders.Models
{
    public class SearchViewModel
    {
        [Display(Name = "رقم المادة")]
        public string ItemNumber { get; set; }
        [Display(Name = "رقم الاتفاقية")]
        public string AgreementNumber { get; set; }
        [Display(Name = "تاريخ من")]
        [RegularExpression(@"^(0[1-9]|[12][0-9]|3[01])/(0[1-9]|1[0-2])/\d{4}$",
            ErrorMessage = "يرجى إدخال التاريخ بالتنسيق الصحيح dd/MM/yyyy")]
        public string FromDate { get; set; }
        [Display(Name = "تاريخ إلى")]
        [RegularExpression(@"^(0[1-9]|[12][0-9]|3[01])/(0[1-9]|1[0-2])/\d{4}$",
            ErrorMessage = "يرجى إدخال التاريخ بالتنسيق الصحيح dd/MM/yyyy")]
        public string ToDate { get; set; }
        [Display(Name = "اختيار السوق")]
        [Required(ErrorMessage = "يرجى اختيار سوق واحد على الأقل")]
        public List<string> SelectedMarketId { get; set; } = new List<string>();
        public List<SelectListItem> Markets { get; set; } = new List<SelectListItem>();
        public DataTable Results { get; set; }
        // خاصية للتحقق من صحة البيانات
        public bool IsValid()
        {
            return (!string.IsNullOrEmpty(ItemNumber) || !string.IsNullOrEmpty(AgreementNumber)) &&
                   (SelectedMarketId != null && SelectedMarketId.Count > 0);
        }
        // خاصية لعرض نص الأسواق المختارة
        public string SelectedMarketsText
        {
            get
            {
                if (SelectedMarketId == null || SelectedMarketId.Count == 0)
                    return "لم يتم اختيار أي سوق";
                if (SelectedMarketId.Count == 1)
                {
                    var market = Markets?.FirstOrDefault(m => m.Value == SelectedMarketId[0]);
                    return market?.Text ?? "سوق غير معروف";
                }
                return $"تم اختيار {SelectedMarketId.Count} من الأسواق";
            }
        }
    }
}
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace MCE_Electronic_Orders.Models
{
    public enum OfferStatus
    {
        NotStarted,  // العرض لم يبدأ بعد
        Active,      // العرض نشط
        Ended        // العرض منتهي
    }

    public class OfferRepoViewModel
    {
        public int? Offer { get; set; }

        [Display(Name = "السنة")]
        public int V_Year { get; set; }

        // تغيير من int إلى List<int>
        [Display(Name = "الأسواق")]
        [Required(ErrorMessage = "الرجاء اختيار سوق واحد على الأقل")]
        public List<int> BranchNos { get; set; }

        // للتوافق مع النماذج القديمة
        public int BranchNo { get; set; }

        [Display(Name = "من تاريخ")]
        [Required(ErrorMessage = "الرجاء إدخال تاريخ البداية")]
        public string FromDate { get; set; }

        [Display(Name = "إلى تاريخ")]
        [Required(ErrorMessage = "الرجاء إدخال تاريخ النهاية")]
        public string ToDate { get; set; }

        public List<SelectListItem> Markets { get; set; }
        public List<OfferRepoData> Data { get; set; }

        public OfferRepoViewModel()
        {
            BranchNos = new List<int>();
            Data = new List<OfferRepoData>();
            Markets = new List<SelectListItem>();
        }
    }

    public class OfferRepoData
    {
        public int BRANCHNO { get; set; }
        public string MARKET_NAME { get; set; }
        public int OFFER_NO { get; set; }
        public string OFFER_DESC { get; set; }
        public decimal NetQty { get; set; }
        public decimal Total { get; set; }
        public decimal ReturnQty { get; set; }
        public decimal ReturnAmount { get; set; }
        public DateTime? OFFER_START_DATE { get; set; }
        public DateTime? OFFER_END_DATE { get; set; }
        public DateTime? FIRST_SALE_DATE { get; set; }
        public DateTime? LAST_SALE_DATE { get; set; }

        // إضافة العمود الجديد لآخر تاريخ إيصال
        public DateTime? LAST_RECEIPT_DATE { get; set; }

        public OfferStatus OfferStatus { get; set; }

        // إضافة خاصية لمقارنة تاريخ العرض مع اليوم الحالي
        public OfferStatus CurrentStatus
        {
            get
            {
                var today = DateTime.Today;
                if (OFFER_START_DATE.HasValue && today < OFFER_START_DATE.Value)
                    return OfferStatus.NotStarted;
                else if (OFFER_END_DATE.HasValue && today > OFFER_END_DATE.Value)
                    return OfferStatus.Ended;
                else
                    return OfferStatus.Active;
            }
        }

        // طريقة لاستخراج وصف حالة العرض بالعربية حسب حالة الاستعلام
        public string GetOfferStatusText()
        {
            switch (OfferStatus)
            {
                case OfferStatus.NotStarted:
                    return "لم يبدأ بعد";
                case OfferStatus.Active:
                    return "نشط";
                case OfferStatus.Ended:
                    return "مـنتهي";
                default:
                    return "غير معروف";
            }
        }

        // طريقة لاستخراج وصف حالة العرض بالعربية حسب التاريخ الحالي
        public string GetCurrentStatusText()
        {
            switch (CurrentStatus)
            {
                case OfferStatus.NotStarted:
                    return "لم يبدأ بعد";
                case OfferStatus.Active:
                    return "نشط";
                case OfferStatus.Ended:
                    return "مــنتهي";
                default:
                    return "غير معروف";
            }
        }

        // طريقة لتحديد ما إذا كان العرض غير منتهي 
        // (تم بيعه بعد تاريخ انتهاء العرض)
        public bool IsNonEndedOffer()
        {
            return LAST_SALE_DATE.HasValue && OFFER_END_DATE.HasValue &&
                   LAST_SALE_DATE.Value > OFFER_END_DATE.Value;
        }
    }

    public class Markets
    {
        public int STORE_CODE { get; set; }
        public string MARKET_NAME { get; set; }
    }

    public class OfferSearchModel
    {
        public int? offer { get; set; }
        public int v_year { get; set; }
        public List<int> branch_nos { get; set; }
        public string from_date { get; set; }
        public string to_date { get; set; }
    }
}
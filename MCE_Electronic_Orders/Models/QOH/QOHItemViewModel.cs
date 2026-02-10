using System;
using System.ComponentModel.DataAnnotations;

namespace MCE_Electronic_Orders.Models.QOH
{
    public class QOHItemViewModel
    {
        [Display(Name = "رقم الحصر")]
        public int QohNo { get; set; }

        [Display(Name = "رقم الصنف")]
        public string QohItemNo { get; set; }

        [Display(Name = "الباركود")]
        public string QohItemBarcode { get; set; }

        [Display(Name = "رقم الاتفاقية")]
        public string QohAgrNo { get; set; }

        [Display(Name = "السعر الحالي")]
        [DataType(DataType.Currency)]
        public decimal ItemCurrPrice { get; set; }

        [Display(Name = "رمز الشركة")]
        public int QohCompany { get; set; }

        [Display(Name = "الحالة")]
        public int QohStatus { get; set; }

        [Display(Name = "السنة")]
        public int QohYear { get; set; }

        [Display(Name = "تاريخ الإدخال")]
        [DataType(DataType.DateTime)]
        public DateTime QohInsertDate { get; set; }

        [Display(Name = "رمز الحالة")]
        public int QohFlag { get; set; }

        [Display(Name = "عرض")]
        public int QohIsOffer { get; set; }

        [Display(Name = "الكمية")]
        public decimal? QohItemQty { get; set; }

        [Display(Name = "اسم الصنف")]
        public string ItemName { get; set; }

        [Display(Name = "اسم الشركة")]
        public string CompanyName { get; set; }
    }
}

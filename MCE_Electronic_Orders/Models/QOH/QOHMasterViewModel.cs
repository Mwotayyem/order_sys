using System;
using System.ComponentModel.DataAnnotations;

namespace MCE_Electronic_Orders.Models.QOH
{
    public class QOHMasterViewModel
    {
        [Display(Name = "رقم الحصر")]
        public int QohNo { get; set; }

        [Display(Name = "نوع الحصر")]
        public int QohType { get; set; }

        [Display(Name = "وصف النوع")]
        public string QohTypeDesc { get; set; }

        [Display(Name = "كود السوق")]
        public string QohMarketsCode { get; set; }

        [Display(Name = "تاريخ الحصر")]
        [DataType(DataType.Date)]
        public DateTime QohDate { get; set; }

        [Display(Name = "الحالة")]
        public int QohStatus { get; set; }

        [Display(Name = "وصف الحالة")]
        public string QohStatusDesc { get; set; }

        [Display(Name = "تاريخ الطباعة")]
        [DataType(DataType.Date)]
        public DateTime? QohPrintDate { get; set; }

        [Display(Name = "ملاحظة خاصة")]
        public string QohSpecialNote { get; set; }

        [Display(Name = "السنة")]
        public int QohYear { get; set; }

        [Display(Name = "تاريخ الإدخال")]
        [DataType(DataType.DateTime)]
        public DateTime QohInsertDate { get; set; }

        [Display(Name = "المستخدم")]
        public string QohModifyUser { get; set; }

        [Display(Name = "رمز الحالة")]
        public int QohFlag { get; set; }

        [Display(Name = "وصف رمز الحالة")]
        public string QohFlagDesc { get; set; }

        [Display(Name = "مجموع الكميات")]
        public decimal? QtySum { get; set; }
    }
}

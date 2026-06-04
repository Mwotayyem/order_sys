using System;

namespace MCE_Electronic_Orders.Models
{
    public class ReceiptItem
    {
        public string ReciptNo { get; set; }
        public string ItemCode { get; set; }
        public decimal ItemQty { get; set; }
        public decimal SalePrice { get; set; }
        public decimal AqabaPrice { get; set; }
        public string R_ID { get; set; } // <-- إضافة هذا العمود
        public int ReciptFlag { get; set; }
        public DateTime? VoucherDate { get; set; } // إضافة هذه الخاصية
        public string StoreNo { get; set; }
        public string Notes { get; set; }
        public string TrnExdate { get; set; }
        public bool IsConvertedToInvoice => VoucherDate.HasValue; // خاصية للتحقق من التحويل
    }
}


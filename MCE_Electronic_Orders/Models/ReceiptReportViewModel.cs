using System;
using System.Collections.Generic;

namespace MCE_Electronic_Orders.Models
{
    public class ReceiptItemViewModel
    {
        public string ItemCode { get; set; }
        public decimal ItemQty { get; set; }
        public decimal ItemSalePrice { get; set; }
        public decimal ItemAqabaPrice { get; set; }
        public decimal ItemTotal { get; set; } // ✅ مجموع المادة (الكمية × السعر)
    }

    public class ReceiptReportViewModel
    {
        public string ReceiptNo { get; set; }
        public DateTime? EnterDate { get; set; }
        public string ReceiptStatus { get; set; }
        public int? NumOfPrint { get; set; }
        public DateTime? PrintDate { get; set; }
        public DateTime? VoucherDate { get; set; }
        public string Notes { get; set; }
        public string Store { get; set; }
        public decimal TotalAmount { get; set; } // ✅ إجمالي قيمة الوصل
        public List<ReceiptItemViewModel> Items { get; set; } = new List<ReceiptItemViewModel>();
        public string SupplierNo { get; set; }
        public string CompanyName { get; set; }

    }
}
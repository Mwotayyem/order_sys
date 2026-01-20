using System;
using System.Collections.Generic;

namespace MCE_Electronic_Orders.Models
{
    public class InvoiceViewModel
    {
        public string InvoiceNo { get; set; }
        public string MarketCode { get; set; }
        public string MarketName { get; set; }
        public string StoreNo { get; set; }
        public string Phone { get; set; } // رقم الوصل
        public string SerialNo { get; set; } // HIS_SRL
        public DateTime InvoiceDate { get; set; }
        public string CompanyName { get; set; }
        public string InvoiceType { get; set; } // فاتورة صرف وهمي
        public string InvoiceCategory { get; set; } // صرف
        public string BranchName { get; set; } // اسم الطابق - جديد
        public int PrintCount { get; set; } // ⭐ جديد
        public List<InvoiceItemViewModel> Items { get; set; }
        public decimal TotalAmount { get; set; }
        public string PrintedBy { get; set; }
        public string StoreSerial { get; set; } // تسلسل مستودع - HIS_SERIAL
       
    }

    public class InvoiceItemViewModel
    {
        public int RowNumber { get; set; }
        public string ItemCode { get; set; }
        public string ItemName { get; set; }
        public decimal Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal AqabaPrice { get; set; } // هنا سعر العقبة
        public decimal TotalPrice { get; set; }
        public string PrintedBy { get; set; }
        public int PrintCount { get; set; }
    }
}
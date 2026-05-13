using System;
using System.Collections.Generic;

namespace MCE_Electronic_Orders.Models
{
    public class ReceiptModel
    {
        public string RECIPT_NO { get; set; }               // رقم الوصل
        public DateTime? PRINT_DATE { get; set; }           // تاريخ طباعة الوصل
        public DateTime? VOUCHER_DATE { get; set; }         // تاريخ التحويل إلى فاتورة (التسليم)
        public DateTime? ENT_DATE { get; set; }             // تاريخ الوصل
        public string NOTES { get; set; }                   // الملاحظات
        public string MARKET_NAME { get; set; }             // اسم السوق
        public string COMP_NAME { get; set; }               // اسم الشركة
        public int RECIVE_TYPE { get; set; }                // المدة المقررة للتسليم
        public int DIFF { get; set; }                       // الفرق بين الطباعة والتسليم

        // ✅ الحقول الجديدة حسب التعديل
        public string MAX_HIS_VOUCHER { get; set; }         // أعلى رقم فاتورة في سجل الحركة
        public decimal TOTAL_PRICE { get; set; }            // مجموع الأسعار الكلي من سجل الحركة
    }

    public class SarfModel
    {
        public DateTime FromDate { get; set; } = DateTime.Now.AddMonths(-1);
        public DateTime ToDate { get; set; } = DateTime.Now;
        public bool IsLateReceipts { get; set; } = false;
        public int DaysLate { get; set; } = 21;
        public List<ReceiptModel> Results { get; set; } = new List<ReceiptModel>();
    }
}

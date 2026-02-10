using System;

namespace MCE_Electronic_Orders.Models
{
    public class InvoiceReportViewModel
    {
        public string Voucher { get; set; }          // رقم الفاتورة
        public string CompanyName { get; set; }      // اسم الشركة
        public string MarketName { get; set; }       // اسم السوق
        public DateTime? EnterDate { get; set; }     // تاريخ الإدخال
        public decimal TotalPrice { get; set; }      // الإجمالي
        public string InvoiceType { get; set; }      // نوع الفاتورة
        public string StoreNo { get; set; }          // رقم المستودع
        public string StoreSerial { get; set; }      // تسلسل مستودع (HIS_SERIAL)

        // الحقول الجديدة
        public string ReceiptNo { get; set; }        // رقم الوصل
        public string ReceiptStatus { get; set; }    // حالة الوصل (مطبوع / محول إلى فاتورة / ملغي)
        public DateTime? ReceiptEnterDate { get; set; }  // RM.ENT_DATE
        public DateTime? ReceiptPrintDate { get; set; }  // RM.PRINT_DATE
        public string ReceiptNotes { get; set; }     // RM.NOTES

        // الحقول الخاصة بالمواد إذا أردنا عرضها
        public string ItemCode { get; set; }
        public string ItemName { get; set; }
        public decimal Qty { get; set; }
        public decimal Price { get; set; }
    }

}

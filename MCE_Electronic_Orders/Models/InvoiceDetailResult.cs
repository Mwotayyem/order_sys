using System;

namespace MCE_Electronic_Orders.Models
{
    // في ملف Models
    public class InvoiceDetailResult
    {
        public string MarketName { get; set; }
        public int StoreCode { get; set; }
        public int ReceiptNo { get; set; }
        public int PosNo { get; set; }
        public int BranchNo { get; set; }
        public DateTime InvoiceDate { get; set; }
        public decimal Total { get; set; }
        public decimal DiscountValue { get; set; }
        public decimal DiscountPercent { get; set; }
        public decimal NetValue { get; set; }
        public decimal PayValueCheck { get; set; }
        public decimal PayValueVisa { get; set; }
    }
}

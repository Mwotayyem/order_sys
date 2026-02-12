using System;

namespace MCE_Electronic_Orders.Models.VoucherReceipt
{
    public class QOHRefundItem
    {
        public decimal QohNo { get; set; }
        public int Year { get; set; }
        public string ItemNo { get; set; }
        public string ShortName { get; set; }
        public decimal Total { get; set; }
        public string Status { get; set; }
    }
}

using System.Collections.Generic;

namespace MCE_Electronic_Orders.Models.VoucherReceipt
{
    public class QOHRefundViewModel
    {
        public int Year { get; set; }
        public string SearchQohNos { get; set; }
        public List<QOHRefundItem> Items { get; set; } = new List<QOHRefundItem>();
        public decimal TotalRefunds { get; set; } // Sum of positive totals
        public decimal TotalBonuses { get; set; } // Sum of negative totals (as absolute or negative? usually display as proper value)
    }
}

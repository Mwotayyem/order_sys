using System;

namespace MCE_Electronic_Orders.Models
{
    public class ItemPriceHistoryViewModel
    {
        public string ItemCode { get; set; }
        public decimal ItemPriceType { get; set; }
        public decimal ItemSalePrice { get; set; }
        public DateTime VtrnDate { get; set; }
    }
}

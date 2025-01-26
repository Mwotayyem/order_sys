using System.Collections.Generic;

namespace MCE_Electronic_Orders.Models
{
    public class ItemTransactionViewModel
    {
        public string ItemCode { get; set; }
        public string ItemDescription { get; set; }
        public decimal NetQuantity { get; set; }
        public decimal AveragePrice { get; set; }
        public List<TransactionDetailViewModel> TransactionDetails { get; set; }
    }
}

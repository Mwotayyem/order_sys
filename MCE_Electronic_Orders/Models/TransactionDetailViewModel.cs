using System;

namespace MCE_Electronic_Orders.Models
{
    public class TransactionDetailViewModel
    {
        public string DocType { get; set; }
        public decimal Quantity { get; set; }
        public DateTime Date { get; set; }
    }
}

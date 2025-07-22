namespace MCE_Electronic_Orders.Models
{
    public class ReceiptItem
    {
        public string ReciptNo { get; set; }
        public string ItemCode { get; set; }
        public int ItemQty { get; set; }
        public decimal SalePrice { get; set; }
        public decimal AqabaPrice { get; set; }
    }
}


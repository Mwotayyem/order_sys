using System;

namespace MCE_Electronic_Orders.Models
{
    public class ItemOffer
    {
        public int OffSerial { get; set; }
        public string OffItemNo { get; set; }
        public string OffItemBarcode { get; set; }
        public decimal OffItemOldPrice { get; set; }
        public decimal OffItemNewPrice { get; set; }
        public DateTime OffStDate { get; set; }
        public DateTime OffEnDate { get; set; }
        public string OffIsActive { get; set; }
        public DateTime? OffPrintDate { get; set; }

    }
}

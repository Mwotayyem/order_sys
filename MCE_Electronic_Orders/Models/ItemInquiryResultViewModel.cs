using System;

namespace MCE_Electronic_Orders.Models
{
    public class ItemInquiryResultViewModel
    {
        public string ItemCode { get; set; }
        public string ItemName { get; set; }
        public string BarcodeItemNo { get; set; }
        public string AgreementNo { get; set; }
        public string AgreementDesc { get; set; }
        public decimal ItemSalePrice { get; set; }
        public decimal TrnBqty { get; set; }
        public string TrnExdate { get; set; }
        public string TrnStore { get; set; }
        public string MssStop { get; set; }
        public string ItemType { get; set; }
        
        // New columns from SP
        public decimal TrnCap { get; set; }
        public string TrnSupplier { get; set; }
        public decimal ItemAqabaPrice { get; set; }
        public DateTime? ReqEndate { get; set; }
        public string MohDate { get; set; }
        public decimal Jnn { get; set; }
        public string ReqSupplier { get; set; }
    }
}

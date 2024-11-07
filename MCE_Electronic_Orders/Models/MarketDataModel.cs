using System;

namespace MCE_Electronic_Orders.Models
{
    public class MarketDataModel
    {
        public string MARKET_ID { get; set; }
        public string MARKET_NAME { get; set; }
        public string REGION_NAME { get; set; }
        public int CURYEAR { get; set; }
        public string RECEIPTNO { get; set; }
        public string POSNO { get; set; }
        public string REC_NO { get; set; }
        public string ITEMNO { get; set; }
        public string ITEMSHORTNAME { get; set; }
        public string ITMUNIT { get; set; }
        public int ITEMQTY { get; set; }
        public decimal ITEMPRICE { get; set; }
        public decimal TOTAL_PRICE { get; set; }
        public decimal DISCOUNT { get; set; }
        public string POS_STATUS { get; set; }
        public DateTime CREATED_DATE { get; set; }
        public DateTime? MODIFIED_DATE { get; set; }
        public string CREATED_USER { get; set; }
        public string MODIFIED_USER { get; set; }
        public string BARCODE { get; set; }
        public decimal ITMTAX { get; set; }
    }
}

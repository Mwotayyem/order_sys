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
        public string AGREEMENT_NO { get; set; }
        public string ITEMSHORTNAME { get; set; }
        public string ITMUNIT { get; set; }
        // تغيير النوع من int إلى decimal
        public decimal NETQTY { get; set; }
        public decimal NETVALUE { get; set; }
        public int BRANCHNO { get; set; }
        public decimal ITEMQTY { get; set; }
        // إضافة الحقول الجديدة
        public DateTime? FIRST_SALE_DATE { get; set; } // تاريخ أول عملية بيع
        public DateTime? LAST_SALE_DATE { get; set; } // تاريخ آخر عملية بيع
        public decimal SaleQt { get; set; }
        public decimal ReturnQt { get; set; }
        public decimal ITEMPRICE { get; set; }
        public decimal TOTAL_PRICE { get; set; }
        public decimal DISCOUNT { get; set; }
        public decimal FINAL_DISCOUNT { get; set; }
        public string POS_STATUS { get; set; }
        public DateTime CREATED_DATE { get; set; }
        public DateTime? MODIFIED_DATE { get; set; }
        public string CREATED_USER { get; set; }
        public string MODIFIED_USER { get; set; }
        public string BARCODE { get; set; }
        public decimal ITMTAX { get; set; }
    }
}
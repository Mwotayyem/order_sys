using System;
using System.Collections.Generic;

public class StocktakingViewModel
{
    // Search Criteria
    public int? TRANS_ID { get; set; }
    public DateTime? TRANS_DATE { get; set; }
    // Header Information
    public int? HeaderTransID { get; set; }
    public string TRANS_NAME { get; set; }
    public string TRANS_CODE { get; set; }
    public DateTime? HeaderTransDate { get; set; }
    public int? USER_ID { get; set; }
    public int? MARKET_ID { get; set; }
    public string MANAGER_NAME { get; set; }
    public DateTime? TS { get; set; }
    public int? STATUSID { get; set; }
    public DateTime? STATUSDATE { get; set; }
    // Details
    public List<StocktakingDetailItem> Details { get; set; }
    // Inner class for Details
    public class StocktakingDetailItem
    {
        public int? LAST_TRANS_ID { get; set; }
        public int? TRANS_ID { get; set; }
        public int? TRANS_DID { get; set; }
        public int? USER_ID { get; set; }
        public string ITEM_CODE { get; set; }
        public string ITEM_BARCODE { get; set; }
        public string ITEM_DESC { get; set; }
        public decimal? ITEM_PRICE { get; set; }
        public int? ITEM_QTY { get; set; }
        public string SECTION_ID { get; set; }
        public string SECTION_NAME { get; set; }
        public DateTime? TRANS_DATE { get; set; }
        public DateTime? TS { get; set; }
        public int? APP_TRANS_DID { get; set; }
        public int? APP_SESSION_ID { get; set; }
        public string TRANS_NAME { get; set; }
        public string USER_NAME { get; set; }
    }
}
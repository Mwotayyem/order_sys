using System;
using Newtonsoft.Json;

namespace MCE_Electronic_Orders.Models
{
    public class MarketSalesData
    {
        [JsonProperty("ITEM_CODE")]
        public string ITEM_CODE { get; set; }

        [JsonProperty("ITEMSHORTNAME")]
        public string ITEMSHORTNAME { get; set; }

        [JsonProperty("GROUP1_DESC")]
        public string GROUP1_DESC { get; set; }

        [JsonProperty("GROUP2_DESC")]
        public string GROUP2_DESC { get; set; }

        [JsonProperty("GROUP3_DESC")]
        public string GROUP3_DESC { get; set; }

        [JsonProperty("BRANCH_DESC")]
        public string BRANCH_DESC { get; set; }

        [JsonProperty("BRANCHNO")]
        public int BRANCHNO { get; set; }

        [JsonProperty("TOTAL_QTY")]
        public decimal TOTAL_QTY { get; set; }

        [JsonProperty("TOTAL_PRICE")]
        public decimal TOTAL_PRICE { get; set; }
    }
}

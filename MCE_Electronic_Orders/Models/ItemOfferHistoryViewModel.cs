using System;
using System.Collections.Generic;

namespace MCE_Electronic_Orders.Models
{
    public class ItemOfferHistoryViewModel
    {
        public int Year { get; set; } = DateTime.Now.Year;
        public string ItemNo { get; set; }
        public DateTime FromDate { get; set; } = DateTime.Now.AddMonths(-1);
        public DateTime ToDate { get; set; } = DateTime.Now;
        public List<ItemOfferHistoryResult> Results { get; set; } = new List<ItemOfferHistoryResult>();
    }

    public class ItemOfferHistoryResult
    {
        public int Branchno { get; set; }
        public string MarketName { get; set; }
        public string OfferId { get; set; }
        public string OfferDesc { get; set; }
        public string ItemNo { get; set; }
        public string ItemName { get; set; }
        public decimal OriginalPrice { get; set; }
        public decimal OfferPrice { get; set; }
        public decimal DiscountPct { get; set; }
        public int CompanyNo { get; set; }
        public string CompanyName { get; set; }
        public decimal Quantity { get; set; }
        public decimal ReturnValue { get; set; }
        public decimal CompanyShare { get; set; }
        public decimal MceShare { get; set; }
        public DateTime OfferStartDate { get; set; }
        public DateTime OfferEndDate { get; set; }
        public DateTime FirstSaleDate { get; set; }
        public DateTime LastSaleDate { get; set; }
        public string OfferStatus { get; set; }
        public int OfferDays { get; set; }
    }
}

using System;

namespace MCE_Electronic_Orders.Models
{
    public class OfferItemSalesAnalysisViewModel
    {
        public int BranchNo { get; set; }
        public string MarketName { get; set; }
        public int OfferId { get; set; }
        public string OfferDesc { get; set; }
        public string ItemNo { get; set; }
        public string ItemName { get; set; }
        public decimal OriginalPrice { get; set; }
        public decimal OfferPrice { get; set; }
        public int CompanyNo { get; set; }
        public string CompanyName { get; set; }
        public decimal Quantity { get; set; }
        public decimal ReturnValue { get; set; }
        public decimal CompanyShare { get; set; }
        public decimal MceShare { get; set; }
        public DateTime? OfferStartDate { get; set; }
        public DateTime? OfferEndDate { get; set; }
        public DateTime? FirstSaleDate { get; set; }
        public DateTime? LastSaleDate { get; set; }
    }

    public class OfferItemSalesAnalysisSearchModel
    {
        public int Year { get; set; }
        public int? BranchNo { get; set; }
        public string FromDate { get; set; }
        public string ToDate { get; set; }
        public int? OfferId { get; set; }
        public System.Collections.Generic.List<Microsoft.AspNetCore.Mvc.Rendering.SelectListItem> Markets { get; set; }

    }
}

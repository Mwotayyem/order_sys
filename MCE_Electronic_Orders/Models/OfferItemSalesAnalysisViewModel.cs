using System;
using System.Collections.Generic;
using System.Linq;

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

        public string OfferStatus { get; set; } // Active / Ended
        public string SalesStatus { get; set; } // Natural / Late Sale
    }

    public class OfferItemSalesAnalysisSearchModel
    {
        public int Year { get; set; }
        public List<int> BranchNos { get; set; } = new List<int>();
        public int? BranchNo { get; set; }
        public List<int> CompanyNos { get; set; } = new List<int>();
        public string FromDate { get; set; }
        public string ToDate { get; set; }
        public int? OfferId { get; set; }
        public string OfferIds { get; set; }
        public int? CompanyId { get; set; }
        public int ReportType { get; set; } = 1; 
        public System.Collections.Generic.List<Microsoft.AspNetCore.Mvc.Rendering.SelectListItem> Markets { get; set; } = new List<Microsoft.AspNetCore.Mvc.Rendering.SelectListItem>();
        public System.Collections.Generic.List<Microsoft.AspNetCore.Mvc.Rendering.SelectListItem> Companies { get; set; } = new List<Microsoft.AspNetCore.Mvc.Rendering.SelectListItem>();
    }
    
    public class OfferSalesDashboardViewModel
    {
        public List<OfferItemSalesAnalysisViewModel> AllOffers { get; set; } = new List<OfferItemSalesAnalysisViewModel>();

        // Statistics
        public int TotalOffers { get; set; }
        public int ActiveOffersCount { get; set; }
        public int EndedOffersCount { get; set; }
        
        public decimal TotalReturn { get; set; }
        
        // Market Groups (Table per Market)
        public List<MarketGroup> MarketGroups { get; set; } = new List<MarketGroup>();
        
        // Summaries
        public List<MarketSummary> MarketSummaries { get; set; } = new List<MarketSummary>();
        public List<CompanySummary> CompanySummaries { get; set; } = new List<CompanySummary>();
        public GlobalSummary GlobalSummary { get; set; } = new GlobalSummary();
        public List<OfferItemSalesAnalysisViewModel> LateOffers { get; set; } = new List<OfferItemSalesAnalysisViewModel>();
    }

    public class MarketGroup
    {
        public string MarketName { get; set; }
        public List<OfferItemSalesAnalysisViewModel> Offers { get; set; }
    }

    public class MarketSummary
    {
        public string MarketName { get; set; }
        public int OfferCount { get; set; }
        public decimal TotalReturn { get; set; }
    }

    public class CompanySummary
    {
        public int CompanyNo { get; set; }
        public string CompanyName { get; set; }
        public int OfferCount { get; set; }
        public decimal TotalQuantity { get; set; }
        public decimal TotalReturn { get; set; } // Sum of Share + Share
        public decimal TotalCompanyShare { get; set; }
        public decimal TotalMceShare { get; set; }
        public List<OfferItemSalesAnalysisViewModel> CompanyOffers { get; set; }
    }

    public class GlobalSummary
    {
        public int MarketCount { get; set; }
        public int OfferCount { get; set; }
        public decimal TotalReturn { get; set; }
    }
}

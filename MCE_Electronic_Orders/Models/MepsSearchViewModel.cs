using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc.Rendering;
namespace MCE_Electronic_Orders.Models
{
    public class MepsSearchViewModel
    {
        public List<int> SelectedMarketIds { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public List<SelectListItem> Markets { get; set; }
        public List<SearchResult> Results { get; set; }
        public MepsSearchViewModel()
        {
            SelectedMarketIds = new List<int>();
            Markets = new List<SelectListItem>();
            Results = new List<SearchResult>();
        }
    }
    public class SearchResult
    {
        public int CurYear { get; set; }
        public int MarketId { get; set; }
        public string MarketName { get; set; }
        public string PosNo { get; set; }
        public string ReceiptNo { get; set; }
        public string CustNo { get; set; }
        public decimal Total { get; set; }
        public decimal DiscountValue { get; set; }
        public decimal DiscountPercent { get; set; }
        public decimal NetValue { get; set; }
        public DateTime CreatedDate { get; set; }
    }
}
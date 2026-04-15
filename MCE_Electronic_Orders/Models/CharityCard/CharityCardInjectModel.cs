using System;
using System.Collections.Generic;

namespace MCE_Electronic_Orders.Models.CharityCard
{
    public class CharityCardInjectModel
    {
        public DateTime BookDate { get; set; } = DateTime.Today;
        public DateTime EnterDate { get; set; } = DateTime.Today;
        public DateTime SearchFromDate { get; set; } = DateTime.Today.AddDays(-1);
        public DateTime SearchToDate { get; set; } = DateTime.Today;
        public string BookNo { get; set; }
        public string Message { get; set; }
        public bool IsSuccess { get; set; }

        // InputCard properties
        public int MarketId { get; set; }
        public string MarketDesc { get; set; }
        public List<ScannedCardItem> ScannedCards { get; set; } = new List<ScannedCardItem>();
    }

    public class ScannedCardItem
    {
        public int RecId { get; set; }
        public string Serial { get; set; }
        public decimal Amount { get; set; }
        public string Company { get; set; }
        public string ValidDate { get; set; }
        public string Barcode { get; set; }
        public int MarketId { get; set; }
        public string EnterDate { get; set; }
        public string BookNo { get; set; }
        public string BookDate { get; set; }
    }

    public class AutoInjectMarketReportModel
    {
        public int MarketId { get; set; }
        public string MarketName { get; set; }
        public int Count { get; set; }
        public decimal Total { get; set; }
    }

    public class AutoInjectCompanyReportModel
    {
        public int CompanyId { get; set; }
        public string CompanyName { get; set; }
        public string BatchNo { get; set; }
        public int Count { get; set; }
        public decimal Total { get; set; }
    }
}

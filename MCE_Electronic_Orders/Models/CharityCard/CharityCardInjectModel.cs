using System;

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

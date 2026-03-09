using System;
using System.ComponentModel.DataAnnotations;
using System.Collections.Generic;

namespace MCE_Electronic_Orders.Models
{
    public class AggOfferReportViewModel
    {
        [Display(Name = "من تاريخ")]
        [DataType(DataType.Date)]
        public DateTime FromDate { get; set; } = DateTime.Now.AddDays(-30);

        [Display(Name = "إلى تاريخ")]
        [DataType(DataType.Date)]
        public DateTime ToDate { get; set; } = DateTime.Now;

        [Display(Name = "نوع التقرير")]
        public string ReportType { get; set; } = "Market";

        public List<AggOfferMarketModel> MarketDetails { get; set; } = new List<AggOfferMarketModel>();
        public List<AggOfferCompanyAggModel> CompanyAggregates { get; set; } = new List<AggOfferCompanyAggModel>();
        public List<AggOfferMarketAggModel> MarketAggregates { get; set; } = new List<AggOfferMarketAggModel>();
    }

    public class AggOfferMarketModel
    {
        public int MARKET_NO { get; set; }
        public string MARKET_NAME { get; set; }
        public int COMPANY_NO { get; set; }
        public string COMP_NAME01 { get; set; }
        public decimal Return_value { get; set; }
        public decimal Company_perce { get; set; }
        public decimal mce_perce { get; set; }
    }

    public class AggOfferCompanyAggModel
    {
        public int COMPANY_NO { get; set; }
        public string COMP_NAME01 { get; set; }
        public decimal Return_value { get; set; }
        public decimal Company_perce { get; set; }
        public decimal mce_perce { get; set; }
    }

    public class AggOfferMarketAggModel
    {
        public int MARKET_NO { get; set; }
        public string MARKET_NAME { get; set; }
        public decimal Return_value { get; set; }
        public decimal Company_perce { get; set; }
        public decimal mce_perce { get; set; }
    }
}

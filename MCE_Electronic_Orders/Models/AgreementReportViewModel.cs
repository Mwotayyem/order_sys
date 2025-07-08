using System;
using System.Collections.Generic;

namespace MCE_Electronic_Orders.Models.ViewModels
{
    public class AgreementReportViewModel
    {
        public string AgreementNo { get; set; }

        // 1. Summary by Tier
        public List<AgreementTierSummary> TierSummaries { get; set; } = new List<AgreementTierSummary>();

        // 2. Grand Totals
        public int GrandItems { get; set; }
        public decimal GrandSales { get; set; }
        public string GrandItemsPercent { get; set; }
        public string GrandSalesPercent { get; set; }

        // 3. Agreement Info
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public string CompanyName { get; set; }
        public int ItemsCount { get; set; }
        public decimal TotalAgreementSales { get; set; }
        public decimal TotalSalesPeriod1 { get; set; }
        public decimal TotalSalesPeriod2 { get; set; }
        public string AgreementPercent1 { get; set; }
        public string AgreementPercent2 { get; set; }
    }

    public class AgreementTierSummary
    {
        public string FinalTier { get; set; }
        public int ItemsCount { get; set; }
        public string ItemsPercent { get; set; }
        public decimal TotalSales { get; set; }
        public string SalesPercent { get; set; }
    }
}

using System;
using System.Collections.Generic;

namespace MCE_Electronic_Orders.Models
{
    public class CompanyViewModel
    {
        public string CompanyName { get; set; }
        public int CompanyCode { get; set; }
        public List<CompanyOfferData> OfferData { get; set; }
        public decimal TotalDifference { get; set; }
        public decimal TotalCompanyShare { get; set; }
        public decimal TotalMCEShare { get; set; }
        public decimal TotalReturnedItems { get; set; }
        public int OffersCount { get; set; }

        public CompanyViewModel()
        {
            OfferData = new List<CompanyOfferData>();
        }
    }

    public class CompanyOfferData
    {
        public int OfferNo { get; set; }
        public string OfferDesc { get; set; }
        public decimal Difference { get; set; }
        public decimal CompanyShare { get; set; }
        public decimal MCEShare { get; set; }
        public int SoldItems { get; set; }
        public int ReturnedItems { get; set; }
        public DateTime? OfferStartDate { get; set; }
        public DateTime? OfferEndDate { get; set; }
        public OfferStatus OfferStatus { get; set; }
    }

    public class CompanyReportViewModel
    {
        public int V_Year { get; set; }
        public List<int> BranchNos { get; set; }
        public string FromDate { get; set; }
        public string ToDate { get; set; }
        public List<Markets> Markets { get; set; }
        public List<CompanyViewModel> Companies { get; set; }

        public CompanyReportViewModel()
        {
            BranchNos = new List<int>();
            Markets = new List<Markets>();
            Companies = new List<CompanyViewModel>();
        }
    }
}
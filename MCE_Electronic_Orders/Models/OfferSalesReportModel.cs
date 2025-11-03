using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;

namespace MCE_Electronic_Orders.Models
{
    // Model for Market Report
    public class MarketReportModel
    {
        public int MarketNo { get; set; }
        public string MarketName { get; set; }
        public decimal TotalDifference { get; set; }
    }

    // Model for Company Report
    public class CompanyReportModel
    {
        public int CompanyNo { get; set; }
        public string CompanyName { get; set; }
        public decimal TotalDifference { get; set; }
        public decimal CompanyShare { get; set; }
        public decimal MCEShare { get; set; }
    }

    // Main Model for the View
    public class OfferSalesReportModel
    {
        [Required(ErrorMessage = "السنة مطلوبة")]
        [Range(2000, 2100, ErrorMessage = "السنة يجب أن تكون بين 2000 و 2100")]
        public int Year { get; set; } = DateTime.Now.Year;

        [Required(ErrorMessage = "تاريخ البداية مطلوب")]
        [DataType(DataType.Date)]
        public DateTime FromDate { get; set; } = DateTime.Now.AddMonths(-1);

        [Required(ErrorMessage = "تاريخ النهاية مطلوب")]
        [DataType(DataType.Date)]
        public DateTime ToDate { get; set; } = DateTime.Now;

        public List<MarketReportModel> MarketReports { get; set; } = new List<MarketReportModel>();
        public List<CompanyReportModel> CompanyReports { get; set; } = new List<CompanyReportModel>();

        // Totals for Market Report
        public decimal MarketTotalDifference => MarketReports.Sum(x => x.TotalDifference);

        // Totals for Company Report
        public decimal CompanyTotalDifference => CompanyReports.Sum(x => x.TotalDifference);
        public decimal CompanyTotalShare => CompanyReports.Sum(x => x.CompanyShare);
        public decimal MCETotalShare => CompanyReports.Sum(x => x.MCEShare);
    }
}
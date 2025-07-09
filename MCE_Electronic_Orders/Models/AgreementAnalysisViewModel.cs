using Microsoft.AspNetCore.Mvc.Rendering;
using System;
using System.Collections.Generic;

namespace MCE_Electronic_Orders.Models.ViewModels
{
    public class AgreementAnalysisViewModel
    {
        public string SelectedAgreement { get; set; }
        public int? Year { get; set; }
        public List<string> SelectedMarketIds { get; set; }
        public AgreementReportViewModel Report { get; set; }  // أضف هذا السطر
        public int? SelectedCategoryType { get; set; } // نوع الصنف

        public List<SelectListItem> Agreements { get; set; } = new List<SelectListItem>();
        public List<SelectListItem> Markets { get; set; } = new List<SelectListItem>();
        public List<SelectListItem> CategoryTypes { get; set; } = new List<SelectListItem>(); // قائمة نوع الصنف

        public List<AnalysisResultRow> Results { get; set; } = new List<AnalysisResultRow>();
        public List<MarketAnalysisSummary> AnalysisSummary { get; set; }
    }

    public class AnalysisResultRow
    {
        public string FinalTier { get; set; }
        public string ShortName { get; set; } // أضف هذا السطر
        public string ItemNo { get; set; }
        public DateTime? DateFrom { get; set; }
        public DateTime? DateTo { get; set; }
        public int DaysCount { get; set; }
        public int TotalQty { get; set; }
        public decimal QtyPerDay { get; set; }
        public decimal TotalPrice { get; set; }
        public decimal JDPerDay { get; set; }
    }
}

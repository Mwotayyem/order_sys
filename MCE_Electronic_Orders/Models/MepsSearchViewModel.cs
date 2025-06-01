using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace MCE_Electronic_Orders.Models
{
    public class MepsSearchViewModel
    {
        public List<string> SelectedMarketIds { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public decimal? NetValueFilter { get; set; }

        // التقارير المطلوبة فقط
        public List<MarketSummaryResult> MarketSummary { get; set; }
        public List<CompanyPercentageResult> CompanyPercentages { get; set; }

        public MepsSearchViewModel()
        {
            MarketSummary = new List<MarketSummaryResult>();
            CompanyPercentages = new List<CompanyPercentageResult>();
            SelectedMarketIds = new List<string>();
        }
    }

    // كلاس لتقرير ملخص الأسواق
    public class MarketSummaryResult
    {
        public string MarketName { get; set; }
        public int InvoiceCount { get; set; }
        public decimal TotalNetValue { get; set; }
        public DateTime? LastUpdateDate { get; set; } // إضافة تاريخ آخر تحديث
    }

    // كلاس لتقرير نسب الشركات - مبسط ليحتوي على الاسم والنسبة فقط
    public class CompanyPercentageResult
    {
        public string CompanyName { get; set; }
        public decimal Percentage { get; set; }
    }
}
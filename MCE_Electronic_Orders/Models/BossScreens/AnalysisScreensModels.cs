using Microsoft.AspNetCore.Mvc.Rendering;
using System;
using System.Collections.Generic;

namespace MCE_Electronic_Orders.Models.BossScreens
{
    // ══════════════════════════════════════════════════════════════════
    //  1. AGR MARKET ANALYSIS  –  تحليل الأسواق حسب اتفاقية
    // ══════════════════════════════════════════════════════════════════
    public class AgrMarketAnalysisViewModel
    {
        public string FilterAgrNo { get; set; }
        public int FilterYear { get; set; } = DateTime.Now.Year;

        public List<SelectListItem> Agreements { get; set; } = new();

        public AgrMarketHeaderRow HeaderInfo { get; set; }
        public List<AgrMarketSummaryRow> SummaryRows { get; set; } = new();
    }

    public class AgrMarketHeaderRow
    {
        public string AgrNo { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public string CompName { get; set; }
        public int AgrItems { get; set; }
        public decimal TotAgrSales { get; set; }
        public DateTime? MinDateFrom { get; set; }
        public DateTime? MaxDateTo { get; set; }
        public decimal MceTotSales { get; set; }
        public decimal MceTotSales1 { get; set; }
        public string AgrMcePercent { get; set; }
        public string AgrMcePercent1 { get; set; }
    }

    public class AgrMarketSummaryRow
    {
        public int FinalTier { get; set; }
        public int ItemsCount { get; set; }
        public string ItemsPercent { get; set; }
        public decimal TotSales { get; set; }
        public string SalesPercent { get; set; }
    }

    public class AgrMarketTierXRow
    {
        public int FinalTier { get; set; }
        public int MarketId { get; set; }
        public string MarketName { get; set; }
        public DateTime? DateFrom { get; set; }
        public DateTime? DateTo { get; set; }
        public int DaysCount { get; set; }
        public decimal TotQty { get; set; }
        public decimal QtyDay { get; set; }
        public decimal TotPrice { get; set; }
        public decimal JdDay { get; set; }
    }

    // ══════════════════════════════════════════════════════════════════
    //  2. ITEM MARKET SUMMARY ANALYSIS  –  تحليل ملخص بند-سوق
    // ══════════════════════════════════════════════════════════════════
    public class AgreementAnalysisBossViewModel
    {
        public string FilterAgrNo { get; set; }
        public List<SelectListItem> Agreements { get; set; } = new();
        public AgreementAnalysisTotals Totals { get; set; }
        public List<AgreementAnalysisSummaryRow> SummaryRows { get; set; } = new();
    }

    public class AgreementAnalysisTotals
    {
        public string AgrNo { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public string CompName { get; set; }
        public int AgrItems { get; set; }
        public decimal TotAgrSales { get; set; }
        public DateTime? MinDateFrom { get; set; }
        public DateTime? MaxDateTo { get; set; }
        public decimal MceTotSales { get; set; }
        public int GrandItems { get; set; }
        public decimal GrandSales { get; set; }
    }

    public class AgreementAnalysisSummaryRow
    {
        public int FinalTier { get; set; }
        public int ItemsCount { get; set; }
        public string ItemsPercent { get; set; }
        public decimal TotSales { get; set; }
        public string SalesPercent { get; set; }
    }

    public class AgreementAnalysisDetailRow
    {
        public string AgrNo { get; set; }
        public int FinalTier { get; set; }
        public string ItemNo { get; set; }
        public string ItemDesc { get; set; }
        public DateTime? DateFrom { get; set; }
        public DateTime? DateTo { get; set; }
        public int DaysCount { get; set; }
        public decimal TotQty { get; set; }
        public decimal QtyDay { get; set; }
        public decimal TotPrice { get; set; }
        public decimal JdDay { get; set; }
    }

    public class ItemMarketSummaryAnalysisViewModel
    {
        public string FilterAgrNo { get; set; }
        public int FilterYear { get; set; } = DateTime.Now.Year;
        public int? FilterMarketId { get; set; }
        public int? FilterCategoryType { get; set; }

        public List<SelectListItem> Agreements { get; set; } = new();
        public List<SelectListItem> Markets { get; set; } = new();
        public List<SelectListItem> Categories { get; set; } = new();

        public ItemMarketSummaryAnalysisTotals Totals { get; set; }
        public List<ItemMarketSummaryAnalysisTierRow> TierRows { get; set; } = new();
    }

    public class ItemMarketSummaryAnalysisTotals
    {
        public int FoodCnt { get; set; }
        public decimal FoodSales { get; set; }
        public int NonFoodCnt { get; set; }
        public decimal NonFoodSales { get; set; }
        public int InvestCnt { get; set; }
        public decimal InvestSales { get; set; }
        public int TotCnt { get; set; }
        public decimal TotSales { get; set; }

        public string FoodCntPercent { get; set; }
        public string NonFoodCntPercent { get; set; }
        public string InvestCntPercent { get; set; }

        public string FoodSalesPercent { get; set; }
        public string NonFoodSalesPercent { get; set; }
        public string InvestSalesPercent { get; set; }
    }

    public class ItemMarketSummaryAnalysisTierRow
    {
        public int FinalTier { get; set; }
        public int ItemsCount { get; set; }
        public string ItemsPercent { get; set; }
        public decimal TotSales { get; set; }
        public string SalesPercent { get; set; }
    }

    public class ItemMarketSummaryAnalysisDetailRow
    {
        public int FinalTier { get; set; }
        public string ItemNo { get; set; }
        public string ItemDesc { get; set; }
        public int MarketId { get; set; }
        public DateTime? DateFrom { get; set; }
        public DateTime? DateTo { get; set; }
        public int DaysCount { get; set; }
        public decimal TotQty { get; set; }
        public decimal QtyDay { get; set; }
        public decimal TotPrice { get; set; }
        public decimal JdDay { get; set; }
    }

    // ══════════════════════════════════════════════════════════════════
    //  3. ITEM MARKET SUMMARY ANA CAT  –  تحليل حسب الفئات
    // ══════════════════════════════════════════════════════════════════
    public class ItemMarketSummaryAnaCatViewModel
    {
        public string FilterAgrNo { get; set; }
        public int FilterYear { get; set; } = DateTime.Now.Year;
        public int? FilterMarketId { get; set; }
        public int? FilterItemCat { get; set; } = 4;
        public int? FilterMainCat { get; set; }
        public int? FilterSubCat { get; set; }

        public List<SelectListItem> Agreements { get; set; } = new();
        public List<SelectListItem> Markets { get; set; } = new();
        public List<SelectListItem> ItemCats { get; set; } = new();
        public List<SelectListItem> MainCats { get; set; } = new();

        public ItemMarketSummaryAnaCatTotals Totals { get; set; }
        public List<ItemMarketSummaryAnaCatRow> CategoryRows { get; set; } = new();
    }

    public class ItemMarketSummaryAnaCatTotals
    {
        public int FoodCnt { get; set; }
        public decimal FoodSales { get; set; }
        public int NonFoodCnt { get; set; }
        public decimal NonFoodSales { get; set; }
        public int InvestCnt { get; set; }
        public decimal InvestSales { get; set; }
        public int AqsatCnt { get; set; }
        public decimal AqsatSales { get; set; }
        public int TotCnt { get; set; }
        public decimal TotSales { get; set; }

        public string FoodCntPercent { get; set; }
        public string NonFoodCntPercent { get; set; }
        public string InvestCntPercent { get; set; }
        public string AqsatCntPercent { get; set; }

        public string FoodSalesPercent { get; set; }
        public string NonFoodSalesPercent { get; set; }
        public string InvestSalesPercent { get; set; }
        public string AqsatSalesPercent { get; set; }
    }

    public class ItemMarketSummaryAnaCatRow
    {
        public int FinalTier { get; set; }
        public int ItemsCount { get; set; }
        public string ItemsPercent { get; set; }
        public decimal TotSales { get; set; }
        public string SalesPercent { get; set; }
    }

    public class ItemMarketSummaryAnaCatTierXRow
    {
        public int FinalTier { get; set; }
        public string ItemNo { get; set; }
        public string ItemDesc { get; set; }
        public int MarketId { get; set; }
        public DateTime? DateFrom { get; set; }
        public DateTime? DateTo { get; set; }
        public int DaysCount { get; set; }
        public decimal TotQty { get; set; }
        public decimal QtyDay { get; set; }
        public decimal TotPrice { get; set; }
        public decimal JdDay { get; set; }
    }
}

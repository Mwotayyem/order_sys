using Microsoft.AspNetCore.Mvc.Rendering;
using System;
using System.Collections.Generic;

namespace MCE_Electronic_Orders.Models.BossScreens
{
    // ─── ViewModel الرئيسي ────────────────────────────────────────────────────
    public class AgrSummaryAnalysisViewModel
    {
        // فلاتر البحث
        public int?   FilterYear    { get; set; }
        public int?   FilterCompCode { get; set; }
        public int    ShowHide      { get; set; } = 0;   // 0=الكل 1=النشطة فقط
        public int    ExpiersInCk   { get; set; } = 0;   // 0=الكل 1=قريبة الانتهاء
        public int?   EndsIn        { get; set; }        // ينتهي خلال N يوم
        public string SortBy        { get; set; } = "AGRMNT_NO";
        public string AscDesc       { get; set; } = "DESC";

        // قوائم الاختيار
        public List<SelectListItem> Companies { get; set; } = new();
        public List<SelectListItem> Years     { get; set; } = new();

        // نتائج
        public List<AgreementSummaryRow> AgreementRows { get; set; } = new();
        public List<InvestSummaryRow>    InvestRows    { get; set; } = new();
    }

    // ─── صف اتفاقية في الجدول الرئيسي ────────────────────────────────────────
    public class AgreementSummaryRow
    {
        public string    AgrNo         { get; set; }
        public DateTime? StartDate     { get; set; }
        public DateTime? EndDate       { get; set; }
        public int?      ExpiersIn     { get; set; }   // أيام الانتهاء
        public decimal   GrandQty      { get; set; }
        public decimal   GrandPrice    { get; set; }
        public decimal   GrandDiscount { get; set; }
        public string    AgrAge        { get; set; }   // % تقدم العمر
        public string    AgrTarget     { get; set; }   // % الهدف
        public string    TargetStatus  { get; set; }   // وضع الهدف
        public decimal?  AgrmnTarget   { get; set; }
        public decimal?  SupposedSales { get; set; }
    }

    // ─── ملخص الاستثمار ────────────────────────────────────────────────────────
    public class InvestSummaryRow
    {
        public string  GroupDesc     { get; set; }
        public decimal GrandQty      { get; set; }
        public decimal GrandPrice    { get; set; }
        public decimal GrandDiscount { get; set; }
    }

    // ─── تفاصيل اتفاقية واحدة (AJAX) ─────────────────────────────────────────
    public class AgreementDetailRow
    {
        public string    AgrNo          { get; set; }
        public DateTime? StartDate      { get; set; }
        public DateTime? EndDate        { get; set; }
        public string    CompName       { get; set; }
        public int       AgrItems       { get; set; }
        public decimal   TotAgrSales    { get; set; }
        public DateTime? MinDateFrom    { get; set; }
        public DateTime? MaxDateTo      { get; set; }
        public decimal   MceTotSales    { get; set; }
        public decimal   MceTotSales1   { get; set; }
        public string    AgrMcePercent  { get; set; }
        public string    AgrMcePercent1 { get; set; }
    }

    // ─── ملخص الفئات TIER ─────────────────────────────────────────────────────
    public class TierSummaryRow
    {
        public int     FinalTier    { get; set; }
        public int     ItemsCount   { get; set; }
        public string  ItemsPercent { get; set; }
        public decimal TotSales     { get; set; }
        public string  SalesPercent { get; set; }
    }

    public class TierXRow
    {
        public int     FinalTier   { get; set; }
        public string  ItemNo      { get; set; }
        public string  ItemDesc    { get; set; }
        public DateTime? DateFrom  { get; set; }
        public DateTime? DateTo    { get; set; }
        public int     DaysCount   { get; set; }
        public decimal TotQty      { get; set; }
        public decimal QtyDay      { get; set; }
        public decimal TotPrice    { get; set; }
        public decimal JdDay       { get; set; }
    }
}

using Microsoft.AspNetCore.Mvc.Rendering;
using System;
using System.Collections.Generic;

namespace MCE_Electronic_Orders.Models.BossScreens
{
    // ══════════════════════════════════════════════
    //  COMPARE ITEMS  –  مقارنة المواد بين الأسواق
    // ══════════════════════════════════════════════
    public class CompareItemsViewModel
    {
        public int? FilterMarket1 { get; set; }
        public int? FilterMarket2 { get; set; }
        public int FilterYear { get; set; } = DateTime.Now.Year;
        public int NumberMaxSales { get; set; } = 100;
        public int MnMx { get; set; } = 1; // 1 = الأكثر مبيعاً, 2 = الأقل مبيعاً

        public List<Microsoft.AspNetCore.Mvc.Rendering.SelectListItem> Markets { get; set; } = new();

        public List<CompareItemRow> ItemRows { get; set; } = new();
    }

    public class CompareItemRow
    {
        public int RowNum { get; set; }
        public string ItemNo { get; set; }
        public string ItemDesc { get; set; }
        public decimal MaxSales { get; set; }
        public decimal Sales1 { get; set; }
        public decimal Sales2 { get; set; }
    }

    public class CompareMarketSaleRow
    {
        public string  MarketDesc  { get; set; }
        public decimal Sales       { get; set; }
        public decimal Discount    { get; set; }
        public decimal Net         { get; set; }
    }

    // ══════════════════════════════════════════════
    //  QOH PERIOD QUERY  –  استعلام حصر الفترة
    // ══════════════════════════════════════════════
    public class QohPeriodQueryViewModel
    {
        public int? FilterQohNo { get; set; }
        public int? FilterQohYear { get; set; } = DateTime.Now.Year;

        public List<QohMasterRow> MasterRows { get; set; } = new();
        public List<QohInitiationRow> DetailRows { get; set; } = new();
    }

    public class QohMasterRow
    {
        public int QohNo { get; set; }
        public int QohYear { get; set; }
        public int QohFlag { get; set; }
        public int QohType { get; set; }
        public string StatusDesc { get; set; }
        public string QohDesc { get; set; }
        public string QohActiveDate { get; set; }
        public string QohInitiationDate { get; set; }
        public int QohItemCnt { get; set; }
        public decimal QohPeriod { get; set; }
        public string FollowUp { get; set; }
    }

    public class QohInitiationRow
    {
        public int QohNo { get; set; }
        public int QohYear { get; set; }
        public string QohItemNo { get; set; }
        public string ItemName { get; set; }
        public decimal QohItemPrice { get; set; }
        public decimal ItemCurrPrice { get; set; }
        public decimal QohItemQty { get; set; }
        public int QohCompany { get; set; }
        public string CompName { get; set; }
        public decimal PriceDiff { get; set; }
    }

    // ══════════════════════════════════════════════
    //  RECEIPT VOUCHER  –  وصولات الأسواق
    // ══════════════════════════════════════════════
    public class ReceiptVoucherBossViewModel
    {
        public int?      FilterYear    { get; set; }
        public int?      FilterMonth   { get; set; }
        public int?      FilterMarket  { get; set; }
        public string    FilterRegion  { get; set; }
        public DateTime? FilterDateFrom { get; set; }
        public DateTime? FilterDateTo   { get; set; }

        public List<SelectListItem> Markets { get; set; } = new();
        public List<SelectListItem> Months  { get; set; } = new();
        public List<SelectListItem> Regions { get; set; } = new();

        public List<ReceiptMarketRow> Rows          { get; set; } = new();
        public ReceiptMarketTotals    Totals         { get; set; }
    }

    public class ReceiptMarketRow
    {
        public int     MarketId    { get; set; }
        public string  MarketDesc  { get; set; }
        public decimal TotReceipts { get; set; }
        public decimal TotDiscount { get; set; }
        public decimal TotNet      { get; set; }
        public int     ReceiptCount{ get; set; }
    }

    public class ReceiptMarketTotals
    {
        public decimal GrandReceipts { get; set; }
        public decimal GrandDiscount { get; set; }
        public decimal GrandNet      { get; set; }
        public int     GrandCount    { get; set; }
    }
}

using Microsoft.AspNetCore.Mvc.Rendering;
using System;
using System.Collections.Generic;

namespace MCE_Electronic_Orders.Models.BossScreens
{
    // ══════════════════════════════════════════════
    //  SHOW SALES DATA  –  بيانات مبيعات الأسواق
    // ══════════════════════════════════════════════
    public class ShowSalesDataViewModel
    {
        public int    FilterYear   { get; set; } = DateTime.Now.Year;
        public int?   FilterMonth  { get; set; }
        public DateTime? FilterDay { get; set; }
        public int?   FilterRegion { get; set; }

        public List<SelectListItem> Regions { get; set; } = new();
        public List<SelectListItem> Months  { get; set; } = new();

        public List<MarketSalesRow>  MarketRows  { get; set; } = new();
        public MarketYearsCompareRow CompareRow  { get; set; }
        public int? SelectedMarketId { get; set; }
    }

    public class MarketSalesRow
    {
        public int    MarketId   { get; set; }
        public string MarketDesc { get; set; }
        public decimal Sales     { get; set; }
        public decimal Discount  { get; set; }
        public decimal Net       { get; set; }
        public int CurrYear      { get; set; }
        public int PastYear      { get; set; }
        public int TwoYears      { get; set; }
    }

    public class MarketYearsCompareRow
    {
        public decimal Sales    { get; set; }
        public decimal Discount { get; set; }
        public decimal Net      { get; set; }
        public decimal Sales1   { get; set; }
        public decimal Discount1{ get; set; }
        public decimal Net1     { get; set; }
        public decimal Sales2   { get; set; }
        public decimal Discount2{ get; set; }
        public decimal Net2     { get; set; }
    }

    // ══════════════════════════════════════════════
    //  SHOW DISCOUNT DATA  –  خصومات MEPS
    // ══════════════════════════════════════════════
    public class ShowDiscountDataViewModel
    {
        public int    FilterYear   { get; set; } = DateTime.Now.Year;
        public int?   FilterMonth  { get; set; }
        public DateTime? FilterDay { get; set; }
        public string FilterRegion { get; set; }

        public List<SelectListItem> Regions { get; set; } = new();
        public List<SelectListItem> Months  { get; set; } = new();

        public List<MarketDiscountRow>  MarketRows { get; set; } = new();
        public MarketDiscountCompareRow CompareRow  { get; set; }
        public int? SelectedMarketId { get; set; }
    }

    public class MarketDiscountRow
    {
        public int    MarketId    { get; set; }
        public string MarketDesc  { get; set; }
        public decimal Cia        { get; set; }
        public decimal Css        { get; set; }
        public decimal Jopost     { get; set; }
        public decimal TotDiscount{ get; set; }
        public int CurrYear       { get; set; }
        public int PastYear       { get; set; }
        public int TwoYears       { get; set; }
    }

    public class MarketDiscountCompareRow
    {
        public decimal Cia    { get; set; }
        public decimal Css    { get; set; }
        public decimal Jopost { get; set; }
        public decimal TotDiscount  { get; set; }
        public decimal Cia1   { get; set; }
        public decimal Css1   { get; set; }
        public decimal Jopost1{ get; set; }
        public decimal TotDiscount1 { get; set; }
        public decimal Cia2   { get; set; }
        public decimal Css2   { get; set; }
        public decimal Jopost2{ get; set; }
        public decimal TotDiscount2 { get; set; }
    }
}

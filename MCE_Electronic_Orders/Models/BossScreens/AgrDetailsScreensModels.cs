using Microsoft.AspNetCore.Mvc.Rendering;
using System;
using System.Collections.Generic;

namespace MCE_Electronic_Orders.Models.BossScreens
{
    // ══════════════════════════════════════════════════════════════════
    //  1. AGR SUMMARY  –  خلاصة الاتفاقيات
    // ══════════════════════════════════════════════════════════════════
    public class AgrSummaryViewModel
    {
        public int? FilterYear { get; set; } = DateTime.Now.Year;
        public int? FilterCompCode { get; set; }

        public List<SelectListItem> Companies { get; set; } = new();

        public List<AgrSummaryRow> SummaryRows { get; set; } = new();
        public List<AgrSummaryInvestRow> InvestRows { get; set; } = new();
    }

    public class AgrSummaryRow
    {
        public string AgrNo { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public int? ExpiresIn { get; set; }
        public decimal GrandQty { get; set; }
        public decimal GrandPrice { get; set; }
        public decimal GrandDiscount { get; set; }
        public string AgrAge { get; set; }
    }

    public class AgrSummaryInvestRow
    {
        public string GroupDesc { get; set; }
        public decimal GrandQty { get; set; }
        public decimal GrandPrice { get; set; }
        public decimal GrandDiscount { get; set; }
    }

    // ══════════════════════════════════════════════════════════════════
    //  2. AGR ITEMS  –  تفاصيل مواد الاتفاقية
    // ══════════════════════════════════════════════════════════════════
    public class AgrItemsViewModel
    {
        public string FilterAgrNo { get; set; }
        public long? FilterItemNo { get; set; }
        public int? FilterCompCode { get; set; }
        public int FilterYear { get; set; } = DateTime.Now.Year;

        public List<SelectListItem> Agreements { get; set; } = new();
        public List<SelectListItem> Companies { get; set; } = new();

        public List<AgrAgreementFullRow> AgreementRows { get; set; } = new();
        public List<AgrItemRow> ItemRows { get; set; } = new();
        public AgrItemTotals Totals { get; set; }
        public List<AgrMarketRow> MarketRows { get; set; } = new();
        public List<AgrMarketRow> MarketsNoSales { get; set; } = new();
    }

    public class AgrAgreementFullRow
    {
        public string AgrNo { get; set; }
        public int CompCode { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public DateTime? ValidTo { get; set; }
        public decimal Target { get; set; }
        public int ItemCount { get; set; }
        public decimal TotQty { get; set; }
        public decimal TotPrice { get; set; }
        public decimal TotDiscount { get; set; }
        public string Period { get; set; }
    }

    public class AgrItemRow
    {
        public string ItemNo { get; set; }
        public string ItemDesc { get; set; }
        public decimal TotQty { get; set; }
        public decimal TotPrice { get; set; }
        public decimal TotDiscount { get; set; }
    }

    public class AgrItemTotals
    {
        public decimal TotalQty { get; set; }
        public decimal TotalPrice { get; set; }
        public decimal TotalDiscount { get; set; }
    }

    public class AgrMarketRow
    {
        public int MarketId { get; set; }
        public string MarketDesc { get; set; }
        public decimal TotQty { get; set; }
        public decimal TotSales { get; set; }
        public decimal TotDiscount { get; set; }
    }

    // ══════════════════════════════════════════════════════════════════
    //  3. AGR MARKETS  –  تفاصيل أسواق الاتفاقية
    // ══════════════════════════════════════════════════════════════════
    public class AgrMarketsViewModel
    {
        public string FilterAgrNo { get; set; }
        public long? FilterItemNo { get; set; }
        public int? FilterCompCode { get; set; }
        public int FilterYear { get; set; } = DateTime.Now.Year;

        public List<SelectListItem> Agreements { get; set; } = new();
        public List<SelectListItem> Companies { get; set; } = new();

        public List<AgrAgreementFullRow> AgreementRows { get; set; } = new();
        public List<AgrMarketSalesRow> MarketRows { get; set; } = new();
        // Item details via AJAX
    }

    // ══════════════════════════════════════════════════════════════════
    //  4. AGR OFFERS  –  خلاصة العروض
    // ══════════════════════════════════════════════════════════════════
    public class AgrOffersViewModel
    {
        public int? FilterYear { get; set; } = DateTime.Now.Year;
        public int? FilterCompCode { get; set; }

        public List<SelectListItem> Companies { get; set; } = new();

        public List<AgrOfferRow> OfferRows { get; set; } = new();
    }

    public class AgrOfferRow
    {
        public string CompName { get; set; }
        public decimal TotOriginal { get; set; }
        public decimal TotOffer { get; set; }
        public decimal MceShare { get; set; }
        public decimal CompShare { get; set; }
        public decimal TotReturn { get; set; }
        public int OfferCount { get; set; }
    }

    public class AgrOfferDetailRow
    {
        public string OfferNo { get; set; }
        public string OfferDesc { get; set; }
        public decimal TotOriginal { get; set; }
        public decimal TotOffer { get; set; }
        public decimal TotReturn { get; set; }
    }

    public class AgrItemTotalsRow
    {
        public string ItemCode { get; set; }
        public decimal TotQtyBtw { get; set; }
        public decimal TotPriceBtw { get; set; }
        public decimal TotDiscountBtw { get; set; }
        public decimal TotQtyAfter { get; set; }
        public decimal TotPriceAfter { get; set; }
        public decimal TotDiscountAfter { get; set; }
        public decimal TotQty { get; set; }
        public decimal TotPrice { get; set; }
        public decimal TotDiscount { get; set; }
    }

    public class AgrItemPriceTotalsRow
    {
        public string AgrNo { get; set; }
        public string ItemNo { get; set; }
        public decimal ItemPrice { get; set; }
        public decimal TotQtyBtw { get; set; }
        public decimal TotPriceBtw { get; set; }
        public decimal TotDiscountBtw { get; set; }
        public decimal TotQtyAfter { get; set; }
        public decimal TotPriceAfter { get; set; }
        public decimal TotDiscountAfter { get; set; }
        public decimal TotQty { get; set; }
        public decimal TotPrice { get; set; }
        public decimal TotDiscount { get; set; }
        public int? OfYear { get; set; }
    }

    // Returned by GET_MARKETS_WITH_SALES / GET_MARKETS_WITHOUT_SALES
    public class AgrMarketSalesRow
    {
        public int MarketId { get; set; }
        public string MarketName { get; set; }
        public decimal TotQtyBtw { get; set; }
        public decimal TotPriceBtw { get; set; }
        public decimal TotDiscountBtw { get; set; }
        public decimal TotQtyAfter { get; set; }
        public decimal TotPriceAfter { get; set; }
        public decimal TotDiscountAfter { get; set; }
        public decimal TotQty { get; set; }
        public decimal TotPrice { get; set; }
        public decimal TotDiscount { get; set; }
    }

    public class AgrAgreementMarketItemRow
    {
        public string ItemCode { get; set; }
        public string ItemDesc { get; set; }
        public decimal TotQtyBtw { get; set; }
        public decimal TotPriceBtw { get; set; }
        public decimal TotDiscountBtw { get; set; }
        public decimal TotQtyAfter { get; set; }
        public decimal TotPriceAfter { get; set; }
        public decimal TotDiscountAfter { get; set; }
        public decimal TotQty { get; set; }
        public decimal TotPrice { get; set; }
        public decimal TotDiscount { get; set; }
    }
}

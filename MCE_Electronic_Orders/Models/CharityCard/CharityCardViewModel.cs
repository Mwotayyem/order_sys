using System;
using System.Collections.Generic;

namespace MCE_Electronic_Orders.Models.CharityCard
{
    /// <summary>
    /// تقرير جميع البطاقات - مدخلة وغير مدخلة حسب الشركة
    /// </summary>
    public class AllCardsReportViewModel
    {
        public int CompanyId { get; set; }
        public string CompanyName { get; set; }
        public int CountOut { get; set; }
        public decimal SumOut { get; set; }
        public int CountIn { get; set; }
        public decimal SumIn { get; set; }
    }

    /// <summary>
    /// تقرير البطاقات حسب الدفعة
    /// </summary>
    public class CardsByBatchViewModel
    {
        public int CompanyId { get; set; }
        public string CompanyName { get; set; }
        public string BatchNo { get; set; }
        public int CountOut { get; set; }
        public decimal SumOut { get; set; }
        public int CountIn { get; set; }
        public decimal SumIn { get; set; }
    }

    /// <summary>
    /// تقرير البطاقات حسب الدفعة والمبلغ
    /// </summary>
    public class CardsByBatchAndAmountViewModel
    {
        public int CompanyId { get; set; }
        public string CompanyName { get; set; }
        public int CountOut { get; set; }
        public decimal SumOut { get; set; }
        public int CountIn { get; set; }
        public decimal SumIn { get; set; }
        public string BatchNo { get; set; }
    }

    /// <summary>
    /// تقرير البطاقات بين تاريخين
    /// </summary>
    public class BetweenDatesViewModel
    {
        public int CompanyId { get; set; }
        public string CompanyName { get; set; }
        public string BatchNo { get; set; }
        public string BarcodeSubstring { get; set; }
        public decimal TotalAmount { get; set; }
        public int MarketId { get; set; }
        public string MarketName { get; set; }
        public string BookNo { get; set; }
        public DateTime BookDate { get; set; }
        public DateTime EnterDate { get; set; }
        public decimal CouponAmount { get; set; } // قيمة الكوبونات
    }

    /// <summary>
    /// تقرير البطاقات غير المدخلة - تفصيلي
    /// </summary>
    public class NotInCardDetailViewModel
    {
        public string CompanyName { get; set; }
        public string BatchNo { get; set; }
        public string Serial { get; set; }
        public decimal Amount { get; set; }
        public decimal RemainingAmount { get; set; }
    }

    /// <summary>
    /// تقرير البطاقات غير المدخلة - ملخص
    /// </summary>
    public class NotInCardSummaryViewModel
    {
        public string CompanyName { get; set; }
        public string BatchNo { get; set; }
        public int Count { get; set; }
        public decimal Amount { get; set; }
        public decimal SumAmount { get; set; }
        public int CouponType { get; set; } // إضافة هذا

    }

    /// <summary>
    /// تقرير المبيعات غير الواردة - تفصيلي
    /// </summary>
    public class SalesNotArrivedDetailViewModel
    {
        public int MarketID { get; set; }
        public string MarketName { get; set; }
        public string CashierNo { get; set; }
        public string CashierName { get; set; }
        public int PosNo { get; set; }
        public string ReceiptNo { get; set; }
        public string SlipDate { get; set; }
        public string CompanyNo { get; set; }
        public string CompanyName { get; set; }
        public string Barcode { get; set; }
        public string AccountNo { get; set; }
        public decimal Amount { get; set; }
    }

    /// <summary>
    /// تقرير المبيعات غير الواردة - ملخص
    /// </summary>
    public class SalesNotArrivedSummaryViewModel
    {
        public int BranchNo { get; set; }
        public string MarketName { get; set; }
        public int Count { get; set; }
        public decimal Total { get; set; }
    }

    /// <summary>
    /// تقرير الأسواق بين تاريخين
    /// </summary>
    public class MarketsBetweenDatesViewModel
    {
        public int MarketId { get; set; }
        public string AccountNo { get; set; }
        public string MarketName { get; set; }
        public decimal Total { get; set; }
    }

    /// <summary>
    /// تقرير الملخص حسب رقم الدفعة
    /// </summary>
    public class SumByBatchNoViewModel
    {
        public int CompanyId { get; set; }
        public string CompanyName { get; set; }
        public int CountOut { get; set; }
        public decimal SumOut { get; set; }
        public int CountIn { get; set; }
        public decimal SumIn { get; set; }
        public int RemainingCount => CountOut - CountIn;
        public decimal RemainingAmount => SumOut - SumIn;
    }

    /// <summary>
    /// تقرير حسب التاريخ
    /// </summary>
    public class ByDateViewModel
    {
        public int CompanyId { get; set; }
        public string CompanyName { get; set; }
        public string BatchNo { get; set; }
        public int CountOut { get; set; }
        public decimal SumOut { get; set; }
        public int CountIn { get; set; }
        public decimal SumIn { get; set; }
    }

    /// <summary>
    /// تقرير البحث حسب السوق
    /// </summary>
    public class SearchByMarketViewModel
    {
        public int MarketId { get; set; }
        public string MarketName { get; set; }
        public string BookNo { get; set; }
        public DateTime BookDate { get; set; }
        public DateTime EnterDate { get; set; }
        public int Count { get; set; }
        public decimal Amount { get; set; }
    }

    /// <summary>
    /// تقرير طباعة الدفتر
    /// </summary>
    public class PrintBookViewModel
    {
        public int MarketId { get; set; }
        public string MarketDesc { get; set; }
        public decimal Amount { get; set; }
        public int AmountCount { get; set; }
        public decimal Total { get; set; }
        public string BookNo { get; set; }
        public DateTime BookDate { get; set; }
        public int CompanyId { get; set; }
        public string CompanyName { get; set; }
        public string BatchNo { get; set; }
    }
}

using System;

namespace MCE_Electronic_Orders.Models
{
    public class ItemDiagnosticViewModel
    {
        public string ItemCode { get; set; }
        public string ItemName { get; set; }

        // 1. وجود المادة
        public bool IsExistInSystem { get; set; }

        // 2. الارتباط بالمورد
        public bool IsLinkedToSupplier { get; set; }
        public int SupplierTotalRequests { get; set; }
        public int SupplierActiveRequests { get; set; }
        public bool SupplierHasExpiredOnly { get; set; }
        public DateTime? SupplierMaxEndate { get; set; }

        // 3. الاتفاقية
        public bool HasValidAgreement { get; set; }
        public int AgreementTotalCount { get; set; }
        public int AgreementActiveCount { get; set; }
        public int AgreementInactiveCount { get; set; }
        public int AgreementExpiredCount { get; set; }
        public DateTime? AgreementMaxEndDate { get; set; }
        public string LastAgreementNo { get; set; }

        // 4. ربط السوق
        public bool IsLinkedToMarket { get; set; }
        public string MarketAgreementNo { get; set; }

        // 5. MOH
        public bool IsValidInMoh { get; set; }
        public int MohTotalCount { get; set; }
        public int MohActiveCount { get; set; }
        public bool MohHasExpiredOnly { get; set; }
        public DateTime? MohMaxExdate { get; set; }
        public string MohJnnValue { get; set; }

        // 6. الرصيد والإيقاف
        public bool HasStockInStore { get; set; }
        public decimal? StockQuantity { get; set; }
        public string StockStopFlag { get; set; }
        public decimal? StockPrice { get; set; }
        public DateTime? StockExdate { get; set; }
        public bool IsStopped { get; set; }
    }
}
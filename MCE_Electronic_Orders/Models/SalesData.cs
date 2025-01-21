// Models/SalesData.cs
using System;

namespace MCE_Electronic_Orders.Models
{
    public class SalesData
    {
        public string BranchNo { get; set; }
        public int Year { get; set; }
        public DateTime Date { get; set; }
        public decimal SalesAmount { get; set; }
        public decimal CashSales { get; set; }
        public decimal ReturnAmount { get; set; }
        public int SalesCount { get; set; }
        public int ReturnCount { get; set; }
        public decimal InCashSales { get; set; }
        public decimal CreditSales { get; set; }
        public decimal ReceivableValue { get; set; }
        public int TalbatCount { get; set; }
        public decimal TalbatReturn { get; set; }
        public int TalbatReturnCount { get; set; }
        public decimal CouponSales { get; set; }
        public int VisaCount { get; set; }
    }
}
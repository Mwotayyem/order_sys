using System;
using System.Collections.Generic;
using System.Data;

namespace MCE_Electronic_Orders.Models.VoucherReceipt
{
    public class MarketItem
    {
        public string MarketId { get; set; }
        public string MarketDesc { get; set; }
        public string IpAddress { get; set; }
        public int SystemId { get; set; }
    }

    public class ConnToMarketViewModel
    {
        public List<MarketItem> MarketList { get; set; } = new List<MarketItem>();
        public DataTable SalesSummary { get; set; }
        public DataTable DisconnectedMarkets { get; set; }
        public DataTable NotCloseSales { get; set; } // ✅ إضافة جديدة
        public DateTime FromDate { get; set; } = DateTime.Now.AddDays(-1);
        public DateTime ToDate { get; set; } = DateTime.Now.AddDays(-1);
        public string ResultMessage { get; set; }
        public bool IsSuccess { get; set; }
        public List<string> SelectedMarkets { get; set; } = new List<string>(); // ✅ لحفظ الأسواق المحددة
    }
}

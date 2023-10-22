using System;
using System.Collections.Generic;

#nullable disable

namespace MCE_Electronic_Orders.Models
{
    public partial class OrdersFinDetail
    {
        public decimal? DtlsReqno { get; set; }
        public Int64 ItemNo { get; set; }
        public string ItemDesc { get; set; }
        public decimal CostVal { get; set; }
        public decimal PriceVal { get; set; }
        public int Qty { get; set; }
        public decimal TotalVal { get; set; }
        public decimal DtlsSeq { get; set; }
        public decimal CostDiff { get; set; }
        public decimal PriceDiff { get; set; }
        public string DtlsVoucherNo { get; set; }
        public byte ReturnReason { get; set; }
        public string Barcode { get; set; }

        public virtual OrdersFinMaster DtlsVoucherNoNavigation { get; set; }

      

    }
}

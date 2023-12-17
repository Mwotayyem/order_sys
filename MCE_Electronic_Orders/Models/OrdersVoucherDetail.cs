using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;

#nullable disable

namespace MCE_Electronic_Orders.Models
{
    public partial class OrdersVoucherDetail
    {
        public int? AggNo { get; set; }
        public string ItemNo { get; set; }
        public string ItemDesc { get; set; }
        public decimal CostVal { get; set; }
        public decimal PriceVal { get; set; }
        public int Qty { get; set; }
        public decimal TotalVal { get; set; }
        public int DtlsSeq { get; set; }
        public decimal CostDiff { get; set; }
        public decimal PriceDiff { get; set; }
        public string DtlsVoucherNo { get; set; }
        public int ReturnReason { get; set; }
        [NotMapped]
        public string ReturnReasonDesc { get; set; }
        [NotMapped]
        public string VoucherStatus { get; set; }
        public string Barcode { get; set; }
        public string Notes { get; set; }
        public int? UpdateQtyFlag { get; set; }

        public virtual OrdersVoucherMaster DtlsVoucherNoNavigation { get; set; }
    }
}

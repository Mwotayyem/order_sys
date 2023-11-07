using System;
using System.Collections.Generic;

#nullable disable

namespace MCE_Electronic_Orders.Models
{
    public partial class OrdersFinMaster
    {
        public OrdersFinMaster()
        {
            OrdersFinDetails = new HashSet<OrdersFinDetail>();
        }

        public int MasterSeq { get; set; }
        public int MarketNo { get; set; }
        public string MarketDesc { get; set; }
        public int SupplierNo { get; set; }
        public string SupplierDesc { get; set; }
        public decimal TotalVal { get; set; }
        public DateTime DateTrn { get; set; }
        public string UserMan { get; set; }
        public string VoucherNo { get; set; }
        public decimal SumCostVal { get; set; }
        public decimal SumPriceVal { get; set; }
        public string VoucherNote { get; set; }
        public byte? VoucherStatus { get; set; }
        public byte VoucherType { get; set; }
        public byte? CircleFlag { get; set; }
        public int? PayNo { get; set; }
        public string ToTradeUser { get; set; }
        public DateTime? ToTradeDate { get; set; }
        public string ToFincUser { get; set; }
        public DateTime? ToFincDate { get; set; }
        public byte? UpdateFlag { get; set; }
        public decimal? SupplierNatId { get; set; }
        public Int64? CompVouno { get; set; }
        public string Usernamedeleted { get; set; }
        public DateTime? Datedeleted { get; set; }
        public string Deletenote { get; set; }
        public int Flag { get; set; }

        public virtual ICollection<OrdersFinDetail> OrdersFinDetails { get; set; }
    }
}

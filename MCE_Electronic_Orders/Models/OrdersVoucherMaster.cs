using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;

#nullable disable

namespace MCE_Electronic_Orders.Models
{
    public partial class OrdersVoucherMaster
    {
        public OrdersVoucherMaster()
        {
            OrdersVoucherDetails = new HashSet<OrdersVoucherDetail>();
        }

        public int MasterSeq { get; set; }
        public int MarketNo { get; set; }
        public string MarketDesc { get; set; }
        public int SupplierNo { get; set; }
        public string SupplierDesc { get; set; }
        public decimal? TotalVal { get; set; }
        public DateTime DateTrn { get; set; }
        public string UserMan { get; set; }
        public string VoucherNo { get; set; }
        public decimal SumCostVal { get; set; }
        public decimal SumPriceVal { get; set; }
        public string VoucherNote { get; set; }
        [NotMapped]
        public string VoucherStatusDesc { get; set; }
        public int? VoucherStatus { get; set; }
        public int VoucherType { get; set; }
        [NotMapped]
        public string VoucherTypeDesc { get; set; }
        public string ToFincUser { get; set; }
        public DateTime? ToFincDate { get; set; }
        public int? UpdateFlag { get; set; }
        public int? SupplierNatId { get; set; }
        public int? CompVouno { get; set; }
        public string UsernameDeleted { get; set; }
        public DateTime? DateDeleted { get; set; }
        public string DeleteNote { get; set; }
        public string BatchNo { get; set; }
        public int? Flag { get; set; }

        public virtual ICollection<OrdersVoucherDetail> OrdersVoucherDetails { get; set; }
    }
}

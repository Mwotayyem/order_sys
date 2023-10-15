using System;
using System.Collections.Generic;

#nullable disable

namespace MCE_Electronic_Orders.Models
{
    public partial class OrdersStorsHd
    {
        public OrdersStorsHd()
        {
            OrdersStoreDtls = new HashSet<OrdersStoreDtl>();
        }

        public decimal OrdersReqNo { get; set; }
        public decimal? OrdersLinkNo { get; set; }
        public DateTime? OrdersStartDate { get; set; }
        public DateTime? OrdersExdate { get; set; }
        public decimal? OrdersStoreNo { get; set; }
        public decimal? OrdersStatus { get; set; }
        public string OrdersStatusDesc { get; set; }
        public decimal? OrdersUnit { get; set; }
        public string OrdersUnitDesc { get; set; }
        public DateTime? OrdersRequsetDate { get; set; }
        public decimal? OrdersReceiptSer { get; set; }
        public string OrdersCreateduser { get; set; }
        public DateTime? OrdersCreateddate { get; set; }
        public string OrdersModifieduser { get; set; }
        public decimal? OrdersMarketid { get; set; }
        public decimal OrdersFlag { get; set; }
        public string OrderMarketName { get; set; }
        public DateTime? OrdersModifieddate { get; set; }

        public virtual ICollection<OrdersStoreDtl> OrdersStoreDtls { get; set; }
    }
}

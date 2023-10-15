using System;
using System.Collections.Generic;

#nullable disable

namespace MCE_Electronic_Orders.Models
{
    public partial class OrdersStoreDtl
    {
        public decimal OrderDtlNo { get; set; }
        public decimal DtlItemno { get; set; }
        public string DtlItembar { get; set; }
        public decimal DtlFlag { get; set; }
        public string DtlItemDesc { get; set; }
        public decimal? DtlItemQty { get; set; }
        public decimal? DtlStoreNo { get; set; }
        public string CreatedUser { get; set; }
        public DateTime? CreatedDate { get; set; }
        public decimal? DtlMarketId { get; set; }
        public decimal DtlStoreSeq { get; set; }
        public string DtlModifiedUser { get; set; }
        public DateTime? DtlModifiedDate { get; set; }
        public decimal? DtlCqty { get; set; }
        public decimal? DtlItemstatus { get; set; }

        public virtual OrdersStorsHd OrderDtlNoNavigation { get; set; }
    }
}

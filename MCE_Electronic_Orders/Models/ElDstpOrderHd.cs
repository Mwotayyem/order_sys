using System;
using System.Collections.Generic;

#nullable disable

namespace MCE_Electronic_Orders.Models
{
    public partial class ElDstpOrderHd
    {
        public ElDstpOrderHd()
        {
            ElDstpOrderDtls = new HashSet<ElDstpOrderDtl>();
        }

        public decimal DstpSrl { get; set; }
        public decimal? DstpItemsNo { get; set; }
        public decimal? DstpItemBar { get; set; }
        public string DstpItemDesc { get; set; }
        public decimal? DstpMarketId { get; set; }
        public string DstpMarketName { get; set; }
        public string DstpCreateUser { get; set; }
        public DateTime? DstpCreateDate { get; set; }
        public decimal? Flag { get; set; }
        public decimal? Status { get; set; }
        public decimal? DstpStoreNo { get; set; }

        public virtual ICollection<ElDstpOrderDtl> ElDstpOrderDtls { get; set; }
    }
}

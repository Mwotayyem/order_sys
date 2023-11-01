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

        public long DstpSrl { get; set; }
        public long? DstpItemsNo { get; set; }
        public long? DstpItemBar { get; set; }
        public string DstpItemDesc { get; set; }
        public long? DstpMarketId { get; set; }
        public string DstpMarketName { get; set; }
        public string DstpCreateUser { get; set; }
        public DateTime? DstpCreateDate { get; set; }
        public long? Flag { get; set; }
        public long? Status { get; set; }
        public long? DstpStoreNo { get; set; }

        public virtual ICollection<ElDstpOrderDtl> ElDstpOrderDtls { get; set; }
    }
}

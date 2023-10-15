using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;

#nullable disable

namespace MCE_Electronic_Orders.Models
{
    public partial class ElDstpOrderDtl
    {
        public decimal? DstpDtlSer { get; set; }
        public string DstpDtlItemName { get; set; }
        public decimal? DstpDtlMarketId { get; set; }
        public string DstpDtlMarketName { get; set; }
        public decimal? DstpItemQty { get; set; }
        public decimal DstpSeq { get; set; }
        public decimal? Dstpitennum { get; set; }
        [NotMapped]
        public decimal? DstpitennumStatus2 { get; set; }


        public virtual ElDstpOrderHd DstpDtlSerNavigation { get; set; }
    }
}

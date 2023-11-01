using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;

#nullable disable

namespace MCE_Electronic_Orders.Models
{
    public partial class ElDstpOrderDtl
    {
        public long? DstpDtlSer { get; set; }
        public string DstpDtlItemName { get; set; }
        public long? DstpDtlMarketId { get; set; }
        public string DstpDtlMarketName { get; set; }
        public long? DstpItemQty { get; set; }
        public long DstpSeq { get; set; }
        public long? Dstpitennum { get; set; }
        [NotMapped]
        public long? DstpitennumStatus2 { get; set; }


        public virtual ElDstpOrderHd DstpDtlSerNavigation { get; set; }
    }
}

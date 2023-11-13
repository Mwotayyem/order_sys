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
        public string Dstpitennum { get; set; }
    
        [NotMapped]
        public string CompName { get; set; }
        public long? Flag { get; set; }


        public virtual ElDstpOrderHd DstpDtlSerNavigation { get; set; }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace MCE_Electronic_Orders.Models
{
    public class distrputionmix
    {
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



        public decimal? DstpDtlSer { get; set; }
        public string DstpDtlItemName { get; set; }
        public decimal? DstpDtlMarketId { get; set; }
        public string DstpDtlMarketName { get; set; }
        public decimal? DstpItemQty { get; set; }
        public decimal DstpSeq { get; set; }
        public decimal? Dstpitennum { get; set; }




        public virtual ElDstpOrderHd DstpDtlSerNavigation { get; set; }
        public IEnumerable<ElDstpOrderHd> ElDstpOrderHds { get; set; }
        public IEnumerable<ElDstpOrderDtl> ElDstpOrderDtls { get; set; }
        public IEnumerable<Mixed_Dstp_HD_DTL> MHD { get; set; }

        public IEnumerable<OrdersMarket> OrdersMarket { get; set; }
        public IEnumerable<OrdersLookupTable> OrdersLookupTable { get; set; }

    }
}

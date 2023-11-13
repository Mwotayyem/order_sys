using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace MCE_Electronic_Orders.Models
{
    public class StoresMixedViews
    {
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
        public IEnumerable<OrdersStorsHd> OrdersStorsHds { get; set; }
        public IEnumerable<OrdersStoreDtl> OrdersStoreDtls { get; set; }
        public IEnumerable<CommdivView> CommdivViews { get; set; }
        public IEnumerable<Mixed_Stors_Hd_Dtls> HD { get; set; }

        public IEnumerable<OrdersMarket> OrdersMarket { get; set; }
        public IEnumerable<OrdersLookupTable> OrdersLookupTable { get; set; }
    }
}

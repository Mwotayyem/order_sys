using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;
using System.Web.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MCE_Electronic_Orders.Models
{
    public class Mixed_Dstp_HD_DTL
    {
        private readonly HashSet<ElDstpOrderDtl> ElDstpOrderDtls;

        public Mixed_Dstp_HD_DTL()
        {
            elDstpOrderDtls = new HashSet<ElDstpOrderDtl>();
        }
        [Display(Name = "رقم التوزيعه")]
        public long DstpSrl { get; set; }
        [Display(Name = "رقم الماده")]
        public long? DstpItemsNo { get; set; }
        [Display(Name = " الباركود")]
        public long? DstpItemBar { get; set; }
        [Display(Name = "اسم الماده")]
        public string DstpItemDesc { get; set; }
        [Display(Name = "رقم السوق ")]
        public long DstpMarketId { get; set; }
        [Display(Name = "اسم السوق")]
        public string DstpMarketName { get; set; }
        public bool Selected { get; set; }
        [Display(Name = "اسم المستخدم")]
        public string DstpCreateUser { get; set; }
        [Display(Name = "تاريخ الدخول")]
        public DateTime? DstpCreateDate { get; set; }
        public long? Flag { get; set; }
        [Display(Name = " حالة التوزيعه")]
        public long? Status { get; set; }
        public long? DstpStoreNo { get; set; }

        public virtual ICollection<ElDstpOrderDtl> elDstpOrderDtls { get; set; }


        [Display(Name = "رقم التوزيعه")]
        public long DstpDtlSer { get; set; }
        [Display(Name = "اسم الماده")]

        public string DstpDtlItemName { get; set; }
        [Display(Name = "رقم السوق ")]
        public long? DstpDtlMarketId { get; set; }
        [Display(Name = "اسم السوق")]
        public string DstpDtlMarketName { get; set; }
        [Display(Name = "الكميه")]
        public long? DstpItemQty { get; set; }
        public long? Dstpitennum { get; set; }
        public long DstpSeq { get; set; }
        public virtual ElDstpOrderHd OrderNoNavigation { get; set; }
        //***********************Marktes*********************

        public long MarketId { get; set; }
        public string MarketName { get; set; }
        public string IpAddress { get; set; }
        public long? RegionId { get; set; }
        public string RegionName { get; set; }
        public long? StoreCode { get; set; }
        public long? ActiveFlag { get; set; }
        public string DbLink { get; set; }
        public long? IsInvest { get; set; }
        public string NielsenCode { get; set; }
        public string TnsName { get; set; }

        public string Message { get; set; }
        public List<SelectListItem> _market1 { get; set; }
        public IEnumerable<OrdersMarket> Market_Collection { get; set; }
        //***********************Marktes*********************



        public IEnumerable<ElDstpOrderHd> ElD_HD_Collection { get; set; }
        public IEnumerable<ElDstpOrderDtl> ElD_DTL_Collection { get; set; }

        public IEnumerable<OrdersLookupTable> OrdersLookupTable { get; set; }
        public IEnumerable<OrdersStorsHd> Orders_HDT_Collection { get; set; }
        public IEnumerable<OrdersStoreDtl> Orders_DTLS_Collection { get; set; }


       

    }
}

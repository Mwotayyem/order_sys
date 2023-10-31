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
        public decimal DstpSrl { get; set; }
        [Display(Name = "رقم الماده")]
        public decimal? DstpItemsNo { get; set; }
        [Display(Name = " الباركود")]
        public decimal? DstpItemBar { get; set; }
        [Display(Name = "اسم الماده")]
        public string DstpItemDesc { get; set; }
        [Display(Name = "رقم السوق ")]
        public Int64 DstpMarketId { get; set; }
        [Display(Name = "اسم السوق")]
        public string DstpMarketName { get; set; }
        public bool Selected { get; set; }
        [Display(Name = "اسم المستخدم")]
        public string DstpCreateUser { get; set; }
        [Display(Name = "تاريخ الدخول")]
        public DateTime? DstpCreateDate { get; set; }
        public decimal? Flag { get; set; }
        [Display(Name = " حالة التوزيعه")]
        public decimal? Status { get; set; }
        public decimal? DstpStoreNo { get; set; }

        public virtual ICollection<ElDstpOrderDtl> elDstpOrderDtls { get; set; }


        [Display(Name = "رقم التوزيعه")]
        public decimal DstpDtlSer { get; set; }
        [Display(Name = "اسم الماده")]

        public string DstpDtlItemName { get; set; }
        [Display(Name = "رقم السوق ")]
        public decimal? DstpDtlMarketId { get; set; }
        [Display(Name = "اسم السوق")]
        public string DstpDtlMarketName { get; set; }
        [Display(Name = "الكميه")]
        public decimal? DstpItemQty { get; set; }
        public decimal? Dstpitennum { get; set; }
        public decimal DstpSeq { get; set; }
        public virtual ElDstpOrderHd OrderNoNavigation { get; set; }
        //***********************Marktes*********************

        public decimal MarketId { get; set; }
        public string MarketName { get; set; }
        public string IpAddress { get; set; }
        public decimal? RegionId { get; set; }
        public string RegionName { get; set; }
        public decimal? StoreCode { get; set; }
        public decimal? ActiveFlag { get; set; }
        public string DbLink { get; set; }
        public decimal? IsInvest { get; set; }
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

using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;

namespace MCE_Electronic_Orders.Models
{
    public class Mixed_Stors_Hd_Dtls
    {
        public Mixed_Stors_Hd_Dtls()
        {
            OrdersStoreDtls = new HashSet<OrdersStoreDtl>();
        }

        [Display(Name = "رقم الطلب")]
        public Int64 OrdersReqNo { get; set; }
        [Display(Name = "رقم الاتفاقية")]
        public Int64? OrdersLinkNo { get; set; }
        [Display(Name = "تاريخ بدء الاتفاقية")]
        public DateTime? OrdersStartDate { get; set; }
        [Display(Name = "تاريخ نهاية الاتفاقية")]
        public DateTime? OrdersExdate { get; set; }
        [Display(Name = "رقم المستودع")]
        public Int64? OrdersStoreNo { get; set; }
        [Display(Name = "حالة الفاتورة")]
        public Int64? OrdersStatus { get; set; }
        [Display(Name = "وصف الحالة")]
        public string OrdersStatusDesc { get; set; }
        [Display(Name = "رقم الوحدة")]
        public Int64? OrdersUnit { get; set; }
        [Display(Name = "الوحدة")]
        public string OrdersUnitDesc { get; set; }
        [Display(Name = "تاريخ الطلب")]
        public DateTime? OrdersRequsetDate { get; set; }
        [Display(Name = "رقم الفاتورة")]
        public Int64? OrdersReceiptSer { get; set; }
        [Display(Name = "المستخدم")]
        public string OrdersCreateduser { get; set; }
        [Display(Name = "تاريخ الدخول")]
        public DateTime? OrdersCreateddate { get; set; }
        [Display(Name = " اسم المعدل")]
        public string OrdersModifieduser { get; set; }
        [Display(Name = "رقم السوق")]
        public Int64? OrdersMarketid { get; set; }
        [Display(Name = "حالة الطلب")]
        public Int64? OrdersFlag { get; set; }
        [Display(Name = "اسم السوق")]
        public string OrderMarketName { get; set; }
        [Display(Name = "تاريخ التعديل")]
        public DateTime? OrdersModifieddate { get; set; }

        public virtual ICollection<OrdersStoreDtl> OrdersStoreDtls { get; set; }


        [Display(Name = "رقم الطلب")]
        public Int64? OrderDtlNo { get; set; }
        [Display(Name = "رقم المادة")]
        public int DtlItemno { get; set; }
        [Display(Name = "باركود المادة")]
        public Int64? DtlItembar { get; set; }
        [Display(Name = "حالة الطلب")]
        public Int64? DtlFlag { get; set; }
        [Display(Name = "اسم المادة")]
        public string DtlItemDesc { get; set; }

        [Display(Name = "الكمية")]
        public Int64? DtlItemQty { get; set; }
        [Display(Name = "رقم المستودع")]
        public Int64? DtlStoreNo { get; set; }

        [Display(Name = "اسم المستخدم")]
        public string CreatedUser { get; set; }
        [Display(Name = "تاريخ الدخول")]
        public DateTime? CreatedDate { get; set; }
        [Display(Name = "رقم السوق")]
        public Int64? DtlMarketId { get; set; }
        public Int64? DtlStoreSeq { get; set; }
        [Display(Name = "اسم المعدل")]
        public string DtlModifiedUser { get; set; }
        [Display(Name = "تاريخ التعديل")]
        public DateTime? DtlModifiedDate { get; set; }
        [Display(Name = "الكمية الرئيسية")]
        public decimal? DtlCqty { get; set; }
        [Display(Name = "حالة المادة")]
        public decimal? DtlItemstatus { get; set; }


        public virtual OrdersStorsHd OrderDtlNoNavigation { get; set; }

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





        public IEnumerable<OrdersStorsHd> HD_Collection { get; set; }
        public IEnumerable<OrdersStoreDtl> DTL_Collection { get; set; }
    }
}

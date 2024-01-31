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

        [Display(Name = "رقم المادة")]
        public string ItemCode { get; set; }
        [Display(Name = " تصنيف التجارية رئيسي")]
        public decimal? MainGroup { get; set; }
        [Display(Name = " تصنيف التجارية فرعي")]
        public decimal? SubGroup { get; set; }
        [Display(Name = "تصنيف _المستوى الاول")]
        public decimal? Group1 { get; set; }
        [Display(Name = "تصنيف _المستوى الثاني")]
        public decimal? Group2 { get; set; }
        [Display(Name = "تصنيف _المستوى الثالث")]
        public decimal? Group3 { get; set; }
        [Display(Name = "الماركة")]
        public decimal? BrandCode { get; set; }
        [Display(Name = "النكهة")]
        public decimal? FalvorCode { get; set; }
        [Display(Name = "وحدة الحجم")]
        public decimal? VolumeCode { get; set; }
        [Display(Name = "الحجم")]
        public decimal? VolumeCapicity { get; set; }
        [Display(Name = "الشكل/نوع التعبئة")]
        public decimal? PackCode { get; set; }
        [Display(Name = "الاسم")]
        public string FullName { get; set; }
        [Display(Name = "الاسم المختصر")]
        public string ShortName { get; set; }
        [Display(Name = "وحدات الشراء")]
        public decimal? PurchaseUnit { get; set; }
        [Display(Name = "وحدات الصرف")]
        public decimal? IssueUnit { get; set; }
        //public string ItemDesce { get; set; }
        //[Display(Name = "حالة المادة")]
        //public decimal? Status { get; set; }

        //public decimal ItemSrlCode { get; set; }
        [Display(Name = "بلد المنشأ")]
        public decimal? CountryCode { get; set; }
        //public decimal? OfferCheck { get; set; }
        //public decimal? ItemMaxSale { get; set; }
        //public decimal? CheckInvest { get; set; }
        //public decimal? AppItem { get; set; }
        //public decimal? NewAppItem { get; set; }
        //public string RelatedBarcodes { get; set; }
        [Display(Name = "صورة المادة")]
        public byte[] Img { get; set; }
        [Display(Name = "حالة المادة")]
        public decimal? Itmsstatus { get; set; }
        [Display(Name = "رقم الطلب")]
        public Int64? OrderDtlNo { get; set; }
        [Display(Name = "رقم المادة")]
        public int DtlItemno { get; set; }
        [Display(Name = "باركود المادة")]
        public string DtlItembar { get; set; }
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

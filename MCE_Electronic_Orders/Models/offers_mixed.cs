using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Threading.Tasks;
using System.Web.WebPages.Html;
using static MCE_Electronic_Orders.Controllers.OffersAddController;

namespace MCE_Electronic_Orders.Models
{
    public class offers_mixed
    {
        // Offer Model Properties
        [Display(Name = "رقم العرض")]

        public decimal? OfferNo { get; set; }
        [Display(Name = "تفاصيل العرض")]

        public string OfferDesc { get; set; }
        [Display(Name = "وصف  العرض")]

        public decimal? OfferTYPE { get; set; }

        [Display(Name = "نوع العرض")]
        public decimal? OfferCode { get; set; }
        [Display(Name = "تاريخ بداية العرض")]
        [DisplayFormat(DataFormatString = "{0:dd/MM/yyyy}", ApplyFormatInEditMode = true)]
        [DataType(DataType.Date)]

        public DateTime? OfferStartDate { get; set; }
        [Display(Name = "تاريخ نهاية العرض")]
        [DisplayFormat(DataFormatString = "{0:dd/MM/yyyy}", ApplyFormatInEditMode = true)]
        [DataType(DataType.Date)]

        public DateTime? OfferEndDate { get; set; }
        public string ExtendReason { get; set; }
        public string CancelReason { get; set; }
        [Display(Name = "حالة العرض")]

        public decimal? Status { get; set; }
        public DateTime? PrintDate { get; set; }
        public decimal? OfferCompany { get; set; }
        public decimal? OfferSpecialNote { get; set; }
        [Display(Name = "سنة  العرض")]

        public decimal? OfferYear { get; set; }
        public decimal? EndNow { get; set; }

        // OfferItem Model Properties
        public string AgrmntNo { get; set; }
        public string ItemCode { get; set; }
        [Display(Name = "الباركود ")]

        public string ItemBarcode { get; set; }
        [Display(Name = "سعر العرض")]
        public decimal? ItemOfferPrice { get; set; }
          [Display(Name = "سعر المادة")]

        public decimal? ItemCurrPrice { get; set; }
        [Display(Name = "نسبة المؤسسة")]
        public decimal? ItemMceCost { get; set; }
        [Display(Name = "نسبة الشركة")]
        public decimal? ItemCompanyCost { get; set; }
        [Display(Name = "الكمية ")]
        public decimal? OfferQty { get; set; }
        //public decimal? OfferType { get; set; }
        [Display(Name = "الكمية المجانيه ")]
        public decimal? OfferFreeQty { get; set; }
        [Display(Name = "سعر المادة  المجانيه ")]
        public decimal? OfferFreePrice { get; set; }
        [Display(Name = "المادة المجانيه ")]
        public string OfferFreeItems { get; set; }

        // OfferMarket Model Properties
        public decimal? MarketNo { get; set; }

        // CommdivView Model Properties
        public string FullName { get; set; }
        public string StoreNo { get; set; }
        public decimal? COST_PRICE { get; set; }
        public string Country { get; set; }
        public string VolumeUnit { get; set; }
        public string VolumeCapicity { get; set; }
        public string BrandName { get; set; }

        // Item Model Properties
        public decimal? MainGroup { get; set; }
        public decimal? SubGroup { get; set; }
        public decimal? Group1 { get; set; }
        public decimal? Group2 { get; set; }
        public decimal? Group3 { get; set; }
        public decimal? BrandCode { get; set; }
        public decimal? FalvorCode { get; set; }
        public decimal? VolumeCode { get; set; }
        public decimal? PackCode { get; set; }
        public string ShortName { get; set; }
        public string ItemDesce { get; set; }
        public decimal? ItemSrlCode { get; set; }
        public decimal? CountryCode { get; set; }
        public decimal? OfferCheck { get; set; }
        public decimal? ItemMaxSale { get; set; }
        public decimal? CheckInvest { get; set; }
        public decimal? AppItem { get; set; }
        public decimal? NewAppItem { get; set; }
        public string RelatedBarcodes { get; set; }
        public byte[] Img { get; set; }
        public decimal? ITEMSSTATUS { get; set; }
        [Display(Name = " سعر البيع")]
        public decimal? ItemSalePrice { get; set; }

        // Mixed_Check_Hd_Dtl Model Properties
        public long? Captureno { get; set; }
        public string Description { get; set; }
        public long? Compno { get; set; }
        public string Compname { get; set; }
        public long? Aggno { get; set; }
        public DateTime? Enterdate { get; set; }
        public long? Receiptser { get; set; }
        public string Createduser { get; set; }
        public DateTime? Strdate { get; set; }
        public DateTime? Enddate { get; set; }
        public string Bookno { get; set; }
        public DateTime? Bookdate { get; set; }
        public long Flag { get; set; }
        public string Barcode { get; set; }
        public long Seq { get; set; }
        public string Itemno { get; set; }
        public string Itemname { get; set; }
        public long? Itemqty { get; set; }
        public string Result { get; set; }
        public string SupplySubject { get; set; }
        public string Note { get; set; }
        public string Bookno1 { get; set; }
        public long CAPTURENO { get; set; }
        public decimal? CostPrice { get; set; }
        public string Weight { get; set; }
        public string Brand { get; set; }
        public string OriginCountry { get; set; }
        public string RESULT_NOTE { get; set; }
        public string RESULT_BOOKNO { get; set; }
        public DateTime? ResultBookDate { get; set; }
        public long? TEST_RESULT { get; set; }
        public long? Storeid { get; set; }
        public long? Storeid2 { get; set; }
        public string BatchNo { get; set; }

        [Display(Name = "رقم الطلب")]
        public Int64 OrderNo { get; set; }
        [Display(Name = "رقم الشركة")]
        public Int64? CompNo { get; set; }
        [Display(Name = "اسم الشركة")]
        public string CompName { get; set; }
        [Display(Name = "رقم الاتفاقية")]
        public Int64? AggNo { get; set; }
        [Display(Name = "تاريخ الطلب")]
        public DateTime? RequsetDate { get; set; }
        [Display(Name = "تسلسل الفاتورة")]
        public Int64? ReceiptSer { get; set; }
        
        [Display(Name = "اسم المستخدم")]
        public string CreatedUser { get; set; }
        [Display(Name = "تاريخ الدخول")]
        public DateTime? CreatedDate { get; set; }
        [Display(Name = "تاريخ التعديل")]
        public DateTime? ModifiedDate { get; set; }
        [Display(Name = "اسم المعدل")]
        public string ModifiedUser { get; set; }
        public Int64 BranchNo { get; set; }
        [NotMapped]
        [Display(Name = " الكمية الاصلية")]
        public virtual ICollection<MarketBranchDtl> MarketBranchDtls { get; set; }

        public Int64 AgrmntCompCode { get; set; }


        [Display(Name = "رقم الطلب")]
        public Int64? OrderNo2 { get; set; }
        [Display(Name = "رقم المادة")]

        public Int64 ItemNo { get; set; }
        [Display(Name = "اسم المادة")]
        public string ItemName { get; set; }
        [Display(Name = "الكمية")]
        public Int64? ItemQty { get; set; }
        [Display(Name = "حالة المادة")]
        public Int64? ItemStatus { get; set; }
        [Display(Name = "تاريخ الدخول")]
        public DateTime? CreatedDate2 { get; set; }
        [Display(Name = "اسم المستخدم")]
        public string CreatedUser2 { get; set; }
        [Display(Name = "اسم المعدل")]
        public string ModifiedUser2 { get; set; }
        [Display(Name = "تاريخ التعديل")]
        public DateTime? ModifiedDate2 { get; set; }
        [Display(Name = "سعر المادة")]
        public decimal? ItemPrice { get; set; }
        [Display(Name = "المجموع")]
        public decimal? ItemTotalPrice { get; set; }
        [Display(Name = "رقم السوق")]
        public Int64 BranchIdNo { get; set; }

        public virtual MarketBranchHd OrderNoNavigation { get; set; }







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

        [NotMapped]
        [Display(Name = "الكمية المدخلة")]
        public long? EnteredQty { get; set; }


        

        public IEnumerable<MarketBranchHd> Header_Collection { get; set; }
        public IEnumerable<Item> itemstatus { get; set; }
        public IEnumerable<MarketBranchDtl> Details_Collection { get; set; }
        public IEnumerable<StoreRecycling> recyclings { get; set; }
        public IEnumerable<StoreCheckItemsDtl> StoreCheckItemsDtls { get; set; }
        public IEnumerable<StoreCheckItemsHd> HdR_Collection { get; set; }
        public IEnumerable<StoreCheckItemsDtl> DTLS_Collection { get; set; }
       
        public IEnumerable<CommdivView> CommdivViews { get; set; }
        public IEnumerable<OrdersLookupTable> OrdersLookupTable { get; set; }
       
        public IEnumerable<OfferMarket> OfferMarkets { get; set; }
        
        public IEnumerable<Offer> Offers{ get; set; }
        public IEnumerable<OfferItem> OfferItems { get; set; }
        //public virtual ICollection<OfferItem> OfferItems { get; set; }


    }
}
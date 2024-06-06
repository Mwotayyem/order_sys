using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Threading.Tasks;
using System.Web.Mvc;

namespace MCE_Electronic_Orders.Models
{
    public class senter
    {
        public senter SenterModel { get; set; }
        [RegularExpression(@"^\$?\d+(\.(\d{1}))?$")]
        [StringLength(8, MinimumLength = 8, ErrorMessage = "رقم الماده يجب ان يكون 8 خانات")]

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
        public string ItemDesce { get; set; }
        [Display(Name = "حالة المادة")]
        public decimal? Status { get; set; }

        public decimal ItemSrlCode { get; set; }
        [Display(Name = "بلد المنشأ")]
        public decimal? CountryCode { get; set; }
        public decimal? OfferCheck { get; set; }
        [Display(Name = "حد البيع  ")]
        public decimal? ItemMaxSale { get; set; }
        public decimal? CheckInvest { get; set; }
        public decimal? AppItem { get; set; }
        public decimal? NewAppItem { get; set; }
        public string RelatedBarcodes { get; set; }
        [Display(Name = "صورة المادة")]
        public byte[] Img { get; set; }
        [Display(Name = "حالة المادة")]
        public decimal? ITEMSSTATUS { get; set; }
        [NotMapped]
        [StringLength(13, MinimumLength = 8, ErrorMessage = "رقم الماده يجب ان لا يقل عن خانات")]
        [Display(Name = " الباركود")]
        public string Barcode { get; set; }
        [NotMapped]
        [Display(Name = " سعر التكلفة")]
        public decimal? ItemSalePrice { get; set; }
        public List<Item> Items { get; set; } = new List<Item>();
        [Display(Name = " السعر الجديد")]
        public decimal? ITEMNEWPRICE { get; set; }
        public decimal? ITEMPRICESTATUS { get; set; }
        [NotMapped]
        [Display(Name = " سعر السوق")]
        public decimal ItemPriceType { get; set; }
        [NotMapped]
        [Display(Name = " نسبة ربح المؤسسة")]
       
        public decimal? ItemSaleTax { get; set; }
        [NotMapped]
        [Display(Name = " رقم الاتفاقية")]

        public string Ag_no { get; set; }
        public IEnumerable<Item> item_Collection { get; set; }
        public IEnumerable<ItemMainGroupCode> ItemMainGroupCodee { get; set; }
        //public IEnumerable<ItemPrice> ItemPics { get; set; }

        //public IEnumerable<ItemMarketSelect> item_Collection4 { get; set; }
        public IEnumerable<ItemBarcode> ItemBarcodes { get; set; }
        public IEnumerable<ItemMarketSelect> item_Collection4 { get; set; }


        public IEnumerable<ItemPrice> ItemPics { get; set; }

        
    }
}

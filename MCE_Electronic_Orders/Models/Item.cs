using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;

#nullable disable

namespace MCE_Electronic_Orders.Models
{
    public partial class Item
    {
        public string ItemCode { get; set; }
        public decimal? MainGroup { get; set; }
        public decimal? SubGroup { get; set; }
        public decimal? Group1 { get; set; }
        public decimal? Group2 { get; set; }
        public decimal? Group3 { get; set; }
        public decimal? BrandCode { get; set; }
        public decimal? FalvorCode { get; set; }
        public decimal? VolumeCode { get; set; }
        public decimal? VolumeCapicity { get; set; }
        public decimal? PackCode { get; set; }
        public string FullName { get; set; }
        public string ShortName { get; set; }
        public decimal? PurchaseUnit { get; set; }
        public decimal? IssueUnit { get; set; }
        public string ItemDesce { get; set; }
        public decimal? Status { get; set; }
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
        [NotMapped]
        public decimal MarketId { get; set; }
        [NotMapped]
        public string ItemsId { get; set; }
      
        //public string Barcode { get; set; }
        [NotMapped]
        
        public decimal? ItemSalePrice { get; set; }
        public IEnumerable<ItemPrice> ItemPics { get; set; }

        //public IEnumerable<ItemBarcode> ItemBarcodes { get; set; }
    }
}

using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

#nullable disable

namespace MCE_Electronic_Orders.Models
{
    public partial class Item
    {
        public string ItemCode { get; set; }
        public int? MainGroup { get; set; }
        public int? SubGroup { get; set; }
        public int? Group1 { get; set; }
        public int? Group2 { get; set; }
        public int? Group3 { get; set; }
        public int? BrandCode { get; set; }
        public int? FalvorCode { get; set; }
        public int? VolumeCode { get; set; }
        public int? VolumeCapicity { get; set; }
        public int? PackCode { get; set; }
        public string FullName { get; set; }
        public string ShortName { get; set; }
        public int? PurchaseUnit { get; set; }
        public int? IssueUnit { get; set; }
        public string ItemDesce { get; set; }
        public int? Status { get; set; }
        public int ItemSrlCode { get; set; }
        public int? CountryCode { get; set; }
        public int? OfferCheck { get; set; }
        public int? ItemMaxSale { get; set; }
        public int? CheckInvest { get; set; }
        public int? AppItem { get; set; }
        public int? NewAppItem { get; set; }
        public string RelatedBarcodes { get; set; }
        public byte[] ItmImageFile { get; set; }

        [NotMapped]
        public List<IFormFile> Files { get; set; }
        [NotMapped]

        public virtual ICollection<Item> Items_Collection { get; set; }
        [NotMapped]

        public IEnumerable<Item> Items_Enumerable { get; set; }
    }
}

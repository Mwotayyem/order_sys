using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

#nullable disable

namespace MCE_Electronic_Orders.Models
{
    public partial class OfferItem
    {
        public string AgrmntNo { get; set; }
        public string ItemCode { get; set; }
        public string ItemBarcode { get; set; }
        public decimal? OfferNo { get; set; }
        public decimal? ItemOfferPrice { get; set; }
        public decimal? ItemCurrPrice { get; set; }
        public decimal? ItemMceCost { get; set; }
        public decimal? ItemCompanyCost { get; set; }
        public decimal? Status { get; set; }
        public decimal? OfferYear { get; set; }
        public decimal? OfferQty { get; set; }
        public decimal? OfferType { get; set; }
        public decimal? OfferFreeQty { get; set; }
        public decimal? OfferFreePrice { get; set; }
        public string OfferFreeItems { get; set; }

        public virtual Offer Offer { get; set; }
        [Display(Name = "اسم المادة")]
        [NotMapped]

        public string ItemName { get; set; }
        [Display(Name = "االسوق")]
        [NotMapped]
        public decimal? MarketNo { get; set; }
        [NotMapped]
        public string ItemFullName { get; set; }

    }
}

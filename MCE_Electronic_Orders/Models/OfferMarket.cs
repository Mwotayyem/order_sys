using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;

#nullable disable

namespace MCE_Electronic_Orders.Models
{
    public partial class OfferMarket
    {
        public decimal? OfferNo { get; set; }
        public decimal? MarketNo { get; set; }
        public decimal? Status { get; set; }
        public decimal? OfferYear { get; set; }

        public virtual Offer Offer { get; set; }
        [NotMapped]
        public string MarketName { get; set; }
    }
}

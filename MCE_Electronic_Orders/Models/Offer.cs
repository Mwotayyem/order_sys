using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;

#nullable disable

namespace MCE_Electronic_Orders.Models
{
    public partial class Offer
    {
        public Offer()
        {
            OfferItems = new HashSet<OfferItem>();
            OfferMarkets = new HashSet<OfferMarket>();
        }

        public decimal? OfferNo { get; set; }
        public string OfferDesc { get; set; }
        public decimal? OfferCode { get; set; }
        public DateTime? OfferStartDate { get; set; }
        public DateTime? OfferEndDate { get; set; }
        public string ExtendReason { get; set; }
        public string CancelReason { get; set; }
        public decimal? Status { get; set; }
        public DateTime? PrintDate { get; set; }
        public decimal? OfferCompany { get; set; }
        public decimal? OfferSpecialNote { get; set; }
        public decimal? OfferYear { get; set; }
        public decimal? EndNow { get; set; }
        [NotMapped]

        public decimal? OfferTYPE { get; set; }
        [NotMapped]
        public Int64 AgrmntCompCode { get; set; }

        [NotMapped]
        public string CompName { get; set; }
        public virtual ICollection<OfferItem> OfferItems { get; set; }
        public virtual ICollection<OfferMarket> OfferMarkets { get; set; }
       

    }
}

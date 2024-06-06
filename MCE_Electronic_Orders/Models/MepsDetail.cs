using System;
using System.Collections.Generic;

#nullable disable

namespace MCE_Electronic_Orders.Models
{
    public partial class MepsDetail
    {
        public decimal? Id { get; set; }
        public decimal? Phone { get; set; }
        public string NewMarket2 { get; set; }
        public string FullPerso { get; set; }
        public DateTime? DeliveredDate { get; set; }
        public decimal? NatNo { get; set; }
        public string PatchDate { get; set; }
        public string UserName { get; set; }
        public string DeliveredMarket { get; set; }
        public decimal? Flag { get; set; }
        public decimal? MarketId { get; set; }
        public DateTime? RefundDate { get; set; }
        public string NewSerial { get; set; }
    }
}

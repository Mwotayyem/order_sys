using System;
using System.Collections.Generic;

#nullable disable

namespace MCE_Electronic_Orders.Models
{
    public partial class MarketCode
    {
        public decimal CCode { get; set; }
        public string CDesc { get; set; }
        public decimal? CValue { get; set; }
        public decimal? Status { get; set; }
        public decimal? CMarketInStore { get; set; }
    }
}

using System.Collections.Generic;

namespace MCE_Electronic_Orders.Models
{
    public class SelectMarketViewModel
    {
        public string ReturnUrl { get; set; }
        public List<MarketOption> Markets { get; set; } = new List<MarketOption>();
    }

    public class MarketOption
    {
        public string MarketId { get; set; }
        public string MarketName { get; set; }
        public string IpAddress { get; set; }
    }
}

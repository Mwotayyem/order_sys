using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;

#nullable disable

namespace MCE_Electronic_Orders.Models
{
    public partial class OrdersMarket
    {
        public long MarketId { get; set; }
        public string MarketName { get; set; }
        public string IpAddress { get; set; }
        public long? RegionId { get; set; }
        public string RegionName { get; set; }
        public long? StoreCode { get; set; }
        public long? ActiveFlag { get; set; }
        public string DbLink { get; set; }
        public long? IsInvest { get; set; }
        public string NielsenCode { get; set; }
        public string TnsName { get; set; }
        [NotMapped]
        public string ItemsId { get; set; }
    }
}

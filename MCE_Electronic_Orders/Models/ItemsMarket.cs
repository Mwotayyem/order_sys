using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;

#nullable disable

namespace MCE_Electronic_Orders.Models
{
    public partial class ItemsMarket
    {
        public decimal MarketId { get; set; }
        
        public string Ag_no { get; set; }
        [NotMapped] 
        public string MarketName { get; set; }
        [NotMapped]
        public IEnumerable<OrdersMarket> Market_Collection { get; set; }
    }
}

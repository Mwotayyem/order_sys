using System;
using System.Collections.Generic;

#nullable disable

namespace MCE_Electronic_Orders.Models
{
    public partial class ItemsOrderTotal
    {
        public string ItemNo { get; set; }
        public int? ItemQtyTotal { get; set; }
        public int? MaxVal { get; set; }
    }
}

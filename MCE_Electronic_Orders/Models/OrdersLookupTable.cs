using System;
using System.Collections.Generic;

#nullable disable

namespace MCE_Electronic_Orders.Models
{
    public partial class OrdersLookupTable
    {
        public int? Type { get; set; }
        public int? Code { get; set; }
        public string Descertion { get; set; }
    }
}

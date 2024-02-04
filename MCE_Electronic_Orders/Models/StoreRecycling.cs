using System;
using System.Collections.Generic;

#nullable disable

namespace MCE_Electronic_Orders.Models
{
    public partial class StoreRecycling
    {
        public string ItemParcode { get; set; }
        public decimal? ItemCode { get; set; }
        public decimal? StoredFrom { get; set; }
        public decimal? StoredTo { get; set; }
        public decimal? ItemQty { get; set; }
        public DateTime? TransDate { get; set; }
        public decimal? TransStatues { get; set; }

        public IEnumerable<StoreCheckItemsHd> HdR_Collection { get; set; }

    }
}

using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

#nullable disable

namespace MCE_Electronic_Orders.Models
{
    public partial class MarketBranchDtl
    {
        public decimal? OrderNo { get; set; }
        public decimal? ItemNo { get; set; }
        public string ItemName { get; set; }
        public decimal? ItemQty { get; set; }
        public decimal? ItemStatus { get; set; }
        public DateTime? CreatedDate { get; set; }
        public string CreatedUser { get; set; }
        public string ModifiedUser { get; set; }
        public DateTime? ModifiedDate { get; set; }
        public decimal? ItemPrice { get; set; }
        public decimal? ItemTotalPrice { get; set; }
        [Key]

        public decimal BranchIdNo { get; set; }
    }
}

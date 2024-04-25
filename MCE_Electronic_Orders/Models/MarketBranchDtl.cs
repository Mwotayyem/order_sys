using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

#nullable disable

namespace MCE_Electronic_Orders.Models
{
    public partial class MarketBranchDtl
    {
        [Key]
        public Int64 OrderNo { get; set; }
        public Int64 ItemNo { get; set; }
        public string ItemName { get; set; }
        public Int64? ItemQty { get; set; }
        public Int64? ItemStatus { get; set; }
        [NotMapped]
        public string ItemStatus2 { get; set; }

        [NotMapped]
        [Display(Name = "الكمية المدخلة")]
        public long? EnteredQty { get; set; }


        [NotMapped]
        public long? OrderStatus { get; set; }
        public DateTime? CreatedDate { get; set; }
        public string CreatedUser { get; set; }
        public string Barcode { get; set; }
        public string ModifiedUser { get; set; }
        public DateTime? ModifiedDate { get; set; }
        public decimal? ItemPrice { get; set; }
        public decimal? ItemTotalPrice { get; set; }
        public Int64 BranchIdNo { get; set; }
        public Int64 Storeid { get; set; }
        [NotMapped]
        public Int64 flag { get; set; }
        [NotMapped]
        public Int64? status { get; set; }

        public virtual MarketBranchHd OrderNoNavigation { get; set; }
    }
}

using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

#nullable disable

namespace MCE_Electronic_Orders.Models
{
    public partial class MarketBranchHd
    {
        [Key]
        public decimal OrderNo { get; set; }
        public decimal? CompNo { get; set; }
        public string CompName { get; set; }
        public decimal? AggNo { get; set; }
        public DateTime? RequsetDate { get; set; }
        public decimal? ReceiptSer { get; set; }
        public decimal? Status { get; set; }
        public string CreatedUser { get; set; }
        public DateTime? CreatedDate { get; set; }
        public DateTime? ModifiedDate { get; set; }
        public string ModifiedUser { get; set; }
    }
}

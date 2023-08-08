using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace MCE_Electronic_Orders.Models
{
    public class Mixed_Header
    {
        public Mixed_Header()
        {
            MarketBranchDtls = new HashSet<MarketBranchDtl>();
        }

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

        public virtual ICollection<MarketBranchDtl> MarketBranchDtls { get; set; }


        public IEnumerable<MarketBranchHd> Header_Collection { get; set; }
    }
}

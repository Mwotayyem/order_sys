using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace MCE_Electronic_Orders.Models
{
    public class Mixed_Header_Details
    {
      
            public Mixed_Header_Details()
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
        



     
            public decimal? OrderNo2 { get; set; }
            public decimal? ItemNo { get; set; }
            public string ItemName { get; set; }
            public decimal? ItemQty { get; set; }
            public decimal? ItemStatus { get; set; }
            public DateTime? CreatedDate2 { get; set; }
            public string CreatedUser2 { get; set; }
            public string ModifiedUser2 { get; set; }
            public DateTime? ModifiedDate2 { get; set; }
            public decimal? ItemPrice { get; set; }
            public decimal? ItemTotalPrice { get; set; }
            public decimal BranchIdNo { get; set; }

            public virtual MarketBranchHd OrderNoNavigation { get; set; }






        public IEnumerable<MarketBranchHd> Header_Collection { get; set; }
        public IEnumerable<MarketBranchDtl> Details_Collection { get; set; }


        //public IEnumerable<Mixed_Header_Details> Mixed_Header_Collection { get; set; }


       
    }
}

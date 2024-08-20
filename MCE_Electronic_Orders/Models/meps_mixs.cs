    using System;
    using System.Collections.Generic;
    using System.ComponentModel.DataAnnotations.Schema;
    using System.Linq;
    using System.Threading.Tasks;

    namespace MCE_Electronic_Orders.Models
    {
        public class meps_mixs
        {
            public decimal Id { get; set; }
            public decimal? NatNo { get; set; }
            public string FullName { get; set; }

       
            public decimal? Phone { get; set; }
            public string NewMarket2 { get; set; }
            public string FullPerso { get; set; }
            public DateTime? DeliveredDate { get; set; }
      
            public string PatchDate { get; set; }
            public string UserName { get; set; }
            public string DeliveredMarket { get; set; }
            public decimal? Flag { get; set; }
            public decimal? MarketId { get; set; }
            public DateTime? RefundDate { get; set; }
            public string NewSerial { get; set; }
            [NotMapped]
            public decimal? ReceiptNo { get; set; }
            public decimal? BranchNo { get; set; }
            public decimal? POSNo { get; set; }


        }
    }

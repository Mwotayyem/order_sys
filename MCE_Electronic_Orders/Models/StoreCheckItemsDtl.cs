using System;
using System.Collections.Generic;

#nullable disable

namespace MCE_Electronic_Orders.Models
{
    public partial class StoreCheckItemsDtl
    {
        public decimal Seq { get; set; }
        public decimal Itemno { get; set; }
        public string Itemname { get; set; }
        public decimal? Itemqty { get; set; }
        public string Batchno { get; set; }
        public decimal? Result { get; set; }
        public string Note { get; set; }
        public string Bookno { get; set; }
        public decimal? CAPTURENO { get; set; }

    }
}

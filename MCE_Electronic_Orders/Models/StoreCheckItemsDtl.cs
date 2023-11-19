using System;
using System.Collections.Generic;

#nullable disable

namespace MCE_Electronic_Orders.Models
{
    public partial class StoreCheckItemsDtl
    {
        public long Seq { get; set; }
        public long? ItmFlage { get; set; }
    
        public long? ReceivedQty { get; set; }
        public string Itemno { get; set; }
        public string Itemname { get; set; }
        public long Itemqty { get; set; }
        public string Batchno { get; set; }
        public string Result { get; set; }
        public string Note { get; set; }
        public string Bookno { get; set; }
        public long CAPTURENO { get; set; }

        public string Barcode { get; set; }

    }
}

using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;

#nullable disable

namespace MCE_Electronic_Orders.Models
{
    public partial class StoreCheckItemsDtl
    {
        public StoreCheckItemsDtl()
        {
            StoreCheckItemsReceivedDtls = new HashSet<StoreCheckItemsReceivedDtl>();
        }

        public long? Seq { get; set; }
        public string Itemno { get; set; }
        public string Itemname { get; set; }
        public long? Itemqty { get; set; }
        public string Result { get; set; }
        [NotMapped]
        public int? Resultid { get; set; }
        public string Note { get; set; }
        public string Bookno { get; set; }
        public long? Captureno { get; set; }
        public long? UpdateQtyFlag { get; set; }
        public string Barcode { get; set; }
        public decimal? CostPrice { get; set; }
        public long? StoreId { get; set; }

        public virtual StoreCheckItemsHd CapturenoNavigation { get; set; }
        public virtual ICollection<StoreCheckItemsReceivedDtl> StoreCheckItemsReceivedDtls { get; set; }
    }
}

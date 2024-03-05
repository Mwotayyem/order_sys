using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;

#nullable disable

namespace MCE_Electronic_Orders.Models
{
    public  class ItemsTotalTransaction
    {
        public ItemsTotalTransaction()
        {
            ItemsTotal_Collections = new HashSet<ItemsTotalTransaction>();
        }

        public string ItemNo { get; set; }
        [NotMapped]
        public string FullName { get; set; }
        public decimal? OriginalQty { get; set; }
        public decimal? DamagedQty { get; set; }
        public decimal? NetQty { get; set; }
        public decimal? LimitQty { get; set; }
        public decimal? Storeid { get; set; }
        public decimal? Transid { get; set; }
        [NotMapped]
        public string StoreDesc { get; set; }
        [NotMapped]
        public string ShortName { get; set; }
        [NotMapped]
        public string Barcode { get; set; }
        public  ICollection<ItemsTotalTransaction> ItemsTotal{ get; set; }

        public IEnumerable<ItemsTotalTransaction> ItemsTotal_Collections { get; set; }
        
    }
}

using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;

#nullable disable

namespace MCE_Electronic_Orders.Models
{
    public partial class ElDstpOrderHd
    {
        public ElDstpOrderHd()
        {
            ElDstpOrderDtls = new HashSet<ElDstpOrderDtl>();
        }

        public long DstpSrl { get; set; }
        public long DstpItemsNo { get; set; }
        public string DstpItemBar { get; set; }
        public string DstpItemDesc { get; set; }
        public string DstpCreateUser { get; set; }
        public DateTime? DstpCreateDate { get; set; }
        public long? Status { get; set; }
        [NotMapped]
        public string Status_name { get; set; }
        [NotMapped]
        public string Market_name { get; set; }
        public string BookNo { get; set; }

        public long? DstpStoreNo { get; set; }
        [NotMapped]
        public DateTime DateFrom { get; set; }
        [NotMapped]
        public DateTime DateTo { get; set; }
        public virtual ICollection<ElDstpOrderDtl> ElDstpOrderDtls { get; set; }
    }
}

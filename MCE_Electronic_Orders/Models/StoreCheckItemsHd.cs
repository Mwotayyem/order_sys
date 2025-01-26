using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

#nullable disable

namespace MCE_Electronic_Orders.Models
{
    public partial class StoreCheckItemsHd
    {
        public StoreCheckItemsHd()
        {
            StoreCheckItemsDtls = new HashSet<StoreCheckItemsDtl>();
            StoreCheckItemsReceivedDtls = new HashSet<StoreCheckItemsReceivedDtl>();
        }
       
        public long? Captureno { get; set; }
        public string Description { get; set; }
        public long? Compno { get; set; }
        public string Compname { get; set; }
        public long? Aggno { get; set; }
        [DisplayFormat(ApplyFormatInEditMode = true, DataFormatString = "{0:dd/MM/yyyy HH:MM:ss tt}")]
        public DateTime? Enterdate { get; set; }
        public long? Status { get; set; }
        [NotMapped]
        public string StatusName { get; set; }
        public string Createduser { get; set; }
        [DisplayFormat(ApplyFormatInEditMode = true, DataFormatString = "{0:dd/MM/yyyy}")]
        [DataType(DataType.Date)]
        public DateTime? Strdate { get; set; }
        [DisplayFormat(ApplyFormatInEditMode = true, DataFormatString = "{0:dd/MM/yyyy}")]
        [DataType(DataType.Date)]
        public DateTime? Enddate { get; set; }
        public string Bookno { get; set; }
        [DisplayFormat(ApplyFormatInEditMode = true, DataFormatString = "{0:dd/MM/yyyy}")]
        public DateTime? Bookdate { get; set; }
        public long Flag { get; set; }
        [NotMapped]
        public string Note { get; set; }
        [Display(Name = "ترصيد مسبق؟ ")]
        public string balance { get; set; }
        public string SupplySubject { get; set; }
        [NotMapped]
        public string SupplySubject_Name { get; set; }
        
        [NotMapped]
        public int STOREID { get; set; }
        public string Qty_P { get; set; }
        public virtual ICollection<StoreCheckItemsDtl> StoreCheckItemsDtls { get; set; }
        public virtual ICollection<StoreCheckItemsReceivedDtl> StoreCheckItemsReceivedDtls { get; set; }
    }
}

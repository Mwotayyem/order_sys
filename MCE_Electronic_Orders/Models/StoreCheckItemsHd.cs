using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

#nullable disable

namespace MCE_Electronic_Orders.Models
{
    public partial class StoreCheckItemsHd
    {
        public long Captureno { get; set; }
        public string Description { get; set; }
        public long Compno { get; set; }
        public string Compname { get; set; }
        public long Aggno { get; set; }
        [DisplayFormat(ApplyFormatInEditMode = true, DataFormatString = "{0:dd/MM/yyyy HH:MM:ss tt}")]
        public DateTime? Enterdate { get; set; }
        public long? Receiptser { get; set; }
        public long Status { get; set; }
        [NotMapped]
        public string StatusName { get; set; }
        public string Createduser { get; set; }
        public string Batchno { get; set; }
        [Required]
        [Display(Name = "تاريخ التوريد من")]
        [DisplayFormat(ApplyFormatInEditMode = true, DataFormatString = "{0:dd/MM/yyyy}")]
        [DataType(DataType.Date)]
        public DateTime? Strdate { get; set; }
        [Required]
        [Display(Name = "تاريخ التوريد الى")]
        [DisplayFormat(ApplyFormatInEditMode = true, DataFormatString = "{0:dd/MM/yyyy}")]
        [DataType(DataType.Date)]

        public DateTime? Enddate { get; set; }
        public string Bookno { get; set; }
        public DateTime? Bookdate { get; set; }
        public long Flag { get; set; }
        [NotMapped]
        public string Note { get; set; }
    }
}

using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

#nullable disable

namespace MCE_Electronic_Orders.Models
{
    public partial class StoreCheckItemsHd
    {
        public decimal Captureno { get; set; }
        public string Description { get; set; }
        public decimal? Compno { get; set; }
        public string Compname { get; set; }
        public decimal? Aggno { get; set; }
        [DisplayFormat(ApplyFormatInEditMode = true, DataFormatString = "{0:dd/MM/yyyy HH:MM:ss tt}")]
        public DateTime? Enterdate { get; set; }
        public decimal? Receiptser { get; set; }
        public decimal? Status { get; set; }
        public string Createduser { get; set; }
        public string Batchno { get; set; }
        public DateTime? Strdate { get; set; }
        public DateTime? Enddate { get; set; }
        public string Bookno { get; set; }
        public DateTime? Bookdate { get; set; }
        public decimal? Flag { get; set; }
        [NotMapped]
        public string Note { get; set; }
    }
}

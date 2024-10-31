using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;

#nullable disable

namespace MCE_Electronic_Orders.Models
{
    public partial class StoreCheckItemsCheckDtl
    {
        [NotMapped]
      
        public string Barcode { get; set; }
        public long? Seq { get; set; }
        public long? CaptureNo { get; set; }
        public long? SeqDtl { get; set; }
        public string BatchNo { get; set; }
        public long? CheckQty { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public DateTime? ResultDate { get; set; }
        public string CreatedUser { get; set; }
        public DateTime? CaretedDate { get; set; }
        public string ProvenanceCountry { get; set; }
        [NotMapped]
        public string CheckNotes { get; set; }
        [NotMapped]

        public long Result { get; set; }
     
        public DateTime? enterdate { get; set; }
    }
}

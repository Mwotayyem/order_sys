using System;
using System.Collections.Generic;

#nullable disable

namespace MCE_Electronic_Orders.Models
{
    public partial class StoreCheckItemsCheckDtl
    {
        public decimal? Seq { get; set; }
        public decimal? CaptureNo { get; set; }
        public decimal? SeqDtl { get; set; }
        public string BatchNo { get; set; }
        public decimal? CheckQty { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public DateTime? ResultDate { get; set; }
        public string CreatedUser { get; set; }
        public DateTime? CaretedDate { get; set; }
        public string ProvenanceCountry { get; set; }
        public string CheckNotes { get; set; }

    }
}

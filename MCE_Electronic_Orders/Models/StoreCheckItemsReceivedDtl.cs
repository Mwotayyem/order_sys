using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;

#nullable disable

namespace MCE_Electronic_Orders.Models
{
    public partial class StoreCheckItemsReceivedDtl
    {
        public long Seq { get; set; }
        public long? CaptureNo { get; set; }
        public long? SeqDtl { get; set; }
        public string BatchNo { get; set; }
        public long? ReceivedQty { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public DateTime? ResultDate { get; set; }
        public string Result { get; set; }
        public long? Store_Id { get; set; }
        public DateTime? CreatedDate { get; set; }
        public string CreatedUser { get; set; }

        public virtual StoreCheckItemsHd CaptureNoNavigation { get; set; }
        public virtual StoreCheckItemsDtl SeqDtlNavigation { get; set; }
     
    }
}

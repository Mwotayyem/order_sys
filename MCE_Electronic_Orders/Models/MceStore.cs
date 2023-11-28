using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

#nullable disable

namespace MCE_Electronic_Orders.Models
{
    public partial class MceStore
    {
        
        public Int64 StoreNo { get; set; }
       
        public string StoreDesc { get; set; }
       
        public Int64 StoreStatus { get; set; }
    }
}

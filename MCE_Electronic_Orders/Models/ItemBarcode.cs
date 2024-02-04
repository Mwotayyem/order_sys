using System;
using System.Collections.Generic;

#nullable disable

namespace MCE_Electronic_Orders.Models
{
    public partial class ItemBarcode
    {
        public string ItemCode { get; set; }
        public string Barcode { get; set; }
        public decimal? BarcodeType { get; set; }
        public decimal? Status { get; set; }
    }
}

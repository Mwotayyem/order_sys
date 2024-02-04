using System;
using System.Collections.Generic;

#nullable disable

namespace MCE_Electronic_Orders.Models
{
    public partial class ItemSubGroupCode
    {
        public decimal CCode { get; set; }
        public string CDesc { get; set; }
        public string CValue { get; set; }
        public decimal? Status { get; set; }
        public decimal? CMainGroup { get; set; }
    }
}

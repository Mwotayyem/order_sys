using System;
using System.Collections.Generic;

#nullable disable

namespace MCE_Electronic_Orders.Models
{
    public partial class ItemCat
    {
        public string CatId { get; set; }
        public string CatArDesc { get; set; }
        public string CatEnDesc { get; set; }
        public string SubCatId { get; set; }
        public string SubCatArDesc { get; set; }
        public string SubCatEnDesc { get; set; }
    }
}

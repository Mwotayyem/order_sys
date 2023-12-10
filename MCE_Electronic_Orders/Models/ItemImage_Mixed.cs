using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;

namespace MCE_Electronic_Orders.Models
{

    public partial class ItemImage_Mixed
    {

        public decimal Id { get; set; }
        public string Barcode { get; set; }
        public string ItemCode { get; set; }
        public string ItemDesc { get; set; }
        public byte[] ImageFile { get; set; }

        public List<IFormFile> Files { get; set; }

        public virtual ICollection<ItemImage> Items_Collection { get; set; }
        public IEnumerable<ItemImage> Items_Enumerable { get; set; }
        public IEnumerable<CommdivView> CommdivViews { get; set; }



    }
}

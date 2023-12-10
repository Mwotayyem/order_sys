using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;

#nullable disable

namespace MCE_Electronic_Orders.Models
{
    public partial class ItemImage
    {
        public decimal Id { get; set; }
        public string Barcode { get; set; }
        public string ItemCode { get; set; }
        public byte[] ImageFile { get; set; }
        //[NotMapped]
        //public List<IFormFile> Files { get; set; }
    }
}

using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

#nullable disable

namespace MCE_Electronic_Orders.Models
{
    [ModelMetadataType(typeof(StoreCheckItemsDtl_MetaData))]
    public partial class StoreCheckItemsDtl
    {

    }
    
        public partial class StoreCheckItemsDtl_MetaData
        {
        [Display(Name = "التسلسل")]
        public decimal Seq { get; set; }
        [Display(Name = "رقم المادة")]
        public decimal Itemno { get; set; }
        [Display(Name = "اسم المادة")]
        public string Itemname { get; set; }
        [Display(Name = "الكمية")]
        public decimal? Itemqty { get; set; }
        [Display(Name = "رقم التشغيلة")]
        public string Batchno { get; set; }
        [Display(Name = "النتيجة")]
        public decimal? Result { get; set; }
        [Display(Name = "ملاحظات")]
        public string Note { get; set; }
        [Display(Name = "رقم الكتاب")]
        public string Bookno { get; set; }
        [Display(Name = "رقم التشغيلة")]
        public decimal? CAPTURENO { get; set; }

    }
}

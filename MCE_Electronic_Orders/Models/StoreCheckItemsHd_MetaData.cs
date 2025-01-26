using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

#nullable disable

namespace MCE_Electronic_Orders.Models
{
    [ModelMetadataType(typeof(StoreCheckItemsHd_MetaData))]
    public partial class StoreCheckItemsHd
    {

    }
    public partial class StoreCheckItemsHd_MetaData
    {
        public string Qty_P { get; set; }
        [Required]
        [Display(Name = "التسلسل")]
        public long Captureno { get; set; }
        [Display(Name = "الوصف")]
        public string Description { get; set; }
        [Display(Name = "رقم الشركة")]
        [Required]

        public long? Compno { get; set; }
        [Display(Name = "اسم الشركة")]

        public string Compname { get; set; }
        [Display(Name = "رقم الاتفاقية")]
        public long Aggno { get; set; }
        [Display(Name = "تاريخ الادخال")]
        [DisplayFormat(ApplyFormatInEditMode = true, DataFormatString = "{0:dd/MM/yyyy HH:MM:ss tt}")]
        public DateTime? Enterdate { get; set; }
        [Display(Name = "رقم الضبط")]

        public long? Receiptser { get; set; }
        [Display(Name = "الحالة")]
        public long Status { get; set; }
        [Display(Name = "")]
        public string Createduser { get; set; }
        [Display(Name = "رقم التشغيلة")]
        [Required]

        public string Batchno { get; set; }
        [Display(Name = "ترصيد مسبق؟ ")]
        public string balance { get; set; }
        [Display(Name = "تاريخ التوريد من")]
        [DisplayFormat(ApplyFormatInEditMode = true, DataFormatString = "{0:dd/MM/yyyy}")]
        [DataType(DataType.Date)]
        public DateTime? Strdate { get; set; }
        //[Required]
        [Display(Name = "تاريخ التوريد الى")]
        [DisplayFormat(ApplyFormatInEditMode = true, DataFormatString = "{0:dd/MM/yyyy}")]
        [DataType(DataType.Date)]

        public DateTime? Enddate { get; set; }
        [Display(Name = "رقم الكتاب")]

        public string Bookno { get; set; }
        [Display(Name = "تاريخ الكتاب")]

        public DateTime? Bookdate { get; set; }
        [Display(Name = "الحالة")]
        public long Flag { get; set; }

        [NotMapped]
        public int STOREID { get; set; }

    }
}

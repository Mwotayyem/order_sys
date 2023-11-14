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
        [Display(Name = "التسلسل")]
        public decimal Captureno { get; set; }
        [Display(Name = "الوصف")]
        public string Description { get; set; }
        [Display(Name = "رقم الشركة")]
        public decimal? Compno { get; set; }
        [Display(Name = "اسم الشركة")]
        public string Compname { get; set; }
        [Display(Name = "رقم الاتفاقية")]
        public decimal? Aggno { get; set; }
        [Display(Name = "تاريخ الادخال")]
        [DisplayFormat(ApplyFormatInEditMode = true, DataFormatString = "{0:dd/MM/yyyy HH:MM:ss tt}")]
        public DateTime? Enterdate { get; set; }
        [Display(Name = "رقم الضبط")]
        public decimal? Receiptser { get; set; }
        [Display(Name = "الحالة")]
        public decimal? Status { get; set; }
        [Display(Name = "")]
        public string Createduser { get; set; }
        [Display(Name = "رقم التشغيلة")]
        public string Batchno { get; set; }
        [Display(Name ="التاريخ من")]
        public DateTime? Strdate { get; set; }
        [Display(Name = "التاريخ الى")]
        public DateTime? Enddate { get; set; }
        [Display(Name = "رقم الكتاب")]
        public string Bookno { get; set; }
        [Display(Name = "تاريخ الكتاب")]
        public DateTime? Bookdate { get; set; }
        [Display(Name = "الحالة")]
        public decimal? Flag { get; set; }
       
    }
}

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
        public long? Seq { get; set; }
        [Display(Name = "رقم المادة")]
        public string Itemno { get; set; }
        [Display(Name = "اسم المادة")]
        public string Itemname { get; set; }
        [Display(Name = "الكمية")]
        public long? Itemqty { get; set; }
        
        [Display(Name = "قبل / بعد الصرف")]

        public string Result { get; set; }
        [Display(Name = "ملاحظات")]
        public string Note { get; set; }
        [Display(Name = "رقم الكتاب")]
        public string Bookno { get; set; }
        
        [Display(Name = "الباركود")]
        public string Barcode { get; set; }
        [Display(Name = "سعر التكلفة")]

        public decimal? CostPrice { get; set; }
        [Display(Name = " ملاحظات المعاينه ")]
        public string RESULT_NOTE { get; set; }
        [Display(Name = " رقم كتاب المعاينه ")]
        public string RESULT_BOOKNO { get; set; }
        [Display(Name = " نتيجة  المعاينه ")]

        public long? TEST_RESULT { get; set; }
        [Display(Name = "رقم التشغيلة")]
        public string BatchNo { get; set; }
    }
}

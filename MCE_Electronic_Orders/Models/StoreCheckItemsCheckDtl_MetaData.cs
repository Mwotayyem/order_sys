using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

#nullable disable

namespace MCE_Electronic_Orders.Models
{

    [ModelMetadataType(typeof(StoreCheckItemsCheckDtl_MetaData))]
    public partial class StoreCheckItemsCheckDtl
    {

    }
    public partial class StoreCheckItemsCheckDtl_MetaData
    {
        [Required]
        [Display(Name = "التسلسل")]
        public long? Seq { get; set; }
        [Required]
        [Display(Name = "رقم التوريد")]
        public long? CaptureNo { get; set; }
        [Required]
        [Display(Name = "تسلسل المادة الرئيسي")]
        public long? SeqDtl { get; set; }
        [Required]
        [Display(Name = "رقم التشغيلة")]
        public string BatchNo { get; set; }
      
        [Required]
        [DisplayFormat(ApplyFormatInEditMode = true, DataFormatString = "{0:dd/MM/yyyy HH:MM:ss tt}")]
        [Display(Name = "التاريخ من")]
        public DateTime? StartDate { get; set; }
        [Required]
        [DisplayFormat(ApplyFormatInEditMode = true, DataFormatString = "{0:dd/MM/yyyy HH:MM:ss tt}")]
        [Display(Name = "التاريخ الى")]
        public DateTime? EndDate { get; set; }
        [Required]
        [DisplayFormat(ApplyFormatInEditMode = true, DataFormatString = "{0:dd/MM/yyyy HH:MM:ss tt}")]
        [Display(Name = "تاريخ الفحص")]
        public DateTime? ResultDate { get; set; }
        [Required]
        [Display(Name = "نتيجة الفحص")]
        public string Result { get; set; }
        [Required]
        [Display(Name = "المستودع")]
        public long? Store_Id { get; set; }

        public string CreatedUser { get; set; }
        [NotMapped]
        public int? compno { get; set; }

        public decimal? CheckQty { get; set; }

        public DateTime? CaretedDate { get; set; }
        public string ProvenanceCountry { get; set; }
        public string CheckNotes { get; set; }

        public virtual StoreCheckItemsDtl SeqDtlNavigation { get; set; }
        public virtual StoreCheckItemsHd CaptureNoNavigation { get; set; }
        [NotMapped]
        public IEnumerable<OrdersLookupTable> LookupTable_Collections { get; set; }
        public IEnumerable<StoreCheckItemsCheckDtl> Details_Collections { get; set; }

    }
}

using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

#nullable disable

namespace MCE_Electronic_Orders.Models
{
    public partial class Mixed_StoreCheckItemsCheckDtl
    {
        [NotMapped]
        [Display(Name = "الباركود")]
        public long? Barcode { get; set; }
        
        [Display(Name = "التسلسل")]
        public long? Seq { get; set; }
        [Required]
        [Display(Name = "رقم التوريد")]
        public long? CaptureNo { get; set; }
        [Required]
        [Display(Name = "تسلسل المادة الرئيسي")]
        public long? SeqDtl { get; set; }
       
        [Display(Name = "رقم التشغيلة")]
        public string BatchNo { get; set; }
        [Required]
        [DisplayFormat(ApplyFormatInEditMode = true, DataFormatString = "{0:dd/MM/yyyy HH:MM:ss tt}")]
        [Display(Name = "تاريخ الانتاج")]
        public DateTime? StartDate { get; set; }
        [Required]
        [DisplayFormat(ApplyFormatInEditMode = true, DataFormatString = "{0:dd/MM/yyyy HH:MM:ss tt}")]
        [Display(Name = "تاريخ الانتهاء")]
        public DateTime? EndDate { get; set; }
        
        [DisplayFormat(ApplyFormatInEditMode = true, DataFormatString = "{0:dd/MM/yyyy HH:MM:ss tt}")]
        [Display(Name = "تاريخ الفحص")]
        public DateTime? ResultDate { get; set; }
        public string CreatedUser { get; set; }
        public DateTime? CaretedDate { get; set; }
        public string ProvenanceCountry { get; set; }
        [Display(Name = "ملاحظات المعاينة")]

        public string CheckNotes { get; set; }
      
        [NotMapped]
        [Display(Name = "الوزن")]
        public string Weight { get; set; }

        [NotMapped]
        [Display(Name = "الماركة")]
        public string Brand { get; set; }

        [NotMapped]
        [Display(Name = "بلد المنشأ")]
        public string OriginCountry { get; set; }
        [NotMapped]
        [Display(Name = "نتيجة الفحص")]
        public string Result { get; set; }

        [Display(Name = "عدد العينات")]
        public long CheckQty { get; set; }
        [Display(Name = "تاريخ المعاينة")]
        public DateTime? enterdate { get; set; } = DateTime.Now;
        public virtual StoreCheckItemsDtl SeqDtlNavigation { get; set; }
        public virtual StoreCheckItemsHd CaptureNoNavigation { get; set; }
        [NotMapped]
        public IEnumerable<OrdersLookupTable> LookupTable_Collections { get; set; }
        public IEnumerable<StoreCheckItemsCheckDtl> Details_Collections { get; set; }
        public IEnumerable<CommdivView> CommdivView { get; set; }
        public IEnumerable<ItemImage> ItemImages { get; set; }
    }
}

using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Threading.Tasks;

namespace MCE_Electronic_Orders.Models
{
    public class Mixed_Check_Hd_Dtl
    {
        public Mixed_Check_Hd_Dtl()
        {
            StoreCheckItemsDtls = new HashSet<StoreCheckItemsDtl>();
        }
        [NotMapped]
        [Display(Name = "الاجراء")]
        public string Qty_P { get; set; }
        [Required]
        [Display(Name = "رقم التوريد")]
        public long? Captureno { get; set; }
        [Required]
        [Display(Name = "الوصف")]       
        public string Description { get; set; }
        [Required]
        [Display(Name = "رقم الشركة")]
        public long? Compno { get; set; }
       
        [Display(Name = "اسم الشركة")]
        public string Compname { get; set; }
        [Required]
        [Display(Name = "رقم الاتفاقية")]
        public long? Aggno { get; set; }
        [Required]
        [Display(Name = "تاريخ الادخال")]
        [DisplayFormat(ApplyFormatInEditMode = true, DataFormatString = "{0:dd/MM/yyyy HH:MM:ss tt}")]
        public DateTime? Enterdate { get; set; }
        
        [Display(Name = "رقم الضبط")]
        public long? Receiptser { get; set; }
        [Display(Name = "الحالة")]
        public long Status { get; set; }
        [Display(Name = "")]
        public string Createduser { get; set; }
        [NotMapped]
        public string CurrentArabicYear { get; set; }
        //[NotMapped]
        //[Display(Name = "المستودع")]
        //public long? Store_Id { get; set; }

        [Required]
        [Display(Name = "تاريخ التوريد من")]
        [DisplayFormat(ApplyFormatInEditMode = true, DataFormatString = "{0:dd/MM/yyyy}")]
        [DataType(DataType.Date)]
        public DateTime? Strdate { get; set; }
        //[Required]
        [Display(Name = "تاريخ التوريد الى")]
        [DisplayFormat(ApplyFormatInEditMode = true, DataFormatString = "{0:dd/MM/yyyy}")]
        [DataType(DataType.Date)]

        public DateTime? Enddate { get; set; }
        [Required]
        [Display(Name = "رقم الكتاب")]
        public string Bookno { get; set; }
        [Required]
        [DisplayFormat(ApplyFormatInEditMode = true, DataFormatString = "{0:dd/MM/yyyy}")]

        [Display(Name = "تاريخ الكتاب")]
        public DateTime? Bookdate { get; set; }
        [Display(Name = "الحالة")]
        public long Flag { get; set; }
        
        [Required]
        [Display(Name = "الباركود")]
        public string Barcode { get; set; }
        public string CheckNotes { get; set; }




        public Int64 AgrmntNo { get; set; }
            // Other properties like Barcode, ItemCode, etc.
        


        [Display(Name = "التسلسل")]
        public long Seq { get; set; }
        [Required]
        [Display(Name = "رقم المادة")]
        public string Itemno { get; set; }
        //[Required]
        [Display(Name = "اسم المادة")]
        public string Itemname { get; set; }
        
        [Display(Name = "الكمية")]
        
        public long? Itemqty { get; set; }
        [Display(Name = "الصرف قبل / بعد ")]
        public string Result { get; set; }
       
        [Required]
        [Display(Name = "موضوع كتاب التوريد")]
        public string SupplySubject { get; set; }
        [Display(Name = "ملاحظات")]
        public string Note { get; set; }
        [Display(Name = "رقم الكتاب")]
        public string Bookno1 { get; set; }
        [Display(Name = "رقم التوريد")]
        public long CAPTURENO { get; set; }
        [Display(Name = "سعر التكلفة")]
        
        public decimal? CostPrice { get; set; }

        [NotMapped]
        [Display(Name = "الوزن")]
        public string Weight { get; set; }

        [NotMapped]
        [Display(Name = "الماركة")]
        public string Brand { get; set; }

        [NotMapped]
        [Display(Name = "بلد المنشأ")]
        public string OriginCountry { get; set; }

        [Display(Name = " ملاحظات الفحص ")]
        public string RESULT_NOTE { get; set; }
        [Display(Name = " رقم كتاب الفحص ")]
        public string RESULT_BOOKNO { get; set; }


        [Display(Name = " تاريخ كتاب الفحص ")]
        public DateTime? ResultBookDate { get; set; }


        [Display(Name = " نتيجة  الفحص ")]

        public long? TEST_RESULT { get; set; }
        [Display(Name = "رقم المستودع")]
        [Required(ErrorMessage = "يجب اختيار مستودع.")]
        public long? Storeid { get; set; }
        [Display(Name = "رقم المستودع")]
        [NotMapped]
        public long? Storeid2 { get; set; }

        [Display(Name = "رقم التشغيلة")]
        public string BatchNo { get; set; }

        [Display(Name = "نتيجة الفحص ")]
        public long? LAPRESULT { get; set; }
        [Display(Name = "رقم كتاب الفحص   ")]
        public string LAPBOOKNO { get; set; }
        [Display(Name = "ملاحظات الفحص   ")]
        public string LAPNOTS { get; set; }
        [NotMapped]
      
        //public StoreRecycling recyclingInfo { get; set; }
        public virtual ICollection<StoreCheckItemsDtl> StoreCheckItemsDtls { get; set; }
        public virtual ICollection<StoreRecycling> recyclings { get; set; }

        public IEnumerable<StoreCheckItemsHd> HdR_Collection { get; set; }
        public IEnumerable<StoreCheckItemsDtl> DTLS_Collection { get; set; }
        public IEnumerable<OrdersLookupTable> OrdersLookupTables { get; set; }
        public IEnumerable<CommdivView> CommdivViews { get; set; }
        public Microsoft.AspNetCore.Mvc.Rendering.SelectList TestResultSelectList { get; set; }
        public string AnotherField { get; internal set; }
        public string SomeField { get; internal set; }
        //public IEnumerable<StoreRecycling> recyclings { get; set; }


    }
}

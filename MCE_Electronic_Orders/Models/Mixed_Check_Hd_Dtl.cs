using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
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

        [Display(Name = "رقم الضبط")]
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
        [Display(Name = "التاريخ من")]
        public DateTime? Strdate { get; set; }
        [Display(Name = "التاريخ الى")]
        public DateTime? Enddate { get; set; }
        [Display(Name = "رقم الكتاب")]
        public string Bookno { get; set; }
        [Display(Name = "تاريخ الكتاب")]
        public DateTime? Bookdate { get; set; }
        [Display(Name = "الحالة")]
        public decimal? Flag { get; set; }


        public virtual ICollection<StoreCheckItemsDtl> StoreCheckItemsDtls { get; set; }



        [Display(Name = "التسلسل")]
        public decimal Seq { get; set; }
        [Display(Name = "رقم المادة")]
        public string Itemno { get; set; }
        [Display(Name = "اسم المادة")]
        public string Itemname { get; set; }
        [Display(Name = "الكمية")]
        public decimal? Itemqty { get; set; }
        [Display(Name = "رقم الدفعة")]
        public string Batchno1 { get; set; }
        [Display(Name = "النتيجة")]
        public decimal? Result { get; set; }
        [Display(Name = "ملاحظات")]
        public string Note { get; set; }
        [Display(Name = "رقم الكتاب")]
        public string Bookno1 { get; set; }
        [Display(Name = "رقم التشغيلة")]
        public decimal? CAPTURENO { get; set; }


        public IEnumerable<StoreCheckItemsHd> HdR_Collection { get; set; }
        public IEnumerable<StoreCheckItemsDtl> DTLS_Collection { get; set; }
        public IEnumerable<OrdersLookupTable> OrdersLookupTables { get; set; }


    }
}

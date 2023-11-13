using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Threading.Tasks;

namespace MCE_Electronic_Orders.Models
{
    public class Mixed_Vouchers_HD
    {
        public Mixed_Vouchers_HD()
        {
            Master_Collections = new HashSet<OrdersFinMaster>();
            Details_Collections = new HashSet<OrdersFinDetail>();
            LookupTable_Collections = new HashSet<OrdersLookupTable>();
        }

        [Display(Name = "التسلسل")]
        public int MasterSeq { get; set; }
        [Display(Name = "رقم السوق")]
        public int MarketNo { get; set; }
        [Display(Name = "اسم السوق")]
        public string MarketDesc { get; set; }
        [Display(Name = "رقم الشركة")]
        public int SupplierNo { get; set; }
        [Display(Name = "اسم الشركة")]
        public string SupplierDesc { get; set; }
        [Display(Name = "قيمة الضبط الكلية")]
        public decimal TotalVal { get; set; }
        [Display(Name = "تاريخ الضبط")]
        //اوتماتيك
        [DisplayFormat(ApplyFormatInEditMode =true,DataFormatString ="{0:dd/MM/yyyy HH:MM:ss tt}")]
        public DateTime DateTrn { get; set; }
        [Display(Name = "تاريخ من")]
        [DisplayFormat(ApplyFormatInEditMode = true, DataFormatString = "{0:dd/MM/yyyy HH:MM:ss tt}")]

        [NotMapped]
        public DateTime DateFrom { get; set; }
        [Display(Name = "تاريخ الى")]
        [DisplayFormat(ApplyFormatInEditMode = true, DataFormatString = "{0:dd/MM/yyyy HH:MM:ss tt}")]

        [NotMapped]
        public DateTime DateTo { get; set; }
        [Display(Name = "اسم منشئ الضبط")]
        public string UserMan { get; set; }
        [Display(Name = "رقم الضبط")]
        public string VoucherNo { get; set; }
        [Display(Name = "فروقات سعر الكلفة")]
        public decimal SumCostVal { get; set; }
        [Display(Name = "فروقات سعر البيع")]
        public decimal SumPriceVal { get; set; }
        [Display(Name = "ملاحظات")]
        public string VoucherNote { get; set; }
        public string Note { get; set; }
        [Display(Name = "حالة الضبط")]
        public byte? VoucherStatus { get; set; }
        [Display(Name = "نوع الضبط")]
        // 0 تسليم
        // 1 اتلاف
        // 2نقص فاتورة
        public byte VoucherType { get; set; }
        [Display(Name = "رقم التحويل")]
        public byte? CircleFlag { get; set; }
        [Display(Name = "رقم الدفعة")]
        public int? PayNo { get; set; }
        [Display(Name = "اسم مستخدم التجارية")]
        public string ToTradeUser { get; set; }
        [Display(Name = "تاريخ الترحيل الى التجارية")]
        public DateTime? ToTradeDate { get; set; }
        [Display(Name = "اسم مستخدم المالية")]
        public string ToFincUser { get; set; }
        [Display(Name = "تاريخ الترحيل الى المالية")]
        public DateTime? ToFincDate { get; set; }
        [Display(Name = "حالة الترحيل")]
        public byte? UpdateFlag { get; set; }
        [Display(Name = "الرقم الوطني للشركة")]
        public decimal? SupplierNatId { get; set; }
        [Display(Name = "فاتورة الشركة")]
        public Int64? CompVouno { get; set; }
        [Display(Name = "اسم مستخدم حذف الضبط")]
        public string Usernamedeleted { get; set; }
        [Display(Name = "تاريخ حذف الضبط")]
        public DateTime? Datedeleted { get; set; }
        [Display(Name = "سبب حذف الضبط")]
        public string Deletenote { get; set; }
        public int Flag { get; set; }


        public virtual ICollection<OrdersFinDetail> OrdersFinDetails { get; set; }
        public virtual ICollection<OrdersFinMaster> OrdersFinMasters { get; set; }




        [Display(Name = "رقم الاتفاقية")]
        public Int64? DtlsReqno { get; set; }

        [Display(Name = "رقم المادة")]
        public Int64 ItemNo { get; set; }

        [Display(Name = "اسم المادة")]
        public string ItemDesc { get; set; }
        [Display(Name = "سعر التكلفة")]
        public decimal CostVal { get; set; }
        [Display(Name = "سعر البيع")]
        public decimal PriceVal { get; set; }
        [Display(Name = "الكمية")]
        public int Qty { get; set; }
        [Display(Name = "مجموع سعر الكميات")]
        public decimal TotalVal1 { get; set; }
        [Display(Name = "تسلسل الضبط")]
        public decimal DtlsSeq { get; set; }
        [Display(Name = "فروقات سعر التكلفة")]
        public decimal CostDiff { get; set; }
        [Display(Name = "فروقات سعر البيع")]
        public decimal PriceDiff { get; set; }
        [Display(Name = "رقم الضبط")]
        public string DtlsVoucherNo { get; set; }
        [Display(Name = "سبب ارجاع المادة")]
        public byte ReturnReason { get; set; }
        [Display(Name = "الباركود")]
        public string Barcode { get; set; }

        public virtual OrdersFinMaster DtlsVoucherNoNavigation { get; set; }






        public decimal? Type { get; set; }
        public decimal? Code { get; set; }
        public string Descertion { get; set; }

        public IEnumerable<OrdersLookupTable> LookupTable_Collections { get; set; }
        public IEnumerable<OrdersFinDetail> Details_Collections { get; set; }
        public IEnumerable<OrdersFinMaster> Master_Collections { get; set; }
        public IEnumerable<OrdersMarket> OrdersMarket { get; set; }

    }
}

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
            Master_Collections = new HashSet<OrdersVoucherMaster>();
            Details_Collections = new HashSet<OrdersVoucherDetail>();
            LookupTable_Collections = new HashSet<OrdersLookupTable>();
            OrdersVoucherDetails = new HashSet<OrdersVoucherDetail>();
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
        public decimal? TotalVal { get; set; }
        [Display(Name = "تاريخ الضبط")]
        [DisplayFormat(ApplyFormatInEditMode = true, DataFormatString = "{0:dd/MM/yyyy HH:MM:ss tt}")]
        //اوتماتيك
        public DateTime DateTrn { get; set; }
        [Display(Name = "اسم منشئ الضبط")]
        public string UserMan { get; set; }
        [Display(Name = "رقم الضبط")]
        public string VoucherNo { get; set; }
        [Display(Name = "مجموع سعر الكلفة")]
        public decimal SumCostVal { get; set; }
        [Display(Name = "مجموع سعر البيع")]
        public decimal SumPriceVal { get; set; }
        [Display(Name = "ملاحظات")]
        public string VoucherNote { get; set; }
        [Display(Name = "حالة الضبط")]
        public int? VoucherStatus { get; set; }
        [NotMapped]
        [Display(Name = "حالة الضبط")]
        public string VoucherStatusDesc { get; set; }
        [Display(Name = "نوع الضبط")]
        // 0 تسليم
        // 1 اتلاف
        // 2نقص فاتورة
        public int VoucherType { get; set; }
        [Display(Name = "اسم مستخدم المالية")]
        public string ToFincUser { get; set; }
        [Display(Name = "تاريخ الترحيل الى المالية")]
        public DateTime? ToFincDate { get; set; }
        [Display(Name = "حالة الترحيل")]
        public int? UpdateFlag { get; set; }
        [Display(Name = "الرقم الوطني للشركة")]
        public int? SupplierNatId { get; set; }
        [Display(Name = "فاتورة الشركة")]
        public int? CompVouno { get; set; }
        [Display(Name = "اسم مستخدم حذف الضبط")]
        public string UsernameDeleted { get; set; }
        [Display(Name = "تاريخ حذف الضبط")]
        public DateTime? DateDeleted { get; set; }
        [Display(Name = "سبب حذف الضبط")]
        public string DeleteNote { get; set; }
        [Display(Name = "رقم الدفعة")]
        public string BatchNo { get; set; }

        public int? Flag { get; set; }

        [NotMapped]
        [DisplayFormat(ApplyFormatInEditMode = true, DataFormatString = "{0:dd/MM/yyyy HH:MM:ss tt}")]
        public DateTime? DateFrom { get; set; }

        [NotMapped]
        [DisplayFormat(ApplyFormatInEditMode = true, DataFormatString = "{0:dd/MM/yyyy HH:MM:ss tt}")]
        public DateTime? DateTo { get; set; }

        [NotMapped]
        [Display(Name = "نوع الضبط")]
        public string VoucherTypeDesc { get; set; }

        //*******************************************Details*********************************
        [Display(Name = "رقم الاتفاقية")]
        public int? AggNo { get; set; }

        [Display(Name = "رقم المادة")]
        public string ItemNo { get; set; }

        [Display(Name = "اسم المادة")]
        public string ItemDesc { get; set; }
        [Display(Name = "سعر التكلفة")]
        public decimal CostVal { get; set; }
        [Display(Name = "سعر البيع")]
        public decimal PriceVal { get; set; }
        [Display(Name = "الكمية")]
        public int Qty { get; set; }
        [Display(Name = "الفرق")]
        public decimal TotalVal_Details { get; set; }
        [Display(Name = "تسلسل الضبط")]
        public decimal DtlsSeq { get; set; }
        [Display(Name = "مجموع سعر التكلفة")]
        public decimal CostDiff { get; set; }
        [Display(Name = "مجموع سعر البيع")]
        public decimal PriceDiff { get; set; }
        [Display(Name = "رقم الضبط")]
        public string DtlsVoucherNo { get; set; }
        [Display(Name = "سبب ارجاع المادة")]
        public int ReturnReason { get; set; }
        [Display(Name = "الباركود")]
        public string Barcode { get; set; }
        public int? UpdateQtyFlag { get; set; }
        [Display(Name = "الملاحظات")]
        public string Notes { get; set; }


        public virtual OrdersVoucherMaster DtlsVoucherNoNavigation { get; set; }




        public decimal? Type { get; set; }
        public decimal? Code { get; set; }
        public string Descertion { get; set; }

        public virtual ICollection<OrdersVoucherDetail> OrdersVoucherDetails { get; set; }

        public virtual ICollection<OrdersVoucherMaster> OrdersVoucherMasters { get; set; }

        public IEnumerable<OrdersLookupTable> LookupTable_Collections { get; set; }
        public IEnumerable<OrdersVoucherDetail> Details_Collections { get; set; }
        public IEnumerable<OrdersVoucherMaster> Master_Collections { get; set; }
        public IEnumerable<OrdersMarket> OrdersMarket { get; set; }

    }
}

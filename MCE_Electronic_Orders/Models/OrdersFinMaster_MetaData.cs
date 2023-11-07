using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

#nullable disable

namespace MCE_Electronic_Orders.Models
{
    public partial class OrdersFinMaster_MetaData
    {
        [ModelMetadataType(typeof(OrdersFinMaster_MetaData))]
        public partial class OrdersFinMaster
        {
            public OrdersFinMaster()
            {
                OrdersFinDetails = new HashSet<OrdersFinDetail>();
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
            [DisplayFormat(ApplyFormatInEditMode = true, DataFormatString = "{0:dd/MM/yyyy HH:MM:ss tt}")]
            //اوتماتيك
            public DateTime DateTrn { get; set; }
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
            [Display(Name = "رقم الترحيل")]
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
            public decimal? CompVouno { get; set; }
            [Display(Name = "اسم مستخدم حذف الضبط")]
            public string Usernamedeleted { get; set; }
            [Display(Name = "تاريخ حذف الضبط")]
            public DateTime? Datedeleted { get; set; }
            [Display(Name = "سبب حذف الضبط")]
            public string Deletenote { get; set; }
            public virtual ICollection<OrdersFinDetail> OrdersFinDetails { get; set; }

        }
    }
}
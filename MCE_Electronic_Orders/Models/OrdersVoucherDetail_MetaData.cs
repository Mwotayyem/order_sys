using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

#nullable disable

namespace MCE_Electronic_Orders.Models
{
    public partial class OrdersVoucherDetail_MetaData
    {
        [ModelMetadataType(typeof(OrdersVoucherDetail_MetaData))]
        public partial class OrdersFinDetail
        {

        }

        [Display(Name = "رقم الاتفاقية")]
        public decimal? AggNo { get; set; }

        [Display(Name = "رقم المادة")]
        public decimal ItemNo { get; set; }

        [Display(Name = "اسم المادة")]
        public string ItemDesc { get; set; }
        [Display(Name = "سعر التكلفة")]
        public decimal CostVal { get; set; }
        [Display(Name = "سعر البيع")]
        public decimal PriceVal { get; set; }
        [Display(Name = "الكمية")]
        public int Qty { get; set; }
        [Display(Name = "مجموع سعر الكميات")]
        public decimal TotalVal { get; set; }
        [Display(Name = "تسلسل الضبط")]
        public decimal DtlsSeq { get; set; }
        [Display(Name = "فروقات سعر التكلفة")]
        public decimal CostDiff { get; set; }
        [Display(Name = "فروقات سعر البيع")]
        public decimal PriceDiff { get; set; }
        [Display(Name = "رقم الضبط")]
        public string DtlsVoucherNo { get; set; }
        [Display(Name = "سبب ارجاع المادة")]
        public byte? ReturnReason { get; set; }
        [Display(Name = "الباركود")]
        public string Barcode { get; set; }
        [Display(Name = "الملاحظات")]
        public decimal? UpdateQtyFlag { get; set; }

        public string Notes { get; set; }

        public virtual OrdersVoucherMaster DtlsVoucherNoNavigation { get; set; }


    }
}

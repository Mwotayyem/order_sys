using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;

namespace MCE_Electronic_Orders.Models
{
    [ModelMetadataType(typeof(OrdersStorsHdMetaData))]
    public partial class OrdersStorsHd
    {

    }

    public class OrdersStorsHdMetaData
    {
        [Display(Name = "رقم الطلب")]
        public Int64 OrdersReqNo { get; set; }
        [Display(Name = "رقم الاتفاقية")]
        public Int64? OrdersLinkNo { get; set; }
        [Display(Name = "تاريخ بدء الاتفاقية")]
        public DateTime? OrdersStartDate { get; set; }
        [Display(Name = "تاريخ نهاية الاتفاقية")]
        public DateTime? OrdersExdate { get; set; }
        [Display(Name = "رقم المستودع")]
        public Int64? OrdersStoreNo { get; set; }
        [Display(Name = "حالة الفاتورة")]
        public Int64? OrdersStatus { get; set; }
        [Display(Name = "وصف الحالة")]
        public string OrdersStatusDesc { get; set; }
        [Display(Name = "رقم الوحدة")]
        public Int64? OrdersUnit { get; set; }
        [Display(Name = "الوحدة")]
        public string OrdersUnitDesc { get; set; }
        [Display(Name = "تاريخ الطلب")]
        public DateTime? OrdersRequsetDate { get; set; }
        [Display(Name = "رقم الفاتورة")]
        public Int64? OrdersReceiptSer { get; set; }
        [Display(Name = "المستخدم")]
        public string OrdersCreateduser { get; set; }
        [Display(Name = "تاريخ الدخول")]
        public DateTime? OrdersCreateddate { get; set; }
        [Display(Name = " اسم المعدل")]
        public string OrdersModifieduser { get; set; }
        [Display(Name = "رقم السوق")]
        public Int64? OrdersMarketid { get; set; }
        [Display(Name = "حالة الطلب")]
        public Int64? OrdersFlag { get; set; }
        [Display(Name = "اسم السوق")]
        public string OrderMarketName { get; set; }
        [Display(Name = "تاريخ التعديل")]
        public DateTime? OrdersModifieddate { get; set; }

        public virtual ICollection<OrdersStoreDtl> OrdersStoreDtls { get; set; }
    }
}

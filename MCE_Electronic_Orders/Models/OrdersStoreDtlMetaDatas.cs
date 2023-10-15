using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;

namespace MCE_Electronic_Orders.Models
{

    [ModelMetadataType(typeof(OrdersStoreDtlMetaDatas))]
    public partial class OrdersStoreDtl
    {

    }

    public class OrdersStoreDtlMetaDatas
    {
        [Display(Name = "رقم الطلب")]
        public Int64? OrderDtlNo { get; set; }
        [Display(Name = "رقم المادة")]
        public int DtlItemno { get; set; }
        [Display(Name = "باركود المادة")]
        public Int64? DtlItembar { get; set; }
        [Display(Name = "حالة الطلب")]
        public Int64? DtlFlag { get; set; }
        [Display(Name = "اسم المادة")]
        public string DtlItemDesc { get; set; }

        [Display(Name = "الكمية")]
        public Int64? DtlItemQty { get; set; }
        [Display(Name = "رقم المستودع")]
        public Int64? DtlStoreNo { get; set; }

        [Display(Name = "اسم المستخدم")]
        public string CreatedUser { get; set; }
        [Display(Name = "تاريخ الدخول")]
        public DateTime? CreatedDate { get; set; }
        [Display(Name = "رقم السوق")]
        public Int64? DtlMarketId { get; set; }
        public Int64? DtlStoreSeq { get; set; }
        [Display(Name = "اسم المعدل")]
        public string DtlModifiedUser { get; set; }
        [Display(Name = "تاريخ التعديل")]
        public DateTime? DtlModifiedDate { get; set; }
        [Display(Name = "الكمية الرئيسية")]
        public decimal? DtlCqty { get; set; }
        [Display(Name = "حالة المادة")]
        public decimal? DtlItemstatus { get; set; }


        public virtual OrdersStorsHd OrderDtlNoNavigation { get; set; }

    }
}

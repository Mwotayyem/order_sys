using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;

namespace MCE_Electronic_Orders.Models
{
    [ModelMetadataType(typeof(MarketBranchDtlMetaData))]
    public partial class MarketBranchDtl
    {

    }
    public class MarketBranchDtlMetaData
    {
        [Display(Name = "رقم الطلب")]
        public decimal? OrderNo { get; set; }
        [Display(Name = "رقم المادة")]
        [RegularExpression(@"^\$?\d+(\.(\d{1}))?$")]
        public decimal? ItemNo { get; set; }
        [Display(Name = "اسم المادة")]
        public string ItemName { get; set; }
        [Display(Name = "الكمية")]
        public decimal? ItemQty { get; set; }
        [Display(Name = "حالة المادة")]
        public decimal? ItemStatus { get; set; }
        [Display(Name = "تاريخ الدخول")]
        public DateTime? CreatedDate { get; set; }
        [Display(Name = "اسم المستخدم")]
        public string CreatedUser { get; set; }
        [Display(Name = "اسم المعدل")]
        public string ModifiedUser { get; set; }
        [Display(Name = "تاريخ التعديل")]
        public DateTime? ModifiedDate { get; set; }
        [Display(Name = "سعر المادة")]
        public decimal? ItemPrice { get; set; }
        [Display(Name = "المجموع")]
        public decimal? ItemTotalPrice { get; set; }
        [Display(Name = "رقم السوق")]
        public decimal BranchIdNo { get; set; }

        public virtual MarketBranchHd OrderNoNavigation { get; set; }
    }
}

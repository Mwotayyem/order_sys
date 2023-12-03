using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;

namespace MCE_Electronic_Orders.Models
{
    [ModelMetadataType(typeof(MceStoreMetaData))]
    public partial class MceStore
    {
       


    }
    public class MceStoreMetaData
    {
        [Display(Name = "حالة المستودع")]
        public Int64 StoreNo { get; set; }
        [Display(Name = "اسم المستودع")]
        public string StoreDesc { get; set; }
        [Display(Name = "رقم المستودع")]
        public bool StoreStatus { get; set; }

    }
}



   
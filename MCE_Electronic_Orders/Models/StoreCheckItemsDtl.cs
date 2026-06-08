using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

#nullable disable

namespace MCE_Electronic_Orders.Models
{
    public partial class StoreCheckItemsDtl
    {
        public StoreCheckItemsDtl()
        {
            StoreCheckItemsReceivedDtls = new HashSet<StoreCheckItemsReceivedDtl>();
        }

        public long? Seq { get; set; }
        public string Itemno { get; set; }
        [NotMapped]
        public string Itemname { get; set; }
        public long? Itemqty { get; set; }
        [Required]
        public string Result { get; set; }
        [NotMapped]
        public int? Resultid { get; set; }
        [NotMapped]
        [DataType(DataType.Date)]
        public DateTime? Enddate { get; set; }
        [NotMapped]
        public long? CheckItem_Examined { get; set; }
        public string Note { get; set; }
        public string Bookno { get; set; }
        public long? Captureno { get; set; }
        public string Barcode { get; set; }
        public decimal? CostPrice { get; set; }
        public string RESULT_NOTE { get; set; }
        public string RESULT_BOOKNO { get; set; }
        public DateTime? ResultBookDate { get; set; }
        public long? TEST_RESULT { get; set; }
        public long? Storeid { get; set; }
        [NotMapped]
        [Display(Name = "الوزن")]
        public string Weight { get; set; }

        [NotMapped]
        [Display(Name = "الماركة")]
        public string Brand { get; set; }

        [NotMapped]
        [Display(Name = "بلد المنشأ")]
        public string OriginCountry { get; set; }
        public string BatchNo { get; set; }
        [NotMapped]
        public bool HasLapDocu { get; set; }
        public virtual StoreCheckItemsHd CapturenoNavigation { get; set; }
        public virtual ICollection<StoreCheckItemsReceivedDtl> StoreCheckItemsReceivedDtls { get; set; }
        public long? LAPRESULT { get; set; }
        public string LAPBOOKNO { get; set; }
        public string LAPNOTS { get; set; }
    }
}

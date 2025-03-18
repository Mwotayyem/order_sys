using System;
using System.ComponentModel.DataAnnotations;

namespace MCE_Electronic_Orders.Models
{
    public class OfferReportViewModel
    {
        [Required(ErrorMessage = "تاريخ البداية مطلوب")]
        [Display(Name = "من تاريخ")]
        [DataType(DataType.Date)]
        public DateTime FromDate { get; set; }

        [Required(ErrorMessage = "تاريخ النهاية مطلوب")]
        [Display(Name = "إلى تاريخ")]
        [DataType(DataType.Date)]
        public DateTime ToDate { get; set; }

        [Required(ErrorMessage = "السنة مطلوبة")]
        [Display(Name = "السنة")]
        public int Year { get; set; }
    }

    public class OfferDetailsModel
    {
        public int OfferId { get; set; }
        public string ItemNo { get; set; }
        public string ItemShortName { get; set; }
        public decimal ItemCurrentPrice { get; set; }
        public decimal ItemOfferPrice { get; set; }
        public decimal ItemMceCost { get; set; }
        public decimal ItemCompanyCost { get; set; }
        public int ItemQuantity { get; set; }
        public decimal TotalCompanyCost { get; set; }
        public decimal TotalMceCost { get; set; }
    }
}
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
        [DateGreaterThan("FromDate", ErrorMessage = "تاريخ النهاية يجب أن يكون أكبر من أو يساوي تاريخ البداية")]
        public DateTime ToDate { get; set; }

        [Required(ErrorMessage = "السنة مطلوبة")]
        [Display(Name = "السنة")]
        public int Year { get; set; }
    }
    public class DateGreaterThanAttribute : ValidationAttribute
    {
        private readonly string _comparisonProperty;

        public DateGreaterThanAttribute(string comparisonProperty)
        {
            _comparisonProperty = comparisonProperty;
        }

        protected override ValidationResult IsValid(object value, ValidationContext validationContext)
        {
            var property = validationContext.ObjectType.GetProperty(_comparisonProperty);
            if (property == null)
                return new ValidationResult($"خطأ في التحقق: الخاصية {_comparisonProperty} غير موجودة");

            var comparisonValue = property.GetValue(validationContext.ObjectInstance) as DateTime?;
            var currentValue = value as DateTime?;

            if (currentValue.HasValue && comparisonValue.HasValue && currentValue.Value < comparisonValue.Value)
                return new ValidationResult(ErrorMessage);

            return ValidationResult.Success;
        }
    }
    //public class OfferDetailsModel
    //{
    //    public int OfferId { get; set; }
    //    public string ItemNo { get; set; }
    //    public string ItemShortName { get; set; }
    //    public decimal ItemCurrentPrice { get; set; }
    //    public decimal ItemOfferPrice { get; set; }
    //    public decimal ItemMceCost { get; set; }
    //    public decimal ItemCompanyCost { get; set; }
    //    public int ItemQuantity { get; set; }
    //    public decimal TotalCompanyCost { get; set; }
    //    public decimal TotalMceCost { get; set; }
    //}
    public class OfferDetailsModel
    {
        public int BranchCode { get; set; }
        public string MarketName { get; set; }
        public int OfferId { get; set; }
        public string OfferDesc { get; set; }
        public string ItemNo { get; set; }
        public string ItemShortName { get; set; }
        public decimal ItemCurrentPrice { get; set; }
        public decimal ItemOfferPrice { get; set; }
        public int CompanyCode { get; set; }
        public string CompanyName { get; set; }
        public int ItemQuantity { get; set; }
        public decimal TotalProfit { get; set; }
        public decimal TotalCompanyCost { get; set; }
        public decimal TotalMceCost { get; set; }
        public DateTime OfferStartDate { get; set; }
        public DateTime OfferEndDate { get; set; }
        public DateTime FirstSaleDate { get; set; }
        public DateTime LastSaleDate { get; set; }

        // خصائص محسوبة للتوافق مع الصفحة الحالية
        public decimal ItemMceCost => TotalMceCost / (ItemQuantity > 0 ? ItemQuantity : 1);
        public decimal ItemCompanyCost => TotalCompanyCost / (ItemQuantity > 0 ? ItemQuantity : 1);
    }
}
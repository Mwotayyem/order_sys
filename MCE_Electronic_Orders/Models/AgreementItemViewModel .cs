namespace MCE_Electronic_Orders.Models
{
    public class AgreementItemViewModel
    {
        public string ItemCode { get; set; }
        public string Barcode { get; set; }
        public string FullName { get; set; }
        public decimal SalesPrice { get; set; }
        public decimal CostPrice { get; set; }
        public string Country { get; set; }
        public string VolumeUnit { get; set; }
        public string VolumeCapacity { get; set; }
        public string BrandName { get; set; }
    }
}

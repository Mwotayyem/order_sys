using System;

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
        public string AgrmntNo { get; set; }
        public Int64 AgrmntCompCode { get; set; }
        public long CompanyCode { get; set; }
        public string CompanyName { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public DateTime? AgrmntStartDate { get; set; }
        public DateTime? AgrmntEndDate { get; set; }
        public DateTime? LastTransactionDate { get; set; }
        public DateTime? LastSaleDate { get; set; }
        public bool HasImage { get; set; } = false;


    }
}

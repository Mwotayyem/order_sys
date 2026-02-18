using System;

namespace MCE_Electronic_Orders.Models
{
    public class ItemDiagnosticViewModel
    {
        public string ItemCode { get; set; }
        public bool IsExistInSystem { get; set; }
        public bool IsLinkedToSupplier { get; set; }
        public bool HasValidAgreement { get; set; }
        public bool IsLinkedToMarket { get; set; }
        public bool IsValidInMoh { get; set; }
        public bool HasStockInStore { get; set; }
        public bool IsStopped { get; set; }
    }
}

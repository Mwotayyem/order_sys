using System.Collections.Generic;
using MCE_Electronic_Orders.Controllers;

namespace MCE_Electronic_Orders.Models
{
    public class ItemsInquiryViewModel
    {
        public int? SelectedSupplierId { get; set; }
        public string SelectedStoreNo { get; set; }
        public string SelectedMarketNo { get; set; }

        public List<SupplierLookupViewModel> Suppliers { get; set; }
        public List<StoreLookupViewModel> Stores { get; set; }
        public List<MarketViewModel> Markets { get; set; }

        public List<ItemInquiryResultViewModel> Items { get; set; }

        public ItemsInquiryViewModel()
        {
            Suppliers = new List<SupplierLookupViewModel>();
            Stores = new List<StoreLookupViewModel>();
            Markets = new List<MarketViewModel>();
            Items = new List<ItemInquiryResultViewModel>();
        }
    }
}

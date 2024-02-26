using MCE_Electronic_Orders.Models;
using System.Collections.Generic;

namespace MCE_Electronic_Orders.ViewModels
{
    public class EnquiryViewModel
    {
        public ItemMarketSelect ItemMarketSelectData { get; set; }
        public senter SenterData { get; set; }

        public IEnumerable<senter> item_Collection4 { get; set; }
    }
}

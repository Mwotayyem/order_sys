using System.Collections.Generic;

namespace MCE_Electronic_Orders.Models.QOH
{
    public class QOHDetailsViewModel
    {
        public QOHMasterViewModel Master { get; set; }
        public List<QOHItemViewModel> Items { get; set; }
    }
}

using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace MCE_Electronic_Orders.Models.QOH
{
    public class QOHMasterIndexViewModel
    {
        [Display(Name = "السنة")]
        public int? Year { get; set; }

        [Display(Name = "رقم الحصر")]
        public int? QohNo { get; set; }

        public List<QOHMasterViewModel> QOHMasters { get; set; }

        public string Message { get; set; }
        public bool IsSuccess { get; set; }
    }
}

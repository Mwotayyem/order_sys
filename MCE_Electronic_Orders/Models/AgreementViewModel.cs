using static ItemsController;
using System.Collections.Generic;
using System;

namespace MCE_Electronic_Orders.Models
{
    public class AgreementViewModel
    {
        public string AgreementNo { get; set; }
        public long CompanyCode { get; set; }
        public string CompanyName { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public List<AgreementItemViewModel> Items { get; set; } = new List<AgreementItemViewModel>();
    }

}

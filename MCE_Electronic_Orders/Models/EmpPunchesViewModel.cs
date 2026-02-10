using System;
using System.Collections.Generic;

namespace MCE_Electronic_Orders.Models
{
    public class EmpPunchViewModel
    {
        public string EmpCode { get; set; }
        public string EmpName { get; set; }
        public string SccNo { get; set; }
        public DateTime? WorkDay { get; set; }
        public DateTime? EnterTime { get; set; }
        public DateTime? OutTime { get; set; }
        public decimal WorkHours { get; set; }
        public string TerminalAlias { get; set; }
        public string Note { get; set; }
    }

    public class EmpPunchesSearchModel
    {
        public string FromDate { get; set; }
        public string ToDate { get; set; }
    }
}

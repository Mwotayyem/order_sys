using System;
using System.Collections.Generic;

namespace MCE_Electronic_Orders.Models.QOH
{
    public class DistributionAnalysisViewModel
    {
        public int? QohNo { get; set; }
        public int Year { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }

        // Generic result set — holds whatever columns/rows the procedure returns.
        public List<string> Columns { get; set; } = new List<string>();
        public List<List<string>> Rows { get; set; } = new List<List<string>>();
    }

    public class DistributionAnalysisItem
    {
        public string ItemCode { get; set; }
        public string ItemName { get; set; }
        public decimal Net { get; set; } // الموجود (صافي)
        public decimal AveragePrice { get; set; } // متوسط السعر
        public decimal Disbursed { get; set; } // صرف
        public decimal Returned { get; set; } // مرتجع
        public decimal AutoRollForwardTo { get; set; } // تدوير إلية
        public decimal AutoRollForwardFrom { get; set; } // تدوير منه
        public string ProposedDistribution { get; set; } // التوزيعة المقترحة
    }
}

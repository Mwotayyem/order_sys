using System;

namespace MCE_Electronic_Orders.Models
{
    public class ItemAgreement
    {
        public int AggAgrmntNo { get; set; }
        public string AggItemNo { get; set; }
        public DateTime AggStDate { get; set; }
        public DateTime AggEnDate { get; set; }
        public string AggStatus { get; set; }
        public string CompanyName { get; set; }
        public int AggComCode { get; set; }
        public string AmanatStatus { get; set; }
        public string AgrServicesStatus { get; set; }


    }
}

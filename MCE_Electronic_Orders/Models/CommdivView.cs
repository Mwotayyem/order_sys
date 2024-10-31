using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;

#nullable disable

namespace MCE_Electronic_Orders.Models
{
    public partial class CommdivView
    {
        public string AgrmntNo { get; set; }
        public string AggSbstr { get; set; }
        public Int64 AgrmntCompCode { get; set; }
        public decimal? AgrmntTypeCode { get; set; }
        public DateTime? AgrmntStartDate { get; set; }
        public DateTime? AgrmntEndDate { get; set; }
        public string AgrmntReciveType { get; set; }
        public string AgrmntNote { get; set; }
        public decimal AggStatus { get; set; }
        public decimal? AgrmntTarget { get; set; }
        public decimal? AgrmntProfitRatio { get; set; }
        public decimal ItmesStatus { get; set; }
        public decimal? ItemPurcahsePrice { get; set; }
        public decimal? ItemSalesPrice { get; set; }
        public string CompName { get; set; }
        public decimal? CompStatus { get; set; }
        public DateTime? CompStartDate { get; set; }
        public string Barcode { get; set; }
        public string ItemCode { get; set; }
        public string FullName { get; set; }
        [NotMapped]
        public string StoreNo { get; set; }
        public decimal? COST_PRICE { get; set; }
        public string Country { get; set; }
        public string VolumeUnit { get; set; }
        public string VolumeCapicity { get; set; }
        public string BrandName { get; set; }
    
        internal static IEnumerable<CommdivView> ToList()
        {
            throw new NotImplementedException();
        }
    }
}

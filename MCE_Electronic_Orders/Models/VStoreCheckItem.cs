using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

#nullable disable

namespace MCE_Electronic_Orders.Models
{
    public partial class VStoreCheckItem
    {
        public decimal CapturenoH { get; set; }
        public string Description { get; set; }
        public decimal? Compno { get; set; }
        public string Compname { get; set; }
        public decimal? Aggno { get; set; }
        public DateTime? Enterdate { get; set; }
        public decimal? Status { get; set; }
        public string Createduser { get; set; }
        public DateTime? Strdate { get; set; }
        public DateTime? Enddate { get; set; }
        public DateTime? ResultBookDate { get; set; }
        public string BooknoH { get; set; }
        public DateTime? Bookdate { get; set; }
        public decimal? Flag { get; set; }
        public decimal? SeqD { get; set; }
        public string Itemno { get; set; }
        public decimal? Itemqty { get; set; }
        public string ResultD { get; set; }
        public string Note { get; set; }
        public string BooknoD { get; set; }
        public decimal? CapturenoD { get; set; }
        public string Barcode { get; set; }
        public decimal? CostPrice { get; set; }
        public decimal? TestResult { get; set; }
        public string ResultBookno { get; set; }
        public string ResultNote { get; set; }
        public string BatchNoH { get; set; }
        public decimal? SeqRd { get; set; }
        public decimal? CaptureNoRd { get; set; }
        public decimal? SeqDtlRd { get; set; }
        public string BatchNoD { get; set; }
        public decimal? ReceivedQty { get; set; }
        public DateTime? StartDateRd { get; set; }
        public DateTime? EndDateRd { get; set; }
        public DateTime? ResultDaterd { get; set; }
        public string ResultRd { get; set; }
        public decimal? StoreId { get; set; }
        public string CreatedUserRd { get; set; }
        public DateTime? CaretedDateRd { get; set; }
        public decimal? UpdateQtyFlag { get; set; }
        public decimal? SeqCd { get; set; }
        public decimal? CaptureNoCd { get; set; }
        public decimal? SeqDtlCd { get; set; }
        public string BatchNoCd { get; set; }
        public decimal? CheckQty { get; set; }
        public DateTime? StartDateCd { get; set; }
        public DateTime? EndDateCd { get; set; }
        public string StartDateCdFormatted
        {
            get => StartDateCd.HasValue ? StartDateCd.Value.ToString("yyyy-MM-dd") : "غير محدد";
        }

        public string EndDateCdFormatted
        {
            get => EndDateCd.HasValue ? EndDateCd.Value.ToString("yyyy-MM-dd") : "غير محدد";
        }
        public DateTime? ResultDateCd { get; set; }
        public string CreatedUserCd { get; set; }
        public DateTime? CaretedDateCd { get; set; }
        public string ProvenanceCountry { get; set; }
        public string AgrmntNo { get; set; }
        public string AggSbstr { get; set; }
        public decimal AgrmntCompCode { get; set; }
        public decimal? AgrmntTypeCode { get; set; }
        [DisplayFormat(ApplyFormatInEditMode = true, DataFormatString = "{0:dd/MM/yyyy}")]

        public DateTime? AgrmntStartDate { get; set; }
        [DisplayFormat(ApplyFormatInEditMode = true, DataFormatString = "{0:dd/MM/yyyy}")]
        public DateTime? AgrmntEndDate { get; set; }
        public string AgrmntReciveType { get; set; }
        public string AgrmntNote { get; set; }
        public decimal AggStatus { get; set; }
        public decimal? AgrmntTarget { get; set; }
        public decimal? AgrmntProfitRatio { get; set; }
        public decimal ItmesStatus { get; set; }
        public decimal? ItemPurcahsePrice { get; set; }
        public decimal? ItemSalesPrice { get; set; }
        public string CompName1 { get; set; }
        public decimal? CompStatus { get; set; }
        public DateTime? CompStartDate { get; set; }
        public string BarcodeV { get; set; }
        public string ItemCode { get; set; }
        public string FullName { get; set; }
        public string Country { get; set; }
        public string VolumeUnit { get; set; }
        public string BrandName { get; set; }
        public decimal VolumeCapicity { get; set; }
        public decimal? CostPriceV { get; set; }
        public string CheckNotes { get; set; }

        [NotMapped] // ← أضف هذا السطر
        public CommdivView CommdivData { get; set; }
        public IEnumerable<VStoreCheckItem> View_Collection { get; set; }
    }
}

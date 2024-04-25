using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;

namespace MCE_Electronic_Orders.Models
{
    public class Mix_item_price
    {
        public Mix_item_price()
        {
        }
        public string ItemCode { get; set; }
        public string ItemBarcode { get; set; }
        public decimal ItemPriceType { get; set; }
        public decimal? ItemPurcahseTax { get; set; }
        public decimal? ItemSaleTax { get; set; }
        public decimal? ItemProfitPrcnt { get; set; }
        public decimal? ItemSalePrice { get; set; }
        public decimal? Status { get; set; }
        public decimal? ITEMNEWPRICE { get; set; }
        public decimal? ITEMPRICESTATUS { get; set; }
        public string MceProfitMethod { get; set; }
        [NotMapped]
        public IEnumerable<CommdivView> CommdivViews { get; set; }
        //[NotMapped]
        public IEnumerable<ItemPrice> Item_Price { get; set; }
    }
}




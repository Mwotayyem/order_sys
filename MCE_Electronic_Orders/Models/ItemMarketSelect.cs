using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Data.Entity;
using System.Linq;
using System.Threading.Tasks;

namespace MCE_Electronic_Orders.Models
{
    public class ItemMarketSelect
    {

        public decimal MarketId { get; set; }
        public string ItemsId { get; set; }

        public IEnumerable<OrdersMarket> Market_Collection { get; set; }
        public List<ItemsMarket> ItemsMarket { get; set; } = new List<ItemsMarket>();
        public IEnumerable<ItemsMarket> ElD_HDmarket { get; set; }
        public IEnumerable<ItemsMarket> item_Collection { get; set; }
        public IEnumerable<senter> item_Collection2 { get; set; }
        public IEnumerable<senter> item_Collection3 { get; set; }
        public IEnumerable<senter> item_Collection4 { get; set; }
        public virtual DbSet<CommdivView> CommdivViews { get; set; }
        public virtual DbSet<ElDstpOrderDtl> ElDstpOrderDtls { get; set; }
        public virtual DbSet<ElDstpOrderHd> ElDstpOrderHds { get; set; }
        public virtual DbSet<MarketBranchDtl> MarketBranchDtls { get; set; }
        public virtual DbSet<MarketBranchHd> MarketBranchHds { get; set; }
        public virtual DbSet<OrdarsSerial> OrdarsSerials { get; set; }
        public virtual DbSet<OrdersVoucherDetail> OrdersVoucherDetails { get; set; }
        public virtual DbSet<OrdersVoucherMaster> OrdersVoucherMasters { get; set; }
        public virtual DbSet<OrdersMarket> OrdersMarkets { get; set; }
        public virtual DbSet<OrdersStoreDtl> OrdersStoreDtls { get; set; }
        public virtual DbSet<OrdersStorsHd> OrdersStorsHds { get; set; }
        public virtual DbSet<MceStore> MceStores { get; set; }
        public virtual DbSet<ItemPrice> ItemPrices { get; set; }
        public virtual DbSet<ItemsTotalTransaction> ItemsTotalTransactions { get; set; }
        public virtual DbSet<StoreViewM> StoreViewMs { get; set; }
        public virtual DbSet<OrdersLookupTable> OrdersLookupTables { get; set; }
        public virtual DbSet<StoreCheckItemsDtl> StoreCheckItemsDtls { get; set; }
        public virtual DbSet<StoreCheckItemsHd> StoreCheckItemsHds { get; set; }
        public virtual DbSet<StoreCheckItemsReceivedDtl> StoreCheckItemsReceivedDtls { get; set; }
        public virtual DbSet<ItemImage> ItemImages { get; set; }
        public virtual DbSet<VStoreCheckItem> VStoreCheckItems { get; set; }
        public virtual DbSet<Item> Items { get; set; }
        public virtual DbSet<ItemBrandCode> ItemBrandCodes { get; set; }
        public virtual DbSet<ItemGroup1> ItemGroup1s { get; set; }
        public virtual DbSet<ItemGroup2> ItemGroup2s { get; set; }
        public virtual DbSet<ItemGroup3> ItemGroup3s { get; set; }
        public virtual DbSet<ItemVolumeCode> ItemVolumeCodes { get; set; }
        public virtual DbSet<ItemPackCode> ItemPackCodes { get; set; }
        public virtual DbSet<ItemFlavorCode> ItemFlavorCodes { get; set; }
        public virtual DbSet<ItemCountryCode> ItemCountryCodes { get; set; }
        public virtual DbSet<ItemCat> ItemCats { get; set; }
        public virtual DbSet<ItemSubGroupCode> ItemSubGroupCodes { get; set; }
        public virtual DbSet<ItemMainGroupCode> ItemMainGroupCodes { get; set; }
        public virtual DbSet<ItemMeasurementCode> ItemMeasurementCodes { get; set; }
        public virtual DbSet<ItemPic> ItemPics { get; set; }
        public virtual DbSet<ItemsMarket> ItemsMarkets { get; set; }
        public virtual DbSet<ItemBarcode> ItemBarcodes { get; set; }
        public IEnumerable<ElDstpOrderHd> ElD_HD_Collection { get; set; }
        public virtual DbSet<StoreCheckItemsCheckDtl> StoreCheckItemsCheckDtls { get; set; }
      
       


    }
}

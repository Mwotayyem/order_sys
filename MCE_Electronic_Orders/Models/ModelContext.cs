using System;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using static MCE_Electronic_Orders.Controllers.MarketBranchHdsController;

#nullable disable

namespace MCE_Electronic_Orders.Models
{
    public partial class ModelContext : DbContext
    {
        public ModelContext()
        {
        }

        public ModelContext(DbContextOptions<ModelContext> options)
            : base(options)
        {
        }
        public virtual DbSet<MarketCode> MarketCodes { get; set; }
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
        public virtual DbSet<StoreRecycling> StoreRecyclings { get; set; }
        public virtual DbSet<StoreCheckItemsCheckDtl> StoreCheckItemsCheckDtls { get; set; }
        public virtual DbSet<VSelectstore> VSelectstores { get; set; }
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
        public virtual DbSet<Offer> Offers { get; set; }
        public virtual DbSet<OfferItem> OfferItems { get; set; }
        public virtual DbSet<OfferMarket> OfferMarkets { get; set; }
        public virtual DbSet<MepsDetail> MepsDetails { get; set; }
        public virtual DbSet<MepsMaster> MepsMasters { get; set; }
        public DbSet<MCECARDSWAP> MCECARDSWAP { get; set; }


        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
            {
#warning To protect potentially sensitive information in your connection string, you should move it out of source code. You can avoid scaffolding the connection string by using the Name= syntax to read it from configuration - see https://go.microsoft.com/fwlink/?linkid=2131148. For more guidance on storing connection strings, see http://go.microsoft.com/fwlink/?LinkId=723263.
                optionsBuilder.UseOracle("Data Source=(DESCRIPTION=(ADDRESS=(PROTOCOL=TCP)(HOST=192.168.30.15)(PORT=1521))(CONNECT_DATA=(SERVICE_NAME=mce)));Persist Security Info=True;User Id=COMMDIV;Password=COMMDIVPASS;");
            }
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.HasDefaultSchema("COMMDIV");
            modelBuilder.Entity<StoreRecycling>(entity =>
            {
                entity.HasKey(e => new { e.ItemCode, e.StoredFrom, e.TransDate })
                   .HasName("STORE_RECYCLING_PK");
               

                entity.ToTable("STORE_RECYCLING");

                entity.Property(e => e.ItemCode)
                    .HasColumnType("NUMBER")
                    .HasColumnName("ITEM_CODE");

                entity.Property(e => e.ItemParcode)
                    .HasMaxLength(200)
                    .IsUnicode(false)
                    .HasColumnName("ITEM_PARCODE");

                entity.Property(e => e.ItemQty)
                    .HasColumnType("NUMBER")
                    .HasColumnName("ITEM_QTY");

                entity.Property(e => e.StoredFrom)
                    .HasColumnType("NUMBER")
                    .HasColumnName("STORED_FROM");

                entity.Property(e => e.StoredTo)
                    .HasColumnType("NUMBER")
                    .HasColumnName("STORED_TO");

                entity.Property(e => e.TransDate)
                    .HasColumnType("DATE")
                    .ValueGeneratedOnAdd()
                    .HasColumnName("TRANS_DATE");


                entity.Property(e => e.TransDate)
                    .HasColumnType("DATE")
                    .HasColumnName("TRANS_DATE")
                    .HasDefaultValueSql("sysdate\n");

                entity.Property(e => e.TransStatues)
                    .HasColumnType("NUMBER")
                    .HasColumnName("TRANS_STATUES");
            });

            modelBuilder.Entity<MCECARDSWAP>(entity =>
            {
                entity.ToTable("MCECARDSWAP");

                entity.HasKey(e => e.ID);

                entity.Property(e => e.ID)
                      .HasColumnName("ID")
                      .ValueGeneratedOnAdd(); // ⭐ هذا هو السطر الأساسي لتفعيل التوليد من الـ Trigger

                entity.Property(e => e.CARDSEQUENCE)
                      .HasColumnName("CARDSEQUENCE");
            });


            base.OnModelCreating(modelBuilder);
            modelBuilder.Entity<VSelectstore>(entity =>
            {
                entity.HasNoKey();

                entity.ToView("V_SELECTSTORE");

                entity.Property(e => e.ItemNo)
                    .HasMaxLength(500)
                    .IsUnicode(false)
                    .HasColumnName("ITEM_NO");

                entity.Property(e => e.StoreDesc)
                    .HasMaxLength(250)
                    .IsUnicode(false)
                    .HasColumnName("STORE_DESC");

                entity.Property(e => e.StoreNo)
                    .HasColumnType("NUMBER")
                    .HasColumnName("STORE_NO");
            });
            modelBuilder.Entity<MepsDetail>(entity =>
            {
                entity.HasNoKey();

                entity.ToTable("MEPS_DETAILS");

                entity.Property(e => e.DeliveredDate)
                    .HasColumnType("DATE")
                    .HasColumnName("DELIVERED_DATE");

                entity.Property(e => e.DeliveredMarket)
                    .HasMaxLength(50)
                    .IsUnicode(false)
                    .HasColumnName("DELIVERED_MARKET");

                entity.Property(e => e.Flag)
                    .HasColumnType("NUMBER")
                    .HasColumnName("FLAG");

                entity.Property(e => e.FullPerso)
                    .HasMaxLength(250)
                    .IsUnicode(false)
                    .HasColumnName("FULL_PERSO");

                entity.Property(e => e.Id)
                    .HasColumnType("NUMBER")
                    .HasColumnName("ID");

                entity.Property(e => e.MarketId)
                    .HasColumnType("NUMBER")
                    .HasColumnName("MARKET_ID");

                entity.Property(e => e.NatNo)
                    .HasColumnType("NUMBER")
                    .HasColumnName("NAT_NO");

                entity.Property(e => e.NewMarket2)
                    .HasMaxLength(250)
                    .IsUnicode(false)
                    .HasColumnName("NEW_MARKET2");

                entity.Property(e => e.NewSerial)
                    .HasMaxLength(250)
                    .IsUnicode(false)
                    .HasColumnName("NEW_SERIAL");

                entity.Property(e => e.PatchDate)
                    .HasMaxLength(30)
                    .IsUnicode(false)
                    .HasColumnName("PATCH_DATE");

                entity.Property(e => e.Phone)
                    .HasColumnType("NUMBER")
                    .HasColumnName("PHONE");

                entity.Property(e => e.RefundDate)
                    .HasColumnType("DATE")
                    .HasColumnName("REFUND_DATE");

                entity.Property(e => e.UserName)
                    .HasMaxLength(50)
                    .IsUnicode(false)
                    .HasColumnName("USER_NAME");
            });

            modelBuilder.Entity<MepsMaster>(entity =>
            {
                entity.HasNoKey();

                entity.ToTable("MEPS_MASTER");

                entity.Property(e => e.FullName)
                    .HasMaxLength(90)
                    .HasColumnName("FULL_NAME");

                entity.Property(e => e.Id)
                    .HasColumnType("NUMBER")
                    .HasColumnName("ID");

                entity.Property(e => e.NatNo)
                    .HasColumnType("NUMBER")
                    .HasColumnName("NAT_NO");
            });

            modelBuilder.Entity<ItemBarcode>(entity =>
            {
                entity.HasKey(e => new { e.ItemCode, e.Barcode })
                    .HasName("ITEM_BARCODE_PK");

                entity.ToTable("ITEM_BARCODE");

                entity.HasIndex(e => e.Barcode, "ITEM_BARCODE_UNIQUE")
                    .IsUnique();

                entity.HasIndex(e => e.ItemCode, "ITEM_CODE_UNIQUE")
                    .IsUnique();

                entity.Property(e => e.ItemCode)
                    .HasMaxLength(30)
                    .IsUnicode(false)
                    .ValueGeneratedOnAdd()
                    .HasColumnName("ITEM_CODE");

                entity.Property(e => e.Barcode)
                    .HasMaxLength(13)
                    .IsUnicode(false)
                    .ValueGeneratedOnAdd()
                    .HasColumnName("BARCODE");

                entity.Property(e => e.BarcodeType)
                    .HasColumnType("NUMBER")
                    .HasColumnName("BARCODE_TYPE");

                entity.Property(e => e.Status)
                    .HasColumnType("NUMBER")
                    .ValueGeneratedOnAdd()
                    .HasColumnName("STATUS");
            });

            modelBuilder.Entity<MarketCode>(entity =>
            {
                entity.HasKey(e => e.CCode)
                    .HasName("SYS_C0013509");

                entity.ToTable("MARKET_CODES");

                entity.Property(e => e.CCode)
                    .HasColumnType("NUMBER")
                    .HasColumnName("C_CODE");

                entity.Property(e => e.CDesc)
                    .HasMaxLength(500)
                    .IsUnicode(false)
                    .HasColumnName("C_DESC");

                entity.Property(e => e.CMarketInStore)
                    .HasColumnType("NUMBER")
                    .HasColumnName("C_MARKET_IN_STORE");

                entity.Property(e => e.CValue)
                    .HasColumnType("NUMBER")
                    .HasColumnName("C_VALUE");

                entity.Property(e => e.Status)
                    .HasColumnType("NUMBER")
                    .HasColumnName("STATUS");
            });




            modelBuilder.Entity<ItemsMarket>(entity =>
            {
                entity.HasKey(e => new { e.Ag_no, e.MarketId })
                    .HasName("ITEMS_MARKET_PK");

                entity.ToTable("ITEMS_MARKET");

                entity.Property(e => e.Ag_no)
                    .HasMaxLength(30)
                    .IsUnicode(false)
                    .HasColumnName("AGR_NO");

                entity.Property(e => e.MarketId)
                    .HasColumnType("NUMBER")
                    .HasColumnName("MARKET_ID");
            });

            modelBuilder.Entity<Offer>(entity =>
            {
                entity.HasKey(e => new { e.OfferNo, e.OfferYear })
                    .HasName("OFFERS_PK");

                entity.ToTable("OFFERS");

                entity.HasIndex(e => new { e.OfferNo, e.OfferYear }, "OFFERS_PK")
                    .IsUnique();

                entity.HasIndex(e => e.OfferCode, "OFFER_CODE_IDX");

                entity.HasIndex(e => e.OfferYear, "OFFER_YEAR_IDX");

                entity.Property(e => e.OfferNo)
                    .HasColumnType("NUMBER")
                    .ValueGeneratedOnAdd()
                    .HasColumnName("OFFER_NO");

                entity.Property(e => e.OfferYear)
                    .HasColumnType("NUMBER")
                    .ValueGeneratedOnAdd()
                    .HasColumnName("OFFER_YEAR")
                    .HasDefaultValueSql("TO_NUMBER(TO_CHAR(SYSDATE,'YYYY'))");

                entity.Property(e => e.CancelReason)
                    .HasMaxLength(500)
                    .IsUnicode(false)
                    .ValueGeneratedOnAdd()
                    .HasColumnName("CANCEL_REASON");

                entity.Property(e => e.EndNow)
                    .HasColumnType("NUMBER")
                    .HasColumnName("END_NOW");

                entity.Property(e => e.ExtendReason)
                    .HasMaxLength(500)
                    .IsUnicode(false)
                    .ValueGeneratedOnAdd()
                    .HasColumnName("EXTEND_REASON");

                entity.Property(e => e.OfferCode)
                    .HasColumnType("NUMBER")
                    .ValueGeneratedOnAdd()
                    .HasColumnName("OFFER_CODE");

                entity.Property(e => e.OfferCompany)
                    .HasColumnType("NUMBER")
                    .ValueGeneratedOnAdd()
                    .HasColumnName("OFFER_COMPANY");

                entity.Property(e => e.OfferDesc)
                    .HasMaxLength(500)
                    .IsUnicode(false)
                    .ValueGeneratedOnAdd()
                    .HasColumnName("OFFER_DESC");

                entity.Property(e => e.OfferEndDate)
                    .HasColumnType("DATE")
                    .ValueGeneratedOnAdd()
                    .HasColumnName("OFFER_END_DATE");

                entity.Property(e => e.OfferSpecialNote)
                    .HasColumnType("NUMBER")
                    .ValueGeneratedOnAdd()
                    .HasColumnName("OFFER_SPECIAL_NOTE");

                entity.Property(e => e.OfferStartDate)
                    .HasColumnType("DATE")
                    .ValueGeneratedOnAdd()
                    .HasColumnName("OFFER_START_DATE");

                entity.Property(e => e.PrintDate)
                    .HasColumnType("DATE")
                    .ValueGeneratedOnAdd()
                    .HasColumnName("PRINT_DATE");

                entity.Property(e => e.Status)
                    .HasColumnType("NUMBER")
                    .ValueGeneratedOnAdd()
                    .HasColumnName("STATUS");
            });

            modelBuilder.Entity<OfferItem>(entity =>
            {
                entity.HasKey(e => new { e.AgrmntNo, e.ItemCode, e.ItemBarcode, e.OfferNo, e.OfferYear })
                    .HasName("OFFER_ITEMS_NEW_PK");

                entity.ToTable("OFFER_ITEMS");

                entity.HasIndex(e => new { e.ItemCode, e.Status }, "IDX01");

                entity.HasIndex(e => new { e.Status, e.ItemCode, e.OfferNo, e.OfferYear }, "IDX02");

                entity.HasIndex(e => e.ItemCode, "IDX_03");

                entity.HasIndex(e => e.ItemCompanyCost, "IDX_COMP");

                entity.HasIndex(e => e.ItemMceCost, "IDX_MCE");

                entity.HasIndex(e => e.OfferYear, "IDX_YEAR");

                entity.HasIndex(e => new { e.AgrmntNo, e.ItemCode, e.ItemBarcode, e.OfferNo, e.OfferYear }, "OFFER_ITEMS_NEW_PK")
                    .IsUnique();

                entity.Property(e => e.AgrmntNo)
                    .HasMaxLength(500)
                    .IsUnicode(false)
                    .HasColumnName("AGRMNT_NO");

                entity.Property(e => e.ItemCode)
                    .HasMaxLength(30)
                    .IsUnicode(false)
                    .ValueGeneratedOnAdd()
                    .HasColumnName("ITEM_CODE");

                entity.Property(e => e.ItemBarcode)
                    .HasMaxLength(13)
                    .IsUnicode(false)
                    .HasColumnName("ITEM_BARCODE");

                entity.Property(e => e.OfferNo)
                    .HasColumnType("NUMBER")
                    .ValueGeneratedOnAdd()
                    .HasColumnName("OFFER_NO");

                entity.Property(e => e.OfferYear)
                    .HasColumnType("NUMBER")
                    .ValueGeneratedOnAdd()
                    .HasColumnName("OFFER_YEAR")
                    .HasDefaultValueSql("TO_NUMBER(TO_CHAR(SYSDATE,'YYYY'))");

                entity.Property(e => e.ItemCompanyCost)
                    .HasColumnType("NUMBER")
                    .HasColumnName("ITEM_COMPANY_COST");

                entity.Property(e => e.ItemCurrPrice)
                    .HasColumnType("NUMBER")
                    .HasColumnName("ITEM_CURR_PRICE");

                entity.Property(e => e.ItemMceCost)
                    .HasColumnType("NUMBER")
                    .HasColumnName("ITEM_MCE_COST");

                entity.Property(e => e.ItemOfferPrice)
                    .HasColumnType("NUMBER")
                    .HasColumnName("ITEM_OFFER_PRICE");

                entity.Property(e => e.OfferFreeItems)
                    .HasMaxLength(30)
                    .IsUnicode(false)
                    .HasColumnName("OFFER_FREE_ITEMS");

                entity.Property(e => e.OfferFreePrice)
                    .HasColumnType("NUMBER")
                    .HasColumnName("OFFER_FREE_PRICE");

                entity.Property(e => e.OfferFreeQty)
                    .HasColumnType("NUMBER")
                    .HasColumnName("OFFER_FREE_QTY");

                entity.Property(e => e.OfferQty)
                    .HasColumnType("NUMBER")
                    .HasColumnName("OFFER_QTY");

                entity.Property(e => e.OfferType)
                    .HasColumnType("NUMBER")
                    .HasColumnName("OFFER_TYPE");

                entity.Property(e => e.Status)
                    .HasColumnType("NUMBER")
                    .HasColumnName("STATUS");

                entity.HasOne(d => d.Offer)
                    .WithMany(p => p.OfferItems)
                    .HasForeignKey(d => new { d.OfferNo, d.OfferYear })
                    .OnDelete(DeleteBehavior.ClientSetNull)
                    .HasConstraintName("OFFER_ITEMS_R01");
            });

            modelBuilder.Entity<OfferMarket>(entity =>
            {
                entity.HasKey(e => new { e.OfferNo, e.MarketNo, e.OfferYear })
                    .HasName("OFFER_MARKETS_PK");

                entity.ToTable("OFFER_MARKETS");

                entity.HasIndex(e => new { e.Status, e.MarketNo, e.OfferNo, e.OfferYear }, "IDX03");

                entity.HasIndex(e => e.MarketNo, "IDX_MARKET");

                entity.HasIndex(e => e.OfferNo, "IDX_OFFER");

                entity.HasIndex(e => e.OfferYear, "IDX_OFF_YEAR");

                entity.HasIndex(e => new { e.OfferNo, e.MarketNo, e.OfferYear }, "OFFER_MARKETS_PK")
                    .IsUnique();

                entity.Property(e => e.OfferNo)
                    .HasColumnType("NUMBER")
                    .ValueGeneratedOnAdd()
                    .HasColumnName("OFFER_NO");

                entity.Property(e => e.MarketNo)
                    .HasColumnType("NUMBER")
                    .ValueGeneratedOnAdd()
                    .HasColumnName("MARKET_NO");

                entity.Property(e => e.OfferYear)
                    .HasColumnType("NUMBER")
                    .ValueGeneratedOnAdd()
                    .HasColumnName("OFFER_YEAR")
                    .HasDefaultValueSql("TO_NUMBER(TO_CHAR(SYSDATE,'YYYY'))");

                entity.Property(e => e.Status)
                    .HasColumnType("NUMBER")
                    .ValueGeneratedOnAdd()
                    .HasColumnName("STATUS");

                entity.HasOne(d => d.Offer)
                    .WithMany(p => p.OfferMarkets)
                    .HasForeignKey(d => new { d.OfferNo, d.OfferYear })
                    .OnDelete(DeleteBehavior.ClientSetNull)
                    .HasConstraintName("OFFER_MARKETS_R01");
            });




            modelBuilder.Entity<ItemSubGroupCode>(entity =>
            {
                entity.HasKey(e => e.CCode)
                    .HasName("SYS_C0013489");

                entity.ToTable("ITEM_SUB_GROUP_CODES");

                entity.Property(e => e.CCode)
                    .HasColumnType("NUMBER")
                    .HasColumnName("C_CODE");

                entity.Property(e => e.CDesc)
                    .HasMaxLength(500)
                    .IsUnicode(false)
                    .HasColumnName("C_DESC");

                entity.Property(e => e.CMainGroup)
                    .HasColumnType("NUMBER")
                    .HasColumnName("C_MAIN_GROUP");

                entity.Property(e => e.CValue)
                    .HasMaxLength(5)
                    .IsUnicode(false)
                    .HasColumnName("C_VALUE");

                entity.Property(e => e.Status)
                    .HasColumnType("NUMBER")
                    .HasColumnName("STATUS");
            });



            modelBuilder.Entity<ItemCat>(entity =>
            {
                entity.HasNoKey();

                entity.ToTable("ITEM_CATS");

                entity.Property(e => e.CatArDesc)
                    .HasMaxLength(200)
                    .IsUnicode(false)
                    .HasColumnName("CAT_AR_DESC");

                entity.Property(e => e.CatEnDesc)
                    .HasMaxLength(200)
                    .IsUnicode(false)
                    .HasColumnName("CAT_EN_DESC");

                entity.Property(e => e.CatId)
                    .HasMaxLength(30)
                    .IsUnicode(false)
                    .HasColumnName("CAT_ID");

                entity.Property(e => e.SubCatArDesc)
                    .HasMaxLength(200)
                    .IsUnicode(false)
                    .HasColumnName("SUB_CAT_AR_DESC");

                entity.Property(e => e.SubCatEnDesc)
                    .HasMaxLength(200)
                    .IsUnicode(false)
                    .HasColumnName("SUB_CAT_EN_DESC");

                entity.Property(e => e.SubCatId)
                    .HasMaxLength(30)
                    .IsUnicode(false)
                    .HasColumnName("SUB_CAT_ID");
            });






            modelBuilder.Entity<ItemCountryCode>(entity =>
            {
                entity.HasKey(e => e.CCode)
                    .HasName("COUNTRY_ITEM_CODES");

                entity.ToTable("ITEM_COUNTRY_CODES");

                entity.Property(e => e.CCode)
                    .HasColumnType("NUMBER")
                    .HasColumnName("C_CODE");

                entity.Property(e => e.CDesc)
                    .HasMaxLength(500)
                    .IsUnicode(false)
                    .HasColumnName("C_DESC");

                entity.Property(e => e.CValue)
                    .HasColumnType("NUMBER")
                    .HasColumnName("C_VALUE");

                entity.Property(e => e.Status)
                    .HasColumnType("NUMBER")
                    .HasColumnName("STATUS");
            });





            modelBuilder.Entity<ItemFlavorCode>(entity =>
            {
                entity.HasKey(e => e.CCode)
                    .HasName("SYS_C0013493");

                entity.ToTable("ITEM_FLAVOR_CODES");

                entity.Property(e => e.CCode)
                    .HasColumnType("NUMBER")
                    .HasColumnName("C_CODE");

                entity.Property(e => e.CDesc)
                    .HasMaxLength(500)
                    .IsUnicode(false)
                    .HasColumnName("C_DESC");

                entity.Property(e => e.CValue)
                    .HasColumnType("NUMBER")
                    .HasColumnName("C_VALUE");

                entity.Property(e => e.Status)
                    .HasColumnType("NUMBER")
                    .HasColumnName("STATUS");
            });

            modelBuilder.Entity<Item>(entity =>
            {
                entity.HasKey(e => e.ItemCode)
                    .HasName("SYS_C0013551");

                entity.ToTable("ITEMS");

                entity.HasIndex(e => e.ShortName, "IDX_0005");

                entity.Property(e => e.ItemCode)
                    .HasMaxLength(40)
                    .IsUnicode(false)
                    .ValueGeneratedOnAdd()
                    .HasColumnName("ITEM_CODE");

                entity.Property(e => e.AppItem)
                    .HasColumnType("NUMBER")
                    .HasColumnName("APP_ITEM")
                    .HasDefaultValueSql("0");

                entity.Property(e => e.BrandCode)
                    .HasColumnType("NUMBER")
                    .HasColumnName("BRAND_CODE");

                entity.Property(e => e.CheckInvest)
                    .HasColumnType("NUMBER")
                    .HasColumnName("CHECK_INVEST");

                entity.Property(e => e.CountryCode)
                    .HasColumnType("NUMBER")
                    .HasColumnName("COUNTRY_CODE");

                entity.Property(e => e.FalvorCode)
                    .HasColumnType("NUMBER")
                    .HasColumnName("FALVOR_CODE");

                entity.Property(e => e.FullName)
                    .HasMaxLength(500)
                    .IsUnicode(false)
                    .ValueGeneratedOnAdd()
                    .HasColumnName("FULL_NAME");

                entity.Property(e => e.Group1)
                    .HasColumnType("NUMBER")
                    .HasColumnName("GROUP_1");

                entity.Property(e => e.Group2)
                    .HasColumnType("NUMBER")
                    .HasColumnName("GROUP_2");

                entity.Property(e => e.Group3)
                    .HasColumnType("NUMBER")
                    .HasColumnName("GROUP_3");

                entity.Property(e => e.Img)
                    .HasColumnType("BLOB")
                    .HasColumnName("IMG");

                entity.Property(e => e.IssueUnit)
                    .HasColumnType("NUMBER")
                    .HasColumnName("ISSUE_UNIT");

                entity.Property(e => e.ItemDesce)
                    .HasMaxLength(500)
                    .IsUnicode(false)
                    .HasColumnName("ITEM_DESCE");

                entity.Property(e => e.ItemMaxSale)
                    .HasColumnType("NUMBER")
                    .ValueGeneratedOnAdd()
                    .HasColumnName("ITEM_MAX_SALE")
                    .HasDefaultValueSql("0");

                entity.Property(e => e.ItemSrlCode)
                    .HasColumnType("NUMBER")
                    .ValueGeneratedOnAdd()
                    .HasColumnName("ITEM_SRL_CODE");

                entity.Property(e => e.MainGroup)
                    .HasColumnType("NUMBER")
                    .ValueGeneratedOnAdd()
                    .HasColumnName("MAIN_GROUP");

                entity.Property(e => e.NewAppItem)
                    .HasColumnType("NUMBER")
                    .HasColumnName("NEW_APP_ITEM")
                    .HasDefaultValueSql("0");

                entity.Property(e => e.OfferCheck)
                    .HasColumnType("NUMBER")
                    .HasColumnName("OFFER_CHECK");

                entity.Property(e => e.PackCode)
                    .HasColumnType("NUMBER")
                    .ValueGeneratedOnAdd()
                    .HasColumnName("PACK_CODE");

                entity.Property(e => e.PurchaseUnit)
                    .HasColumnType("NUMBER")
                    .HasColumnName("PURCHASE_UNIT");

                entity.Property(e => e.RelatedBarcodes)
                    .HasMaxLength(1500)
                    .IsUnicode(false)
                    .HasColumnName("RELATED_BARCODES");

                entity.Property(e => e.ShortName)
                    .HasMaxLength(500)
                    .IsUnicode(false)
                    .ValueGeneratedOnAdd()
                    .HasColumnName("SHORT_NAME");

                entity.Property(e => e.Status)
                    .HasColumnType("NUMBER")
                    .ValueGeneratedOnAdd()
                    .HasColumnName("STATUS");

                entity.Property(e => e.SubGroup)
                    .HasColumnType("NUMBER")
                    .ValueGeneratedOnAdd()
                    .HasColumnName("SUB_GROUP");

                entity.Property(e => e.VolumeCapicity)
                    .HasColumnType("NUMBER")
                    .HasColumnName("VOLUME_CAPICITY");

                entity.Property(e => e.VolumeCode)
                    .HasColumnType("NUMBER")
                    .HasColumnName("VOLUME_CODE");
            });



            modelBuilder.Entity<ItemBrandCode>(entity =>
            {
                entity.HasKey(e => e.CCode)
                    .HasName("SYS_C0013491");

                entity.ToTable("ITEM_BRAND_CODES");

                entity.Property(e => e.CCode)
                    .HasColumnType("NUMBER")
                    .HasColumnName("C_CODE");

                entity.Property(e => e.CDesc)
                    .HasMaxLength(500)
                    .IsUnicode(false)
                    .HasColumnName("C_DESC");

                entity.Property(e => e.CValue)
                    .HasColumnType("NUMBER")
                    .HasColumnName("C_VALUE");

                entity.Property(e => e.Status)
                    .HasColumnType("NUMBER")
                    .HasColumnName("STATUS");
            });

            modelBuilder.Entity<ItemGroup1>(entity =>
            {
                entity.HasKey(e => e.Group1)
                    .HasName("ITEM_GROUP_1_PK");

                entity.ToTable("ITEM_GROUP_1");

                entity.Property(e => e.Group1)
                    .HasColumnType("NUMBER")
                    .HasColumnName("GROUP_1");

                entity.Property(e => e.GroupDesc)
                    .HasMaxLength(500)
                    .IsUnicode(false)
                    .HasColumnName("GROUP_DESC");
            });


            modelBuilder.Entity<ItemGroup2>(entity =>
            {
                entity.HasKey(e => new { e.Group1, e.Group2 })
                    .HasName("ITEM_GROUP_2_PK");

                entity.ToTable("ITEM_GROUP_2");

                entity.Property(e => e.Group1)
                    .HasColumnType("NUMBER")
                    .HasColumnName("GROUP_1");

                entity.Property(e => e.Group2)
                    .HasColumnType("NUMBER")
                    .HasColumnName("GROUP_2");

                entity.Property(e => e.GroupDesc)
                    .HasMaxLength(500)
                    .IsUnicode(false)
                    .HasColumnName("GROUP_DESC");
            });


            modelBuilder.Entity<ItemGroup3>(entity =>
            {
                entity.HasKey(e => new { e.Group2, e.Group3 })
                    .HasName("ITEM_GROUP_3_PK");

                entity.ToTable("ITEM_GROUP_3");

                entity.Property(e => e.Group2)
                    .HasColumnType("NUMBER")
                    .HasColumnName("GROUP_2");

                entity.Property(e => e.Group3)
                    .HasColumnType("NUMBER")
                    .HasColumnName("GROUP_3");

                entity.Property(e => e.GroupDesc)
                    .HasMaxLength(500)
                    .IsUnicode(false)
                    .HasColumnName("GROUP_DESC");
            });


            modelBuilder.Entity<ItemVolumeCode>(entity =>
            {
                entity.HasKey(e => e.CCode)
                    .HasName("SYS_C0013495");

                entity.ToTable("ITEM_VOLUME_CODES");

                entity.Property(e => e.CCode)
                    .HasColumnType("NUMBER")
                    .HasColumnName("C_CODE");

                entity.Property(e => e.CDesc)
                    .HasMaxLength(500)
                    .IsUnicode(false)
                    .HasColumnName("C_DESC");

                entity.Property(e => e.CValue)
                    .HasColumnType("NUMBER")
                    .HasColumnName("C_VALUE");

                entity.Property(e => e.Status)
                    .HasColumnType("NUMBER")
                    .HasColumnName("STATUS");
            });


            modelBuilder.Entity<ItemPackCode>(entity =>
            {
                entity.HasKey(e => e.CCode)
                    .HasName("SYS_C0013497");

                entity.ToTable("ITEM_PACK_CODES");

                entity.Property(e => e.CCode)
                    .HasColumnType("NUMBER")
                    .HasColumnName("C_CODE");

                entity.Property(e => e.CDesc)
                    .HasMaxLength(500)
                    .IsUnicode(false)
                    .HasColumnName("C_DESC");

                entity.Property(e => e.CValue)
                    .HasColumnType("NUMBER")
                    .HasColumnName("C_VALUE");

                entity.Property(e => e.Status)
                    .HasColumnType("NUMBER")
                    .HasColumnName("STATUS");
            });

            modelBuilder.Entity<ItemMainGroupCode>(entity =>
            {
                entity.HasKey(e => e.CCode)
                    .HasName("SYS_C0013487");

                entity.ToTable("ITEM_MAIN_GROUP_CODES");

                entity.Property(e => e.CCode)
                    .HasColumnType("NUMBER")
                    .HasColumnName("C_CODE");

                entity.Property(e => e.CDesc)
                    .HasMaxLength(500)
                    .IsUnicode(false)
                    .HasColumnName("C_DESC");

                entity.Property(e => e.CValue)
                    .HasColumnType("NUMBER")
                    .HasColumnName("C_VALUE");

                entity.Property(e => e.Status)
                    .HasColumnType("NUMBER")
                    .HasColumnName("STATUS");
            });

            modelBuilder.Entity<ItemMeasurementCode>(entity =>
            {
                entity.HasKey(e => e.CCode)
                    .HasName("SYS_C0013499");

                entity.ToTable("ITEM_MEASUREMENT_CODES");

                entity.Property(e => e.CCode)
                    .HasColumnType("NUMBER")
                    .HasColumnName("C_CODE");

                entity.Property(e => e.CDesc)
                    .HasMaxLength(500)
                    .IsUnicode(false)
                    .HasColumnName("C_DESC");

                entity.Property(e => e.CValue)
                    .HasMaxLength(500)
                    .IsUnicode(false)
                    .HasColumnName("C_VALUE");

                entity.Property(e => e.Status)
                    .HasColumnType("NUMBER")
                    .HasColumnName("STATUS");
            });



            modelBuilder.Entity<ItemPic>(entity =>
            {
                entity.HasNoKey();

                entity.ToTable("ITEM_PIC");

                entity.Property(e => e.ItmBarcode)
                    .HasMaxLength(20)
                    .IsUnicode(false)
                    .HasColumnName("ITM_BARCODE");

                entity.Property(e => e.ItmCode)
                    .HasMaxLength(30)
                    .IsUnicode(false)
                    .HasColumnName("ITM_CODE");

                entity.Property(e => e.ItmImagename)
                    .HasMaxLength(500)
                    .IsUnicode(false)
                    .HasColumnName("ITM_IMAGENAME");

                entity.Property(e => e.ItmShortname)
                    .HasMaxLength(200)
                    .IsUnicode(false)
                    .HasColumnName("ITM_SHORTNAME");
            });









            modelBuilder.Entity<ItemImage>(entity =>
            {

                entity.ToTable("ITEM_IMAGES");

                entity.Property(e => e.Id)
                    .HasColumnType("INT")
                    .ValueGeneratedOnAdd()
                    .HasColumnName("ID");

                entity.Property(e => e.Barcode)
                    .HasMaxLength(13)
                    .IsUnicode(false)
                    .HasColumnName("BARCODE");

                entity.Property(e => e.ImageFile)
                    .IsRequired()
                    .HasColumnType("BLOB")
                    .HasColumnName("IMAGE_FILE");

                entity.Property(e => e.ItemCode)
                    .HasMaxLength(30)
                    .IsUnicode(false)
                    .HasColumnName("ITEM_CODE");
            });
            modelBuilder.Entity<ItemPrice>(entity =>
            {
                entity.HasKey(e => new { e.ItemCode, e.ItemBarcode, e.ItemPriceType })
                    .HasName("ITEM_PRICE_PK01");

                entity.ToTable("ITEM_PRICE");

                entity.HasIndex(e => new { e.ItemPriceType, e.ItemBarcode }, "ITEM_PRICE_IDX01");

                entity.Property(e => e.ItemCode)
                    .HasMaxLength(30)
                    .IsUnicode(false)
                    .ValueGeneratedOnAdd()
                    .HasColumnName("ITEM_CODE");

                entity.Property(e => e.ItemBarcode)
                    .HasMaxLength(13)
                    .IsUnicode(false)
                    .ValueGeneratedOnAdd()
                    .HasColumnName("ITEM_BARCODE");
                entity.Property(e => e.ITEMPRICESTATUS)
                   .HasColumnType("INT")
                   .ValueGeneratedOnAdd()
                   .HasColumnName("ITEM_PRICE_STATUS");


                entity.Property(e => e.ITEMNEWPRICE)
                    .HasColumnType("NUMBER")
                    .ValueGeneratedOnAdd()
                    .HasColumnName("ITEM_NEW_PRICE");

                entity.Property(e => e.ItemPriceType)
                    .HasColumnType("INT")
                    .ValueGeneratedOnAdd()
                    .HasColumnName("ITEM_PRICE_TYPE");

                entity.Property(e => e.ItemProfitPrcnt)
                    .HasColumnType("NUMBER")
                    .ValueGeneratedOnAdd()
                    .HasColumnName("ITEM_PROFIT_PRCNT");

                entity.Property(e => e.ItemPurcahseTax)
                    .HasColumnType("NUMBER")
                    .ValueGeneratedOnAdd()
                    .HasColumnName("ITEM_PURCAHSE_TAX");

                entity.Property(e => e.ItemSalePrice)
                    .HasColumnType("NUMBER")
                    .ValueGeneratedOnAdd()
                    .HasColumnName("ITEM_SALE_PRICE");

                entity.Property(e => e.ItemSaleTax)
                    .HasColumnType("NUMBER")
                    .ValueGeneratedOnAdd()
                    .HasColumnName("ITEM_SALE_TAX");


                entity.Property(e => e.MceProfitMethod)
                    .HasMaxLength(1)
                    .IsUnicode(false)
                    .ValueGeneratedOnAdd()
                    .HasColumnName("MCE_PROFIT_METHOD")
                    .IsFixedLength(true);

                entity.Property(e => e.Status)
                    .HasColumnType("INT")
                    .ValueGeneratedOnAdd()
                    .HasColumnName("STATUS");
            });

            modelBuilder.Entity<StoreCheckItemsCheckDtl>(entity =>
            {
                entity.HasKey(e => e.Seq)
                    .HasName("STORE_CHECK_ITEMS_CHECK__PK");

                entity.ToTable("STORE_CHECK_ITEMS_CHECK_DTL");

                entity.Property(e => e.Seq)
                    .HasColumnType("int")
                    .ValueGeneratedOnAdd()
                    .HasColumnName("SEQ");


                entity.Property(e => e.BatchNo)
                    .HasMaxLength(150)
                    .IsUnicode(false)
                    .ValueGeneratedOnAdd()
                    .HasColumnName("BATCH_NO");

                entity.Property(e => e.CaptureNo)
                    .HasColumnType("INT")
                    .ValueGeneratedOnAdd()
                    .HasColumnName("CAPTURE_NO");

                entity.Property(e => e.CaretedDate)
                    .HasColumnType("DATE")
                    .ValueGeneratedOnAdd()
                    .HasColumnName("CARETED_DATE");

                entity.Property(e => e.CheckQty)
                    .HasColumnType("INT")
                    .ValueGeneratedOnAdd()
                    .HasColumnName("CHECK_QTY");

                entity.Property(e => e.CreatedUser)
                    .HasMaxLength(150)
                    .IsUnicode(false)
                    .ValueGeneratedOnAdd()
                    .HasColumnName("CREATED_USER");

                entity.Property(e => e.EndDate)
                    .HasColumnType("DATE")
                    .ValueGeneratedOnAdd()
                    .HasColumnName("END_DATE");

                entity.Property(e => e.ProvenanceCountry)
                    .HasMaxLength(500)
                    .IsUnicode(false)
                    .ValueGeneratedOnAdd()
                    .HasColumnName("PROVENANCE_COUNTRY");

                entity.Property(e => e.CheckNotes)
                    .HasMaxLength(1000)
                    .IsUnicode(false)
                    .ValueGeneratedOnAdd()
                    .HasColumnName("CHECK_NOTES");

                entity.Property(e => e.ResultDate)
                    .HasColumnType("DATE")
                    .ValueGeneratedOnAdd()
                    .HasColumnName("RESULT_DATE");

                entity.Property(e => e.SeqDtl)
                    .HasColumnType("int")
                    .ValueGeneratedOnAdd()
                    .HasColumnName("SEQ_DTL");

                entity.Property(e => e.StartDate)
                    .HasColumnType("DATE")
                    .ValueGeneratedOnAdd()
                    .HasColumnName("START_DATE");

                entity.Property(e => e.enterdate)
                   .HasColumnType("DATE")
                   .ValueGeneratedOnAdd()
                   .HasColumnName("ENTER_DATE");
            });



            modelBuilder.Entity<VStoreCheckItem>(entity =>
            {
                entity.HasNoKey();

                entity.ToView("V_STORE_CHECK_ITEMS");

                entity.Property(e => e.AggSbstr)
                    .HasMaxLength(8)
                    .IsUnicode(false)
                    .HasColumnName("AGG_SBSTR");

                entity.Property(e => e.AggStatus)
                    .HasColumnType("NUMBER")
                    .HasColumnName("AGG_STATUS");

                entity.Property(e => e.Aggno)
                    .HasColumnType("NUMBER")
                    .HasColumnName("AGGNO");

                entity.Property(e => e.AgrmntCompCode)
                    .HasColumnType("NUMBER")
                    .HasColumnName("AGRMNT_COMP_CODE");

                entity.Property(e => e.AgrmntEndDate)
                    .HasColumnType("DATE")
                    .HasColumnName("AGRMNT_END_DATE");

                entity.Property(e => e.AgrmntNo)
                    .IsRequired()
                    .HasMaxLength(500)
                    .IsUnicode(false)
                    .HasColumnName("AGRMNT_NO");

                entity.Property(e => e.AgrmntNote)
                    .HasMaxLength(500)
                    .IsUnicode(false)
                    .HasColumnName("AGRMNT_NOTE");

                entity.Property(e => e.AgrmntProfitRatio)
                    .HasColumnType("NUMBER")
                    .HasColumnName("AGRMNT_PROFIT_RATIO");

                entity.Property(e => e.AgrmntReciveType)
                    .HasMaxLength(1)
                    .IsUnicode(false)
                    .HasColumnName("AGRMNT_RECIVE_TYPE");

                entity.Property(e => e.AgrmntStartDate)
                    .HasColumnType("DATE")
                    .HasColumnName("AGRMNT_START_DATE");

                entity.Property(e => e.AgrmntTarget)
                    .HasColumnType("NUMBER")
                    .HasColumnName("AGRMNT_TARGET");

                entity.Property(e => e.AgrmntTypeCode)
                    .HasColumnType("NUMBER")
                    .HasColumnName("AGRMNT_TYPE_CODE");

                entity.Property(e => e.Barcode)
                    .HasMaxLength(15)
                    .IsUnicode(false)
                    .HasColumnName("BARCODE");

                entity.Property(e => e.BarcodeV)
                    .IsRequired()
                    .HasMaxLength(13)
                    .IsUnicode(false)
                    .HasColumnName("BARCODE_V");

                entity.Property(e => e.BatchNoCd)
                    .HasMaxLength(150)
                    .IsUnicode(false)
                    .HasColumnName("BATCH_NO_CD");

                entity.Property(e => e.BatchNoD)
                    .HasMaxLength(150)
                    .IsUnicode(false)
                    .HasColumnName("BATCH_NO_D");

                entity.Property(e => e.BatchNoH)
                    .HasMaxLength(1)
                    .IsUnicode(false)
                    .HasColumnName("BATCH_NO_H");

                entity.Property(e => e.Bookdate)
                    .HasColumnType("DATE")
                    .HasColumnName("BOOKDATE");

                entity.Property(e => e.BooknoD)
                    .HasMaxLength(250)
                    .IsUnicode(false)
                    .HasColumnName("BOOKNO_D");

                entity.Property(e => e.BooknoH)
                    .HasMaxLength(250)
                    .IsUnicode(false)
                    .HasColumnName("BOOKNO_H");

                entity.Property(e => e.CaptureNoCd)
                    .HasColumnType("NUMBER(38)")
                    .HasColumnName("CAPTURE_NO_CD");

                entity.Property(e => e.CaptureNoRd)
                    .HasColumnType("NUMBER(38)")
                    .HasColumnName("CAPTURE_NO_RD");

                entity.Property(e => e.CapturenoD)
                    .HasColumnType("NUMBER")
                    .HasColumnName("CAPTURENO_D");

                entity.Property(e => e.CapturenoH)
                    .HasColumnType("NUMBER")
                    .HasColumnName("CAPTURENO_H");

                entity.Property(e => e.CaretedDateCd)
                    .HasColumnType("DATE")
                    .HasColumnName("CARETED_DATE_CD");

                entity.Property(e => e.CaretedDateRd)
                    .HasColumnType("DATE")
                    .HasColumnName("CARETED_DATE_RD");

                entity.Property(e => e.CheckQty)
                    .HasColumnType("NUMBER(38)")
                    .HasColumnName("CHECK_QTY");

                entity.Property(e => e.CompName1)
                    .IsRequired()
                    .HasMaxLength(500)
                    .IsUnicode(false)
                    .HasColumnName("COMP_NAME");

                entity.Property(e => e.CompStartDate)
                    .HasColumnType("DATE")
                    .HasColumnName("COMP_START_DATE");

                entity.Property(e => e.CompStatus)
                    .HasColumnType("NUMBER")
                    .HasColumnName("COMP_STATUS");

                entity.Property(e => e.Compname)
                    .HasMaxLength(250)
                    .IsUnicode(false)
                    .HasColumnName("COMPNAME");

                entity.Property(e => e.Compno)
                    .HasColumnType("NUMBER")
                    .HasColumnName("COMPNO");

                entity.Property(e => e.CostPrice)
                    .HasColumnType("NUMBER(20,3)")
                    .HasColumnName("COST_PRICE");

                entity.Property(e => e.CostPriceV)
                    .HasColumnType("NUMBER")
                    .HasColumnName("COST_PRICE_V");

                entity.Property(e => e.CreatedUserCd)
                    .HasMaxLength(150)
                    .IsUnicode(false)
                    .HasColumnName("CREATED_USER_CD");

                entity.Property(e => e.CreatedUserRd)
                    .HasMaxLength(150)
                    .IsUnicode(false)
                    .HasColumnName("CREATED_USER_RD");

                entity.Property(e => e.Createduser)
                    .HasMaxLength(250)
                    .IsUnicode(false)
                    .HasColumnName("CREATEDUSER");

                entity.Property(e => e.Description)
                    .HasMaxLength(250)
                    .IsUnicode(false)
                    .HasColumnName("DESCRIPTION");

                entity.Property(e => e.EndDateCd)
                    .HasColumnType("DATE")
                    .HasColumnName("END_DATE_CD");

                entity.Property(e => e.EndDateRd)
                    .HasColumnType("DATE")
                    .HasColumnName("END_DATE_RD");

                entity.Property(e => e.Enddate)
                    .HasColumnType("DATE")
                    .HasColumnName("ENDDATE");

                entity.Property(e => e.Enterdate)
                    .HasColumnType("DATE")
                    .HasColumnName("ENTERDATE");

                entity.Property(e => e.Flag)
                    .HasColumnType("NUMBER")
                    .HasColumnName("FLAG");

                entity.Property(e => e.FullName)
                    .HasMaxLength(500)
                    .IsUnicode(false)
                    .HasColumnName("FULL_NAME");

                entity.Property(e => e.ItemCode)
                    .IsRequired()
                    .HasMaxLength(30)
                    .IsUnicode(false)
                    .HasColumnName("ITEM_CODE");

                entity.Property(e => e.ItemPurcahsePrice)
                    .HasColumnType("NUMBER")
                    .HasColumnName("ITEM_PURCAHSE_PRICE");

                entity.Property(e => e.ItemSalesPrice)
                    .HasColumnType("NUMBER")
                    .HasColumnName("ITEM_SALES_PRICE");

                entity.Property(e => e.Itemno)
                    .HasMaxLength(30)
                    .IsUnicode(false)
                    .HasColumnName("ITEMNO");

                entity.Property(e => e.Itemqty)
                    .HasColumnType("NUMBER")
                    .HasColumnName("ITEMQTY");

                entity.Property(e => e.ItmesStatus)
                    .HasColumnType("NUMBER")
                    .HasColumnName("ITMES_STATUS");

                entity.Property(e => e.Note)
                    .HasMaxLength(250)
                    .IsUnicode(false)
                    .HasColumnName("NOTE");

                entity.Property(e => e.ProvenanceCountry)
                    .HasMaxLength(500)
                    .IsUnicode(false)
                    .HasColumnName("PROVENANCE_COUNTRY");

                entity.Property(e => e.ReceivedQty)
                    .HasColumnType("NUMBER(38)")
                    .HasColumnName("RECEIVED_QTY");

                entity.Property(e => e.ResultBookno)
                    .HasMaxLength(1)
                    .IsUnicode(false)
                    .HasColumnName("RESULT_BOOKNO");

                entity.Property(e => e.CheckNotes)
                    .HasMaxLength(1)
                    .IsUnicode(false)
                    .HasColumnName("CHECK_NOTES");

                entity.Property(e => e.ResultBookDate)
                    .HasColumnType("DATE")
                    .HasColumnName("RESULT_BOOKDATE");

                entity.Property(e => e.ResultD)
                    .HasMaxLength(30)
                    .IsUnicode(false)
                    .HasColumnName("RESULT_D");

                entity.Property(e => e.ResultDateCd)
                    .HasColumnType("DATE")
                    .HasColumnName("RESULT_DATE_CD");


                entity.Property(e => e.ResultDaterd)
                    .HasColumnType("DATE")
                    .HasColumnName("RESULT_DATERD");

                entity.Property(e => e.ResultNote)
                    .HasMaxLength(1)
                    .IsUnicode(false)
                    .HasColumnName("RESULT_NOTE");

                entity.Property(e => e.ResultRd)
                    .HasMaxLength(150)
                    .IsUnicode(false)
                    .HasColumnName("RESULT_RD");

                entity.Property(e => e.SeqCd)
                    .HasColumnType("NUMBER(38)")
                    .HasColumnName("SEQ_CD");

                entity.Property(e => e.SeqD)
                    .HasColumnType("NUMBER")
                    .HasColumnName("SEQ_D");

                entity.Property(e => e.SeqDtlCd)
                    .HasColumnType("NUMBER")
                    .HasColumnName("SEQ_DTL_CD");

                entity.Property(e => e.SeqDtlRd)
                    .HasColumnType("NUMBER")
                    .HasColumnName("SEQ_DTL_RD");

                entity.Property(e => e.SeqRd)
                    .HasColumnType("NUMBER(38)")
                    .HasColumnName("SEQ_RD");

                entity.Property(e => e.StartDateCd)
                    .HasColumnType("DATE")
                    .HasColumnName("START_DATE_CD");

                entity.Property(e => e.StartDateRd)
                    .HasColumnType("DATE")
                    .HasColumnName("START_DATE_RD");

                entity.Property(e => e.Status)
                    .HasColumnType("NUMBER")
                    .HasColumnName("STATUS");

                entity.Property(e => e.StoreId)
                    .HasColumnType("NUMBER(38)")
                    .HasColumnName("STORE_ID");

                entity.Property(e => e.Strdate)
                    .HasColumnType("DATE")
                    .HasColumnName("STRDATE");

                entity.Property(e => e.TestResult)
                    .HasColumnType("NUMBER")
                    .HasColumnName("TEST_RESULT");

                entity.Property(e => e.UpdateQtyFlag)
                    .HasColumnType("NUMBER(38)")
                    .HasColumnName("UPDATE_QTY_FLAG");



                entity.Property(e => e.BrandName)
                   .HasMaxLength(500)
                   .IsUnicode(false)
                   .HasColumnName("BRAND_NAME");

                 
                entity.Property(e => e.VolumeCapicity)
                    .HasColumnType("NUMBER(38)")
                    .HasColumnName("VOLUME_CAPICITY");

                entity.Property(e => e.VolumeUnit)
                   .HasMaxLength(500)
                   .IsUnicode(false)
                   .HasColumnName("VOLUME_UNIT");

                entity.Property(e => e.Country)
                   .HasMaxLength(500)
                   .IsUnicode(false)
                   .HasColumnName("COUNTRY");

            });
            modelBuilder.Entity<StoreCheckItemsDtl>(entity =>
            {
                entity.HasKey(e => e.Seq)
                    .HasName("STORE_CHECK_ITEMS_DTL_PK");

                entity.ToTable("STORE_CHECK_ITEMS_DTL");

                entity.Property(e => e.Seq)
                    .HasColumnType("int")
                    .ValueGeneratedOnAdd()
                    .HasColumnName("SEQ");

                entity.Property(e => e.Barcode)
                    .HasMaxLength(15)
                    .IsUnicode(false)
                    .HasColumnName("BARCODE");

                entity.Property(e => e.Bookno)
                    .HasMaxLength(250)
                    .IsUnicode(false)
                    .HasColumnName("BOOKNO");

                entity.Property(e => e.Captureno)
                    .HasColumnType("int")
                    .HasColumnName("CAPTURENO");

                entity.Property(e => e.CostPrice)
                    .HasColumnType("NUMBER(20,3)")
                    .HasColumnName("COST_PRICE");

                entity.Property(e => e.Itemno)
                    .IsRequired()
                    .HasMaxLength(30)
                    .IsUnicode(false)
                    .HasColumnName("ITEMNO");

                entity.Property(e => e.LAPBOOKNO)
                    .IsRequired()
                    .HasMaxLength(30)
                    .IsUnicode(false)
                    .HasColumnName("LAP_BOOKNO");
                
                entity.Property(e => e.LAPNOTS)
                    .IsRequired()
                    .HasMaxLength(30)
                    .IsUnicode(false)
                    .HasColumnName("LAP_NOTS");

                entity.Property(e => e.LAPRESULT)
                    .HasColumnType("int")
                    .HasColumnName("LAP_RESULT");

                entity.Property(e => e.Itemqty)
                    .HasColumnType("int")
                    .HasColumnName("ITEMQTY");
                
                
                entity.Property(e => e.Storeid)
                    .HasColumnType("int")
                    .HasColumnName("STORE_ID");

                entity.Property(e => e.Note)
                    .HasMaxLength(250)
                    .IsUnicode(false)
                    .HasColumnName("NOTE");

                entity.Property(e => e.Result)
                    .HasMaxLength(30)
                    .IsUnicode(false)
                    .HasColumnName("RESULT");

                entity.Property(e => e.TEST_RESULT)
                    .HasMaxLength(30)
                    .IsUnicode(false)
                    .HasColumnName("TEST_RESULT");

                entity.Property(e => e.RESULT_NOTE)
                    .HasMaxLength(250)
                    .IsUnicode(false)
                    .HasColumnName("RESULT_NOTE");

                entity.Property(e => e.RESULT_BOOKNO)
                   .HasMaxLength(250)
                   .IsUnicode(false)
                   .HasColumnName("RESULT_BOOKNO");

                entity.Property(e => e.BatchNo)
                    .HasMaxLength(150)
                    .IsUnicode(false)
                    .HasColumnName("BATCH_NO");

                entity.Property(e => e.ResultBookDate)
                    .HasColumnType("DATE")
                    .HasColumnName("RESULT_BOOKDATE");

                entity.HasOne(d => d.CapturenoNavigation)
                    .WithMany(p => p.StoreCheckItemsDtls)
                    .HasForeignKey(d => d.Captureno)
                    .HasConstraintName("FK_STORE_CHECK_ITEMS_DTL");
            });

            modelBuilder.Entity<StoreCheckItemsHd>(entity =>
            {
                entity.HasKey(e => e.Captureno)
                    .HasName("STORE_CHECK_ITEMS_HD_PK");

                entity.ToTable("STORE_CHECK_ITEMS_HD");

                entity.Property(e => e.Captureno)
                    .HasColumnType("int")
                    .ValueGeneratedOnAdd()
                    .HasColumnName("CAPTURENO");

                entity.Property(e => e.Aggno)
                    .HasColumnType("int")
                    .HasColumnName("AGGNO");

                entity.Property(e => e.Bookdate)
                    .HasColumnType("DATE")
                    .HasColumnName("BOOKDATE");

                entity.Property(e => e.Bookno)
                    .HasMaxLength(250)
                    .IsUnicode(false)
                    .HasColumnName("BOOKNO");

                entity.Property(e => e.Compname)
                    .HasMaxLength(250)
                    .IsUnicode(false)
                    .HasColumnName("COMPNAME");

                entity.Property(e => e.Compno)
                    .HasColumnType("int")
                    .HasColumnName("COMPNO");

                entity.Property(e => e.Createduser)
                    .HasMaxLength(250)
                    .IsUnicode(false)
                    .HasColumnName("CREATEDUSER");

                entity.Property(e => e.Description)
                    .HasMaxLength(250)
                    .IsUnicode(false)
                    .HasColumnName("DESCRIPTION");

                entity.Property(e => e.Enddate)
                    .HasColumnType("DATE")
                    .HasColumnName("ENDDATE");

                entity.Property(e => e.Enterdate)
                    .HasColumnType("DATE")
                    .HasColumnName("ENTERDATE");

                entity.Property(e => e.Flag)
                    .HasColumnType("int")
                    .HasColumnName("FLAG")
                    .HasDefaultValueSql("0");

                entity.Property(e => e.Status)
                    .HasColumnType("int")
                    .HasColumnName("STATUS");

                entity.Property(e => e.Strdate)
                    .HasColumnType("DATE")
                    .HasColumnName("STRDATE");

                entity.Property(e => e.SupplySubject)
                 .HasColumnType("int")
                 .HasColumnName("SUPPLY_SUBJECT");

                entity.Property(e => e.Qty_P)
                .HasMaxLength(255)
                .IsUnicode(false)
                .HasColumnName("QTY_P");


             
            });

            modelBuilder.Entity<StoreCheckItemsReceivedDtl>(entity =>
            {
                entity.HasKey(e => e.Seq)
                    .HasName("STORE_CHECK_ITEMS_RECEIVED__PK");

                entity.ToTable("STORE_CHECK_ITEMS_RECEIVED_DTL");

                entity.Property(e => e.Seq)
                    .HasColumnType("int")
                    .ValueGeneratedOnAdd()
                    .HasColumnName("SEQ");

                entity.Property(e => e.BatchNo)
                    .HasMaxLength(150)
                    .IsUnicode(false)
                    .HasColumnName("BATCH_NO");

                entity.Property(e => e.CaptureNo)
                    .HasColumnType("int")
                    .HasColumnName("CAPTURE_NO");

                entity.Property(e => e.CaretedDate)
                    .HasColumnType("DATE")
                    .HasColumnName("CARETED_DATE");

                entity.Property(e => e.CreatedUser)
                    .HasMaxLength(150)
                    .IsUnicode(false)
                    .HasColumnName("CREATED_USER");

                entity.Property(e => e.EndDate)
                    .HasColumnType("DATE")
                    .HasColumnName("END_DATE");

                entity.Property(e => e.ReceivedQty)
                    .HasColumnType("int")
                    .HasColumnName("RECEIVED_QTY");

                entity.Property(e => e.Result)
                    .HasMaxLength(150)
                    .IsUnicode(false)
                    .HasColumnName("RESULT");

                entity.Property(e => e.ResultDate)
                    .HasColumnType("DATE")
                    .HasColumnName("RESULT_DATE");

                entity.Property(e => e.SeqDtl)
                    .HasColumnType("int")
                    .HasColumnName("SEQ_DTL");

                entity.Property(e => e.StartDate)
                    .HasColumnType("DATE")
                    .HasColumnName("START_DATE");

                entity.Property(e => e.Store_Id)
                    .HasColumnType("int")
                    .HasColumnName("STORE_ID");

                entity.Property(e => e.UpdateQtyFlag)
                    .HasColumnType("int")
                    .HasColumnName("UPDATE_QTY_FLAG");

                entity.HasOne(d => d.CaptureNoNavigation)
                    .WithMany(p => p.StoreCheckItemsReceivedDtls)
                    .HasForeignKey(d => d.CaptureNo)
                    .OnDelete(DeleteBehavior.Cascade)
                    .HasConstraintName("CAPTURE_NO_HD");

                entity.HasOne(d => d.SeqDtlNavigation)
                    .WithMany(p => p.StoreCheckItemsReceivedDtls)
                    .HasForeignKey(d => d.SeqDtl)
                    .OnDelete(DeleteBehavior.Cascade)
                    .HasConstraintName("SEQ_DTL");
            });





            modelBuilder.Entity<MceStore>(entity =>
            {
                entity.HasKey(e => e.StoreNo)
                    .HasName("TRANS_ITEM_NO_PK");

                entity.ToTable("MCE_STORE");

                entity.Property(e => e.StoreNo)
                    .HasColumnType("int")
                    .HasColumnName("STORE_NO");

                entity.Property(e => e.StoreDesc)
                    .HasMaxLength(250)
                    .IsUnicode(false)
                    .HasColumnName("STORE_DESC");

                entity.Property(e => e.StoreStatus)
                    .HasColumnType("int")
                    .HasColumnName("STORE_STATUS");
            });

            modelBuilder.Entity<CommdivView>(entity =>
            {
                entity.HasNoKey();

                entity.ToView("COMMDIV_VIEW");

                entity.Property(e => e.AggSbstr)
                    .HasMaxLength(8)
                    .IsUnicode(false)
                    .HasColumnName("AGG_SBSTR");

                entity.Property(e => e.AggStatus)
                    .HasColumnType("int")
                    .HasColumnName("AGG_STATUS");

                entity.Property(e => e.AgrmntCompCode)
                    .HasColumnType("int")
                    .HasColumnName("AGRMNT_COMP_CODE");

                entity.Property(e => e.AgrmntEndDate)
                    .HasColumnType("DATE")
                    .HasColumnName("AGRMNT_END_DATE");

                entity.Property(e => e.AgrmntNo)
                    .IsRequired()
                    .HasMaxLength(500)
                    .IsUnicode(false)
                    .HasColumnName("AGRMNT_NO");

                entity.Property(e => e.AgrmntNote)
                    .HasMaxLength(500)
                    .IsUnicode(false)
                    .HasColumnName("AGRMNT_NOTE");

                entity.Property(e => e.AgrmntProfitRatio)
                    .HasColumnType("int")
                    .HasColumnName("AGRMNT_PROFIT_RATIO");

                entity.Property(e => e.AgrmntReciveType)
                    .HasMaxLength(1)
                    .IsUnicode(false)
                    .HasColumnName("AGRMNT_RECIVE_TYPE");

                entity.Property(e => e.AgrmntStartDate)
                    .HasColumnType("DATE")
                    .HasColumnName("AGRMNT_START_DATE");

                entity.Property(e => e.AgrmntTarget)
                    .HasColumnType("int")
                    .HasColumnName("AGRMNT_TARGET");

                entity.Property(e => e.AgrmntTypeCode)
                    .HasColumnType("int")
                    .HasColumnName("AGRMNT_TYPE_CODE");

                entity.Property(e => e.Barcode)
                    .IsRequired()
                    .HasMaxLength(13)
                    .IsUnicode(false)
                    .HasColumnName("BARCODE");

                entity.Property(e => e.CompName)
                    .IsRequired()
                    .HasMaxLength(500)
                    .IsUnicode(false)
                    .HasColumnName("COMP_NAME");

                entity.Property(e => e.CompStartDate)
                    .HasColumnType("DATE")
                    .HasColumnName("COMP_START_DATE");

                entity.Property(e => e.CompStatus)
                    .HasColumnType("int")
                    .HasColumnName("COMP_STATUS");

                entity.Property(e => e.FullName)
                    .HasMaxLength(500)
                    .IsUnicode(false)
                    .HasColumnName("FULL_NAME");

                entity.Property(e => e.ItemCode)
                    .IsRequired()
                    .HasMaxLength(30)
                    .IsUnicode(false)
                    .HasColumnName("ITEM_CODE");

                entity.Property(e => e.ItemPurcahsePrice)
                    .HasColumnType("NUMBER")
                    .HasColumnName("ITEM_PURCAHSE_PRICE");

                entity.Property(e => e.ItemSalesPrice)
                    .HasColumnType("NUMBER")
                    .HasColumnName("ITEM_SALES_PRICE");
                entity.Property(e => e.COST_PRICE)
                                  .HasColumnType("NUMBER")
                                  .HasColumnName("COST_PRICE");
                entity.Property(e => e.ItmesStatus)
                    .HasColumnType("int")
                    .HasColumnName("ITMES_STATUS");

                entity.Property(e => e.Country)
                    .HasMaxLength(500)
                    .IsUnicode(false)
                    .HasColumnName("COUNTRY");

                entity.Property(e => e.VolumeUnit)
                    .HasMaxLength(500)
                    .IsUnicode(false)
                    .HasColumnName("VOLUME_UNIT");

                entity.Property(e => e.VolumeCapicity)
                    .HasMaxLength(500)
                    .IsUnicode(false)
                    .HasColumnName("VOLUME_CAPICITY");

                entity.Property(e => e.BrandName)
                    .HasMaxLength(500)
                    .IsUnicode(false)
                    .HasColumnName("BRAND_NAME");
            });

            modelBuilder.Entity<ElDstpOrderDtl>(entity =>
            {
                entity.HasKey(e => e.DstpSeq)
                    .HasName("EL_DSTP_ORDER_DTL_PK");

                entity.ToTable("EL_DSTP_ORDER_DTL");

                entity.Property(e => e.DstpSeq)
                    .HasColumnType("int")
                    .ValueGeneratedOnAdd()
                    .HasColumnName("DSTP_SEQ");

                entity.Property(e => e.DstpDtlItemName)
                    .HasMaxLength(250)
                    .IsUnicode(false)
                    .HasColumnName("DSTP_DTL_ITEM_NAME");

                entity.Property(e => e.DstpDtlMarketId)
                    .HasColumnType("int")
                    .HasColumnName("DSTP_DTL_MARKET_ID");

                entity.Property(e => e.DstpDtlMarketName)
                    .HasMaxLength(250)
                    .IsUnicode(false)
                    .HasColumnName("DSTP_DTL_MARKET_NAME");

                entity.Property(e => e.DstpDtlSer)
                    .HasColumnType("int")
                    .HasColumnName("DSTP_DTL_SER");

                entity.Property(e => e.DstpItemQty)
                    .HasColumnType("int")
                    .HasColumnName("DSTP_ITEM_QTY");

                entity.Property(e => e.Dstpitennum)
                   .HasMaxLength(30)
                   .IsUnicode(false)
                   .HasColumnName("DSTPITENNUM");


                entity.Property(e => e.Flag)
                 .HasColumnType("int")
                 .HasColumnName("FLAG");

                entity.HasOne(d => d.DstpDtlSerNavigation)
                    .WithMany(p => p.ElDstpOrderDtls)
                    .HasForeignKey(d => d.DstpDtlSer)
                    .HasConstraintName("EL_DSTP_ORDER_DTL_FK");
            });

            modelBuilder.Entity<ItemsTotalTransaction>(entity =>
            {
                entity.HasKey(e => e.ItemNo)
                    .HasName("ITEMS_TOTAL_TRANSACTION_PK");

                entity.ToTable("ITEMS_TOTAL_TRANSACTION");

                entity.Property(e => e.ItemNo)
                    .HasMaxLength(500)
                    .IsUnicode(false)
                    .HasColumnName("ITEM_NO");

                entity.Property(e => e.DamagedQty)
                    .HasColumnType("NUMBER(38)")
                    .HasColumnName("DAMAGED_QTY");

                entity.Property(e => e.Storeid)
                  .HasColumnType("NUMBER(38)")
                  .HasColumnName("STOREID");

                entity.Property(e => e.Transid)
                  .HasColumnType("NUMBER(38)")
                  .HasColumnName("TRANS_ID");

                entity.Property(e => e.LimitQty)
                    .HasColumnType("NUMBER(38)")
                    .HasColumnName("LIMIT_QTY");

                entity.Property(e => e.NetQty)
                    .HasColumnType("NUMBER(38)")
                    .HasColumnName("NET_QTY");

                entity.Property(e => e.OriginalQty)
                    .HasColumnType("NUMBER(38)")
                    .HasColumnName("ORIGINAL_QTY");
            });



            modelBuilder.Entity<ElDstpOrderHd>(entity =>
            {
                entity.HasKey(e => e.DstpSrl)
                    .HasName("EL_DSTP_ORDER_HD_PK");

                entity.ToTable("EL_DSTP_ORDER_HD");

                entity.Property(e => e.DstpSrl)
                    .HasColumnType("int")
                    .HasColumnName("DSTP_SRL");

                entity.Property(e => e.DstpCreateDate)
                    .HasColumnType("DATE")
                    .HasColumnName("DSTP_CREATE_DATE");

                entity.Property(e => e.DstpCreateUser)
                    .HasMaxLength(250)
                    .IsUnicode(false)
                    .HasColumnName("DSTP_CREATE_USER");


                entity.Property(e => e.BookNo)
                   .IsRequired()
                   .HasMaxLength(150)
                   .IsUnicode(false)
                   .HasColumnName("BOOK_NO");


                entity.Property(e => e.DstpItemBar)
                    .HasColumnType("int")
                    .HasColumnName("DSTP_ITEM_BAR");

                entity.Property(e => e.DstpItemDesc)
                    .HasMaxLength(250)
                    .IsUnicode(false)
                    .HasColumnName("DSTP_ITEM_DESC");

                entity.Property(e => e.DstpItemsNo)
                    .HasColumnType("int")
                    .HasColumnName("DSTP_ITEMS_NO");




                entity.Property(e => e.DstpStoreNo)
                    .HasColumnType("int")
                    .HasColumnName("DSTP_STORE_NO");

                entity.Property(e => e.Status)
                    .HasColumnType("int")
                    .HasColumnName("STATUS");
            });
            modelBuilder.Entity<MarketBranchDtl>(entity =>
            {
                entity.HasKey(e => new { e.OrderNo, e.ItemNo })
                    .HasName("MARKET_BRANCH_DTL_PK");

                entity.ToTable("MARKET_BRANCH_DTL");

                entity.Property(e => e.OrderNo)
                    .HasColumnType("INT")
                    .ValueGeneratedOnAdd()
                    .HasColumnName("ORDER_NO");

                entity.Property(e => e.ItemNo)
                    .HasColumnType("Int")
                    .ValueGeneratedOnAdd()
                    .HasColumnName("ITEM_NO");

                entity.Property(e => e.Storeid)
                  .HasColumnType("Int")
                  .ValueGeneratedOnAdd()
                  .HasColumnName("STORE_ID");

                entity.Property(e => e.BranchIdNo)
                    .HasColumnType("int")
                    .ValueGeneratedOnAdd()
                    .HasColumnName("BRANCH_ID_NO");

                entity.Property(e => e.CreatedDate)
                    .HasColumnType("DATE")
                    .ValueGeneratedOnAdd()
                    .HasColumnName("CREATED_DATE");

                entity.Property(e => e.CreatedUser)
                    .HasMaxLength(250)
                    .IsUnicode(false)
                    .ValueGeneratedOnAdd()
                    .HasColumnName("CREATED_USER");

                entity.Property(e => e.Barcode)
                   .HasMaxLength(13)
                   .IsUnicode(false)
                   .ValueGeneratedOnAdd()
                   .HasColumnName("BARCODE");


                entity.Property(e => e.ItemName)
                    .HasMaxLength(250)
                    .IsUnicode(false)
                    .ValueGeneratedOnAdd()
                    .HasColumnName("ITEM_NAME");

                entity.Property(e => e.ItemPrice)
                    .HasColumnType("FLOAT")
                    .ValueGeneratedOnAdd()
                    .HasColumnName("ITEM_PRICE");

                entity.Property(e => e.ItemQty)
                    .HasColumnType("int")
                    .ValueGeneratedOnAdd()
                    .HasColumnName("ITEM_QTY");

                entity.Property(e => e.ItemStatus)
                    .HasColumnType("int")
                    .ValueGeneratedOnAdd()
                    .HasColumnName("ITEM_STATUS");

                entity.Property(e => e.ItemTotalPrice)
                    .HasColumnType("FLOAT")
                    .ValueGeneratedOnAdd()
                    .HasColumnName("ITEM_TOTAL_PRICE");

                entity.Property(e => e.ModifiedDate)
                    .HasColumnType("DATE")
                    .ValueGeneratedOnAdd()
                    .HasColumnName("MODIFIED_DATE");

                entity.Property(e => e.ModifiedUser)
                    .HasMaxLength(250)
                    .IsUnicode(false)
                    .ValueGeneratedOnAdd()
                    .HasColumnName("MODIFIED_USER");

                entity.HasOne(d => d.OrderNoNavigation)
                    .WithMany(p => p.MarketBranchDtls)
                    .HasForeignKey(d => d.OrderNo)
                    .OnDelete(DeleteBehavior.ClientSetNull)
                    .HasConstraintName("MARKET_BRANCH_DTL_FK");
            });

            modelBuilder.Entity<MarketBranchHd>(entity =>
            {
                entity.HasKey(e => e.OrderNo)
                    .HasName("MARKET_BRANCH_HD_PK");

                entity.ToTable("MARKET_BRANCH_HD");

                entity.Property(e => e.OrderNo)
                    .HasColumnType("int")
                    .HasColumnName("ORDER_NO");

                entity.Property(e => e.AggNo)
                    .HasColumnType("int")
                    .HasColumnName("AGG_NO");

                entity.Property(e => e.BranchNo)
                    .HasColumnType("int")
                    .HasColumnName("BRANCH_NO");

                entity.Property(e => e.CompName)
                    .HasMaxLength(250)
                    .IsUnicode(false)
                    .HasColumnName("COMP_NAME");

                entity.Property(e => e.CompNo)
                    .HasColumnType("int")
                    .HasColumnName("COMP_NO");

                entity.Property(e => e.CreatedDate)
                    .HasColumnType("DATE")
                    .HasColumnName("CREATED_DATE");

                entity.Property(e => e.CreatedUser)
                    .HasMaxLength(250)
                    .IsUnicode(false)
                    .HasColumnName("CREATED_USER");

                entity.Property(e => e.Flag)
                    .HasColumnType("int")
                    .HasColumnName("FLAG")
                    .HasDefaultValueSql("0 ");

                entity.Property(e => e.ModifiedDate)
                    .HasColumnType("DATE")
                    .HasColumnName("MODIFIED_DATE");

                entity.Property(e => e.ModifiedUser)
                    .HasMaxLength(250)
                    .IsUnicode(false)
                    .HasColumnName("MODIFIED_USER");

                entity.Property(e => e.ReceiptSer)
                    .HasColumnType("int")
                    .HasColumnName("RECEIPT_SER");

                entity.Property(e => e.RequsetDate)
                    .HasColumnType("DATE")
                    .HasColumnName("REQUSET_DATE");

                entity.Property(e => e.Status)
                    .HasColumnType("INT")
                    .HasColumnName("STATUS");
            });

            modelBuilder.Entity<OrdarsSerial>(entity =>
            {
                entity.HasNoKey();

                entity.ToView("ORDARS_SERIAL");

                entity.Property(e => e.SerUnit)
                    .IsRequired()
                    .HasMaxLength(3)
                    .IsUnicode(false)
                    .HasColumnName("SER_UNIT");

                entity.Property(e => e.SerV2serial)
                    .IsRequired()
                    .HasMaxLength(10)
                    .IsUnicode(false)
                    .HasColumnName("SER_V2SERIAL");

                entity.Property(e => e.SerV3serial)
                    .IsRequired()
                    .HasMaxLength(10)
                    .IsUnicode(false)
                    .HasColumnName("SER_V3SERIAL");

                entity.Property(e => e.SerV4serial)
                    .IsRequired()
                    .HasMaxLength(10)
                    .IsUnicode(false)
                    .HasColumnName("SER_V4SERIAL");

                entity.Property(e => e.SerV5serial)
                    .IsRequired()
                    .HasMaxLength(10)
                    .IsUnicode(false)
                    .HasColumnName("SER_V5SERIAL");
            });

            modelBuilder.Entity<OrdersVoucherDetail>(entity =>
            {
                entity.HasKey(e => new { e.ItemNo, e.DtlsSeq })
                    .HasName("ORDERS_VOUCHER_DETAILS_PK");

                entity.ToTable("ORDERS_VOUCHER_DETAILS");

                entity.Property(e => e.ItemNo)
                    .HasMaxLength(30)
                    .IsUnicode(false)
                    .HasColumnName("ITEM_NO");

                entity.Property(e => e.DtlsSeq)
                    .HasColumnType("int")
                    .ValueGeneratedOnAdd()
                    .HasColumnName("DTLS_SEQ");

                entity.Property(e => e.AggNo)
                    .HasColumnType("int")
                    .HasColumnName("AGG_NO");

                entity.Property(e => e.Barcode)
                    .IsRequired()
                    .HasMaxLength(13)
                    .IsUnicode(false)
                    .HasColumnName("BARCODE");

                entity.Property(e => e.CostDiff)
                    .HasColumnType("NUMBER(20,3)")
                    .HasColumnName("COST_DIFF");

                entity.Property(e => e.CostVal)
                    .HasColumnType("NUMBER(20,3)")
                    .HasColumnName("COST_VAL");

                entity.Property(e => e.DtlsVoucherNo)
                    .HasMaxLength(9)
                    .IsUnicode(false)
                    .HasColumnName("DTLS_VOUCHER_NO");

                entity.Property(e => e.ItemDesc)
                    .HasMaxLength(500)
                    .IsUnicode(false)
                    .HasColumnName("ITEM_DESC");

                entity.Property(e => e.Notes)
                    .HasMaxLength(500)
                    .IsUnicode(false)
                    .HasColumnName("NOTES");

                entity.Property(e => e.PriceDiff)
                    .HasColumnType("NUMBER(20,3)")
                    .HasColumnName("PRICE_DIFF");

                entity.Property(e => e.PriceVal)
                    .HasColumnType("NUMBER(20,3)")
                    .HasColumnName("PRICE_VAL");

                entity.Property(e => e.Qty)
                    .HasColumnType("int")
                    .HasColumnName("QTY");

                entity.Property(e => e.ReturnReason)
                    .HasPrecision(3)
                    .HasColumnName("RETURN_REASON");

                entity.Property(e => e.TotalVal)
                    .HasColumnType("NUMBER(20,3)")
                    .HasColumnName("TOTAL_VAL");

                entity.Property(e => e.UpdateQtyFlag)
                    .HasColumnType("int")
                    .HasColumnName("UPDATE_QTY_FLAG")
                    .HasDefaultValueSql("0\n");

                entity.HasOne(d => d.DtlsVoucherNoNavigation)
                    .WithMany(p => p.OrdersVoucherDetails)
                    .HasForeignKey(d => d.DtlsVoucherNo)
                    .HasConstraintName("VOUCHER_DETAILS_VOUCHER_NO_FK");
            });

            modelBuilder.Entity<OrdersVoucherMaster>(entity =>
            {
                entity.HasKey(e => e.VoucherNo)
                    .HasName("ORDERS_VOCHER_MASTER_PK");

                entity.ToTable("ORDERS_VOUCHER_MASTER");

                entity.Property(e => e.VoucherNo)
                    .HasMaxLength(9)
                    .IsUnicode(false)
                    .ValueGeneratedOnAdd()
                    .HasColumnName("VOUCHER_NO");

                entity.Property(e => e.CompVouno)
                    .HasColumnType("int")
                    .ValueGeneratedOnAdd()
                    .HasColumnName("COMP_VOUNO");

                entity.Property(e => e.DateDeleted)
                    .HasColumnType("DATE")
                    .ValueGeneratedOnAdd()
                    .HasColumnName("DATE_DELETED");

                entity.Property(e => e.DateTrn)
                    .HasColumnType("DATE")
                    .ValueGeneratedOnAdd()
                    .HasColumnName("DATE_TRN");

                entity.Property(e => e.DeleteNote)
                    .IsRequired()
                    .HasMaxLength(500)
                    .IsUnicode(false)
                    .ValueGeneratedOnAdd()
                    .HasColumnName("DELETE_NOTE");

                entity.Property(e => e.Flag)
                    .HasColumnType("int")
                    .ValueGeneratedOnAdd()
                    .HasColumnName("FLAG");

                entity.Property(e => e.MarketDesc)
                    .HasMaxLength(500)
                    .IsUnicode(false)
                    .ValueGeneratedOnAdd()
                    .HasColumnName("MARKET_DESC");

                entity.Property(e => e.MarketNo)
                    .HasColumnType("int")
                    .ValueGeneratedOnAdd()
                    .HasColumnName("MARKET_NO");

                entity.Property(e => e.MasterSeq)
                    .HasColumnType("int")
                    .ValueGeneratedOnAdd()
                    .HasColumnName("MASTER_SEQ");

                entity.Property(e => e.SumCostVal)
                    .HasColumnType("NUMBER(20,3)")
                    .ValueGeneratedOnAdd()
                    .HasColumnName("SUM_COST_VAL");

                entity.Property(e => e.SumPriceVal)
                    .HasColumnType("NUMBER(20,3)")
                    .ValueGeneratedOnAdd()
                    .HasColumnName("SUM_PRICE_VAL");

                entity.Property(e => e.SupplierDesc)
                    .HasMaxLength(500)
                    .IsUnicode(false)
                    .ValueGeneratedOnAdd()
                    .HasColumnName("SUPPLIER_DESC");

                entity.Property(e => e.SupplierNatId)
                    .HasColumnType("int")
                    .ValueGeneratedOnAdd()
                    .HasColumnName("SUPPLIER_NAT_ID");

                entity.Property(e => e.SupplierNo)
                    .HasColumnType("int")
                    .ValueGeneratedOnAdd()
                    .HasColumnName("SUPPLIER_NO");

                entity.Property(e => e.ToFincDate)
                    .HasColumnType("DATE")
                    .ValueGeneratedOnAdd()
                    .HasColumnName("TO_FINC_DATE");

                entity.Property(e => e.ToFincUser)
                    .HasMaxLength(255)
                    .IsUnicode(false)
                    .ValueGeneratedOnAdd()
                    .HasColumnName("TO_FINC_USER");

                entity.Property(e => e.TotalVal)
                    .HasColumnType("NUMBER(20,3)")
                    .ValueGeneratedOnAdd()
                    .HasColumnName("TOTAL_VAL");

                entity.Property(e => e.UpdateFlag)
                    .HasPrecision(2)
                    .ValueGeneratedOnAdd()
                    .HasColumnName("UPDATE_FLAG");

                entity.Property(e => e.UserMan)
                    .IsRequired()
                    .HasMaxLength(500)
                    .IsUnicode(false)
                    .ValueGeneratedOnAdd()
                    .HasColumnName("USER_MAN");

                entity.Property(e => e.UsernameDeleted)
                    .HasMaxLength(500)
                    .IsUnicode(false)
                    .ValueGeneratedOnAdd()
                    .HasColumnName("USERNAME_DELETED");

                entity.Property(e => e.VoucherNote)
                    .HasMaxLength(300)
                    .IsUnicode(false)
                    .ValueGeneratedOnAdd()
                    .HasColumnName("VOUCHER_NOTE");
                
                entity.Property(e => e.BatchNo)
                   .IsRequired()
                    .HasMaxLength(500)
                    .ValueGeneratedOnAdd()
                    .HasColumnName("BATCH_NO");

                entity.Property(e => e.VoucherStatus)
                    .HasPrecision(2)
                    .ValueGeneratedOnAdd()
                    .HasColumnName("VOUCHER_STATUS");

                entity.Property(e => e.VoucherType)
                    .HasPrecision(2)
                    .ValueGeneratedOnAdd()
                    .HasColumnName("VOUCHER_TYPE");
            });


            modelBuilder.Entity<OrdersLookupTable>(entity =>
            {
                entity.HasNoKey();

                entity.ToTable("ORDERS_LOOKUP_TABLE");

                entity.Property(e => e.Code)
                    .HasColumnType("NUMBER")
                    .HasColumnName("CODE");

                entity.Property(e => e.Descertion)
                    .HasMaxLength(500)
                    .IsUnicode(false)
                    .HasColumnName("DESCERTION");

                entity.Property(e => e.Type)
                    .HasColumnType("NUMBER")
                    .HasColumnName("TYPE");
            });

            modelBuilder.Entity<OrdersMarket>(entity =>
            {
                entity.HasNoKey();

                entity.ToView("ORDERS_MARKETS");

                entity.Property(e => e.ActiveFlag)
                    .HasColumnType("int")
                    .HasColumnName("ACTIVE_FLAG");

                entity.Property(e => e.DbLink)
                    .HasMaxLength(500)
                    .IsUnicode(false)
                    .HasColumnName("DB_LINK");

                entity.Property(e => e.IpAddress)
                    .HasMaxLength(250)
                    .IsUnicode(false)
                    .HasColumnName("IP_ADDRESS");

                entity.Property(e => e.IsInvest)
                    .HasColumnType("int")
                    .HasColumnName("IS_INVEST");

                entity.Property(e => e.MarketId)
                    .HasColumnType("int")
                    .HasColumnName("MARKET_ID");

                entity.Property(e => e.MarketName)
                    .HasMaxLength(250)
                    .IsUnicode(false)
                    .HasColumnName("MARKET_NAME");

                entity.Property(e => e.NielsenCode)
                    .HasMaxLength(250)
                    .IsUnicode(false)
                    .HasColumnName("NIELSEN_CODE");

                entity.Property(e => e.RegionId)
                    .HasColumnType("int")
                    .HasColumnName("REGION_ID");

                entity.Property(e => e.RegionName)
                    .HasMaxLength(250)
                    .IsUnicode(false)
                    .HasColumnName("REGION_NAME");

                entity.Property(e => e.StoreCode)
                    .HasColumnType("int")
                    .HasColumnName("STORE_CODE");

                entity.Property(e => e.TnsName)
                    .HasMaxLength(500)
                    .IsUnicode(false)
                    .HasColumnName("TNS_NAME");
            });

            modelBuilder.Entity<OrdersStoreDtl>(entity =>
            {
                entity.HasKey(e => new { e.OrderDtlNo, e.DtlItemno, e.DtlStoreSeq })
                    .HasName("ORDERS_STORE_DTL_PK");

                entity.ToTable("ORDERS_STORE_DTL");

                entity.Property(e => e.OrderDtlNo)
                    .HasColumnType("NUMBER")
                    .HasColumnName("ORDER_DTL_NO");

                entity.Property(e => e.DtlItemno)
                    .HasColumnType("NUMBER")
                    .HasColumnName("DTL_ITEMNO");

                entity.Property(e => e.DtlStoreSeq)
                    .HasColumnType("NUMBER")
                    .ValueGeneratedOnAdd()
                    .HasColumnName("DTL_STORE_SEQ");

                entity.Property(e => e.CreatedDate)
                    .HasColumnType("DATE")
                    .HasColumnName("CREATED_DATE");

                entity.Property(e => e.CreatedUser)
                    .HasMaxLength(250)
                    .IsUnicode(false)
                    .HasColumnName("CREATED_USER");

                entity.Property(e => e.DtlCqty)
                    .HasColumnType("NUMBER")
                    .HasColumnName("DTL_CQTY");

                entity.Property(e => e.DtlFlag)
                    .HasColumnType("NUMBER")
                    .HasColumnName("DTL_FLAG");

                entity.Property(e => e.DtlItemDesc)
                    .HasMaxLength(250)
                    .IsUnicode(false)
                    .HasColumnName("DTL_ITEM_DESC");

                entity.Property(e => e.DtlItemQty)
                    .HasColumnType("NUMBER")
                    .HasColumnName("DTL_ITEM_QTY");

                entity.Property(e => e.DtlItembar)
                    .HasMaxLength(250)
                    .IsUnicode(false)
                    .HasColumnName("DTL_ITEMBAR");

                entity.Property(e => e.DtlItemstatus)
                    .HasColumnType("NUMBER")
                    .HasColumnName("DTL_ITEMSTATUS");

                entity.Property(e => e.DtlMarketId)
                    .HasColumnType("NUMBER")
                    .HasColumnName("DTL_MARKET_ID");

                entity.Property(e => e.DtlModifiedDate)
                    .HasColumnType("DATE")
                    .HasColumnName("DTL_MODIFIED_DATE");

                entity.Property(e => e.DtlModifiedUser)
                    .HasMaxLength(250)
                    .IsUnicode(false)
                    .HasColumnName("DTL_MODIFIED_USER");

                entity.Property(e => e.DtlStoreNo)
                    .HasColumnType("NUMBER")
                    .HasColumnName("DTL_STORE_NO");

                entity.HasOne(d => d.OrderDtlNoNavigation)
                    .WithMany(p => p.OrdersStoreDtls)
                    .HasForeignKey(d => d.OrderDtlNo)
                    .OnDelete(DeleteBehavior.ClientSetNull)
                    .HasConstraintName("SYS_C0016343");
            });

            modelBuilder.Entity<OrdersStorsHd>(entity =>
            {
                entity.HasKey(e => e.OrdersReqNo)
                    .HasName("ORDERS_STORS_HD_PK");

                entity.ToTable("ORDERS_STORS_HD");

                entity.Property(e => e.OrdersReqNo)
                    .HasColumnType("NUMBER")
                    .HasColumnName("ORDERS_REQ_NO");

                entity.Property(e => e.OrderMarketName)
                    .HasMaxLength(250)
                    .IsUnicode(false)
                    .HasColumnName("ORDER_MARKET_NAME");

                entity.Property(e => e.OrdersCreateddate)
                    .HasColumnType("DATE")
                    .HasColumnName("ORDERS_CREATEDDATE");

                entity.Property(e => e.OrdersCreateduser)
                    .HasMaxLength(250)
                    .IsUnicode(false)
                    .HasColumnName("ORDERS_CREATEDUSER");

                entity.Property(e => e.OrdersExdate)
                    .HasColumnType("DATE")
                    .HasColumnName("ORDERS_EXDATE");

                entity.Property(e => e.OrdersFlag)
                    .HasColumnType("NUMBER")
                    .HasColumnName("ORDERS_FLAG");

                entity.Property(e => e.OrdersLinkNo)
                    .HasColumnType("NUMBER")
                    .HasColumnName("ORDERS_LINK_NO");

                entity.Property(e => e.OrdersMarketid)
                    .HasColumnType("NUMBER")
                    .HasColumnName("ORDERS_MARKETID");

                entity.Property(e => e.OrdersModifieddate)
                    .HasColumnType("DATE")
                    .HasColumnName("ORDERS_MODIFIEDDATE");

                entity.Property(e => e.OrdersModifieduser)
                    .HasMaxLength(250)
                    .IsUnicode(false)
                    .HasColumnName("ORDERS_MODIFIEDUSER");

                entity.Property(e => e.OrdersReceiptSer)
                    .HasColumnType("NUMBER")
                    .HasColumnName("ORDERS_RECEIPT_SER");

                entity.Property(e => e.OrdersRequsetDate)
                    .HasColumnType("DATE")
                    .HasColumnName("ORDERS_REQUSET_DATE");

                entity.Property(e => e.OrdersStartDate)
                    .HasColumnType("DATE")
                    .HasColumnName("ORDERS_START_DATE");

                entity.Property(e => e.OrdersStatus)
                    .HasColumnType("NUMBER")
                    .HasColumnName("ORDERS_STATUS");

                entity.Property(e => e.OrdersStatusDesc)
                    .HasMaxLength(250)
                    .IsUnicode(false)
                    .HasColumnName("ORDERS_STATUS_DESC");

                entity.Property(e => e.OrdersStoreNo)
                    .HasColumnType("NUMBER")
                    .HasColumnName("ORDERS_STORE_NO");

                entity.Property(e => e.OrdersUnit)
                    .HasColumnType("NUMBER")
                    .HasColumnName("ORDERS_UNIT");

                entity.Property(e => e.OrdersUnitDesc)
                    .HasMaxLength(250)
                    .IsUnicode(false)
                    .HasColumnName("ORDERS_UNIT_DESC");
            });

            modelBuilder.Entity<StoreViewM>(entity =>
            {
                entity.HasNoKey();

                entity.ToView("STORE_VIEW_M");

                entity.Property(e => e.Exdate)
                    .HasColumnType("DATE")
                    .HasColumnName("EXDATE");

                entity.Property(e => e.MssCqty)
                    .HasPrecision(10)
                    .HasColumnName("MSS_CQTY");

                entity.Property(e => e.MssEnterDate)
                    .HasColumnType("DATE")
                    .HasColumnName("MSS_ENTER_DATE");

                entity.Property(e => e.MssExdate)
                    .HasColumnType("DATE")
                    .HasColumnName("MSS_EXDATE");

                entity.Property(e => e.MssFlag)
                    .HasMaxLength(1)
                    .IsUnicode(false)
                    .HasColumnName("MSS_FLAG");

                entity.Property(e => e.MssLinkno)
                    .HasMaxLength(11)
                    .IsUnicode(false)
                    .HasColumnName("MSS_LINKNO");

                entity.Property(e => e.MssOrder)
                    .HasMaxLength(15)
                    .IsUnicode(false)
                    .HasColumnName("MSS_ORDER");

                entity.Property(e => e.MssProd)
                    .HasMaxLength(8)
                    .IsUnicode(false)
                    .HasColumnName("MSS_PROD");

                entity.Property(e => e.MssQty)
                    .HasPrecision(10)
                    .HasColumnName("MSS_QTY");

                entity.Property(e => e.MssStat)
                    .HasMaxLength(1)
                    .IsUnicode(false)
                    .HasColumnName("MSS_STAT");

                entity.Property(e => e.MssStdate)
                    .HasColumnType("DATE")
                    .HasColumnName("MSS_STDATE");

                entity.Property(e => e.MssStno)
                    .IsRequired()
                    .HasMaxLength(8)
                    .IsUnicode(false)
                    .HasColumnName("MSS_STNO");

                entity.Property(e => e.MssStop)
                    .HasMaxLength(1)
                    .IsUnicode(false)
                    .HasColumnName("MSS_STOP");

                entity.Property(e => e.MssStore)
                    .IsRequired()
                    .HasMaxLength(3)
                    .IsUnicode(false)
                    .HasColumnName("MSS_STORE");

                entity.Property(e => e.MssTtyno)
                    .HasMaxLength(10)
                    .IsUnicode(false)
                    .HasColumnName("MSS_TTYNO");

                entity.Property(e => e.MssType)
                    .HasMaxLength(1)
                    .IsUnicode(false)
                    .HasColumnName("MSS_TYPE");
                entity.Property(e => e.Uint)
                    .HasColumnType("NUMBER")
                    .HasColumnName("UINT");

                entity.Property(e => e.UnitDesc)
                    .HasMaxLength(14)
                    .IsUnicode(false)
                    .HasColumnName("UNIT_DESC")
                    .IsFixedLength(true);
            });


            modelBuilder.HasSequence("AGREEMENTS_HISTORY_SRL_NO_SEQ");

            modelBuilder.HasSequence("DTL_SEQ");

            modelBuilder.HasSequence("EL_DSTP_ORDER_DTL_SEQ");

            modelBuilder.HasSequence("ITEM_IMAGES_PK");

            modelBuilder.HasSequence("ITEM_SRL_CODE_SEQ");

            modelBuilder.HasSequence("ITEM_TRANSACTION_SEQ");

            modelBuilder.HasSequence("ITEMS_TOTAL_TRANSACTION_SEQ");

            modelBuilder.HasSequence("MCEPOS_ITEMS_SEQ");

            modelBuilder.HasSequence("OFFERS_SEQ");

            modelBuilder.HasSequence("ORDER_NO_MARKET_BRANCH_HD");

            modelBuilder.HasSequence("ORDERS_FIN_DETAILS_SEQ");

            modelBuilder.HasSequence("ORDERS_FIN_MASTER_SEQ");

            modelBuilder.HasSequence("ORDERS_STORE_DTL_SEQ");

            modelBuilder.HasSequence("ORDERS_STORE_DTL2_SEQ");

            modelBuilder.HasSequence("PRICE_SEQ");

            modelBuilder.HasSequence("SEQ_ID");

            modelBuilder.HasSequence("SEQ_ID_STORE_CHAECK_CHECKITEMS");

            modelBuilder.HasSequence("SEQ_ID_STORE_CHAECK_RECEIVED");

            modelBuilder.HasSequence("SQ_AspNetRoleClaims");

            modelBuilder.HasSequence("SQ_AspNetUserClaims");

            modelBuilder.HasSequence("STORE_CHECK_ITEMS_CAPTURENO");

            modelBuilder.HasSequence("STORE_CHECK_ITEMS_DTL_SEQ");

            modelBuilder.HasSequence("STORE_CHECK_ITEMS_SEQ");

            OnModelCreatingPartial(modelBuilder);
        }

        partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
    }
}

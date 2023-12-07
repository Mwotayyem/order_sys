using System;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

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
        public virtual DbSet<CommdivView> CommdivViews { get; set; }
        public virtual DbSet<ElDstpOrderDtl> ElDstpOrderDtls { get; set; }
        public virtual DbSet<ElDstpOrderHd> ElDstpOrderHds { get; set; }
        public virtual DbSet<MarketBranchDtl> MarketBranchDtls { get; set; }
        public virtual DbSet<MarketBranchHd> MarketBranchHds { get; set; }
        public virtual DbSet<OrdarsSerial> OrdarsSerials { get; set; }
        public virtual DbSet<OrdersFinMaster> OrdersFinMasters { get; set; }
        public virtual DbSet<OrdersFinDetail> OrdersFinDetails { get; set; }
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
        public virtual DbSet<Item> Items { get; set; }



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



            modelBuilder.Entity<Item>(entity =>
            {
                entity.HasKey(e => e.ItemCode)
                    .HasName("SYS_C0013551");

                entity.ToTable("ITEMS");

                entity.HasIndex(e => e.ShortName, "IDX_0005");

                entity.Property(e => e.ItemCode)
                    .HasMaxLength(300)
                    .IsUnicode(false)
                    .ValueGeneratedOnAdd()
                    .HasColumnName("ITEM_CODE");

                entity.Property(e => e.AppItem)
                    .HasColumnType("int")
                    .HasColumnName("APP_ITEM")
                    .HasDefaultValueSql("0");

                entity.Property(e => e.BrandCode)
                    .HasColumnType("int")
                    .HasColumnName("BRAND_CODE");

                entity.Property(e => e.CheckInvest)
                    .HasColumnType("int")
                    .HasColumnName("CHECK_INVEST");

                entity.Property(e => e.CountryCode)
                    .HasColumnType("int")
                    .HasColumnName("COUNTRY_CODE");

                entity.Property(e => e.FalvorCode)
                    .HasColumnType("int")
                    .HasColumnName("FALVOR_CODE");

                entity.Property(e => e.FullName)
                    .HasMaxLength(500)
                    .IsUnicode(false)
                    .ValueGeneratedOnAdd()
                    .HasColumnName("FULL_NAME");

                entity.Property(e => e.Group1)
                    .HasColumnType("int")
                    .HasColumnName("GROUP_1");

                entity.Property(e => e.Group2)
                    .HasColumnType("int")
                    .HasColumnName("GROUP_2");

                entity.Property(e => e.Group3)
                    .HasColumnType("int")
                    .HasColumnName("GROUP_3");

                entity.Property(e => e.IssueUnit)
                    .HasColumnType("int")
                    .HasColumnName("ISSUE_UNIT");

                entity.Property(e => e.ItemDesce)
                    .HasMaxLength(500)
                    .IsUnicode(false)
                    .HasColumnName("ITEM_DESCE");

                entity.Property(e => e.ItemMaxSale)
                    .HasColumnType("int")
                    .ValueGeneratedOnAdd()
                    .HasColumnName("ITEM_MAX_SALE")
                    .HasDefaultValueSql("0");

                entity.Property(e => e.ItemSrlCode)
                    .HasColumnType("int")
                    .ValueGeneratedOnAdd()
                    .HasColumnName("ITEM_SRL_CODE");

                entity.Property(e => e.ItmImageFile)
                    .HasColumnType("BLOB")
                    .HasColumnName("ITM_IMAGE_FILE");

                entity.Property(e => e.MainGroup)
                    .HasColumnType("int")
                    .ValueGeneratedOnAdd()
                    .HasColumnName("MAIN_GROUP");

                entity.Property(e => e.NewAppItem)
                    .HasColumnType("int")
                    .HasColumnName("NEW_APP_ITEM")
                    .HasDefaultValueSql("0");

                entity.Property(e => e.OfferCheck)
                    .HasColumnType("int")
                    .HasColumnName("OFFER_CHECK");

                entity.Property(e => e.PackCode)
                    .HasColumnType("int")
                    .ValueGeneratedOnAdd()
                    .HasColumnName("PACK_CODE");

                entity.Property(e => e.PurchaseUnit)
                    .HasColumnType("int")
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
                    .HasColumnType("int")
                    .ValueGeneratedOnAdd()
                    .HasColumnName("STATUS");

                entity.Property(e => e.SubGroup)
                    .HasColumnType("int")
                    .ValueGeneratedOnAdd()
                    .HasColumnName("SUB_GROUP");

                entity.Property(e => e.VolumeCapicity)
                    .HasColumnType("int")
                    .HasColumnName("VOLUME_CAPICITY");

                entity.Property(e => e.VolumeCode)
                    .HasColumnType("int")
                    .HasColumnName("VOLUME_CODE");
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

                entity.Property(e => e.Itemqty)
                    .HasColumnType("int")
                    .HasColumnName("ITEMQTY");

                entity.Property(e => e.Note)
                    .HasMaxLength(250)
                    .IsUnicode(false)
                    .HasColumnName("NOTE");

                entity.Property(e => e.Result)
                    .HasMaxLength(30)
                    .IsUnicode(false)
                    .HasColumnName("RESULT");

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

            modelBuilder.Entity<OrdersFinMaster>(entity =>
            {
                entity.HasKey(e => e.VoucherNo)
                    .HasName("ORDERS_FIN_MASTER_PK");

                entity.ToTable("ORDERS_FIN_MASTER");

                entity.HasIndex(e => e.MarketDesc, "INDEX_MARKET_NAME");

                entity.HasIndex(e => e.MarketNo, "INDEX_MARKID");

                entity.HasIndex(e => e.SupplierNo, "INDEX_SUPPLIER_NO");

                entity.Property(e => e.VoucherNo)
                    .HasMaxLength(9)
                    .IsUnicode(false)
                    .HasColumnName("VOUCHER_NO");

                entity.Property(e => e.CircleFlag)
                    .HasPrecision(2)
                    .HasColumnName("CIRCLE_FLAG");

                entity.Property(e => e.CompVouno)
                    .HasColumnType("int")
                    .HasColumnName("COMP_VOUNO");

                entity.Property(e => e.DateTrn)
                    .HasColumnType("DATE")
                    .HasColumnName("DATE_TRN");

                entity.Property(e => e.MarketDesc)
                    .HasMaxLength(500)
                    .IsUnicode(false)
                    .HasColumnName("MARKET_DESC");

                entity.Property(e => e.MarketNo)
                    .HasColumnType("int")
                    .HasColumnName("MARKET_NO");

                entity.Property(e => e.MasterSeq)
                    .HasColumnType("int")
                    .HasColumnName("MASTER_SEQ");

                entity.Property(e => e.PayNo)
                    .HasPrecision(9)
                    .HasColumnName("PAY_NO");

                entity.Property(e => e.SumCostVal)
                    .HasColumnType("NUMBER(20,3)")
                    .HasColumnName("SUM_COST_VAL");

                entity.Property(e => e.SumPriceVal)
                    .HasColumnType("NUMBER(20,3)")
                    .HasColumnName("SUM_PRICE_VAL");

                entity.Property(e => e.SupplierDesc)
                    .HasMaxLength(500)
                    .IsUnicode(false)
                    .HasColumnName("SUPPLIER_DESC");

                entity.Property(e => e.SupplierNatId)
                    .HasColumnType("int")
                    .HasColumnName("SUPPLIER_NAT_ID");

                entity.Property(e => e.SupplierNo)
                    .HasColumnType("int")
                    .HasColumnName("SUPPLIER_NO");

                entity.Property(e => e.ToFincDate)
                    .HasColumnType("DATE")
                    .HasColumnName("TO_FINC_DATE");

                entity.Property(e => e.ToFincUser)
                    .HasMaxLength(255)
                    .IsUnicode(false)
                    .HasColumnName("TO_FINC_USER");

                entity.Property(e => e.ToTradeDate)
                    .HasColumnType("DATE")
                    .HasColumnName("TO_TRADE_DATE");

                entity.Property(e => e.ToTradeUser)
                    .HasMaxLength(255)
                    .IsUnicode(false)
                    .HasColumnName("TO_TRADE_USER");

                entity.Property(e => e.TotalVal)
                    .HasColumnType("NUMBER(20,3)")
                    .HasColumnName("TOTAL_VAL");

                entity.Property(e => e.UpdateFlag)
                    .HasPrecision(2)
                    .HasColumnName("UPDATE_FLAG");

                entity.Property(e => e.UserMan)
                    .IsRequired()
                    .HasMaxLength(500)
                    .IsUnicode(false)
                    .HasColumnName("USER_MAN");

                entity.Property(e => e.VoucherNote)
                    .HasMaxLength(300)
                    .IsUnicode(false)
                    .HasColumnName("VOUCHER_NOTE");

                entity.Property(e => e.VoucherStatus)
                    .HasPrecision(2)
                    .HasColumnName("VOUCHER_STATUS");

                entity.Property(e => e.VoucherType)
                    .HasPrecision(2)
                    .HasColumnName("VOUCHER_TYPE");

                entity.Property(e => e.Usernamedeleted)
                    .HasMaxLength(300)
                    .IsUnicode(false)
                    .HasColumnName("USERNAME_DELETED");

                entity.Property(e => e.Datedeleted)
                   .HasColumnType("DATE")
                   .HasColumnName("DATE_DELETED");

                entity.Property(e => e.Deletenote)
                   .HasMaxLength(300)
                   .IsUnicode(false)
                   .HasColumnName("DELETE_NOTE");

                entity.Property(e => e.Flag)
                    .HasColumnType("int")
                    .HasColumnName("FLAG");
            });


            modelBuilder.Entity<OrdersFinDetail>(entity =>
            {
                entity.HasKey(e => new { e.ItemNo, e.DtlsVoucherNo })
                    .HasName("ORDERS_FIN_DETAILS_PK");

                entity.ToTable("ORDERS_FIN_DETAILS");

                entity.HasIndex(e => e.DtlsVoucherNo, "IDX11");

                entity.HasIndex(e => e.Barcode, "INDEX_BARCODE");

                entity.Property(e => e.ItemNo)
                    .HasColumnType("INT")
                    .HasColumnName("ITEM_NO");

                entity.Property(e => e.DtlsVoucherNo)
                    .HasMaxLength(9)
                    .IsUnicode(false)
                    .HasColumnName("DTLS_VOUCHER_NO");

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

                entity.Property(e => e.DtlsReqno)
                    .HasColumnType("int")
                    .HasColumnName("DTLS_REQNO");

                entity.Property(e => e.DtlsSeq)
                    .HasColumnType("NUMBER(20)")
                    .HasColumnName("DTLS_SEQ");

                entity.Property(e => e.ItemDesc)
                    .HasMaxLength(500)
                    .IsUnicode(false)
                    .HasColumnName("ITEM_DESC");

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

                entity.HasOne(d => d.DtlsVoucherNoNavigation)
                    .WithMany(p => p.OrdersFinDetails)
                    .HasForeignKey(d => d.DtlsVoucherNo)
                    .OnDelete(DeleteBehavior.ClientSetNull)
                    .HasConstraintName("VOU_MASTER_DTLS_FK1");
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

            modelBuilder.HasSequence("ITEM_SRL_CODE_SEQ");

            modelBuilder.HasSequence("ITEM_TRANSACTION_SEQ");

            modelBuilder.HasSequence("ITEMS_TOTAL_TRANSACTION_SEQ");

            modelBuilder.HasSequence("MCEPOS_ITEMS_SEQ");

            modelBuilder.HasSequence("OFFERS_SEQ");

            modelBuilder.HasSequence("ORDERS_FIN_MASTER_SEQ");

            modelBuilder.HasSequence("ORDERS_STORE_DTL_SEQ");

            modelBuilder.HasSequence("ORDERS_STORE_DTL2_SEQ");

            modelBuilder.HasSequence("PRICE_SEQ");

            modelBuilder.HasSequence("SEQ_ID");

            modelBuilder.HasSequence("SQ_AspNetRoleClaims");

            modelBuilder.HasSequence("SQ_AspNetUserClaims");

            modelBuilder.HasSequence("STORE_CHECK_ITEMS_DTL_SEQ");

            modelBuilder.HasSequence("STORE_CHECK_ITEMS_SEQ");

            modelBuilder.HasSequence("SEQ_ID_STORE_CHAECK_RECEIVED");
            modelBuilder.HasSequence("STORE_CHECK_ITEMS_CAPTURENO");
            modelBuilder.HasSequence("ORDER_NO_MARKET_BRANCH_HD");

            OnModelCreatingPartial(modelBuilder);
        }

        partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
    }
}

using System;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using MCE_Electronic_Orders.Models;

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

        public virtual DbSet<MarketBranchDtl> MarketBranchDtls { get; set; }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
            {
#warning To protect potentially sensitive information in your connection string, you should move it out of source code. You can avoid scaffolding the connection string by using the Name= syntax to read it from configuration - see https://go.microsoft.com/fwlink/?linkid=2131148. For more guidance on storing connection strings, see http://go.microsoft.com/fwlink/?LinkId=723263.
                optionsBuilder.UseOracle("Data Source=(DESCRIPTION=(ADDRESS=(PROTOCOL=TCP)(HOST=192.168.30.15)(PORT=1521))(CONNECT_DATA=(SERVICE_NAME=mce)));Persist Security Info=True;User Id=commdiv;Password=commdivpass;");
            }
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.HasDefaultSchema("COMMDIV");

            modelBuilder.Entity<MarketBranchDtl>(entity =>
            {
                entity.HasKey(e => e.BranchIdNo)
                    .HasName("MARKET_BRANCH_DTL_PK");

                entity.ToTable("MARKET_BRANCH_DTL");

                entity.Property(e => e.BranchIdNo)
                    .HasColumnType("NUMBER")
                    .HasColumnName("BRANCH_ID_NO");

                entity.Property(e => e.CreatedDate)
                    .HasColumnType("DATE")
                    .HasColumnName("CREATED_DATE");

                entity.Property(e => e.CreatedUser)
                    .HasMaxLength(250)
                    .IsUnicode(false)
                    .HasColumnName("CREATED_USER");

                entity.Property(e => e.ItemName)
                    .HasMaxLength(250)
                    .IsUnicode(false)
                    .HasColumnName("ITEM_NAME");

                entity.Property(e => e.ItemNo)
                    .HasColumnType("NUMBER")
                    .HasColumnName("ITEM_NO");

                entity.Property(e => e.ItemPrice)
                    .HasColumnType("FLOAT")
                    .HasColumnName("ITEM_PRICE");

                entity.Property(e => e.ItemQty)
                    .HasColumnType("NUMBER")
                    .HasColumnName("ITEM_QTY");

                entity.Property(e => e.ItemStatus)
                    .HasColumnType("NUMBER")
                    .HasColumnName("ITEM_STATUS");

                entity.Property(e => e.ItemTotalPrice)
                    .HasColumnType("FLOAT")
                    .HasColumnName("ITEM_TOTAL_PRICE");

                entity.Property(e => e.ModifiedDate)
                    .HasColumnType("DATE")
                    .HasColumnName("MODIFIED_DATE");

                entity.Property(e => e.ModifiedUser)
                    .HasMaxLength(250)
                    .IsUnicode(false)
                    .HasColumnName("MODIFIED_USER");

                entity.Property(e => e.OrderNo)
                    .HasColumnType("NUMBER(38)")
                    .HasColumnName("ORDER_NO");
            });

            modelBuilder.HasSequence("AGREEMENTS_HISTORY_SRL_NO_SEQ");

            modelBuilder.HasSequence("ITEM_SRL_CODE_SEQ");

            modelBuilder.HasSequence("MCEPOS_ITEMS_SEQ");

            modelBuilder.HasSequence("OFFERS_SEQ");

            modelBuilder.HasSequence("PRICE_SEQ");

            modelBuilder.HasSequence("SEQ_ID");

            modelBuilder.HasSequence("SQ_AspNetRoleClaims");

            modelBuilder.HasSequence("SQ_AspNetUserClaims");

            OnModelCreatingPartial(modelBuilder);
        }

        partial void OnModelCreatingPartial(ModelBuilder modelBuilder);

        public DbSet<MCE_Electronic_Orders.Models.MarketBranchHd> MarketBranchHd { get; set; }
    }
}

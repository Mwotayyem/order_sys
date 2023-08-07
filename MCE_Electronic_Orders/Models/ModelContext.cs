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

        public virtual DbSet<StoreView> StoreViews { get; set; }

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

            modelBuilder.Entity<StoreView>(entity =>
            {
                entity.HasNoKey();

                entity.ToView("STORE_VIEW");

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
    }
}

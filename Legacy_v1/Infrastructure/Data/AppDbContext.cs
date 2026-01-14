using Microsoft.EntityFrameworkCore;
using GemKBHarvester.Core.Models;

namespace GemKBHarvester.Infrastructure.Data
{
    public class AppDbContext : DbContext
    {
        public DbSet<AuditLog> AuditLogs { get; set; }
        public DbSet<KbEntryEntity> KbEntries { get; set; }
        public DbSet<FinancialTransaction> Transactions { get; set; }
        public DbSet<TransactionRule> TransactionRules { get; set; }

        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<AuditLog>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Action).IsRequired();
                entity.Property(e => e.Timestamp).HasDefaultValueSql("GETDATE()");
            });

            modelBuilder.Entity<KbEntryEntity>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Title).IsRequired().HasMaxLength(255);
            });

            modelBuilder.Entity<FinancialTransaction>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Description).IsRequired().HasMaxLength(200);
                entity.Property(e => e.Category).HasMaxLength(50);
                entity.Property(e => e.Amount).HasColumnType("decimal(18,2)");
            });

            modelBuilder.Entity<TransactionRule>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Pattern).IsRequired().HasMaxLength(100);
                entity.Property(e => e.TargetCategory).IsRequired().HasMaxLength(50);
            });
        }
    }
}

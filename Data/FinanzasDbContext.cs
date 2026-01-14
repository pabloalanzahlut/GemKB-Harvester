using Microsoft.EntityFrameworkCore;
using FinanzasPersonal.Models;

namespace FinanzasPersonal.Data
{
    public class FinanzasDbContext : DbContext
    {
        public FinanzasDbContext(DbContextOptions<FinanzasDbContext> options) : base(options)
        {
        }

        public DbSet<Transaction> Transactions { get; set; }
        public DbSet<ContextFile> ContextFiles { get; set; }
        public DbSet<AuditLogEntry> AuditLogs { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Seed or specific configurations if needed
            modelBuilder.Entity<Transaction>().Property(t => t.Amount).HasPrecision(18, 2);

            // Performance: Indexes for common queries
            modelBuilder.Entity<Transaction>().HasIndex(t => t.Date);
            modelBuilder.Entity<Transaction>().HasIndex(t => t.Category);
            
            modelBuilder.Entity<ContextFile>().HasIndex(c => c.AddedDate);
            modelBuilder.Entity<ContextFile>().HasIndex(c => c.FileName);
        }
    }
}

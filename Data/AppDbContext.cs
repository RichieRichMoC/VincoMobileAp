using Microsoft.EntityFrameworkCore;
using VincoMobileApp.Models;

namespace VincoMobileApp.Data
{
    public class AppDbContext : DbContext
    {
        public DbSet<Transaction> Transactions { get; set; }

        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Configure decimal precision for financial fields
            modelBuilder.Entity<Transaction>()
                .Property(t => t.AmountDebit)
                .HasPrecision(18, 2);

            modelBuilder.Entity<Transaction>()
                .Property(t => t.AmountCredit)
                .HasPrecision(18, 2);

            modelBuilder.Entity<Transaction>()
                .Property(t => t.Balance)
                .HasPrecision(18, 2);

            // Create index on TransactionDate for better query performance
            modelBuilder.Entity<Transaction>()
                .HasIndex(t => t.TransactionDate);
        }
    }
}

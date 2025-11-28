using Microsoft.EntityFrameworkCore;
using ScraperApp.Models;

namespace ScraperApp.DBContext
{
    public class RealEstateDbContext : DbContext
    {
        public DbSet<RealEstate> RealEstates { get; set; }

        public RealEstateDbContext(DbContextOptions<RealEstateDbContext> options)
            : base(options) { }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<RealEstate>()
                .HasIndex(r => r.Code)
                .IsUnique(); // enforce uniqueness
        }
    }
}



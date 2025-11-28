using Microsoft.EntityFrameworkCore;
using ScraperApp.Services;
using ScraperApp.DBContext;
using ScraperApp.Repository;

class Program
{
    static async Task Main(string[] args)
    {
        // 1. Configure DbContext options with SQL Server connection string
        var optionsBuilder = new DbContextOptionsBuilder<RealEstateDbContext>();
        optionsBuilder.UseSqlServer("Server=localhost;Database=RealEstateDB;Trusted_Connection=True;TrustServerCertificate=True;");

        using var dbContext = new RealEstateDbContext(optionsBuilder.Options);
        var repo = new RealEstateRepository(dbContext);

        // 2. Run scraper
        var scraper = new ScrapperService();
        var listings = await scraper.ScrapeAsync();

        // 3. Save results to DB
        await repo.SaveListingsAsync(listings);

        Console.WriteLine($"✅ {listings.Count} listings processed and saved to DB.");
    }
}
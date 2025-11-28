using Microsoft.EntityFrameworkCore;
using ScraperApp.DBContext;
using ScraperApp.Models;

namespace ScraperApp.Repository
{
    public class RealEstateRepository
    {
        private readonly RealEstateDbContext _db;

        public RealEstateRepository(RealEstateDbContext db)
        {
            _db = db;
        }

        public async Task SaveListingsAsync(List<RealEstate> listings)
        {
            foreach (var listing in listings)
            {
                var existing = await _db.RealEstates
                    .FirstOrDefaultAsync(r => r.Code == listing.Code);

                if (existing == null)
                {
                    // New listing → insert
                    listing.PostedDateEstimate ??= listing.ScrapeDate;
                    _db.RealEstates.Add(listing);
                }
                else
                {
                    // Existing listing → update
                    existing.Price = listing.Price;
                    existing.Size = listing.Size;
                    existing.City = listing.City;
                    existing.Neighborhood = listing.Neighborhood;
                    existing.Source = listing.Source;
                    existing.ScrapeDate = listing.ScrapeDate;

                    // Optional: mark RemovedDate later if listing disappears
                }
            }

            await _db.SaveChangesAsync();
        }
    }
}

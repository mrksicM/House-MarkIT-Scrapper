namespace ScraperApp.Models
{
    public class RealEstate
    {
        public int Id { get; set; }
        public string? Code { get; set; }
        public string? City { get; set; }
        public string? Neighborhood { get; set; }
        public decimal Price { get; set; }
        public decimal Size { get; set; }
        public string? Source { get; set; }
        public DateTime ScrapeDate { get; set; }   // when was scraped
        public string? TimeFrame { get; set; }     // "3d", "7d", "30d"
        public DateTime? PostedDateEstimate { get; set; } // optional, derived
        public DateTime? RemovedDate { get; set; } // optional, when removed

        // Computed property for price per size unit
        public decimal? PricePerSize => Size > 0 ? Price / Size : null;
    }
}

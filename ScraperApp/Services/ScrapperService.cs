using System.Globalization;
using Microsoft.Playwright;
using ScraperApp.Models;

namespace ScraperApp.Services
{
    public class ScrapperService
    {
        public async Task<List<RealEstate>> ScrapeAsync()
        {
            var allResults = new List<RealEstate>();
            var seenCodes = new HashSet<string>(); // deduplication set

            using var playwright = await Playwright.CreateAsync();
            await using var browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions { Headless = true });
            var page = await browser.NewPageAsync();


            // Scrape houses with different timeframes
            await ScrapeCategory(page, "https://nekretnine-novisad.rs/prodaja-kuca", "3d", allResults, seenCodes);
            await ScrapeCategory(page, "https://nekretnine-novisad.rs/prodaja-kuca", "7d", allResults, seenCodes);
            await ScrapeCategory(page, "https://nekretnine-novisad.rs/prodaja-kuca", "30d", allResults, seenCodes);

            // Scrape apartments with different timeframes
            await ScrapeCategory(page, "https://nekretnine-novisad.rs/prodaja-stanova", "3d", allResults, seenCodes);
            await ScrapeCategory(page, "https://nekretnine-novisad.rs/prodaja-stanova", "7d", allResults, seenCodes);
            await ScrapeCategory(page, "https://nekretnine-novisad.rs/prodaja-stanova", "30d", allResults, seenCodes);

            Console.WriteLine($"Scraped total results: {allResults.Count}");
            return allResults;
        }

        private async Task<int> ScrapeCategory(IPage page, string categoryUrl, string timeFrame, List<RealEstate> allResults, HashSet<string> seenCodes)
        {
            int totalResults = 0;
            int days = int.Parse(timeFrame.Replace("d", ""));

            for (int pageNum = 1; pageNum <= 50; pageNum++)
            {
                var url = $"{categoryUrl}?days={timeFrame.Replace("d", "")}&page={pageNum}&limit=24";
                await page.GotoAsync(url);

                var cards = await page.QuerySelectorAllAsync("div.styles_property__O0Ari");
                if (cards.Count == 0)
                {
                    Console.WriteLine($"No more results at page {pageNum} for {timeFrame}, stopping.");
                    break;
                }

                foreach (var card in cards)
                {
                    var codeNodes = await card.QuerySelectorAllAsync("div.styles_code___m_ay");

                    var codeNode = codeNodes
                        .Select(async n => (await n.InnerTextAsync()).Trim())
                        .Select(t => t.Result) // unwrap Task<string>
                        .FirstOrDefault(t => t.Contains("Šifra"));

                    string? code = codeNode?
                        .Replace("Šifra:", "")
                        .Replace("#", "")
                        .Trim();

                    // Deduplication check
                    if (string.IsNullOrEmpty(code) || seenCodes.Contains(code))
                        continue;

                    seenCodes.Add(code);
                    var cityNodes = await card.QuerySelectorAllAsync("div.styles_city__jqiRM.text-paragraf-black");

                    string? city = null;
                    decimal size = 0;

                    if (cityNodes.Count >= 1)
                        city = (await cityNodes[0].InnerTextAsync()).Trim();

                    if (cityNodes.Count >= 2)
                    {
                        var areaText = (await cityNodes[1].InnerTextAsync()).Trim();
                        size = ParseSize(areaText);
                    }

                    var neighborhoodNode = await card.QuerySelectorAsync("div.styles_location__Zhmiz");
                    var priceNode = await card.QuerySelectorAsync("div.styles_price2__ktdKF");
                    var linkNode = await card.QuerySelectorAsync("a");

                    // var city = cityNode != null ? (await cityNode.InnerTextAsync()).Trim() : null;
                    // string? areaText = areaNode != null ? (await areaNode.InnerTextAsync()).Trim() : null;
                    var neighborhood = neighborhoodNode != null ? (await neighborhoodNode.InnerTextAsync()).Trim() : null;
                    var priceText = priceNode != null ? (await priceNode.InnerTextAsync()).Trim() : null;
                    var detailUrl = linkNode != null ? await linkNode.GetAttributeAsync("href") : null;

                    int? id = null;
                    if (int.TryParse(code, out var parsed))
                        id = parsed;

                    var scrapeDate = DateTime.UtcNow;
                    var postedEstimate = scrapeDate.AddDays(-(days / 2.0)); // midpoint assumption

                    var listing = new RealEstate
                    {
                        Code = code,
                        City = city,
                        Neighborhood = neighborhood,
                        Size = size,
                        Price = ParsePrice(priceText),
                        Source = detailUrl != null ? $"https://nekretnine-novisad.rs{detailUrl}" : categoryUrl,
                        ScrapeDate = scrapeDate,          // scrape timestamp
                        TimeFrame = timeFrame,            // "3d", "7d", "30d"
                        PostedDateEstimate = postedEstimate
                    };

                    allResults.Add(listing);
                    totalResults++;
                }

                Console.WriteLine($"Page {pageNum} scraped for {timeFrame}, total results so far: {totalResults}");
            }

            return totalResults;
        }

        private decimal ParseSize(string? areaText)
        {
            if (string.IsNullOrWhiteSpace(areaText))
                return 0;

            var cleaned = areaText
                .Replace("m²", "")
                .Replace("m2", "")
                .Trim();

            cleaned = cleaned.Replace(",", ".");

            return decimal.TryParse(cleaned, NumberStyles.Any, CultureInfo.InvariantCulture, out var size)
                ? size
                : 0;
        }

        private decimal ParsePrice(string? text)
        {
            if (string.IsNullOrWhiteSpace(text)) return 0;
            var cleaned = text.Replace("€", "").Replace(".", "").Trim();
            return decimal.TryParse(cleaned, out var price) ? price : 0;
        }

        private async Task<int> GetMaxPages(IPage page, string url)
        {
            await page.GotoAsync(url);

            // Try to find pagination links
            var pageLinks = await page.QuerySelectorAllAsync("ul.pagination li a");
            if (pageLinks.Count > 0)
            {
                var numbers = new List<int>();
                foreach (var link in pageLinks)
                {
                    var text = (await link.InnerTextAsync()).Trim();
                    if (int.TryParse(text, out var num))
                        numbers.Add(num);
                }
                if (numbers.Count > 0)
                    return numbers.Max();
            }

            // Fallback: compute from total results text
            var totalNode = await page.QuerySelectorAsync("div.styles_totalResults__xyz"); // adjust selector
            if (totalNode != null)
            {
                var text = (await totalNode.InnerTextAsync()).Trim();
                var digits = new string(text.Where(char.IsDigit).ToArray());
                if (int.TryParse(digits, out var totalResults))
                    return (int)Math.Ceiling(totalResults / 24.0);
            }

            // Default fallback
            return 1;
        }

    }
}

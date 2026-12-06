using System.Text;

namespace JobMarketTracker
{
    public static class Program
    {
        private const string DefaultCsvPath = "data/offers.csv";

        public static async Task<int> Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;

            var csvPath = args.Length > 0 ? args[0] : DefaultCsvPath;
            var today = GetPolishDate();

            var scrapeResult = await ScrapeAsync();

            var inconsistencies = OfferCountValidator.FindLevelInconsistencies(scrapeResult.Counts);
            ReportInconsistencies(inconsistencies);

            var validCounts = OfferCountValidator.ExcludeInconsistentLevels(scrapeResult.Counts, inconsistencies);
            await SaveAsync(validCounts, today, csvPath);

            return scrapeResult.Failures == 0 && inconsistencies.Count == 0 ? 0 : 1;
        }

        private static async Task<ScrapeResult> ScrapeAsync()
        {
            using var httpClient = JustJoinClient.CreateHttpClient();
            var client = new JustJoinClient(httpClient);
            var counts = new List<OfferCount>();
            var failures = 0;

            foreach (var technology in TrackedSearches.Technologies)
            {
                foreach (var location in TrackedSearches.Locations)
                {
                    foreach (var experienceLevel in TrackedSearches.ExperienceLevels)
                    {
                        var label = FormatLabel(technology, location, experienceLevel);

                        try
                        {
                            var count = await client.GetOfferCountAsync(technology, location, experienceLevel);
                            counts.Add(count);
                            Console.WriteLine($"{label} {count.Offers,6}");
                        }
                        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or InvalidDataException)
                        {
                            failures++;
                            Console.Error.WriteLine($"{label} FAILED: {exception.Message}");
                        }

                        await Task.Delay(TrackedSearches.DelayBetweenRequests);
                    }
                }
            }

            return new ScrapeResult(counts, failures);
        }

        private static void ReportInconsistencies(IReadOnlyList<LevelInconsistency> inconsistencies)
        {
            foreach (var inconsistency in inconsistencies)
            {
                Console.Error.WriteLine(
                    $"{inconsistency.Technology.Name,-22} {inconsistency.Location.Name,-12} INCONSISTENT: " +
                    $"experience levels sum to {inconsistency.LevelsSum}, total is {inconsistency.Total}. " +
                    "Experience level rows skipped, check the experience-levels filter on justjoin.it");
            }
        }

        private static async Task SaveAsync(IReadOnlyList<OfferCount> counts, DateOnly date, string csvPath)
        {
            if (counts.Count == 0)
            {
                Console.Error.WriteLine("Nothing to save");
                return;
            }

            var records = counts.Select(count => new OfferRecord(
                date,
                count.Technology.Slug,
                count.Location.Slug,
                count.ExperienceLevel.Slug,
                count.Offers));

            await new CsvOfferStore(csvPath).UpsertAsync(records);
            Console.WriteLine($"Saved {counts.Count} rows for {date:yyyy-MM-dd} to {csvPath}");
        }

        private static string FormatLabel(Technology technology, Location location, ExperienceLevel experienceLevel)
        {
            return $"{technology.Name,-22} {location.Name,-12} {experienceLevel.Name,-22}";
        }

        private static DateOnly GetPolishDate()
        {
            var polandTimeZone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Warsaw");
            return DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, polandTimeZone));
        }
    }
}

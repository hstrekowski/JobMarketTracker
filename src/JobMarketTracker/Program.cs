using System.Globalization;
using System.Text;
using System.Text.Json;

namespace JobMarketTracker
{
    public static class Program
    {
        private const string DefaultCsvPath = "data/offers.csv";
        private const string UpdatedAtFileName = "updated.json";

        public static async Task<int> Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;

            var csvPath = args.Length > 0 ? args[0] : DefaultCsvPath;
            var reportPath = args.Length > 1 ? args[1] : null;
            var today = GetPolishDate();
            var store = new CsvOfferStore(csvPath);

            var scrapeResult = await ScrapeAsync();

            var inconsistencies = OfferCountValidator.FindLevelInconsistencies(scrapeResult.Counts);
            ReportInconsistencies(inconsistencies);

            var validCounts = OfferCountValidator.ExcludeInconsistentLevels(scrapeResult.Counts, inconsistencies);
            await SaveAsync(validCounts, today, store, csvPath);

            if (reportPath is not null)
            {
                await WriteReportAsync(store, today, reportPath);
            }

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

        private static async Task SaveAsync(IReadOnlyList<OfferCount> counts, DateOnly date, CsvOfferStore store, string csvPath)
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

            await store.UpsertAsync(records);
            await WriteUpdatedAtAsync(csvPath);
            Console.WriteLine($"Saved {counts.Count} rows for {date:yyyy-MM-dd} to {csvPath}");
        }

        private static async Task WriteUpdatedAtAsync(string csvPath)
        {
            var directory = Path.GetDirectoryName(Path.GetFullPath(csvPath)) ?? ".";
            var updatedAt = DateTimeOffset.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture);
            var json = JsonSerializer.Serialize(new { updatedAt });

            await File.WriteAllTextAsync(Path.Combine(directory, UpdatedAtFileName), json + "\n", new UTF8Encoding(false));
        }

        private static async Task WriteReportAsync(CsvOfferStore store, DateOnly date, string reportPath)
        {
            var records = await store.LoadAsync();
            var html = DailyReport.BuildHtml(records, date);

            await File.WriteAllTextAsync(reportPath, html, new UTF8Encoding(false));
            Console.WriteLine($"Report written to {reportPath}");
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

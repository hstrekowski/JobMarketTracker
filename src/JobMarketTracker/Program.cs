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

            using var httpClient = JustJoinClient.CreateHttpClient();
            var client = new JustJoinClient(httpClient);
            var results = new List<OfferCount>();
            var failures = 0;

            foreach (var technology in TrackedSearches.Technologies)
            {
                foreach (var location in TrackedSearches.Locations)
                {
                    try
                    {
                        var result = await client.GetOfferCountAsync(technology, location);
                        results.Add(result);
                        Console.WriteLine($"{technology.Name,-8} {location.Name,-12} {result.Offers,6}");
                    }
                    catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or InvalidDataException)
                    {
                        failures++;
                        Console.Error.WriteLine($"{technology.Name,-8} {location.Name,-12} FAILED: {exception.Message}");
                    }

                    await Task.Delay(TrackedSearches.DelayBetweenRequests);
                }
            }

            if (results.Count > 0)
            {
                var records = results.Select(result => new OfferRecord(today, result.Technology.Slug, result.Location.Slug, result.Offers));
                await new CsvOfferStore(csvPath).UpsertAsync(records);
                Console.WriteLine($"Saved {results.Count} rows for {today:yyyy-MM-dd} to {csvPath}");
            }

            return failures == 0 ? 0 : 1;
        }

        private static DateOnly GetPolishDate()
        {
            var polandTimeZone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Warsaw");
            return DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, polandTimeZone));
        }
    }
}

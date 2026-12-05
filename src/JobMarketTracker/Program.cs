using System.Text;

namespace JobMarketTracker
{
    public static class Program
    {
        public static async Task<int> Main()
        {
            Console.OutputEncoding = Encoding.UTF8;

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

            return failures == 0 ? 0 : 1;
        }
    }
}

namespace JobMarketTracker
{
    public sealed class JustJoinClient
    {
        private const int MaxAttempts = 3;

        private readonly HttpClient _httpClient;

        public JustJoinClient(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public static HttpClient CreateHttpClient()
        {
            var client = new HttpClient
            {
                BaseAddress = new Uri("https://justjoin.it/job-offers/"),
                Timeout = TimeSpan.FromSeconds(30),
            };
            client.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (compatible; JobMarketTracker/1.0)");
            client.DefaultRequestHeaders.AcceptLanguage.ParseAdd("en");
            return client;
        }

        public async Task<OfferCount> GetOfferCountAsync(
            Technology technology,
            Location location,
            ExperienceLevel experienceLevel,
            CancellationToken cancellationToken = default)
        {
            var path = BuildPath(technology, location, experienceLevel);
            var html = await GetPageAsync(path, cancellationToken);

            return OfferCountParser.TryParse(html, out var offers)
                ? new OfferCount(technology, location, experienceLevel, offers)
                : throw new InvalidDataException($"Offer count not found in page title of {path}");
        }

        private static string BuildPath(Technology technology, Location location, ExperienceLevel experienceLevel)
        {
            var path = technology.IsAll
                ? location.Slug
                : $"{location.Slug}/{technology.Slug}";

            return experienceLevel.IsAll
                ? path
                : $"{path}?experience-levels={experienceLevel.Slug}";
        }

        private async Task<string> GetPageAsync(string path, CancellationToken cancellationToken)
        {
            for (var attempt = 1; ; attempt++)
            {
                try
                {
                    using var response = await _httpClient.GetAsync(path, cancellationToken);
                    response.EnsureSuccessStatusCode();
                    return await response.Content.ReadAsStringAsync(cancellationToken);
                }
                catch (Exception exception) when (
                    attempt < MaxAttempts
                    && exception is HttpRequestException or TaskCanceledException
                    && !cancellationToken.IsCancellationRequested)
                {
                    await Task.Delay(TimeSpan.FromSeconds(5 * attempt), cancellationToken);
                }
            }
        }
    }
}

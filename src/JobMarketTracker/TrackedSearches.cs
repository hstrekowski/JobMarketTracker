namespace JobMarketTracker
{
    public static class TrackedSearches
    {
        public static readonly IReadOnlyList<Technology> Technologies =
        [
            new("net", ".NET"),
            new("java", "Java"),
            new("python", "Python"),
        ];

        public static readonly IReadOnlyList<Location> Locations =
        [
            new("all-locations", "Cała Polska"),
            new("gdansk", "Gdańsk"),
            new("poznan", "Poznań"),
            new("warszawa", "Warszawa"),
        ];

        public static readonly TimeSpan DelayBetweenRequests = TimeSpan.FromSeconds(2);
    }
}

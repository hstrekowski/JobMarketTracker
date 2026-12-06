namespace JobMarketTracker
{
    public static class TrackedSearches
    {
        public static readonly IReadOnlyList<Technology> Technologies =
        [
            new("net", ".NET"),
            new("java", "Java"),
            new("python", "Python"),
            Technology.All,
        ];

        public static readonly IReadOnlyList<Location> Locations =
        [
            new("all-locations", "Cała Polska"),
            new("remote", "Zdalnie"),
            new("gdansk", "Gdańsk"),
            new("poznan", "Poznań"),
            new("warszawa", "Warszawa"),
            new("bydgoszcz", "Bydgoszcz"),
        ];

        public static readonly IReadOnlyList<ExperienceLevel> ExperienceLevels =
        [
            ExperienceLevel.All,
            new("internship", "Intern"),
            new("junior", "Junior"),
            new("mid", "Mid"),
            new("senior", "Senior"),
            new("team-leader-manager", "Team Leader / Manager"),
            new("c-level", "C-level"),
        ];

        public static readonly TimeSpan DelayBetweenRequests = TimeSpan.FromSeconds(2);
    }
}

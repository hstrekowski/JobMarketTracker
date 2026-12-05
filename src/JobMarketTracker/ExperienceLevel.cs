namespace JobMarketTracker
{
    public sealed record ExperienceLevel(string Slug, string Name)
    {
        public static readonly ExperienceLevel All = new("all", "Wszystkie");

        public bool IsAll => Slug == All.Slug;
    }
}

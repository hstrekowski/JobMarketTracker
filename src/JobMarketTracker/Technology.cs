namespace JobMarketTracker
{
    public sealed record Technology(string Slug, string Name)
    {
        public static readonly Technology All = new("all", "Wszystkie technologie");

        public bool IsAll => Slug == All.Slug;
    }
}

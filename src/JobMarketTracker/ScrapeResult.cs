namespace JobMarketTracker
{
    public sealed record ScrapeResult(IReadOnlyList<OfferCount> Counts, int Failures);
}

namespace JobMarketTracker
{
    public sealed record OfferRecord(DateOnly Date, string Technology, string Location, int Offers);
}

namespace JobMarketTracker
{
    public sealed record LevelInconsistency(Technology Technology, Location Location, int Total, int LevelsSum);
}

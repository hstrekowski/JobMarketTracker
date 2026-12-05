namespace JobMarketTracker
{
    public static class OfferCountValidator
    {
        public static IReadOnlyList<LevelInconsistency> FindLevelInconsistencies(IReadOnlyList<OfferCount> counts)
        {
            var inconsistencies = new List<LevelInconsistency>();

            foreach (var group in counts.GroupBy(count => (count.Technology, count.Location)))
            {
                var total = group.FirstOrDefault(count => count.ExperienceLevel.IsAll);
                if (total is null)
                {
                    continue;
                }

                var levelsSum = group
                    .Where(count => !count.ExperienceLevel.IsAll)
                    .Sum(count => count.Offers);

                if (levelsSum > total.Offers)
                {
                    inconsistencies.Add(new LevelInconsistency(group.Key.Technology, group.Key.Location, total.Offers, levelsSum));
                }
            }

            return inconsistencies;
        }

        public static IReadOnlyList<OfferCount> ExcludeInconsistentLevels(
            IReadOnlyList<OfferCount> counts,
            IReadOnlyList<LevelInconsistency> inconsistencies)
        {
            return counts
                .Where(count => count.ExperienceLevel.IsAll || !inconsistencies.Any(inconsistency =>
                    inconsistency.Technology == count.Technology && inconsistency.Location == count.Location))
                .ToList();
        }
    }
}

using System.Collections.Generic;

namespace SquashClash.Core.Rally
{
    public enum WorldMetric { Perfects, Volleys, BoastWinners, PointStreak, Conceded, ForehandPoints, BackhandPoints }

    public sealed class WorldGoal
    {
        public string Id { get; }
        public WorldMetric Metric { get; }
        public int Target { get; }
    }

    public sealed class WorldDestination
    {
        public string Id { get; }
        public string Name { get; }
        public string Tagline { get; }
        public string Accent { get; }
        public int RequiredCups { get; }
        public int FirstIndex { get; }
        public int Count { get; }
    }

    public sealed class WorldStage
    {
        public string Id { get; }
        public int LegacyNumber { get; }
        public int TourIndex { get; }
        public CareerStage Match { get; }
        public MatchFormat Format { get; }
        public WorldGoal Technical { get; }
        public WorldGoal Mastery { get; }
    }

    public sealed class WorldTourCatalog
    {
        public static WorldTourCatalog Default => null;
        public static WorldTourCatalog Parse(string json) => null;
        public int Version { get; }
        public IReadOnlyList<WorldDestination> Tours { get; }
        public IReadOnlyList<WorldStage> Stages { get; }
    }
}

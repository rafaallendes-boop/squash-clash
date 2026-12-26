namespace SquashClash.Core.Rally
{
    public readonly struct WorldFacts
    {
        public readonly bool Won;

        public WorldFacts(bool won, int perfects = 0, int volleys = 0, int boastWinners = 0, int pointStreak = 0,
            int conceded = 0, int forehandPoints = 0, int backhandPoints = 0) { Won = won; }

        public int Value(WorldMetric metric) => 0;
    }

    public sealed class WorldTourProgress
    {
        public bool Writable => false;
        public int TotalCups => 0;
        public int RequiredCups(int tourIndex) => 0;
        public bool IsOpen(int index) => false;
        public bool TourOpen(int tourIndex) => false;
        public int Cups(int index) => 0;
        public int Record(int index, WorldFacts facts) => 0;
        public static WorldTourProgress Parse(WorldTourCatalog catalog, string text = null, string legacy = null)
            => new WorldTourProgress();
        public string Serialize() => "";
    }
}

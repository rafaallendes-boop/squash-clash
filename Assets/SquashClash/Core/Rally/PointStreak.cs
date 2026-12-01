namespace SquashClash.Core.Rally
{
    public sealed class PointStreak
    {
        public int Current => 0;
        public int Best => 0;

        public void Reset() { }
        public void OnPoint(PlayerId? winner) { }
    }
}

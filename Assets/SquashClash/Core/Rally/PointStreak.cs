namespace SquashClash.Core.Rally
{
    public sealed class PointStreak
    {
        public int Current { get; private set; }
        public int Best { get; private set; }

        public void Reset()
        {
            Current = Best = 0;
        }

        public void OnPoint(PlayerId? winner)
        {
            // A replayed point leaves the streak as it is.
            if (!winner.HasValue) return;
            if (winner.Value != PlayerId.Human)
            {
                Current = 0;
                return;
            }

            Current++;
            if (Current > Best) Best = Current;
        }
    }
}

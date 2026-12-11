using System.Collections.Generic;
using SquashClash.Core.Localization;
namespace SquashClash.Core.Rally
{
    // Result card line (spec 2026-12-02, 5): how the player's points of one match were won, counted in memory from the
    // same strings as the «point-end» metric (PointEndFields). View only: nothing in the game reads it.
    public sealed class PointSummary
    {
        private int longs, shorts, errors;

        // Empty while the player has no points; a category with none is not named.
        public string Line
        {
            get
            {
                var parts = new List<string>();
                if (longs > 0) parts.Add(Loc.Count("summary.long", longs));
                if (shorts > 0) parts.Add(Loc.Count("summary.short", shorts));
                if (errors > 0) parts.Add(Loc.Count("summary.error", errors));
                return parts.Count == 0 ? "" : Loc.Format("summary.points", string.Join(" · ", parts));
            }
        }

        // Only the player's points count: a winning stroke by where it bounced, or a rival error.
        public void OnPoint(PlayerId? winner, string cause, string bounce)
        {
            if (winner != PlayerId.Human) return;
            if (cause == "error" || cause == "tin") errors++;
            else if (cause == "winner" || cause == "unreachable")
            {
                if (bounce == "long") longs++;
                else if (bounce == "short") shorts++;
            }
        }

        public void Reset() => longs = shorts = errors = 0;
    }
}

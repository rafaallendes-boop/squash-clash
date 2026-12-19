using SquashClash.Core.Court;
using SquashClash.Core.Rally;
using SquashClash.Runtime.Rally;
using UnityEngine;

namespace SquashClash.Runtime.Court
{
    internal enum ArenaMoment { Quiet, LongRally, MatchBall, Comeback, Celebration }

    internal sealed class ArenaReaction
    {
        internal ArenaMoment Moment { get; private set; }

        internal void Close(MatchScore score, PointResult point) { }

        internal Vector4 Cue(RallyPhase phase, float age, float remaining) => Vector4.zero;

        internal float Push(RallyPhase phase, float age, float remaining, bool serveGuide, bool replay) => 0;

        internal static void Light(Material material, CourtDimensions court, CourtPalette palette) { }
    }
}

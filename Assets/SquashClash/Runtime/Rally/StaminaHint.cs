using System;
using SquashClash.Core.Rally;

namespace SquashClash.Runtime.Rally
{
    public sealed class StaminaHint
    {
        public static Func<double> Now { get; set; }
        public bool Armed => false;
        public bool Visible => false;
        public bool Eligible => false;

        public void Observe(MatchScore match, FatigueSettings settings, FatigueState human, RallyPhase phase,
            bool eligibleMatch, bool hasLastPoint, bool unobstructed, bool foreground, bool paused, bool systemPaused) { }
    }
}

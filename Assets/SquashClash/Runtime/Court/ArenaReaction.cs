using SquashClash.Core.Court;
using SquashClash.Core.Rally;
using SquashClash.Runtime.Rally;
using UnityEngine;

namespace SquashClash.Runtime.Court
{
    internal enum ArenaMoment { Quiet, LongRally, MatchBall, Comeback, Celebration }

    // A spectator of PointEnded. The match has already awarded the point by then.
    internal sealed class ArenaReaction
    {
        internal ArenaMoment Moment { get; private set; }
        private MatchScore match;
        private int completedGames;
        private bool matchBall, largeLead;

        internal void Close(MatchScore score, PointResult point)
        {
            if (match != score)
            {
                match = score;
                completedGames = 0;
                matchBall = largeLead = false;
            }
            Moment = ArenaMoment.Quiet;
            if (!point.Winner.HasValue) return;
            if (LongRally.IsLong(point.Winner, point.Shots)) Moment = ArenaMoment.LongRally;
            if (score == null) return;

            // A closed game may already read 0–0, or keep its final score until the next serve.
            int lead = Mathf.Abs(score.Human - score.Rival);
            int games = score.CompletedGames.Count;
            if (games != completedGames)
            {
                completedGames = games;
                largeLead = false;
            }
            else if (lead >= 3) largeLead = true;

            // The first tie in the same game consumes the deficit.
            if (matchBall || score.MatchBall) Moment = ArenaMoment.MatchBall;
            matchBall = score.MatchBall;
            if (lead == 0 && largeLead)
            {
                Moment = ArenaMoment.Comeback;
                largeLead = false;
            }
            if (score.Finished) Moment = ArenaMoment.Celebration;
        }

        private static float Ease(float t) => Mathf.SmoothStep(0, 1, t);

        // Light level, sweep progress, travelling wave height and extra participation.
        internal Vector4 Cue(RallyPhase phase, float age, float remaining)
        {
            bool final = phase == RallyPhase.MatchOver;
            if (Moment == ArenaMoment.Quiet || (!final && phase != RallyPhase.PointOver)) return Vector4.zero;
            float envelope = Ease((age - .1f) / .36f) * (final ? 1 : Ease(remaining / .5f));
            if (envelope <= 0) return Vector4.zero;
            float sweep = Ease((age - .12f) / 1.42f);
            switch (Moment)
            {
                case ArenaMoment.Celebration: return new Vector4(envelope, sweep, envelope, 0);
                case ArenaMoment.Comeback: return new Vector4(.9f * envelope, sweep, envelope, .86f * envelope);
                case ArenaMoment.MatchBall: return new Vector4(.78f * envelope, sweep, .55f * envelope, .76f * envelope);
                default: return new Vector4(.55f * envelope, sweep, .74f * envelope, 0);
            }
        }

        internal float Push(RallyPhase phase, float age, float remaining, bool serveGuide, bool replay)
        {
            if (serveGuide || replay || Moment == ArenaMoment.Quiet) return 0;
            if (phase == RallyPhase.MatchOver) return Ease((age - .1f) / 1.35f);
            if (phase != RallyPhase.PointOver) return 0;
            float depth = Moment == ArenaMoment.LongRally ? .3f : .48f;
            return depth * Ease((age - .1f) / .62f) * Ease((remaining - .15f) / .7f);
        }

        internal static void Light(Material material, CourtDimensions court, CourtPalette palette)
        {
            material.SetVector("_ArenaSize", new Vector4(court.Width, court.WallHeight, court.Length, (int)palette.Lights));
            material.SetVector("_ArenaAccent", (Color)palette.Brass);
            material.SetVector("_ArenaLamp", (Color)palette.Lamp);
        }
    }
}

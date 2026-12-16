using System;
using SquashClash.Core.Localization;
using SquashClash.Core.Players;
using SquashClash.Core.Shot;
using UnityEngine;

namespace SquashClash.Core.Rally
{
    // Points the human won by the side of their last stroke the rules accepted (spec 2026-12-15-puntos-por-lado).
    // Sides are the drawn ones: StrokeSide.Drive is the player's forehand. View only: nothing in the game reads it.
    public sealed class SidePointTally
    {
        private StrokeSide? last;

        public event Action<StrokeSide, bool> CandidateReceived;
        public int Forehand { get; private set; }
        public int Backhand { get; private set; }
        public int NoSide { get; private set; }
        public int Accepted { get; private set; }
        public int Rejected { get; private set; }

        public void BeginPoint() => last = null;

        // Every human stroke the director evaluates, with what the rules answered. Only an accepted one changes the side.
        public void OnCandidate(StrokeSide drawnSide, bool accepted)
        {
            if (accepted) { Accepted++; last = drawnSide; }
            else Rejected++;
            CandidateReceived?.Invoke(drawnSide, accepted);
        }

        public void EndPoint(PlayerId? winner)
        {
            if (winner == PlayerId.Human)
            {
                if (last == StrokeSide.Drive) Forehand++;
                else if (last == StrokeSide.Backhand) Backhand++;
                else NoSide++;
            }
            last = null;
        }

        public void Reset()
        {
            Forehand = Backhand = NoSide = Accepted = Rejected = 0;
            last = null;
        }

        // Geometric side of the real contact, against the body at the contact step: the side CausalQuality solved with.
        public static StrokeSide ContactSide(CausalReference reference, long contactStep, Vector3 contact)
            => reference.BodyAt(contactStep).SideFor(contact);

        // The physics player is always right-handed; a left-handed player draws, and is rated on, the other side.
        public static StrokeSide DrawnSide(StrokeSide geometric, bool leftHanded)
            => !leftHanded ? geometric : geometric == StrokeSide.Drive ? StrokeSide.Backhand : StrokeSide.Drive;

        // Label, forehand, separator and backhand, as the result row draws them. Null without a point with a side.
        public static string[] Parts(int forehand, int backhand, Language language)
        {
            int sided = forehand + backhand;
            if (sided == 0) return null;
            int share = (200 * forehand + sided) / (2 * sided); // floor(100·forehand/sided + 0.5); the backhand takes the rest
            string percent = Loc.Get("sides.share", language);
            return new[]
            {
                Loc.Get("sides.label", language),
                string.Format(percent, Loc.Get("trait.forehand", language), share),
                "·",
                string.Format(percent, Loc.Get("trait.backhand", language), 100 - share)
            };
        }

        public static string Line(int forehand, int backhand, Language language)
        {
            var parts = Parts(forehand, backhand, language);
            return parts == null ? "" : string.Join(" ", parts);
        }

        public static StrokeSide? StrongSide(PlayerProfile profile)
        {
            if (profile == null) return null;
            int forehand = profile.Rating(PlayerAttribute.Forehand), backhand = profile.Rating(PlayerAttribute.Backhand);
            if (forehand == backhand) return null;
            return forehand > backhand ? StrokeSide.Drive : StrokeSide.Backhand;
        }
    }
}

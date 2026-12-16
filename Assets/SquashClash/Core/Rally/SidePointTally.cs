using System;
using SquashClash.Core.Localization;
using SquashClash.Core.Players;
using SquashClash.Core.Shot;
using UnityEngine;

namespace SquashClash.Core.Rally
{
    // RED skeleton of «Puntos por lado» (spec 2026-12-15-puntos-por-lado): the signatures the tests name, neutral values, no behavior.
    public sealed class SidePointTally
    {
#pragma warning disable 67
        public event Action<StrokeSide, bool> CandidateReceived;
#pragma warning restore 67
        public int Forehand => 0;
        public int Backhand => 0;
        public int NoSide => 0;
        public int Accepted => 0;
        public int Rejected => 0;

        public void BeginPoint() { }
        public void OnCandidate(StrokeSide drawnSide, bool accepted) { }
        public void EndPoint(PlayerId? winner) { }
        public void Reset() { }

        public static StrokeSide ContactSide(CausalReference reference, long contactStep, Vector3 contact) => default;
        public static StrokeSide DrawnSide(StrokeSide geometric, bool leftHanded) => default;
        public static string Line(int forehand, int backhand, Language language) => "";
        public static StrokeSide? StrongSide(PlayerProfile profile) => null;
    }
}

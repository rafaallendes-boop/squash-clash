using System;
using System.Collections.Generic;
using SquashClash.Core.Court;
using SquashClash.Core.Rally;
using SquashClash.Core.Simulation;
using UnityEngine;

namespace SquashClash.Core.Shot
{
    public readonly struct LobGuardInfo
    {
        public readonly string Reason;
        public readonly float OriginalSpeed, ChosenSpeed;
        public readonly int Evaluations;
        public LobGuardInfo(string reason, float originalSpeed, float chosenSpeed, int evaluations)
        { Reason = reason; OriginalSpeed = originalSpeed; ChosenSpeed = chosenSpeed; Evaluations = evaluations; }
        public bool Acted => Reason == LobGuard.ReasonActed;
    }

    // One "lob-guard" metrics line per human solve inside the zone, so the PO's play shows when the guard acted.
    [Serializable] public sealed class LobGuardTrace
    {
        public long launchId, contactStep; public string attemptId, reason; public bool on, acted; public float originalSpeed, chosenSpeed, y; public int evaluations;
    }

    // Stub (RED): the guard is not implemented yet.
    public static class LobGuard
    {
        public const string ReasonActed = "lob-guard";
        public const float MinAimHeight = 3f;
        public const int BisectionSteps = 14;
        public const int MaxEvaluations = 1 + BisectionSteps;

        public static bool Active(Vector2 requestedAim, in ShotSolution solution) => false;

        public static ShotSolution Apply(Vector3 from, Vector2 requestedAim, float power, in ShotSolution solution, CourtDimensions court,
            IBallSimulationFactory factory, PhysicsParams physics, float footprintRadius, float vMin, out LobGuardInfo info)
        {
            info = new LobGuardInfo("stub", 0, 0, 0);
            return solution;
        }
    }
}

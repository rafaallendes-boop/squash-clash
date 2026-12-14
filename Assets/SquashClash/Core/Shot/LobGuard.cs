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

    // Human-only guard for a lob (design 2026-12-14-guardia-globo). Called by the human ShotController only, after CausalQuality.Solve
    // and the front deep drive; the rival, RallySim and the AI forecast never call it. Far from the front wall the stroke speed is
    // 6 + 22 P m/s and nothing caps a high aim, so a full-power lob leaves the court or hits the back wall before its first bounce.
    // When that happens, the guard keeps the front-wall point of the solved stroke and bisects the speed for the fastest one that is
    // legal to the second bounce with the first bounce before the back wall, then re-solves to the same point with ShotSolver.
    // It changes only the speed of a velocity the caller applies; physics and the ball authority are untouched.
    public static class LobGuard
    {
        public const string ReasonActed = "lob-guard";
        // The height from which a front-wall aim is a lob: the same 3 m as RallyParams.ServeKindLobMinAimY, the serve's lob threshold.
        public const float MinAimHeight = 3f;
        public const int BisectionSteps = 14;
        // One check of the original stroke and the bisection steps.
        public const int MaxEvaluations = 1 + BisectionSteps;

        private enum Flight { Inside, Long, Other }

        // Zone: a lob aim, a solved stroke the front deep drive did not already rewrite. The caller excludes the two-wall shot.
        public static bool Active(Vector2 requestedAim, in ShotSolution solution)
            => solution.Solved && requestedAim.y >= MinAimHeight && solution.Reason != FrontDeepDrive.ReasonActed;

        // Inside: legal to the second bounce and the first bounce before the back wall. Long: out, or the back wall before the first bounce.
        private static Flight Classify(Vector3 from, Vector3 velocity, CourtDimensions court, IBallSimulationFactory factory, PhysicsParams physics, float footprintRadius)
        {
            var rules = new PointRules(court, footprintRadius); rules.Begin(PlayerId.Human, PlayerId.Rival);
            bool front = false, backFirst = false; int floors = 0;
            using (var simulation = factory.Create(physics, court))
            {
                simulation.Reset(new BallState { Position = from, Velocity = velocity });
                var contacts = new List<ContactEvent>(4);
                for (int step = 1; step <= physics.StepHz * 10 && !rules.Closed; step++)
                {
                    contacts.Clear(); simulation.Step(contacts);
                    foreach (var hit in contacts)
                    {
                        if (rules.Closed) break;
                        if (!hit.Persistent)
                        {
                            if (hit.Surface == SurfaceId.FrontWall) front = true;
                            else if (front && floors == 0 && hit.Surface == SurfaceId.BackWall) backFirst = true;
                            if (hit.Surface == SurfaceId.Floor) floors++;
                        }
                        rules.OnBallContact(hit);
                    }
                    if (!rules.Closed && simulation.State.Position.y > court.WallHeight) rules.OnOverTop();
                }
            }
            if (rules.Cause == PointEndCause.Out || backFirst) return Flight.Long;
            return rules.Cause == PointEndCause.DoubleBounce ? Flight.Inside : Flight.Other;
        }

        public static ShotSolution Apply(Vector3 from, Vector2 requestedAim, float power, in ShotSolution solution, CourtDimensions court,
            IBallSimulationFactory factory, PhysicsParams physics, float footprintRadius, float vMin, out LobGuardInfo info)
        {
            info = new LobGuardInfo("inactive", 0, 0, 0);
            if (!Active(requestedAim, solution)) return solution;
            int evaluations = 1; float original = solution.Speed;
            if (Classify(from, solution.Velocity, court, factory, physics, footprintRadius) != Flight.Long)
            { info = new LobGuardInfo("already-legal", original, original, evaluations); return solution; }
            float low = vMin, high = original; ShotSolution best = default; bool found = false;
            for (int i = 0; i < BisectionSteps; i++)
            {
                float mid = (low + high) * .5f; evaluations++;
                // Frozen speed and frozen target: a request the primitive can only meet by lowering the target is not a candidate.
                var candidate = ShotSolver.Solve(new ShotRequest(from, solution.TargetUsed, power), mid, mid, mid, physics.Gravity, physics.BallRadius, court, factory, physics);
                if (candidate.Solved && !candidate.TargetLowered && Classify(from, candidate.Velocity, court, factory, physics, footprintRadius) == Flight.Inside)
                { low = mid; best = candidate; found = true; }
                else high = mid;
            }
            if (!found) { info = new LobGuardInfo("no-legal-speed", original, original, evaluations); return solution; }
            info = new LobGuardInfo(ReasonActed, original, best.Speed, evaluations);
            return new ShotSolution(true, best.Velocity, best.Speed, best.TargetUsed, solution.SpeedRaised, solution.TargetLowered, ReasonActed);
        }
    }
}

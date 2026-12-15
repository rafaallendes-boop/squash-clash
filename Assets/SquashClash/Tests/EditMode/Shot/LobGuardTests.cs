using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using SquashClash.Core.Config;
using SquashClash.Core.Court;
using SquashClash.Core.Players;
using SquashClash.Core.Rally;
using SquashClash.Core.Shot;
using SquashClash.Core.Simulation;
using SquashClash.Core.Tests.Config;
using UnityEngine;

namespace SquashClash.Core.Tests.Shot
{
    // Lob guard (design 2026-12-14-guardia-globo): human-only. A front-wall aim of 3 m or more that would go out or hit the back wall before
    // its first bounce keeps its front-wall point and drops to the fastest speed that bounces inside.
    public sealed class LobGuardTests
    {
        private static RallyContext Context() => new RallyContext(EffectiveConfig.From(ConfigFixtures.Default()),
            new RallyParams(), new AnalyticBallSimulationFactory(UnityEngine.Physics.bounceThreshold));

        private static FatigueArm Arm(string id)
        {
            if (id == "reference") return FatigueArm.None;
            var catalog = PlayerCatalog.Parse(File.ReadAllText(Path.Combine(Application.dataPath, "SquashClash/Editor/PlayerSelection/Players.v1.json")));
            return FatigueArm.None.WithPlayer(PlayerTraits.For(catalog.Resolve(id == "finisher" ? PlayerCatalog.FinisherId : PlayerCatalog.RetrieverId)));
        }

        // The human front-wall path of ShotController.Solve for a contact with no timing error: pace curve, the player's causal vectors,
        // the legal-front bound and the intention, with no guard. Same order as CausalQuality.Solve.
        private static ShotSolution Human(RallyContext ctx, Vector3 from, Vector2 aim, float p, in FatigueArm arm)
        {
            var src = ctx.Config.Source; var settings = CausalSettings.From(src);
            var vectors = CausalQuality.ApplyFatigue(new[] { new CausalVector(0, 0, "timing") }, arm);
            var pace = ShotPace.Requested(p, from, aim, ctx.Physics.BallRadius, src);
            var input = CausalQuality.BoundToLegalFront(CausalQuality.Apply(aim, pace.Speed, vectors, settings), aim, ctx.Court, ctx.Physics.BallRadius);
            return ShotIntentSolver.Solve(new ShotRequest(from, input.Aim, p), aim, input.Speed, (float)src.Get("shot.vCap"), ShotPaceSettings.From(src),
                ctx.Court, ctx.Factory, ctx.Physics, ShotIntentSolver.DefaultFootprintRadius, out _);
        }
        private static ShotSolution Guard(RallyContext ctx, Vector3 from, Vector2 aim, float p, in ShotSolution s, out LobGuardInfo info)
            => LobGuard.Apply(from, aim, p, s, ctx.Court, ctx.Factory, ctx.Physics, ShotIntentSolver.DefaultFootprintRadius, ctx.VMin, out info);

        // Independent of the product predicate: how the flight ends, whether the back wall comes before the first bounce, the first bounce.
        private static (bool inside, bool backBeforeBounce, float firstBounceZ) Flight(RallyContext ctx, Vector3 from, Vector3 velocity)
        {
            var rules = new PointRules(ctx.Court, ShotIntentSolver.DefaultFootprintRadius); rules.Begin(PlayerId.Human, PlayerId.Rival);
            bool front = false, back = false; int floors = 0; float z1 = float.NaN;
            using (var simulation = ctx.Factory.Create(ctx.Physics, ctx.Court))
            {
                simulation.Reset(new BallState { Position = from, Velocity = velocity });
                var contacts = new List<ContactEvent>(4);
                for (int step = 1; step <= ctx.StepHz * 10 && !rules.Closed; step++)
                {
                    contacts.Clear(); simulation.Step(contacts);
                    foreach (var hit in contacts)
                    {
                        if (rules.Closed) break;
                        if (!hit.Persistent && hit.Surface == SurfaceId.FrontWall) front = true;
                        if (!hit.Persistent && front && floors == 0 && hit.Surface == SurfaceId.BackWall) back = true;
                        if (!hit.Persistent && hit.Surface == SurfaceId.Floor && ++floors == 1) z1 = hit.Point.z;
                        rules.OnBallContact(hit);
                    }
                    if (!rules.Closed && simulation.State.Position.y > ctx.Court.WallHeight) rules.OnOverTop();
                }
            }
            return (rules.Cause == PointEndCause.DoubleBounce && !back, back, z1);
        }
        private static void Same(in ShotSolution a, in ShotSolution b)
        {
            Assert.That(a.Solved, Is.EqualTo(b.Solved)); Assert.That(a.Reason, Is.EqualTo(b.Reason));
            Assert.That(a.TargetLowered, Is.EqualTo(b.TargetLowered)); Assert.That(a.SpeedRaised, Is.EqualTo(b.SpeedRaised));
            foreach (var pair in new[] { (a.Speed, b.Speed), (a.Velocity.x, b.Velocity.x), (a.Velocity.y, b.Velocity.y), (a.Velocity.z, b.Velocity.z),
                (a.TargetUsed.x, b.TargetUsed.x), (a.TargetUsed.y, b.TargetUsed.y) })
                Assert.That(BitConverter.SingleToInt32Bits(pair.Item1), Is.EqualTo(BitConverter.SingleToInt32Bits(pair.Item2)));
        }

        private static readonly Vector3 FromBack = new Vector3(3.2f, 1.0f, 8.0f);

        [TestCase("reference")][TestCase("finisher")]
        public void FullPowerLob_FromTheBack_BouncesInsideAtTheSameFrontWallPoint(string player)
        {
            var ctx = Context(); var arm = Arm(player); var aim = new Vector2(3.2f, 4.0f);
            var original = Human(ctx, FromBack, aim, 1f, arm);
            Assert.That(original.Solved, Is.True, "fixture solves");
            Assert.That(FrontDeepDrive.Active(1f, FromBack, aim, ctx.Court), Is.False, "fixture: outside the front deep drive zone");
            Assert.That(Flight(ctx, FromBack, original.Velocity).inside, Is.False, "fixture: today it goes out or into the back wall before the bounce");
            var guarded = Guard(ctx, FromBack, aim, 1f, original, out var info);
            Assert.That(info.Reason, Is.EqualTo(LobGuard.ReasonActed)); Assert.That(info.Acted, Is.True);
            Assert.That(guarded.Reason, Is.EqualTo(LobGuard.ReasonActed)); Assert.That(guarded.Solved, Is.True);
            Assert.That(guarded.TargetUsed.x, Is.EqualTo(original.TargetUsed.x).Within(1e-3f), "same front-wall x");
            Assert.That(guarded.TargetUsed.y, Is.EqualTo(original.TargetUsed.y).Within(1e-3f), "same front-wall y");
            Assert.That(guarded.Speed, Is.LessThan(original.Speed), "slower than the original");
            Assert.That(info.OriginalSpeed, Is.EqualTo(original.Speed)); Assert.That(info.ChosenSpeed, Is.EqualTo(guarded.Speed));
            var flight = Flight(ctx, FromBack, guarded.Velocity);
            Assert.That(flight.inside, Is.True, "legal to the second bounce"); Assert.That(flight.backBeforeBounce, Is.False, "bounces before the back wall");
            Assert.That(ctx.Factory.LiveInstances, Is.Zero);
        }

        [Test]
        public void Evaluations_NeverExceedTheBound()
        {
            var ctx = Context(); var aim = new Vector2(3.2f, 4.0f);
            var original = Human(ctx, FromBack, aim, 1f, FatigueArm.None);
            Guard(ctx, FromBack, aim, 1f, original, out var info);
            Assert.That(info.Evaluations, Is.GreaterThan(1)); Assert.That(info.Evaluations, Is.LessThanOrEqualTo(LobGuard.MaxEvaluations));
            Assert.That(LobGuard.MaxEvaluations, Is.EqualTo(15));
        }

        [Test]
        public void HalfPowerLob_ThatAlreadyLandsInside_IsReturnedBitForBit()
        {
            var ctx = Context(); var aim = new Vector2(3.2f, 4.0f);
            var original = Human(ctx, FromBack, aim, .5f, FatigueArm.None);
            Assert.That(Flight(ctx, FromBack, original.Velocity).inside, Is.True, "fixture: P 0.5 already bounces inside");
            var guarded = Guard(ctx, FromBack, aim, .5f, original, out var info);
            Assert.That(info.Reason, Is.EqualTo("already-legal")); Assert.That(info.Acted, Is.False);
            Same(guarded, original);
        }

        [Test]
        public void BelowThreeMetres_IsReturnedBitForBit()
        {
            var ctx = Context(); var aim = new Vector2(3.2f, 2.9f);
            var original = Human(ctx, FromBack, aim, 1f, FatigueArm.None);
            var guarded = Guard(ctx, FromBack, aim, 1f, original, out var info);
            Assert.That(info.Reason, Is.EqualTo("inactive")); Assert.That(info.Evaluations, Is.Zero);
            Same(guarded, original);
        }

        [Test]
        public void WhenTheFrontDeepDriveActed_TheGuardStaysOut()
        {
            var ctx = Context(); var aim = new Vector2(3.2f, 4.0f);
            var original = Human(ctx, FromBack, aim, 1f, FatigueArm.None);
            var acted = new ShotSolution(true, original.Velocity, original.Speed, original.TargetUsed, false, false, FrontDeepDrive.ReasonActed);
            var guarded = Guard(ctx, FromBack, aim, 1f, acted, out var info);
            Assert.That(info.Reason, Is.EqualTo("inactive")); Assert.That(info.Evaluations, Is.Zero);
            Same(guarded, acted);
        }
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Config;
using SquashClash.Core.Court;
using SquashClash.Core.Players;
using SquashClash.Core.Rally;
using SquashClash.Core.Shot;
using SquashClash.Core.Simulation;
using SquashClash.Core.Tests.Config;
using SquashClash.Core.Tests.Rally;
using UnityEngine;

namespace SquashClash.Core.Tests.Players
{
    // Player types (spec 2026-12-13): the six visible ratings act on the human only; the reference profile is the old game bit for bit.
    public sealed class PlayerTraitsMatchTests
    {
        private static readonly AnalyticBallSimulationFactory Factory = new AnalyticBallSimulationFactory(UnityEngine.Physics.bounceThreshold);
        private PlayerCatalog catalog;
        private PlayerProfile Reference => catalog.Resolve(PlayerCatalog.ReferenceId);
        private PlayerProfile Retriever => catalog.Resolve(PlayerCatalog.RetrieverId);
        private PlayerProfile Finisher => catalog.Resolve(PlayerCatalog.FinisherId);
        private PlayerProfile Tactician => catalog.Resolve(PlayerCatalog.TacticianId);

        [SetUp]
        public void SetUp() => catalog = PlayerCatalog.Parse(File.ReadAllText(Path.Combine(Application.dataPath,
            "SquashClash/Editor/PlayerSelection/Players.v1.json")));

        private sealed class Toucher : IRallyBrain, IRallyVolleyToucher
        {
            private readonly BotBrain inner;
            private readonly double leadMs;
            public Toucher(RallyContext ctx, long seed, double leadMs) { inner = new BotBrain(ctx, 30, seed); this.leadMs = leadMs; }
            public int PerceptionSteps => inner.PerceptionSteps;
            public Vector2 StanceNoise() => inner.StanceNoise();
            public AiShot Decide(in AiObservation o, in ReceptionPlan own) => inner.Decide(o, own);
            public double TouchMsAfterLaunch(in ReceptionPlan own, double bounceTStarMsAfterLaunch) => bounceTStarMsAfterLaunch - leadMs;
        }

        private static RallySim Sim(RallyContext ctx, PlayerProfile profile, bool noProfile, long seed, bool touch)
        {
            IRallyBrain human = touch ? new Toucher(ctx, seed, 850) : new BotBrain(ctx, 30, seed);
            var rival = RivalAi.For(ctx, AiLevel.Medium, RivalStyleId.Fondista, seed + 1);
            return noProfile ? new RallySim(ctx, human, rival) : RallySim.ForPlayer(ctx, human, rival, profile);
        }

        private static List<string> Play(RallyContext ctx, PlayerProfile profile, bool noProfile, long seed, bool touch, int points)
        {
            var log = new List<string>();
            using var sim = Sim(ctx, profile, noProfile, seed, touch);
            for (int k = 0; k < points; k++)
            {
                var o = sim.PlayPoint(k % 2 == 0 ? PlayerId.Rival : PlayerId.Human, k % 4 < 2 ? ServiceBox.Right : ServiceBox.Left);
                log.Add(FatigueIntegrationTests.Signature(o, sim) + "|" + sim.HumanEnergy.Energy.ToString("R") + "|" + sim.RivalEnergy.Energy.ToString("R")
                    + "|" + string.Join(",", o.Receptions.Select(r => r.ContactStep + ":" + (r.Input.Speed).ToString("R") + ":" + r.Input.Aim.y.ToString("R") + ":" + r.VolleySprintFactor.ToString("R"))));
            }
            return log;
        }

        [Test]
        public void ReferenceProfile_PlaysTheOldMatchBitForBit()
        {
            var ctx = RallyFixtures.Context();
            foreach (bool touch in new[] { false, true })
                for (int i = 0; i < 2; i++)
                {
                    var old = Play(ctx, null, true, 20261213 + 2 * i, touch, 14);
                    Assert.That(Play(ctx, Reference, false, 20261213 + 2 * i, touch, 14), Is.EqualTo(old), "reference touch=" + touch);
                    Assert.That(Play(ctx, null, false, 20261213 + 2 * i, touch, 14), Is.EqualTo(old), "null touch=" + touch);
                }
        }

        [Test]
        public void ANonReferenceProfile_ReallyChangesThePlay()
        {
            var ctx = RallyFixtures.Context();
            var old = Play(ctx, null, true, 20261213, true, 14);
            foreach (var p in new[] { Retriever, Finisher, Tactician })
                Assert.That(Play(ctx, p, false, 20261213, true, 14), Is.Not.EqualTo(old), p.Id);
        }

        [Test]
        public void Retriever_EndsTenFixedPointsWithMoreEnergyThanFinisher()
        {
            var ctx = RallyFixtures.Context();
            double Final(PlayerProfile p)
            {
                using var sim = Sim(ctx, p, false, 20261213, true);
                double spent = 0;
                for (int k = 0; k < 10; k++)
                {
                    var o = sim.PlayPoint(k % 2 == 0 ? PlayerId.Rival : PlayerId.Human, k % 4 < 2 ? ServiceBox.Right : ServiceBox.Left);
                    spent += o.HumanFatigue.MovementCost + o.HumanFatigue.StrongCost + o.HumanFatigue.VolleyCost;
                }
                return spent;
            }
            double retriever = Final(Retriever), finisher = Final(Finisher);
            Assert.That(retriever, Is.LessThan(finisher), "energy spent in 10 points");
            using var a = Sim(ctx, Retriever, false, 20261213, true);
            using var b = Sim(ctx, Finisher, false, 20261213, true);
            for (int k = 0; k < 10; k++)
            {
                var server = k % 2 == 0 ? PlayerId.Rival : PlayerId.Human;
                var box = k % 4 < 2 ? ServiceBox.Right : ServiceBox.Left;
                a.PlayPoint(server, box);
                b.PlayPoint(server, box);
            }
            Assert.That(a.HumanEnergy.Energy, Is.GreaterThan(b.HumanEnergy.Energy), "energy left after 10 points");
        }

        // Calibration of 14 Dec (spec section 11): Resistance scales the costs and the recovery between points, never the quiet recovery inside a point.
        [Test]
        public void EnduranceFactors_ScaleCostsAndTheRecoveryBetweenPointsButNotTheQuietRecovery()
        {
            var settings = FatigueSettings.From(ConfigFixtures.Default());
            FatigueState Run(double factor, double recover)
            {
                var s = new FatigueState(settings, 100) { CostFactor = factor, RecoverFactor = recover };
                s.BeginPoint();
                s.Step(2.0, BodyPhase.Approaching, 3f, false);
                s.Strike(1);
                s.Volley(4);
                for (int i = 0; i < 120; i++) s.Step(0, BodyPhase.Waiting, 0, false);
                return s;
            }
            var neutral = Run(1, 1);
            var half = Run(.5, 1);
            Assert.That(half.Point.MovementCost, Is.EqualTo(neutral.Point.MovementCost * .5).Within(1e-9));
            Assert.That(half.Point.StrongCost, Is.EqualTo(neutral.Point.StrongCost * .5).Within(1e-9));
            Assert.That(half.Point.VolleyCost, Is.EqualTo(neutral.Point.VolleyCost * .5).Within(1e-9));
            Assert.That(half.Point.QuietRecovered, Is.EqualTo(neutral.Point.QuietRecovered).Within(1e-9), "quiet recovery is never scaled");
            var fast = Run(1, 1.35);
            var slow = Run(1, .75);
            Assert.That(fast.Point.QuietRecovered, Is.EqualTo(neutral.Point.QuietRecovered).Within(1e-9));
            neutral.ClosePoint();
            fast.ClosePoint();
            slow.ClosePoint();
            Assert.That(fast.Point.BetweenRecovered, Is.EqualTo(neutral.Point.BetweenRecovered * 1.35).Within(1e-9));
            Assert.That(slow.Point.BetweenRecovered, Is.EqualTo(neutral.Point.BetweenRecovered * .75).Within(1e-9));
            Assert.That(fast.Energy, Is.GreaterThan(neutral.Energy));
            Assert.That(slow.Energy, Is.LessThan(neutral.Energy));
        }

        [Test]
        public void TheReferenceProfileAndNullNeverTouchTheRecovery_BitForBit()
        {
            var ctx = RallyFixtures.Context();
            foreach (bool noProfile in new[] { true, false })
            {
                using var sim = Sim(ctx, noProfile ? null : Reference, noProfile, 20261214, false);
                Assert.That(sim.HumanEnergy.RecoverFactor, Is.EqualTo(1.0));
                var bits = new List<long>();
                for (int k = 0; k < 6; k++)
                {
                    var o = sim.PlayPoint(k % 2 == 0 ? PlayerId.Rival : PlayerId.Human, ServiceBox.Right);
                    bits.Add(System.BitConverter.DoubleToInt64Bits(o.HumanFatigue.BetweenRecovered));
                    // The old arithmetic of ClosePoint, recomputed from the point's own numbers.
                    double before = o.HumanFatigue.End;
                    double expected = System.Math.Max(0, System.Math.Min(100, before + ctx.Fatigue.RecoverBetween * (100 - before))) - before;
                    Assert.That(System.BitConverter.DoubleToInt64Bits(o.HumanFatigue.BetweenRecovered), Is.EqualTo(System.BitConverter.DoubleToInt64Bits(expected)), "point " + k);
                }
            }
        }

        [Test]
        public void TheSimulationGivesTheHumanItsTraitsAndTheRivalNone()
        {
            var ctx = RallyFixtures.Context();
            using var sim = Sim(ctx, Finisher, false, 20261213, false);
            Assert.That(sim.HumanEnergy.CostFactor, Is.EqualTo(System.Math.Exp(.5)).Within(1e-5));
            Assert.That(sim.HumanEnergy.RecoverFactor, Is.EqualTo(.75).Within(1e-5));
            Assert.That(sim.RivalEnergy.CostFactor, Is.EqualTo(1.0));
            Assert.That(sim.RivalEnergy.RecoverFactor, Is.EqualTo(1.0));
            Assert.That(sim.Human.RecoveryFactor, Is.EqualTo(.76f).Within(1e-5f));
            Assert.That(sim.Rival.RecoveryFactor, Is.EqualTo(1f));
            sim.SetEnergy(80, 80);
            Assert.That(sim.HumanEnergy.CostFactor, Is.EqualTo(System.Math.Exp(.5)).Within(1e-5));
            Assert.That(sim.HumanEnergy.RecoverFactor, Is.EqualTo(.75).Within(1e-5));
            using var plain = Sim(ctx, Reference, false, 20261213, false);
            Assert.That(plain.HumanEnergy.CostFactor, Is.EqualTo(1.0));
            Assert.That(plain.Human.RecoveryFactor, Is.EqualTo(1f));
        }

        // ---- the striker's arm -------------------------------------------------------------------------------------------------------

        private readonly BodyFrame body = new BodyFrame(new Vector2(3.2f, 5.5f), true, 1.3f, .6f, .4f, 1.1f, .3f);
        private readonly Vector2 aim = new Vector2(2.6f, 1.5f);

        private CausalReference Reference0()
        {
            var flight = new Trajectory();
            for (int i = 0; i <= 230; i++)
                flight.States.Add(new BallState { Step = i, Position = new Vector3(2.6f, .6f, 5.5f + (i - 150) * .01f), Velocity = new Vector3(0, 0, 1) });
            Func<SurfaceId, long, float, ContactEvent> ev = (surface, step, height) =>
            {
                var n = CourtDimensions.InwardNormal(surface);
                return new ContactEvent(surface, new Vector3(2.6f, height, 5.5f) - n * .02f, Vector2.zero, n, step, 0, ContactTiming.Exact, Vector3.zero, false);
            };
            flight.Contacts.Add(ev(SurfaceId.FrontWall, 1, 1.2f));
            flight.Contacts.Add(ev(SurfaceId.Floor, 101, .02f));
            flight.Contacts.Add(ev(SurfaceId.Floor, 201, .02f));
            var plan = new ContactPlan(true, new SimTime(100), new SimTime(200), 150, flight.States[150].Position, StrokeSide.Drive, 1, body,
                new LegalSettings(.05f, 2, 100, 0), CourtDimensions.Standard());
            var clock = new ClockMap();
            clock.Begin(1, 0, 0, 1, 1, 100);
            return CausalQuality.Prepare(flight, plan, clock, new TimingSettings(40, true, 100, false, 0), 0, 1);
        }

        private CausalShotResult Solve(PlayerProfile profile, Vector3 contact, float power)
        {
            var cfg = EffectiveConfig.From(ConfigFixtures.Default());
            var arm = FatigueSettings.From(ConfigFixtures.Default()).Arm(100).WithPlayer(PlayerTraits.For(profile));
            return CausalQuality.Solve(Reference0(), body, contact, aim, power, cfg, Factory, arm);
        }

        [Test]
        public void NeutralArm_ChangesNothing()
        {
            var traits = PlayerTraits.For(Reference);
            var arm = FatigueSettings.From(ConfigFixtures.Default()).Arm(30);
            Assert.That(arm.Active, Is.True);
            Assert.That(arm.WithPlayer(traits).SpeedLoss, Is.EqualTo(arm.SpeedLoss));
            Assert.That(arm.WithPlayer(traits).PositionGain, Is.EqualTo(arm.PositionGain));
            Assert.That(arm.WithPlayer(traits).PowerFraction, Is.EqualTo(0f));
            Assert.That(arm.WithPlayer(traits).ControlFactor, Is.EqualTo(1f));
            var input = new[] { new CausalVector(.3f, -.1f, "timing"), new CausalVector(.4f, -.2f, "stretch") };
            Assert.That(CausalQuality.ApplyFatigue(input, FatigueArm.None.WithPlayer(traits)), Is.SameAs(input));
            Assert.That(CausalQuality.ApplyFatigue(input, FatigueArm.None.WithPlayer(PlayerTraits.For(null))), Is.SameAs(input));
        }

        [Test]
        public void Power_FinisherHitsHarderThanReferenceAndRetrieverSofter()
        {
            var contact = new Vector3(2.6f, .6f, 5.5f);
            var plain = Solve(Reference, contact, .5f);
            Assert.That(plain.Vectors.All(v => v.DeltaHeight == 0 && v.DeltaSpeedFraction == 0), Is.True, "precondition: well placed and on time");
            var finisher = Solve(Finisher, contact, .5f);
            var retriever = Solve(Retriever, contact, .5f);
            Assert.That(finisher.Vectors.Count(v => v.Cause == "player-power"), Is.EqualTo(1));
            Assert.That(finisher.Input.Speed, Is.GreaterThan(plain.Input.Speed));
            Assert.That(retriever.Input.Speed, Is.LessThan(plain.Input.Speed));
            Assert.That(finisher.Solution.Solved && plain.Solution.Solved && retriever.Solution.Solved, Is.True);
            Assert.That(finisher.Solution.Speed, Is.GreaterThan(plain.Solution.Speed));
            Assert.That(plain.Solution.Speed, Is.GreaterThan(retriever.Solution.Speed));
            Assert.That(finisher.Input.Speed / plain.Input.Speed, Is.EqualTo(1.1425f).Within(1e-3f)); // the contact is on the drive side: power .09 + .25 * .7 * .3
        }

        [Test]
        public void Control_TacticianMakesASmallerHeightErrorWhenBadlyPlaced()
        {
            var stretched = new Vector3(2f, .9f, 5.5f);
            var plain = Solve(Reference, stretched, .5f);
            var tactician = Solve(Tactician, stretched, .5f);
            var a = plain.Vectors.First(v => v.Cause == "stretch");
            var b = tactician.Vectors.First(v => v.Cause == "stretch");
            Assert.That(Mathf.Abs(b.DeltaHeight), Is.LessThan(Mathf.Abs(a.DeltaHeight)));
            Assert.That(b.DeltaHeight, Is.EqualTo(a.DeltaHeight * .98f).Within(1e-5f)); // drive side: control .70 + 1.0 * .7 * .4
            Assert.That(tactician.Input.Aim.y - aim.y, Is.LessThan(plain.Input.Aim.y - aim.y));
        }

        // Criterion 3 of spec 12.6 (stretch and jam only): the solve reads the side of the contact itself.
        [Test]
        public void Control_TacticianMissesLessOffTheBackhandThanOffTheForehandWhenBadlyPlaced()
        {
            var cfg = EffectiveConfig.From(ConfigFixtures.Default());
            var arm = FatigueSettings.From(ConfigFixtures.Default()).Arm(100).WithPlayer(PlayerTraits.For(Tactician));
            var drive = CausalQuality.Solve(Reference0(), body, new Vector3(2f, .9f, 5.5f), aim, .5f, cfg, Factory, arm);
            var backhand = CausalQuality.Solve(Reference0(), body, new Vector3(4.4f, .9f, 5.5f), aim, .5f, cfg, Factory, arm);
            var d = drive.Vectors.First(v => v.Cause == "stretch");
            var b = backhand.Vectors.First(v => v.Cause == "stretch");
            Assert.That(b.DeltaHeight / d.DeltaHeight, Is.EqualTo(.58f / .98f).Within(1e-3f));
            var left = FatigueSettings.From(ConfigFixtures.Default()).Arm(100).WithPlayer(PlayerTraits.For(Tactician), true);
            var mirrored = CausalQuality.Solve(Reference0(), body, new Vector3(2f, .9f, 5.5f), aim, .5f, cfg, Factory, left);
            // Same contact as `drive`: left-handed, the geometric Drive side is the drawn backhand (control .70 - .7 * .4 = .42 instead of .98).
            Assert.That(mirrored.Vectors.First(v => v.Cause == "stretch").DeltaHeight / d.DeltaHeight, Is.EqualTo(.42f / .98f).Within(1e-3f));
        }

        [Test]
        public void Control_ScalesStretchAndJamOnTopOfTheFatigueGain()
        {
            var traits = PlayerTraits.For(Tactician);
            var arm = new FatigueArm(.04f, .25f, 1).WithPlayer(traits);
            var input = new[] { new CausalVector(.3f, -.1f, "timing"), new CausalVector(.4f, -.2f, "stretch"), new CausalVector(.3f, -.15f, "jam") };
            var output = CausalQuality.ApplyFatigue(input, arm);
            // A1 (spec section 13): timing follows the general Control factor too, without the fatigue gain.
            Assert.That(output[0].DeltaHeight, Is.EqualTo(.3f * .70f).Within(1e-5f));
            Assert.That(output[1].DeltaHeight, Is.EqualTo(.4f * 1.25f * .70f).Within(1e-5f));
            Assert.That(output[2].DeltaSpeedFraction, Is.EqualTo(-.15f * 1.25f * .70f).Within(1e-5f));
        }

        // ---- volley sprint and recovery ----------------------------------------------------------------------------------------------

        private static (Trajectory t, PointRules rules, PlayerBody body, int delay) NeutralReception(RallyContext ctx)
        {
            var t = ctx.Predict(ctx.NeutralLaunch(PlayerId.Human));
            var rules = ctx.NewRules();
            rules.Begin(null, PlayerId.Human);
            var b = RallyFixtures.Body(ctx, PlayerId.Human, ctx.WaitPosition(PlayerId.Human));
            int delay = ctx.Steps(ctx.Params.ReactionS);
            var plan = ReceptionPlanner.Plan(ctx, t, rules, b, delay, 1);
            b.MoveTo(plan.Stance, delay, BodyPhase.Approaching, BodyPhase.Set);
            return (t, rules, b, delay);
        }

        [Test]
        public void VolleyOffer_FinisherReachesALaterSPrimeAndRetrieverAnEarlierOne()
        {
            var ctx = RallyFixtures.Context();
            var (t, rules, b, delay) = NeutralReception(ctx);
            var plain = HumanVolley.OfferDetail(ctx, t, rules, b, delay, 1);
            Assert.That(plain.Offer.Exists, Is.True, plain.Offer.Reason);
            var neutral = HumanVolley.OfferDetail(ctx, t, rules, b, delay, 1, 0, PlayerTraits.For(Reference));
            Assert.That((neutral.S, neutral.SPrime), Is.EqualTo((plain.S, plain.SPrime)));
            var finisher = HumanVolley.OfferDetail(ctx, t, rules, b, delay, 1, 0, PlayerTraits.For(Finisher));
            var retriever = HumanVolley.OfferDetail(ctx, t, rules, b, delay, 1, 0, PlayerTraits.For(Retriever));
            Assert.That(finisher.SPrime, Is.GreaterThan(plain.SPrime));
            Assert.That(retriever.SPrime, Is.LessThan(plain.SPrime));
            Assert.That(finisher.S, Is.EqualTo(plain.S), "the offer without sprint does not move");
        }

        [Test]
        public void Recovery_FactorActsOnlyWhileRecovering()
        {
            var ctx = RallyFixtures.Context();
            int Steps(float factor, BodyPhase moving, BodyPhase arrived)
            {
                var b = RallyFixtures.Body(ctx, PlayerId.Human, new Vector2(.4f, 3f));
                b.RecoveryFactor = factor;
                b.MoveTo(new Vector2(3.2f, 8f), 0, moving, arrived);
                int n = 0;
                while (b.Phase == moving && n < 2000) { b.Step(); n++; }
                return n;
            }
            int baseRecover = Steps(1f, BodyPhase.Recovering, BodyPhase.Waiting);
            Assert.That(Steps(1.16f, BodyPhase.Recovering, BodyPhase.Waiting), Is.LessThan(baseRecover));
            Assert.That(Steps(.76f, BodyPhase.Recovering, BodyPhase.Waiting), Is.GreaterThan(baseRecover));
            int baseApproach = Steps(1f, BodyPhase.Approaching, BodyPhase.Set);
            Assert.That(Steps(1.16f, BodyPhase.Approaching, BodyPhase.Set), Is.EqualTo(baseApproach), "approaching is untouched");
            Assert.That(Steps(.76f, BodyPhase.Approaching, BodyPhase.Set), Is.EqualTo(baseApproach));
        }

        [Test]
        public void Recovery_TacticianReturnsToTheTInFewerStepsThanReferenceInTheSimulation()
        {
            var ctx = RallyFixtures.Context();
            int Back(PlayerProfile p)
            {
                using var sim = RallySim.ForPlayer(ctx, new BotBrain(ctx, 30, 1), RivalAi.For(ctx, AiLevel.Medium, RivalStyleId.Fondista, 2), p);
                var far = new Vector2(.5f, 9f);
                sim.Human.Teleport(far);
                sim.Human.MoveTo(ctx.WaitPosition(PlayerId.Human), 0, BodyPhase.Recovering, BodyPhase.Waiting);
                int n = 0;
                while (sim.Human.Phase == BodyPhase.Recovering && n < 3000) { sim.Human.Step(); n++; }
                return n;
            }
            Assert.That(Back(Tactician), Is.LessThan(Back(Reference)));
            Assert.That(Back(Finisher), Is.GreaterThan(Back(Reference)));
        }
    }
}

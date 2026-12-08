using System;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Config;
using SquashClash.Core.Rally;
using SquashClash.Core.Shot;
using SquashClash.Core.Simulation;
using SquashClash.Core.Tests.Config;
using UnityEngine;

namespace SquashClash.Core.Tests.Shot
{
    // SP-57 «Recepción del saque», criteria (a) and (b). The reference is written here from the director's own calls
    // (RallyDirector.cs:268-277 and :300-331); it never uses ServeDrillBalls or ShotDrillMode as an oracle.
    public sealed class ServeDrillBallsTests
    {
        private static readonly ServiceBox[] Boxes = { ServiceBox.Right, ServiceBox.Left, ServiceBox.Right, ServiceBox.Left };
        private static readonly ServeType[] Types = { ServeType.Lob, ServeType.Lob, ServeType.Drive, ServeType.Drive };

        private sealed class Reference
        {
            public RallyContext Context;
            public BallState Ball;
            public PointRules Rules;
            public ReceptionPlan Plan;
            public Vector2[] Path;
            public ContactPlan Fixed;
        }

        private static Reference MakeReference(int index)
        {
            var cfg = EffectiveConfig.From(ConfigFixtures.Default());
            Assert.That(cfg.Source.GetBool("fatigue.enabled"), Is.True, "defaults have the fatigue on");
            var ctx = new RallyContext(cfg, new RallyParams(), new AnalyticBallSimulationFactory(Physics.bounceThreshold));
            Assert.That(ctx.ServeKindOn, Is.True);
            var effects = FatigueEffects.For(ctx.Fatigue.Factor(100), ctx.Fatigue);
            Assert.That(effects.ExtraSteps, Is.Zero);
            Assert.That(effects.MovementFactor, Is.EqualTo(1f));

            var box = Boxes[index];
            var ball = ctx.Serve(box, Types[index]);
            var rules = ctx.NewRules();
            rules.BeginServe(PlayerId.Rival, box);
            var body = new PlayerBody(PlayerId.Human, ServePlanner.ReceiverPosition(ctx, box), ctx.Move);
            int delay = ctx.Steps(ctx.Params.ReactionS);
            var trajectory = ctx.Predict(ball);
            var plan = ReceptionPlanner.Plan(ctx, trajectory, rules, body, delay, 1);
            body.MoveTo(plan.Stance, delay, BodyPhase.Approaching, BodyPhase.Set);
            var path = body.PositionsAfter(trajectory.States.Count);
            var refCfg = EffectiveConfig.From(cfg.Source.With("human.x", plan.BodyAtContact.x).With("human.z", plan.BodyAtContact.y));
            var legal = new LegalSettings((float)refCfg.Source.Get("legal.minHeight"), (float)refCfg.Source.Get("legal.maxHeight"),
                refCfg.Physics.StepHz, refCfg.Physics.Gravity, refCfg.Physics.BallRadius, refCfg.Court);
            var fixedPlan = ContactPlanner.Plan(trajectory, BodyFrame.From(refCfg.Source), refCfg.Court, legal, 1);
            return new Reference { Context = ctx, Ball = ball, Rules = rules, Plan = plan, Path = path, Fixed = fixedPlan };
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void Build_IsTheServeOfTheMatch(int index)
        {
            var reference = MakeReference(index);
            var ctx = reference.Context;
            var built = ServeDrillBalls.Build(ctx, index);

            Assert.That(built.Ball.Position, Is.EqualTo(reference.Ball.Position), "ball position");
            Assert.That(built.Ball.Velocity, Is.EqualTo(reference.Ball.Velocity), "ball velocity");
            Assert.That(built.Ball.Step, Is.EqualTo(reference.Ball.Step), "ball step");
            Assert.That(built.Box, Is.EqualTo(Boxes[index]));
            Assert.That(built.Type, Is.EqualTo(Types[index]));
            Assert.That(built.BodyPath[0], Is.EqualTo(ServePlanner.ReceiverPosition(ctx, Boxes[index])), "the body starts in the back quarter");
            Assert.That(reference.Plan.Reachable, Is.True);
            Assert.That(built.BodyAtContact, Is.EqualTo(reference.Plan.BodyAtContact));
            Assert.That(built.BodyPath, Is.EqualTo(reference.Path));
            Assert.That(reference.Fixed.Exists, Is.True, "the fixed-body plan exists");
            Assert.That(built.EarlyMs, Is.EqualTo(ctx.ServeReceptionEarlyMs(PlayerId.Human, reference.Rules)));
            Assert.That(built.EarlyMs, Is.EqualTo(new RallyParams().HumanServeEarlyMs));
            Assert.That(built.RivalPosition, Is.EqualTo(ServePlanner.BoxPosition(ctx, Boxes[index])));
        }

        [Test]
        public void TheFourServesAreLegal()
        {
            var ctx = MakeReference(0).Context;
            for (int i = 0; i < 4; i++)
                Assert.That(ServePlanner.Forecast(ctx, ctx.Serve(Boxes[i], Types[i]), Boxes[i], out _), Is.True, "serve " + i);
        }

        [Test]
        public void Table_HasTheFourServes()
        {
            Assert.That(ServeDrillBalls.Count, Is.EqualTo(4));
            for (int i = 0; i < 4; i++)
            {
                Assert.That(ServeDrillBalls.BoxOf(i), Is.EqualTo(Boxes[i]), "box " + i);
                Assert.That(ServeDrillBalls.TypeOf(i), Is.EqualTo(Types[i]), "type " + i);
            }
        }

        [TestCase(-1)]
        [TestCase(4)]
        public void Build_RejectsAnIndexOutsideTheTable(int index)
        {
            var ctx = MakeReference(0).Context;
            Assert.Throws<ArgumentOutOfRangeException>(() => ServeDrillBalls.Build(ctx, index));
        }

        // (b) Catalog

        [Test]
        public void Catalog_HasTheServeDrillLast()
        {
            var drill = ShotDrills.All.FirstOrDefault(item => item.Id == "serve");
            Assert.That(drill, Is.Not.Null);
            Assert.That(ShotDrills.All[ShotDrills.All.Count - 1], Is.SameAs(drill));
            Assert.That(drill.Name, Is.EqualTo("Recepción"));
            Assert.That(drill.Kind, Is.EqualTo(ShotDrillKind.Serve));
            Assert.That(drill.Launches, Is.EqualTo(new[] { 0, 3, 2, 1, 0, 3, 2, 1 }));
            for (int i = 1; i < drill.Launches.Count; i++)
                Assert.That(drill.Launches[i], Is.Not.EqualTo(drill.Launches[i - 1]), "no two equal serves in a row at " + i);
            foreach (int index in new[] { 0, 1, 2, 3 })
                Assert.That(drill.Launches.Count(launch => launch == index), Is.EqualTo(2), "serve " + index);
        }

        [Test]
        public void Catalog_KeepsDriveAndVolleyAsPractice()
        {
            foreach (string id in new[] { "drive", "volley" })
            {
                var drill = ShotDrills.All.FirstOrDefault(item => item.Id == id);
                Assert.That(drill, Is.Not.Null, id);
                Assert.That(drill.Kind, Is.EqualTo(ShotDrillKind.Practice), id);
            }
        }

        [TestCase(4)]
        [TestCase(-1)]
        public void AServeDrillRejectsAnIndexOutsideTheTable(int index)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new ShotDrill("x", "X", ShotDrillKind.Serve, index));
        }

        [Test]
        public void TheServeSummaryHasNoAfterBounceRow()
        {
            var drill = ShotDrills.All.FirstOrDefault(item => item.Id == "serve");
            Assert.That(drill, Is.Not.Null);
            Assert.That(ShotDrillSummary.Rows(new ShotDrillRun(drill)).Select(row => row.Id), Does.Not.Contain("afterbounce"));
        }
    }
}

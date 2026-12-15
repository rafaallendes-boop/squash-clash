using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Config;
using SquashClash.Core.Court;
using SquashClash.Core.Players;
using SquashClash.Core.Shot;
using SquashClash.Core.Simulation;
using SquashClash.Core.Tests.Config;
using UnityEngine;

namespace SquashClash.Core.Tests.Players
{
    // A1 (spec 2026-12-13, section 13): the general Control factor of the human also scales the causal «timing» vector. Side and fatigue gain do not.
    public sealed class PlayerTimingControlTests
    {
        private PlayerCatalog catalog;
        private PlayerTraits Of(string id) => PlayerTraits.For(catalog.Resolve(id));
        private static readonly AnalyticBallSimulationFactory Factory = new AnalyticBallSimulationFactory(UnityEngine.Physics.bounceThreshold);

        [SetUp]
        public void SetUp() => catalog = PlayerCatalog.Parse(File.ReadAllText(Path.Combine(Application.dataPath,
            "SquashClash/Editor/PlayerSelection/Players.v1.json")));

        private static CausalVector[] Input() => new[] { new CausalVector(.3f, -.1f, "timing"), new CausalVector(.4f, -.2f, "stretch"), new CausalVector(.3f, -.15f, "jam") };

        [Test]
        public void TimingIsScaledByTheGeneralControlFactorOnBothSides()
        {
            foreach (var (id, factor) in new[] { (PlayerCatalog.TacticianId, .70f), (PlayerCatalog.FinisherId, .88f) })
                foreach (var side in new[] { StrokeSide.Drive, StrokeSide.Backhand })
                    foreach (bool left in new[] { false, true })
                    {
                        var output = CausalQuality.ApplyFatigue(Input(), FatigueArm.None.WithPlayer(Of(id), left).ForSide(side));
                        Assert.That(output[0].Cause, Is.EqualTo("timing"));
                        Assert.That(output[0].DeltaHeight, Is.EqualTo(.3f * factor).Within(1e-5f), id + " " + side + " left=" + left);
                        Assert.That(output[0].DeltaSpeedFraction, Is.EqualTo(-.1f * factor).Within(1e-5f), id + " " + side + " left=" + left);
                    }
        }

        [Test]
        public void TheFatigueGainDoesNotScaleTiming()
        {
            var arm = new FatigueArm(.04f, .25f, 1).WithPlayer(Of(PlayerCatalog.TacticianId)).ForSide(StrokeSide.Drive);
            var output = CausalQuality.ApplyFatigue(Input(), arm);
            Assert.That(output[0].DeltaHeight, Is.EqualTo(.3f * .70f).Within(1e-5f));
        }

        [Test]
        public void ARetrieverWithControlFiftyAndTheReferenceKeepTimingBitForBit()
        {
            var input = Input();
            var retriever = CausalQuality.ApplyFatigue(input, FatigueArm.None.WithPlayer(Of(PlayerCatalog.RetrieverId)).ForSide(StrokeSide.Drive));
            Assert.That(retriever[0], Is.EqualTo(input[0]));
            var reference = FatigueArm.None.WithPlayer(Of(PlayerCatalog.ReferenceId));
            Assert.That(CausalQuality.ApplyFatigue(input, reference), Is.SameAs(input));
            Assert.That(CausalQuality.ApplyFatigue(input, FatigueArm.None.WithPlayer(PlayerTraits.For(null))), Is.SameAs(input));
        }

        private readonly BodyFrame body = new BodyFrame(new Vector2(3.2f, 5.5f), true, 1.3f, .6f, .4f, 1.1f, .3f);
        private readonly Vector3 well = new Vector3(2.6f, .6f, 5.5f);
        private readonly Vector2 aim = new Vector2(2.6f, 1.5f);

        private CausalReference Reference()
        {
            var flight = new Trajectory();
            for (int i = 0; i <= 230; i++) flight.States.Add(new BallState { Step = i, Position = new Vector3(2.6f, .6f, 5.5f + (i - 150) * .01f), Velocity = new Vector3(0, 0, 1) });
            Func<SurfaceId, long, float, ContactEvent> ev = (surface, step, height) => { var n = CourtDimensions.InwardNormal(surface); return new ContactEvent(surface, new Vector3(2.6f, height, 5.5f) - n * .02f, Vector2.zero, n, step, 0, ContactTiming.Exact, Vector3.zero, false); };
            flight.Contacts.Add(ev(SurfaceId.FrontWall, 1, 1.2f)); flight.Contacts.Add(ev(SurfaceId.Floor, 101, .02f)); flight.Contacts.Add(ev(SurfaceId.Floor, 201, .02f));
            var plan = new ContactPlan(true, new SimTime(100), new SimTime(200), 150, flight.States[150].Position, StrokeSide.Drive, 1, body, new LegalSettings(.05f, 2, 100, 0), CourtDimensions.Standard());
            var clock = new ClockMap(); clock.Begin(1, 0, 0, 1, 1, 100);
            return CausalQuality.Prepare(flight, plan, clock, new TimingSettings(40, true, 100, false, 0), 0, 1);
        }

        [Test]
        public void ALateRelease_TheTacticianAndTheFinisherMissLessInHeightThanTheAllRounder_EachByItsOwnValue()
        {
            var cfg = EffectiveConfig.From(ConfigFixtures.Default()); var r = Reference();
            // A contact 0.3 m off the planned point: a timing error, the same for every player.
            var late = new Vector3(2.6f, .6f, 5.8f);
            float Error(FatigueArm arm) { var res = CausalQuality.Solve(r, body, late, aim, .5f, cfg, Factory, arm); return res.Vectors.Where(v => v.Cause == "timing").Sum(v => v.DeltaHeight); }
            float completo = Error(FatigueArm.None);
            float tactician = Error(FatigueArm.None.WithPlayer(Of(PlayerCatalog.TacticianId)).ForSide(body.SideFor(late)));
            float finisher = Error(FatigueArm.None.WithPlayer(Of(PlayerCatalog.FinisherId)).ForSide(body.SideFor(late)));
            Assert.That(completo, Is.GreaterThan(0f), "precondition: a late contact carries a timing height error");
            Assert.That(tactician, Is.EqualTo(completo * .70f).Within(1e-5f));
            Assert.That(finisher, Is.EqualTo(completo * .88f).Within(1e-5f));
            Assert.That(tactician, Is.LessThan(finisher));
            Assert.That(finisher, Is.LessThan(completo));
        }
    }
}

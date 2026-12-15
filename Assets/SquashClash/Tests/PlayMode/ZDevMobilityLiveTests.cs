#if UNITY_EDITOR
using System;
using System.Collections;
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
using SquashClash.Runtime.Players;
using SquashClash.Runtime.Rally;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace SquashClash.Runtime.Tests
{
    public sealed class ZMatchMobilityIsolationTests : ZFirstRunFixture
    {
        private int? savedEnabled;
        private string savedProfile;

        [OneTimeSetUp]
        public void SaveEnabledProfileBeforeTheTest()
        {
            if (PlayerPrefs.HasKey(MatchPlayerMobility.EnabledKey))
                savedEnabled = PlayerPrefs.GetInt(MatchPlayerMobility.EnabledKey);
            if (PlayerPrefs.HasKey(PlayerSelection.PreferenceKey))
                savedProfile = PlayerPrefs.GetString(PlayerSelection.PreferenceKey);
            PlayerPrefs.SetInt(MatchPlayerMobility.EnabledKey, 1);
            PlayerPrefs.SetString(PlayerSelection.PreferenceKey, PlayerCatalog.RetrieverId);
            PlayerPrefs.Save();
        }

        [UnitySetUp] public IEnumerator SetUp() => Boot(false);
        [UnityTearDown] public IEnumerator TearDown() => Shutdown();

        [OneTimeTearDown]
        public void RestoreEditorPreferences()
        {
            try
            {
                Assert.That(PlayerPrefs.GetInt(MatchPlayerMobility.EnabledKey), Is.EqualTo(1));
                Assert.That(PlayerPrefs.GetString(PlayerSelection.PreferenceKey), Is.EqualTo(PlayerCatalog.RetrieverId));
            }
            finally
            {
                if (savedEnabled.HasValue) PlayerPrefs.SetInt(MatchPlayerMobility.EnabledKey, savedEnabled.Value);
                else PlayerPrefs.DeleteKey(MatchPlayerMobility.EnabledKey);
                if (savedProfile != null) PlayerPrefs.SetString(PlayerSelection.PreferenceKey, savedProfile);
                else PlayerPrefs.DeleteKey(PlayerSelection.PreferenceKey);
                PlayerPrefs.Save();
            }
        }

        [Test]
        public void RegressionMatchIgnoresTheSavedEnabledProfile()
        {
            Assert.That(app.DevTools, Is.True);
            Assert.That(rally.StartMatch(), Is.True);
            var context = new RallyContext(EffectiveConfig.From(app.Tuning.Applied), rally.Params,
                new AnalyticBallSimulationFactory(UnityEngine.Physics.bounceThreshold));
            var start = rally.Human.Position;
            var target = start + Vector2.up * 6;
            var neutral = new PlayerBody(PlayerId.Human, start, context.Move);

            Assert.That(rally.Human.StepsToReach(target, 0, out _), Is.EqualTo(neutral.StepsToReach(target, 0, out _)),
                "A regression match must use neutral movement even with an enabled profile saved in the Editor.");
            PlayerPrefs.SetString(PlayerSelection.PreferenceKey, PlayerCatalog.FinisherId);
        }
    }

    public sealed class ZDevMobilityLiveTests : ZFirstRunFixture
    {
        private const string EnabledKey = MatchPlayerMobility.EnabledKey;
        [UnitySetUp]
        public IEnumerator SetUp()
        {
            PlayerPrefs.SetString(PlayerSelection.PreferenceKey, PlayerCatalog.RetrieverId);
            yield return Boot(false);
        }

        [UnityTearDown] public IEnumerator TearDown() => Shutdown();

        private static PlayerCatalog Catalog() => PlayerCatalog.Parse(File.ReadAllText(Path.Combine(
            Application.dataPath, "SquashClash/Editor/PlayerSelection/Players.v1.json")));

        [Test]
        public void DevControlsReuseTheSavedIdAndOnlyApplyAtTheNextMatch()
        {
            Assert.That(app.DevTools, Is.True);
            var enabled = Find<Toggle>("player-mobility-enabled");
            var profiles = Find<DropdownField>("player-mobility-profile");
            Assert.That(enabled.value, Is.False);
            Assert.That(profiles.choices.Select(profiles.formatListItemCallback),
                Is.EqualTo(new[] { "Completo", "Fondista", "Definidor", "Estratega" }));
            Assert.That(profiles.value, Is.EqualTo(PlayerCatalog.RetrieverId));

            Assert.That(rally.StartMatch(), Is.True);
            var context = new RallyContext(EffectiveConfig.From(app.Tuning.Applied), rally.Params,
                new AnalyticBallSimulationFactory(UnityEngine.Physics.bounceThreshold));
            var catalog = Catalog();
            var reference = catalog.Resolve(PlayerCatalog.ReferenceId);
            var tactician = catalog.Resolve(PlayerCatalog.TacticianId);
            int LongRun() => rally.Human.StepsToReach(rally.Human.Position + Vector2.up * 6, 0, out _);
            int referenceRun = PlayerTrials.RunSteps(reference, context.Move, 6);
            Assert.That(LongRun(), Is.EqualTo(referenceRun));
            profiles.value = PlayerCatalog.TacticianId;
            enabled.value = true;
            Assert.That(PlayerPrefs.GetString(PlayerSelection.PreferenceKey), Is.EqualTo(tactician.Id));
            Assert.That(PlayerPrefs.GetInt(EnabledKey), Is.EqualTo(1));
            Assert.That(LongRun(), Is.EqualTo(referenceRun));

            Assert.That(Drive(() => rally.Phase == RallyPhase.PointOver), Is.True);
            rally.SkipWait();
            rally.Tick();
            Assert.That(rally.Phase, Is.Not.EqualTo(RallyPhase.PointOver));
            var baselineBody = new PlayerBody(PlayerId.Human, rally.Human.Position, context.Move);
            Assert.That(LongRun(), Is.EqualTo(baselineBody.StepsToReach(baselineBody.Position + Vector2.up * 6, 0, out _)));

            rally.StopMode();
            Assert.That(rally.StartMatch(), Is.True);
            var configured = new PlayerBody(PlayerId.Human, rally.Human.Position,
                PlayerTrials.MovementFor(tactician, context.Move));
            Assert.That(LongRun(), Is.EqualTo(configured.StepsToReach(configured.Position + Vector2.up * 6, 0, out _)));
        }

        [TestCase(PlayerCatalog.FinisherId, ServeType.Drive, false)]
        [TestCase(PlayerCatalog.RetrieverId, ServeType.Lob, true)]
        [TestCase(PlayerCatalog.ReferenceId, ServeType.Lob, true)]
        public void MatchReceptionHasTheSameArrivalAndBodyTrajectoryAsSimulation(string profileId, ServeType serve, bool fatigue)
        {
            PlayerPrefs.SetString(PlayerSelection.PreferenceKey, profileId);
            PlayerPrefs.SetInt(EnabledKey, 1);
            app.Tuning.Set("fatigue.enabled", fatigue ? 1 : 0);
            rally.SetParams(new RallyParams { ServeKindDriveFondo = serve == ServeType.Drive ? 1 : 0 });
            Assert.That(rally.StartMatch(), Is.True);
            Assert.That(Drive(() => rally.Phase == RallyPhase.PointOver && rally.Match.Server == PlayerId.Rival, 120), Is.True);
            rally.SetTestEnergy(40);
            rally.SkipWait();
            rally.Tick();
            Assert.That(rally.Phase, Is.EqualTo(RallyPhase.HumanReception));
            Assert.That(rally.LastServeType, Is.EqualTo(serve));

            var trace = new FirstFlight();
            var context = new RallyContext(EffectiveConfig.From(app.Tuning.Applied), rally.Params, trace);
            var brain = new NoSwing(serve);
            using var sim = RallySim.ForMobilityTrial(context, brain, brain, Catalog().Resolve(profileId));
            trace.Sample = () => trace.Frames.Add((sim.Ball.Step, sim.Human.Position, sim.Human.Velocity, sim.Human.Phase));
            sim.SetEnergy(40, 40);
            var outcome = sim.PlayPoint(PlayerId.Rival, rally.Match.Box);

            var plan = sim.LastPlan;
            Assert.That(outcome.SystemFaults, Is.Zero);
            Assert.That(plan.Reachable, Is.True);
            Assert.That(rally.HumanPlan.ArrivalStep, Is.EqualTo(plan.ArrivalStep));
            Assert.That(rally.HumanPlan.Contact.TStarStep, Is.EqualTo(plan.Contact.TStarStep));
            Assert.That(rally.HumanPlan.Stance.Equals(plan.Stance), Is.True);
            Assert.That(rally.HumanPlan.SlackS, Is.EqualTo(plan.SlackS));
            long first = app.Host.Current.Step;
            int arrival = trace.Frames.FindIndex(frame => frame.phase == BodyPhase.Set);
            Assert.That(arrival, Is.GreaterThan(0));
            Assert.That(trace.Frames[arrival].step, Is.EqualTo(plan.ArrivalStep));

            for (int i = 0; i <= arrival; i++)
            {
                var frame = trace.Frames[i];
                Assert.That(frame.step, Is.EqualTo(first + i));
                Assert.That(app.Host.Current.Step, Is.EqualTo(frame.step));
                Assert.That(rally.Human.Position.Equals(frame.position), Is.True, "position at step " + frame.step);
                Assert.That(rally.Human.Velocity.Equals(frame.velocity), Is.True, "velocity at step " + frame.step);
                Assert.That(rally.Human.Phase, Is.EqualTo(frame.phase), "phase at step " + frame.step);
                if (i == arrival) break;
                app.Host.Advance(StepReal);
                controller.ProcessPending();
                rally.Tick();
            }

            TestContext.WriteLine($"{serve}: {Vector2.Distance(trace.Frames[0].position, plan.Stance):F3} m, {arrival} steps");
        }

        [Test]
        public void MatchVolleyV2UsesTheActiveProfileWhileFatigued()
        {
            const double energy = 60;
            const string profileId = PlayerCatalog.FinisherId;
            PlayerPrefs.SetString(PlayerSelection.PreferenceKey, profileId);
            PlayerPrefs.SetInt(EnabledKey, 1);
            app.Clock.Paused = false;
            app.Tuning.Set("fatigue.enabled", 1);
            rally.StyleOverride = RivalStyleId.Definidor;
            rally.RandomStyles = false;
            rally.Seed = 1;
            rally.SetParams(new RallyParams());

            Assert.That(rally.StartMatch(), Is.True);
            Assert.That(Drive(() => rally.Phase == RallyPhase.PointOver && rally.Match.Server == PlayerId.Rival, 120), Is.True);
            rally.SetTestEnergy(energy);
            rally.SkipWait();
            rally.Tick();
            Assert.That(rally.Phase, Is.EqualTo(RallyPhase.HumanReception));
            Assert.That(rally.FatigueSettings.Enabled, Is.True);
            Assert.That(rally.HumanEnergy.Energy, Is.EqualTo(energy));
            Assert.That(rally.HumanReceptionFatigue, Is.GreaterThan(0));
            Assert.That(controller.VolleyChoiceByTouch, Is.True);
            Assert.That(controller.VolleyShown, Is.True, controller.Volley.Reason);
            Assert.That(controller.TryVolleyWindow(out double touch, out _), Is.True);

            var host = app.Host;
            long start = host.Current.Step;
            long firstBounce = host.Prediction.Contacts.First(c => c.Surface == SurfaceId.Floor && !c.Persistent).Step;
            var context = new RallyContext(host.ActiveConfig, rally.Params,
                new AnalyticBallSimulationFactory(UnityEngine.Physics.bounceThreshold));
            var effects = FatigueEffects.For(context.Fatigue.Factor(energy), context.Fatigue);
            var initial = rally.Human.Position;
            controller.GestureBegan(touch);
            Assert.That(controller.VolleyCommitted, Is.True, controller.VolleyChoice);
            Assert.That(rally.Human.Sprint, Is.EqualTo(1f), "An early touch uses the normal profile movement.");
            var plan = controller.Volley.Plan;
            var reference = controller.VolleyCausalReference;
            Assert.That(reference, Is.Not.Null);
            var expected = new PlayerBody(PlayerId.Human, initial, PlayerTrials.MovementFor(Catalog().Resolve(profileId), context.Move));
            var neutral = new PlayerBody(PlayerId.Human, initial, context.Move);
            int delay = context.Steps(rally.Params.ReactionS) + effects.ExtraSteps;
            foreach (var body in new[] { expected, neutral })
            {
                body.MovementFactor = effects.MovementFactor;
                body.MoveTo(plan.Body.PositionXZ, delay, BodyPhase.Approaching, BodyPhase.Set);
            }

            bool differsFromNeutral = false;
            for (long step = start + 1; step < plan.TStarStep; step++)
            {
                host.Advance(StepReal);
                controller.ProcessPending();
                rally.Tick();
                expected.Step();
                neutral.Step();
                Assert.That(host.Current.Step, Is.EqualTo(step));
                Assert.That(rally.Human.Position.Equals(expected.Position), Is.True, "position at step " + step);
                Assert.That(rally.Human.Velocity.Equals(expected.Velocity), Is.True, "velocity at step " + step);
                Assert.That(reference.BodyAt(step).PositionXZ.Equals(expected.Position), Is.True, "contact frame at step " + step);
                differsFromNeutral |= !expected.Velocity.Equals(neutral.Velocity);
            }
            Assert.That(differsFromNeutral, Is.True, "The actual run must distinguish the profile from neutral movement.");

            Assert.That(host.ClockMap.TrySimToReal(plan.TStarStep, 0, out double release), Is.True);
            host.Advance(release - host.ObservedRealTime);
            controller.Enqueue(new ClosedGesture(host.LaunchId, "profile-volley", 1, touch, release, true,
                GestureOutcome.Swing, new Vector2(3.2f, 2.2f), .5f, controller.Snapshot.Reception, "fixture", release));
            controller.ProcessPending();
            Assert.That(controller.LastOpportunity, Is.EqualTo(Opportunity.Volley));
            Assert.That(controller.UsedCausalReference, Is.SameAs(reference));
            var record = controller.LastRecord;
            Assert.That(record, Is.Not.Null);
            Assert.That(record.Result, Is.EqualTo("Perfect"), record.Reason);
            rally.Tick();
            Assert.That(Drive(() => rally.HumanEnergy.Point.VolleyCost > 0 || rally.SystemFaults > 0, 2), Is.True);
            Assert.That(record.Applied, Is.True, record.Reason);
            Assert.That(record.ContactStep, Is.LessThan(firstBounce));
            // The volley cost is scaled by the profile's endurance (player types, 2026-12-13); neutral profiles pay the plain cost.
            Assert.That(rally.HumanEnergy.Point.VolleyCost, Is.EqualTo(rally.Params.VolleyEnergyCost * (double)PlayerTraits.For(Catalog().Resolve(profileId)).EnduranceCostFactor).Within(1e-9));
            Assert.That(rally.SystemFaults, Is.Zero);
            TestContext.WriteLine($"{profileId}: {record.ContactStep - start} steps to volley, first bounce at {firstBounce - start}, fatigue {record.f_r:F3}");
        }

        private sealed class NoSwing : IRallyBrain, IRallyServer
        {
            private readonly ServeType serve;
            public NoSwing(ServeType serve) => this.serve = serve;
            public ServeType ChooseServe(ServiceBox box) => serve;
            public int PerceptionSteps => 0;
            public Vector2 StanceNoise() => Vector2.zero;
            public AiShot Decide(in AiObservation observation, in ReceptionPlan plan) => default;
        }

        // Only the first ball created by RallySim is authoritative. Its later factory calls are predictions.
        private sealed class FirstFlight : IBallSimulationFactory
        {
            private readonly AnalyticBallSimulationFactory factory = new AnalyticBallSimulationFactory(UnityEngine.Physics.bounceThreshold);
            private bool attached;
            public Action Sample { get; set; }
            public List<(long step, Vector2 position, Vector2 velocity, BodyPhase phase)> Frames { get; } = new();
            public string Name => factory.Name;
            public int LiveInstances => factory.LiveInstances;

            public IBallSimulation Create(PhysicsParams physics, CourtDimensions court)
            {
                var ball = factory.Create(physics, court);
                if (attached) return ball;
                attached = true;
                return new ObservedBall(ball, this);
            }

            private sealed class ObservedBall : IBallSimulation
            {
                private readonly IBallSimulation ball;
                private readonly FirstFlight trace;
                public ObservedBall(IBallSimulation ball, FirstFlight trace) { this.ball = ball; this.trace = trace; }
                public BackendCapabilities Capabilities => ball.Capabilities;
                public BallState State => ball.State;
                public void Reset(in BallState initial) => ball.Reset(initial);
                public void Step(List<ContactEvent> contacts) { trace.Sample(); ball.Step(contacts); }
                public void Dispose() => ball.Dispose();
            }
        }
    }
}
#endif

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
using SquashClash.Core.Simulation;
using SquashClash.Runtime.Players;
using SquashClash.Runtime.Rally;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace SquashClash.Runtime.Tests
{
    public sealed class ZDevMobilityLiveTests : ZFirstRunFixture
    {
        private const string EnabledKey = MatchPlayerMobility.EnabledKey;
        private int previousEnabled;
        private bool hadEnabled;
        private string previousProfile;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            hadEnabled = PlayerPrefs.HasKey(EnabledKey);
            previousEnabled = PlayerPrefs.GetInt(EnabledKey);
            previousProfile = PlayerPrefs.GetString(PlayerSelection.PreferenceKey, "");
            PlayerPrefs.DeleteKey(EnabledKey);
            PlayerPrefs.SetString(PlayerSelection.PreferenceKey, PlayerCatalog.RetrieverId);
            yield return Boot(false);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (hadEnabled) PlayerPrefs.SetInt(EnabledKey, previousEnabled);
            else PlayerPrefs.DeleteKey(EnabledKey);
            if (previousProfile.Length > 0) PlayerPrefs.SetString(PlayerSelection.PreferenceKey, previousProfile);
            else PlayerPrefs.DeleteKey(PlayerSelection.PreferenceKey);
            PlayerPrefs.Save();
            yield return Shutdown();
        }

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

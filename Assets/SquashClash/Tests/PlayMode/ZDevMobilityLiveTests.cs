#if UNITY_EDITOR
using System.Collections;
using System.IO;
using NUnit.Framework;
using SquashClash.Core.Config;
using SquashClash.Core.Players;
using SquashClash.Core.Rally;
using SquashClash.Core.Simulation;
using SquashClash.Runtime.Rally;
using UnityEngine;
using UnityEngine.TestTools;

namespace SquashClash.Runtime.Tests
{
    public sealed class ZDevMobilityLiveTests : ZFirstRunFixture
    {
        [UnitySetUp] public IEnumerator SetUp() => Boot(false);
        [UnityTearDown] public IEnumerator TearDown() => Shutdown();

        [Test]
        public void ReferenceTrialMatchesTheLiveHumanDuringANeutralReception()
        {
            Assert.That(app.DevTools, Is.True, "This comparison runs with the DEV panel available.");
            var catalog = PlayerCatalog.Parse(File.ReadAllText(Path.Combine(Application.dataPath,
                "SquashClash/Editor/PlayerSelection/Players.v1.json")));
            var ctx = new RallyContext(EffectiveConfig.From(app.Tuning.Applied), rally.Params,
                new AnalyticBallSimulationFactory(UnityEngine.Physics.bounceThreshold));
            var brain = new BotBrain(ctx, 30, 1);
            using var trial = RallySim.ForMobilityTrial(ctx, brain, brain, catalog.Resolve("all-round"));

            Assert.That(rally.StartMode(), Is.True);
            Assert.That(rally.HumanPlan.Reachable, Is.True);
            var shadow = trial.Human;
            shadow.Teleport(rally.Human.Position);
            int delay = ctx.Steps(ctx.Params.ReactionS);
            long first = app.Host.Current.Step;
            var plan = ReceptionPlanner.Plan(ctx, ctx.Predict(app.Host.Current), rally.Rules, shadow, delay, 1);
            Assert.That(plan.Contact.TStarStep, Is.EqualTo(rally.HumanPlan.Contact.TStarStep));
            Assert.That(plan.ArrivalStep, Is.EqualTo(rally.HumanPlan.ArrivalStep));
            Assert.That(plan.Stance.Equals(rally.HumanPlan.Stance), Is.True);
            shadow.MoveTo(plan.Stance, delay, BodyPhase.Approaching, BodyPhase.Set);
            for (long step = first + 1; step <= plan.ArrivalStep; step++)
            {
                app.Host.Advance(StepReal);
                controller.ProcessPending();
                rally.Tick();
                Assert.That(app.Host.Current.Step, Is.EqualTo(step));
                shadow.Step();
                Assert.That(shadow.Position.Equals(rally.Human.Position), Is.True, "position at " + step);
                Assert.That(shadow.Velocity.Equals(rally.Human.Velocity), Is.True, "velocity at " + step);
            }
            Assert.That(plan.ArrivalStep, Is.GreaterThan(first + delay));
            Assert.That(rally.Phase, Is.EqualTo(RallyPhase.HumanReception));
            Assert.That(shadow.Phase, Is.EqualTo(BodyPhase.Set));
            TestContext.WriteLine("Compared live movement steps: " + (plan.ArrivalStep - first));
        }
    }
}
#endif

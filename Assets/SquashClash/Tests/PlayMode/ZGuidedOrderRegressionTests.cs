using System.Collections;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Shot;
using UnityEngine.TestTools;

namespace SquashClash.Runtime.Tests
{
    public sealed class ZGuidedOrderRegressionTests : ZFirstRunFixture
    {
        [UnitySetUp] public IEnumerator Setup() => Boot(false);
        [UnityTearDown] public IEnumerator Cleanup() => Shutdown();

        [UnityTest]
        public IEnumerator OrdinarySL1KeepsItsClosureContractRecordsAndPresentation([Values(false, true)] bool late)
        {
            app.Clock.Paused = false;
            app.Tuning.Set("practice.launch", 0);
            Assert.That(app.Practice.TryLaunchCurrent(), Is.True);
            using var run = new ZGuidedRallyDriver(app, Refresh);
            double target = run.Target();
            var timing = controller.Snapshot.Timing;
            double release = late ? run.LateRelease() : target + timing.LatencyCompMs / 1000d;
            var gesture = run.Close(release, late ? "ordinary-late" : "ordinary-perfect");
            var host = app.Host;
            var expected = ContactContract.Decide(release, controller.Presented, host.ClockMap, host.Prediction, timing, false);
            Assert.That(expected.Result, Is.EqualTo(late ? ShotResult.Failed : ShotResult.Perfect));
            int closures = 0;
            controller.GestureClosed += record =>
            {
                if (record.AttemptId != gesture.AttemptId) return;
                closures++;
                Assert.That(record.FingerId, Is.EqualTo(gesture.FingerId));
                Assert.That(record.BeganAtReal, Is.EqualTo(gesture.BeganAt));
                Assert.That(record.ReleaseEventAtReal, Is.EqualTo(gesture.ReleaseAt));
                Assert.That(record.InputReceivedAtReal, Is.EqualTo(gesture.ReceivedAt));
                Assert.That(record.AimX, Is.EqualTo(gesture.Aim.x));
                Assert.That(record.AimY, Is.EqualTo(gesture.Aim.y));
                Assert.That(record.Power, Is.EqualTo(gesture.P));
            };
            run.Deliver(gesture);
            run.Until(() => run.Results.Any(r => r.AttemptId == gesture.AttemptId), "ordinary attempt resolves");
            Assert.That(closures, Is.EqualTo(1));
            var kinds = ZGuidedRallyDriver.Metrics(app).Where(l =>
                l.kind.EndsWith("shot-order") || l.kind.EndsWith("-shot") || l.kind == "shot")
                .Where(l => l.Shot.AttemptId == gesture.AttemptId && l.Shot.LaunchId == gesture.LaunchId)
                .Select(l => l.kind).ToArray();
            Assert.That(kinds, Is.EqualTo(new[] { "shot-order", "shot" }));
            var record = run.Results.Single(r => r.AttemptId == gesture.AttemptId);
            Assert.That(record.Result, Is.EqualTo(expected.Result.ToString()));
            Assert.That(record.ContactStep, Is.EqualTo(expected.ContactStep));
            Assert.That(record.ReleaseCorrectedAtReal, Is.EqualTo(expected.ReleaseCorrectedAtReal));
            var order = ZGuidedRallyDriver.Metrics(app).Single(l => l.kind == "shot-order" && l.Shot.AttemptId == gesture.AttemptId);
            Assert.That(order.Shot.Reason, Is.EqualTo(expected.Reason ?? string.Empty));
            const string correctedField = nameof(ShotRecord.ReleaseCorrectedAtReal);
            var expectedOrder = new ShotRecord { ReleaseCorrectedAtReal = expected.ReleaseCorrectedAtReal }.ToJson();
            Assert.That(ZGuidedRallyDriver.MetricNumber(order.payload, correctedField),
                Is.EqualTo(ZGuidedRallyDriver.MetricNumber(expectedOrder, correctedField)));
            Assert.That(controller.LastPresentation.HasValue, Is.True);
            Assert.That(controller.LastPresentation.Value.Category, Is.EqualTo(late ? PresentationCategory.Failed : PresentationCategory.Perfect));
            yield return null;
        }
    }
}

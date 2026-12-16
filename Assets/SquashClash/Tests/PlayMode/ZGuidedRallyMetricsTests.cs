using System;
using System.Collections;
using System.Diagnostics;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SquashClash.Runtime.Shot;
using UnityEngine;
using UnityEngine.TestTools;

namespace SquashClash.Runtime.Tests
{
    public sealed class ZGuidedRallyMetricsTests : ZFirstRunFixture
    {
        [Serializable]
        private sealed class GuidedTouch
        {
            public long LaunchId;
            public string AttemptId;
            public double TouchBeganAtReal, TouchReleaseAtReal, TouchReceivedAtReal;
        }

        [UnitySetUp] public IEnumerator Setup() => Boot(true, guidedState: 0);
        [UnityTearDown] public IEnumerator Cleanup() => Shutdown();

        private void Correlate(string provenance, long launch, double? expectedTouchRelease = null)
        {
            var lines = ZGuidedRallyDriver.Metrics(app);
            var orders = lines.Where(l => l.kind == provenance + "-shot-order" && l.Shot.LaunchId == launch).ToArray();
            Assert.That(orders, Has.Length.EqualTo(1));
            var order = orders[0].Shot;
            var results = lines.Where(l => l.kind == provenance + "-shot" && l.Shot.LaunchId == launch &&
                l.Shot.AttemptId == order.AttemptId).ToArray();
            Assert.That(results, Has.Length.EqualTo(1));
            Assert.That(results[0].Shot.Result, Is.EqualTo("Perfect"));
            Assert.That(results[0].Shot.ReleaseEventAtReal, Is.EqualTo(order.ReleaseEventAtReal));
            Assert.That(lines.Where(l => l.kind == "shot-order" || l.kind == "shot").Any(l =>
                l.Shot.LaunchId == launch && l.Shot.AttemptId == order.AttemptId), Is.False);
            var touch = lines.Where(l => l.kind == provenance + "-touch")
                .Select(l => JsonUtility.FromJson<GuidedTouch>(l.payload))
                .Where(l => l.LaunchId == launch && l.AttemptId == order.AttemptId).ToArray();
            Assert.That(touch, Has.Length.EqualTo(1));
            Assert.That(touch[0].TouchBeganAtReal, Is.GreaterThan(0));
            Assert.That(touch[0].TouchReleaseAtReal, Is.GreaterThan(touch[0].TouchBeganAtReal));
            Assert.That(touch[0].TouchReceivedAtReal, Is.GreaterThanOrEqualTo(touch[0].TouchReleaseAtReal));
            Assert.That(order.ReleaseEventAtReal, Is.Not.EqualTo(touch[0].TouchReleaseAtReal));
            if (expectedTouchRelease.HasValue)
                Assert.That(touch[0].TouchReleaseAtReal, Is.EqualTo(expectedTouchRelease.Value));
        }

        [UnityTest]
        public IEnumerator ScheduledAndHeldUseDedicatedLineTypesAndNormalAttemptsRemainCalibratable([Values(false, true)] bool held)
        {
            using var run = new ZGuidedRallyDriver(app, Refresh);
            Click("menu-play");
            Refresh();
            ZGuidedRallyDriver.AssertGuidedLayer(root);
            run.FirstStroke();
            var scheduled = run.Results.Single(r => r.Applied);
            Correlate("guided-scheduled", scheduled.LaunchId);
            double release = held ? run.Target() - .080 : run.LateRelease();
            long secondLaunch = app.Host.LaunchId;
            var second = run.Close(release, "second-reception");
            run.Deliver(second);
            run.Until(() => run.Guide.Reception == 3, "second stroke completes");
            if (held) Correlate("guided-held", secondLaunch, release);
            else
            {
                var ordinary = ZGuidedRallyDriver.Metrics(app).Where(l =>
                    (l.kind == "shot-order" || l.kind == "shot") && l.Shot.LaunchId == secondLaunch &&
                    l.Shot.AttemptId == second.AttemptId).ToArray();
                Assert.That(ordinary.Select(l => l.kind), Is.EqualTo(new[] { "shot-order", "shot" }));
                Assert.That(ordinary.All(l => l.Shot.ReleaseEventAtReal == release), Is.True);
            }

            for (int i = 3; i <= 6; i++)
            {
                int reception = i;
                run.Until(() => run.Guide.Reception == reception, "normal reception " + i);
                var original = run.Close(run.LateRelease(), "calibration-normal-" + i);
                run.Deliver(original);
                var lines = ZGuidedRallyDriver.Metrics(app);
                foreach (var kind in new[] { "shot-order", "shot" })
                {
                    var ordinary = lines.Where(l => l.kind == kind && l.Shot.LaunchId == original.LaunchId &&
                        l.Shot.AttemptId == original.AttemptId).ToArray();
                    Assert.That(ordinary, Has.Length.EqualTo(1));
                    Assert.That(ordinary[0].Shot.ReleaseEventAtReal, Is.EqualTo(original.ReleaseAt));
                }
            }
            yield return null;
        }

        [Test]
        public void MetricsSummaryFiltersBothSyntheticTypesFromAnOtherwiseMixedStream()
        {
            // Use the actual Python consumer. This fixture isolates its type selection from solver outcomes.
            string script = Path.Combine(Application.dataPath, "../scripts/metrics-summary.py");
            var start = new ProcessStartInfo("python3")
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                RedirectStandardInput = true,
                WorkingDirectory = Path.GetDirectoryName(script),
                Arguments = "-",
                CreateNoWindow = true
            };
            using var process = Process.Start(start);
            Assert.That(process, Is.Not.Null);
            process.StandardInput.Write(@"
import pathlib, runpy
script = pathlib.Path('metrics-summary.py')
collect = runpy.run_path(str(script))['collect_matches_and_shots']
ordinary = ['unheld', 'normal-1', 'normal-2', 'normal-3', 'normal-4']
rows = []
for n, (prefix, attempt) in enumerate([('guided-scheduled-', 'scheduled'), ('guided-held-', 'held')]
                                      + [('', o) for o in ordinary], start=1):
    payload = {'LaunchId': n, 'AttemptId': attempt, 'ContactStep': 150, 'Applied': True,
               'Result': 'Perfect', 'Reason': 'contact'}
    rows.extend([({'kind': prefix + 'shot-order'}, payload), ({'kind': prefix + 'shot'}, payload)])
_, applied, _, _ = collect([(script, rows)])
print(','.join(p['AttemptId'] for p in applied['Human']))
");
            process.StandardInput.Close();
            if (!process.WaitForExit(10000))
            {
                process.Kill();
                Assert.Fail("metrics-summary.py did not complete");
            }
            Assert.That(process.ExitCode, Is.Zero, process.StandardError.ReadToEnd());
            Assert.That(process.StandardOutput.ReadToEnd().Trim(), Is.EqualTo("unheld,normal-1,normal-2,normal-3,normal-4"));
        }
    }
}

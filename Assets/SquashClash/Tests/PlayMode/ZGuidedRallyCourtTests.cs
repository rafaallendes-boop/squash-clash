using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using SquashClash.Core.Court;
using SquashClash.Core.Localization;
using SquashClash.Core.Shot;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Ball;
using SquashClash.Runtime.Feedback;
using SquashClash.Runtime.Input;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Shot;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Phase = UnityEngine.InputSystem.TouchPhase;

namespace SquashClash.Runtime.Tests
{
    public sealed class ZGuidedRallyCourtTests : ZFirstRunFixture
    {
        [UnitySetUp] public IEnumerator Setup() => Boot(true, guidedState: 0);
        [UnityTearDown] public IEnumerator Cleanup() => Shutdown();

        private void Open(string entry = "menu-play")
        {
            app.DevTools = false;
            Click(entry);
            Refresh();
            ZGuidedRallyDriver.AssertGuidedLayer(root);
        }

        private static int Orders(AppBootstrap app, long id) =>
            ZGuidedRallyDriver.Metrics(app).Count(line => line.kind.EndsWith("shot-order", StringComparison.Ordinal) && line.Shot.LaunchId == id);

        [UnityTest]
        public IEnumerator GuidedReleaseAfterASlowFrameAppliesPerfectAtTheChosenFrontWallPoint()
        {
            using var run = new ZGuidedRallyDriver(app, Refresh);
            Open();
            yield return null;
            var pulled = run.BeginAndPull();
            var camera = UnityEngine.Camera.main;
            var projection = new FrontisProjection(camera.cameraToWorldMatrix, camera.projectionMatrix,
                camera.pixelRect, Screen.safeArea, app.Host.ActiveConfig.Court, app.Host.ObservedRealTime, Time.frameCount);
            Assert.That(projection.TryMap(run.Guide.AimTargetPx, out var aim, out _), Is.True);
            run.Until(() => run.Guide.Step == GuidedStep.Release, "the tutorial shows when to release");
            run.Send(Phase.Ended, pulled);

            var host = app.Host;
            long launch = host.LaunchId;
            long contact = controller.Plan.TStarStep;
            double observedAt = host.LaunchRealTime;
            var advanceFrame = typeof(BallSimulationHost).GetMethod("AdvanceCore",
                BindingFlags.Instance | BindingFlags.NonPublic);
            var discardDeltaFrame = typeof(BallSimulationHost).GetField("discardDeltaFrame",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(advanceFrame, Is.Not.Null);
            Assert.That(discardDeltaFrame, Is.Not.Null);
            // Unity reports the whole frame delta even when the touch relaunches the ball
            // immediately before Update. The first observation is only 2 ms after launch.
            for (int frame = 0; frame < 240 && host.LaunchId == launch && run.Results.All(r => r.LaunchId != launch); frame++)
            {
                double delta = frame == 0 ? 8 * run.StepReal : 1d / 60;
                observedAt += frame == 0 ? .002 : delta;
                bool discard = frame == 0 && (int)discardDeltaFrame.GetValue(host) == Time.frameCount;
                advanceFrame.Invoke(host, new object[] { discard ? 0d : delta, observedAt });
                controller.ProcessPending();
                run.Guide.Tick();
                Refresh();
            }

            var errors = ZGuidedRallyDriver.Metrics(app).Where(line => line.kind == "guided-error").Select(line => line.payload);
            var shot = run.Results.SingleOrDefault(r => r.LaunchId == launch);
            string evidence = $"actual result {shot?.Result}/{shot?.Reason}; errors {string.Join(", ", errors)}";
            Assert.That(shot, Is.Not.Null, evidence);
            Assert.That(shot.Applied, Is.True, evidence);
            Assert.That(shot.Result, Is.EqualTo(nameof(ShotResult.Perfect)));
            Assert.That(shot.ContactStep, Is.EqualTo(contact));
            Assert.That(new Vector2(shot.AimX, shot.AimY), Is.EqualTo(aim));
            Assert.That(shot.Power, Is.InRange(.45f, .55f));
            Assert.That(errors, Is.Empty);
        }

        [UnityTest]
        public IEnumerator FrozenFrontisThenHalfSpeedAndUnlimitedWaitLeadToOneRealAppliedPerfect()
        {
            using var run = new ZGuidedRallyDriver(app, Refresh);
            Open();
            long launch = app.Host.LaunchId;
            long step = app.Host.Current.Step;
            var hostBall = app.Host.Current.Position;
            Assert.That(app.Host.ActiveConfig.Source.GetInt("practice.launch"), Is.Zero, "the guide uses SL1");
            Assert.That(app.Clock.Paused, Is.True);
            int ordinary = 0;
            app.GetComponent<TouchInputAdapter>().SampleReceived += _ => ordinary++;
            run.Until(() => run.Guide.Step == GuidedStep.Aim, "the first front wall contact holds the view");
            var front = app.Host.Prediction.Contacts.First(c => c.Surface == SurfaceId.FrontWall);
            Assert.That(run.Guide.PresentedBall.z, Is.EqualTo(app.Host.Prediction.States[(int)front.Step].Position.z)
                .Within(app.Host.ActiveConfig.Physics.BallRadius), "presentation reaches the front wall");
            var frozen = run.Guide.PresentedBall;
            run.Frame(run.StepReal);
            Assert.That(run.Guide.PresentedBall, Is.EqualTo(frozen));
            var pulled = run.BeginAndPull();
            Assert.That(ordinary, Is.Zero);
            double contact = (controller.Plan.TStarStep - step) * run.StepReal;
            run.Until(() => run.Guide.PresentationSeconds >= contact - ImpactCue.ApproachMs / 1000d,
                "the presentation reaches the last 500 ms");
            double before = run.Guide.PresentationSeconds;
            run.Frame(2 * run.StepReal);
            Assert.That(run.Guide.PresentationSeconds, Is.EqualTo(before + run.StepReal).Within(1e-12));
            run.Until(() => run.Guide.Step == GuidedStep.Release, "the view waits when the ring fits");
            var ring = run.Guide.PresentationRing;
            Assert.That(ring, Is.Not.Null);
            Assert.That(ring.CueState.AtOrAfterIdeal, Is.True);
            Assert.That(Find<Label>(ZGuidedRallyDriver.Instruction).text, Is.EqualTo(Loc.Get("guidedRally.releaseNow")));
            run.Frame(app.Host.Prediction.States.Count * run.StepReal + run.StepReal);
            Assert.That(run.Guide.Step, Is.EqualTo(GuidedStep.Release));
            Assert.That(app.Host.Current.Step, Is.EqualTo(step));
            Assert.That(app.Host.Current.Position, Is.EqualTo(hostBall));

            var anchor = run.Guide.AimTargetPx;
            var camera = UnityEngine.Camera.main;
            var viewport = camera.pixelRect;
            var projection = new FrontisProjection(camera.cameraToWorldMatrix, camera.projectionMatrix, viewport,
                Screen.safeArea, app.Host.ActiveConfig.Court, app.Host.ObservedRealTime, Time.frameCount);
            Assert.That(projection.TryMap(anchor, out var expectedAim, out _), Is.True);
            run.Send(Phase.Ended, pulled);
            run.Frame(0);
            Assert.That(app.Host.LaunchId, Is.GreaterThan(launch));
            Assert.That(app.Clock.Paused, Is.False);
            Assert.That(Find<Label>(ZGuidedRallyDriver.Instruction).text, Is.EqualTo(Loc.Get("guidedRally.watchShot")));
            long executing = app.Host.LaunchId;
            run.Send(Phase.Began, anchor, 111);
            run.Send(Phase.Ended, pulled, 111);
            Assert.That(ordinary, Is.Zero);
            run.Until(() => run.Results.Any(r => r.LaunchId == executing && r.Applied), "the real contact applies");
            var record = run.Results.Single(r => r.LaunchId == executing && r.Applied);
            Assert.That(record.Result, Is.EqualTo("Perfect"));
            Assert.That(record.ContactStep, Is.EqualTo(record.TStarStep));
            Assert.That(new Vector2(record.AimX, record.AimY), Is.EqualTo(expectedAim));
            Assert.That(record.Power, Is.EqualTo(.5f).Within(1e-5));
            Assert.That(Orders(app, executing), Is.EqualTo(1));
            yield return null;
        }

        [UnityTest]
        public IEnumerator EarlyHeldSwingWaitsOutsideQueueAndShowsOnlyOrdinaryContactFeedback()
        {
            using var run = new ZGuidedRallyDriver(app, Refresh);
            Open("menu-drill");
            run.FirstStroke();
            long id = app.Host.LaunchId;
            var feedback = app.GetComponent<ShotFeedback>();
            var flash = app.GetComponent<PerfectFlashView>();
            int perfect = feedback.PerfectCount, valid = feedback.ValidCount, flashes = flash.ShowCount;
            double target = run.Target();
            var held = run.Close(target - .080 + controller.Snapshot.Timing.LatencyCompMs / 1000d, "first-held");
            run.Deliver(held);
            Assert.That(Orders(app, id), Is.Zero);
            Assert.That(run.Results.Any(r => r.LaunchId == id), Is.False);
            controller.Enqueue(run.Close(held.ReleaseAt + run.StepReal, "second-held"));
            controller.ProcessPending();
            Assert.That(Orders(app, id), Is.Zero);
            run.Until(() => run.Results.Any(r => r.LaunchId == id && r.Applied), "one retained contact");
            var shot = run.Results.Single(r => r.LaunchId == id && r.Applied);
            Assert.That(shot.AttemptId, Is.EqualTo(held.AttemptId));
            Assert.That(shot.Result, Is.EqualTo("Perfect"));
            Assert.That(shot.ContactStep, Is.EqualTo(shot.TStarStep));
            Assert.That(Orders(app, id), Is.EqualTo(1));
            Assert.That(Find<Label>(ZGuidedRallyDriver.Instruction).text, Is.EqualTo(Loc.Get("guidedRally.held")));
            Assert.That(feedback.PerfectCount, Is.EqualTo(perfect));
            Assert.That(feedback.ValidCount, Is.EqualTo(valid + 1));
            Assert.That(flash.ShowCount, Is.EqualTo(flashes));
            Assert.That(app.GetComponent<ShotNoteView>().Text, Is.Not.EqualTo(Loc.Get("grade.perfect")));
            yield return null;
        }

        [UnityTest]
        public IEnumerator LateAndUnassistedOrdersUseTheOrdinaryContractAndFourFailuresStillComplete()
        {
            using var run = new ZGuidedRallyDriver(app, Refresh);
            Open("menu-drill");
            run.FirstStroke();
            double secondRelease = run.LateRelease();
            var late = run.Close(secondRelease, "late-unheld");
            var lateControl = ContactContract.Decide(secondRelease, controller.Presented, app.Host.ClockMap,
                app.Host.Prediction, controller.Snapshot.Timing, false);
            run.Deliver(late);
            var second = run.Results.Single(r => r.AttemptId == late.AttemptId);
            Assert.That(second.ReleaseEventAtReal, Is.EqualTo(secondRelease));
            Assert.That(second.Result, Is.EqualTo("Failed"));
            Assert.That(second.ContactStep, Is.EqualTo(lateControl.ContactStep));
            Assert.That(second.Reason, Is.EqualTo(lateControl.Reason));
            for (int i = 0; i < 4; i++)
            {
                int reception = i + 3;
                run.Until(() => run.Guide.Reception == reception, "normal reception " + reception);
                Assert.That(Find<Label>("guided-rally-count").text, Is.EqualTo(Loc.Format("guidedRally.normalAttempt", i + 1, 4)));
                var gesture = run.Close(run.LateRelease(), "normal-" + i);
                var ordinary = ContactContract.Decide(gesture.ReleaseAt, controller.Presented, app.Host.ClockMap,
                    app.Host.Prediction, controller.Snapshot.Timing, false);
                run.Deliver(gesture);
                var shot = run.Results.Single(r => r.AttemptId == gesture.AttemptId);
                Assert.That(shot.ReleaseEventAtReal, Is.EqualTo(gesture.ReleaseAt));
                Assert.That(shot.Result, Is.EqualTo("Failed"));
                Assert.That(shot.Result, Is.EqualTo(ordinary.Result.ToString()));
                Assert.That(shot.Reason, Is.EqualTo(ordinary.Reason));
                Assert.That(shot.ContactStep, Is.EqualTo(ordinary.ContactStep));
                Assert.That(shot.ReleaseCorrectedAtReal, Is.EqualTo(ordinary.ReleaseCorrectedAtReal));
                Assert.That(Orders(app, gesture.LaunchId), Is.EqualTo(1));
            }
            run.Until(() => run.Guide.Step == GuidedStep.Summary, "four evaluated normal swings reach the summary");
            Assert.That(Find<Label>("guided-rally-summary-perfect").text, Is.EqualTo(Loc.Format("guidedRally.summaryPerfect", 0, 4)));
            Assert.That(PlayerPrefs.GetInt(ZGuidedRallyDriver.Key), Is.EqualTo(1));
            Assert.That(rally.Match, Is.Null);
            Assert.That(ShotDrills.All.All(d => !PersonalRecords.DrillBest(d.Id).HasValue), Is.True);
            Click("guided-rally-again");
            Assert.That(run.Guide.Reception, Is.EqualTo(1));
            Click(ZGuidedRallyDriver.Skip);
            Assert.That(flow.Screen, Is.EqualTo(SquashClash.Runtime.Menu.FirstRunScreen.Drills));
            Assert.That(PlayerPrefs.GetInt(ZGuidedRallyDriver.Key), Is.EqualTo(1));
            yield return null;
        }

        [UnityTest]
        public IEnumerator DuplicateSystemEventsReplaceOnePausedLaunchAndOnlyGuidedResumeRestartsIt(
            [Values("aim", "pull", "held", "normal")] string phase)
        {
            using var run = new ZGuidedRallyDriver(app, Refresh);
            Open();
            if (phase == "aim") run.Until(() => run.Guide.Step == GuidedStep.Aim, "aim frame");
            if (phase == "pull") run.BeginAndPull();
            if (phase == "held" || phase == "normal")
            {
                run.FirstStroke();
                if (phase == "normal")
                {
                    run.Deliver(run.Close(run.LateRelease(), "before-normal"));
                    run.Until(() => run.Guide.Reception == 3, "normal reception begins");
                }
                double target = run.Target();
                run.Deliver(run.Close(target - .080, "interrupted"));
                Assert.That(app.Clock.Paused, Is.False);
                Assert.That(rally.Active, Is.False);
            }

            long interrupted = app.Host.LaunchId;
            int reception = run.Guide.Reception;
            int applied = run.Results.Count(r => r.LaunchId == interrupted && r.Applied);
            bool pausedAtLaunch = false;
            app.Host.Launched += _ => pausedAtLaunch = app.Clock.Paused;
            if (phase == "held")
                Assert.That(flow.HoldSystemPause(), Is.True, "the guided court owns system pause before match guards");
            app.SendMessage("OnApplicationFocus", false);
            app.SendMessage("OnApplicationPause", true);
            long newLaunch = app.Host.LaunchId;
            Assert.That(newLaunch, Is.EqualTo(interrupted + 1));
            Assert.That(pausedAtLaunch, Is.True);
            Assert.That(app.GetComponent<ResumeOverlay>().IsVisible, Is.False);
            long step = app.Host.Current.Step;
            run.Frame(run.StepReal * 2);
            Assert.That(app.Host.Current.Step, Is.EqualTo(step));
            Assert.That(run.Results.Count(r => r.LaunchId == interrupted && r.Applied), Is.EqualTo(applied));
            app.SendMessage("OnApplicationFocus", true);
            app.SendMessage("OnApplicationPause", false);
            run.Frame(0);
            yield return null;
            Assert.That(app.Host.LaunchId, Is.EqualTo(newLaunch));
            Assert.That(app.Clock.Paused, Is.True);
            Assert.That(Shown(Find(ZGuidedRallyDriver.Skip)), Is.True);
            Assert.That(Shown(Find("guided-rally-continue")), Is.True);
            int ordinaryTouches = 0;
            app.GetComponent<TouchInputAdapter>().SampleReceived += _ => ordinaryTouches++;
            var center = Find("guided-rally-continue").worldBound.center;
            var panel = root.worldBound;
            var screen = new Vector2((center.x - panel.xMin) / panel.width * Screen.width,
                (panel.yMax - center.y) / panel.height * Screen.height);
            run.Send(Phase.Began, screen, 222);
            run.Send(Phase.Ended, screen, 222);
            Assert.That(ordinaryTouches, Is.Zero);
            if (app.Clock.Paused) Click("guided-rally-continue");
            Assert.That(ordinaryTouches, Is.Zero);
            Assert.That(run.Guide.Reception, Is.EqualTo(reception));
            Assert.That(app.Host.LaunchId, Is.EqualTo(newLaunch));
            Assert.That(app.Clock.Paused, Is.EqualTo(reception == 1));
            if (reception == 1) Assert.That(run.Guide.Step, Is.EqualTo(GuidedStep.Aim));
            else
            {
                var discardFrame = app.Host.GetType().GetField("discardDeltaFrame", BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.That(discardFrame, Is.Not.Null);
                Assert.That(discardFrame.GetValue(app.Host), Is.EqualTo(Time.frameCount),
                    "ResumeAfterSystemPause discards the first resumed frame's delta");
                run.Frame(run.StepReal * 2);
                Assert.That(app.Host.Current.Step, Is.GreaterThan(step));
            }
        }
    }
}

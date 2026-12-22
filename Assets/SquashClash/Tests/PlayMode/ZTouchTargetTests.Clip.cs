using System;
using System.Collections;
using NUnit.Framework;
using SquashClash.Core.Localization;
using SquashClash.Core.Rally;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Rally;
using SquashClash.Runtime.Shot;
using SquashClash.Runtime.Visual;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace SquashClash.Runtime.Tests
{
    // RAL-211, spec §4: the replay pill, the replay and the clip layer. The harness is the minimum of ZClipShareHudTests (and ZReplayButtonTests): a
    // match played without touching the screen, recorded by hand, with the platform's encoder and share sheet doubled.
    public sealed partial class ZTouchTargetTests
    {
        private const float Frame = 1f / 60f;
        private const string ReviewKey = "sc.review.progress";

        private ReplayRecorder rec; private ReplayPlayer player; private ClipExporter exporter; private SwingView swingView;
        private CharacterView[] views;
        private FakeClipEncoder encoder;
        private float acc; private double now; private string savedReview;

        private void SaveClipPrefs()
        {
            savedReview = PlayerPrefs.HasKey(ReviewKey) ? PlayerPrefs.GetString(ReviewKey) : null;
            rec = null; player = null; exporter = null; encoder = null;
        }
        private void CleanupClip()
        {
            if (guidedDriver != null) { guidedDriver.Dispose(); guidedDriver = null; }
            if (exporter != null) exporter.Discard();
            if (player != null) player.Cut();
            ReplayRecorder.Reset(); PointEndFreeze.Reset(); RacketGreetingPose.Enabled = true;
            Screen.sleepTimeout = SleepTimeout.SystemSetting;
        }
        private void RestoreClipPrefs()
        {
            if (savedReview == null) PlayerPrefs.DeleteKey(ReviewKey); else PlayerPrefs.SetString(ReviewKey, savedReview);
        }

        private void StepMatch()
        {
            app.Host.Advance(StepReal); controller.ProcessPending(); rally.Tick(); scape.Tick((float)StepReal); swingView.Tick(StepReal); now += StepReal;
            if (!PointEndFreeze.Active) foreach (var view in views) view.Animate((float)StepReal);
            Refresh();
            acc += (float)StepReal; if (acc >= Frame) { rec.Capture(acc); acc = 0; }
        }
        private bool Until(Func<bool> done, double maxSeconds = 1500)
        {
            int limit = (int)(maxSeconds / StepReal);
            for (int i = 0; i < limit; i++) { if (done()) return true; StepMatch(); }
            return done();
        }

        // A result card with a best point. Without the racket greeting the replay's buttons are ready at once.
        private IEnumerator OpenReplayResult(Language language, bool encoderAvailable)
        {
            ReplayRecorder.Reset(); ReplayRecorder.Enabled = true; RacketGreetingPose.Enabled = false;
            yield return BootSe(language);
            rally.SetNewServe(false);
            PlayerPrefs.SetInt("sc.firstRun.tutorialSeen", 1);
            rec = app.GetComponent<ReplayRecorder>(); player = app.GetComponent<ReplayPlayer>(); exporter = app.GetComponent<ClipExporter>();
            encoder = new FakeClipEncoder();
            var fake = encoder;
            exporter.EncoderFactory = encoderAvailable ? (Func<IClipEncoder>)(() => fake) : null; exporter.Sharer = new FakeClipSharer();
            rec.enabled = false; player.enabled = false; now = 1000; acc = 0; ReplayRecorder.Now = () => now; PointEndFreeze.Reset(); PointEndFreeze.Now = () => now;
            views = new[] { app.Players.Human.GetComponentInChildren<CharacterView>(true), app.Players.Rival.GetComponentInChildren<CharacterView>(true) };
            foreach (var view in views) view.enabled = false;
            swingView = UnityEngine.Object.FindFirstObjectByType<SwingView>();
            rally.Autopilot = false; rally.AutopilotTimingSigmaMs = 30; rally.Seed = 9; rally.StyleOverride = null;
            yield return Tap("menu-play");
            Assert.That(rally.Match, Is.Not.Null, "the match must start");
            Assert.That(Until(() => rally.Phase == RallyPhase.MatchOver), Is.True, "the match must finish");
            Assert.That(Until(() => rally.Human.Phase == BodyPhase.Waiting && rally.Rival.Phase == BodyPhase.Waiting, 30), Is.True, "both bodies end up waiting");
            Assert.That(Until(() => !rec.Recording, 5), Is.True, "the last point's tail is closed");
            hud.Tick(RallyHud.ResultInSeconds);
            yield return Settle();
        }
        private IEnumerator WaitFor(Func<bool> done, string what)
        {
            for (int i = 0; i < 3000 && !done(); i++) { hud.Tick(Frame); Refresh(); yield return null; }
            Assert.That(done(), Is.True, "timed out: " + what);
            yield return Settle();
        }

        // ---- 8. The pill (with and without an encoder) and the open replay ----
        [UnityTest]
        public IEnumerator Replay_PillAndLayer([Values(Language.Spanish, Language.English)] Language language, [Values(true, false)] bool encoderAvailable)
        {
            yield return OpenReplayResult(language, encoderAvailable);
            string[] pill = encoderAvailable ? new[] { "match-result-replay", "match-result-clip" } : new[] { "match-result-replay" };
            Audit("match-result", "replay pill" + (encoderAvailable ? " with clip" : " without encoder"), pill);
            yield return Tap("match-result-replay");
            Assert.That(hud.ReplayOpen, Is.True, "the replay is open");
            Audit("match-replay", "replay layer", "match-replay-slow", "match-replay-skip");
            yield return Tap("match-replay-skip");
            AssertNone();
        }

        // ---- The clip layer, creating and ready ----
        [UnityTest]
        public IEnumerator Clip_CreatingAndReady([Values(Language.Spanish, Language.English)] Language language)
        {
            yield return OpenReplayResult(language, true);
            encoder.FreeSlots = () => 0;
            yield return Tap("match-result-clip");
            yield return WaitFor(() => exporter.State == ClipState.Rendering, "rendering");
            Audit("match-clip", "clip creating", "match-clip-cancel");
            encoder.FreeSlots = () => 4;
            yield return WaitFor(() => exporter.State == ClipState.Ready, "ready");
            Audit("match-clip", "clip ready", "match-clip-share", "match-clip-copy", "match-clip-back");
            AssertNone();
        }
    }
}

using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using SquashClash.Core.Localization;
using SquashClash.Core.Rally;
using SquashClash.Core.Shot;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Rally;
using SquashClash.Runtime.Shot;
using SquashClash.Runtime.Visual;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace SquashClash.Runtime.Tests
{
    // RAL-212 (spec 2026-12-21-best-point-vertical-share, sections 5 and 7, C1 to C8): «Compartir video» in the pill, the export layer, the notices, the
    // copied text and the «clip» line. The harness is the one of ZReplayButtonTests (a match the human plays without touching the screen), with the
    // platform's encoder and share sheet doubled.
    public sealed class ZClipShareHudTests : ZDeviceFixture
    {
        private const float Frame = 1f / 60f;
        private const string ReviewKey = "sc.review.progress";
        [Serializable] private sealed class Line { public string kind, payload; }
        [Serializable] private sealed class MatchPayload { public string matchId; }
        [Serializable] private sealed class ClipPayload { public string matchId, kind, result; public int point, shots; public bool shared; public double exportMs; }
        private sealed class Requester : IStoreReviewRequester { public int Requests; public bool Request() { Requests++; return true; } }

        private ReplayRecorder rec; private ReplayPlayer player; private ClipExporter exporter; private RacketGreetingPose[] poses;
        private CharacterView[] views; private SwingView swingView;
        private FakeClipEncoder encoder; private FakeClipSharer sharer;
        private readonly List<string> copied = new List<string>();
        private double now; private float acc; private string savedReview;

        [UnitySetUp]
        public IEnumerator Keep()
        {
            savedReview = PlayerPrefs.HasKey(ReviewKey) ? PlayerPrefs.GetString(ReviewKey) : null;
            yield break;
        }
        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if (exporter != null) exporter.Discard();
            if (player != null) player.Cut();
            ReplayRecorder.Reset(); PointEndFreeze.Reset(); RacketGreetingPose.Enabled = true; Loc.Current = Language.Spanish;
            Screen.sleepTimeout = SleepTimeout.SystemSetting;
            if (savedReview == null) PlayerPrefs.DeleteKey(ReviewKey); else PlayerPrefs.SetString(ReviewKey, savedReview);
            return Shutdown();
        }

        // ---- harness ----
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
        private IEnumerator Settle() { Refresh(); yield return null; yield return null; Refresh(); yield return null; }

        // A match to MatchOver with both bodies waiting and the recorder's tail closed; the greeting has not started. With a requester, the review prompt
        // is eligible (two earlier matches on two days) and the human wins: one point is played (the best point) and the rest are given to the human.
        private IEnumerator OpenResult(PhoneScreen screen, bool autopilot = false, bool recorderOn = true, bool available = true, Requester review = null)
        {
            ReplayRecorder.Reset(); ReplayRecorder.Enabled = recorderOn;
            yield return Boot(screen, true); rally.SetNewServe(false);
            PlayerPrefs.SetInt("sc.firstRun.tutorialSeen", 1);
            rec = app.GetComponent<ReplayRecorder>(); player = app.GetComponent<ReplayPlayer>(); exporter = app.GetComponent<ClipExporter>();
            encoder = new FakeClipEncoder(); sharer = new FakeClipSharer(); copied.Clear();
            exporter.EncoderFactory = available ? (Func<IClipEncoder>)(() => encoder) : null; exporter.Sharer = sharer;
            hud.ClipCopy = copied.Add;
            if (review != null)
            {
                PlayerPrefs.SetString(ReviewKey, "{\"completedMatches\":2,\"firstMatchDay\":\"2026-12-10\",\"playedOnMultipleDays\":true}");
                var field = typeof(RallyHud).GetField("reviewPrompt", BindingFlags.Instance | BindingFlags.NonPublic);
                var day = new DateTimeOffset(2026, 12, 12, 12, 0, 0, TimeSpan.FromHours(-3));
                field.SetValue(hud, Activator.CreateInstance(field.FieldType, review, false, "clip-tests", (Func<DateTimeOffset>)(() => day), app.UserEvents));
            }
            rec.enabled = false; player.enabled = false; now = 1000; acc = 0; ReplayRecorder.Now = () => now; PointEndFreeze.Reset(); PointEndFreeze.Now = () => now;
            poses = new[] { app.Players.Human.GetComponentInChildren<RacketGreetingPose>(true), app.Players.Rival.GetComponentInChildren<RacketGreetingPose>(true) };
            foreach (var pose in poses) pose.enabled = false;
            views = new[] { app.Players.Human.GetComponentInChildren<CharacterView>(true), app.Players.Rival.GetComponentInChildren<CharacterView>(true) };
            foreach (var view in views) view.enabled = false;
            swingView = UnityEngine.Object.FindFirstObjectByType<SwingView>();
            rally.Autopilot = autopilot; rally.AutopilotTimingSigmaMs = 30; rally.Seed = 9; rally.StyleOverride = null;
            Click("menu-play"); yield return Settle();
            Assert.That(rally.Match, Is.Not.Null, "the match must start");
            if (review != null)
            {
                Assert.That(Until(() => rally.PointsPlayed >= 1 && rally.Phase == RallyPhase.PointOver, 120), Is.True, "one point is played");
                Assert.That(Until(() => !rec.Recording, 5), Is.True);
                while (!rally.Match.Finished) rally.Match.PointWon(PlayerId.Human);
            }
            Assert.That(Until(() => rally.Phase == RallyPhase.MatchOver), Is.True, "the match must finish");
            Assert.That(Until(() => rally.Human.Phase == BodyPhase.Waiting && rally.Rival.Phase == BodyPhase.Waiting, 30), Is.True, "both bodies end up waiting");
            Assert.That(Until(() => !rec.Recording, 5), Is.True, "the last point's tail is closed");
            hud.Tick(RallyHud.ResultInSeconds);
            app.DevTools = false; Find("dev-toggle").style.display = DisplayStyle.None;
            yield return Settle();
        }
        private void Greet(float seconds) { foreach (var view in views) view.Animate(0f); foreach (var pose in poses) pose.Apply(seconds); Refresh(); }
        private IEnumerator Ready(PhoneScreen screen, Requester review = null)
        {
            yield return OpenResult(screen, review: review);
            Greet(0f); Greet((float)RacketGreetingPose.Seconds + .1f);
            yield return Settle();
        }
        private Button ClipButton => Find<Button>("match-result-clip");
        private bool Visible(string name) { var e = root.Q(name); return e != null && Shown(e); }
        private IEnumerator Run(Func<bool> done, string what, int maxFrames = 3000)
        {
            for (int i = 0; i < maxFrames && !done(); i++) { hud.Tick(Frame); Refresh(); yield return null; }
            Assert.That(done(), Is.True, "timed out: " + what);
            yield return Settle();
        }
        private IEnumerator Tap(string name) { Click(name); yield return Settle(); }
        private IEnumerator Export()
        {
            Click("match-result-clip");
            yield return Run(() => exporter.State == ClipState.Ready, "ready");
        }
        private Line[] ReadLines() => File.ReadAllLines(app.Metrics.CurrentFilePath).Select(JsonUtility.FromJson<Line>).ToArray();
        private ClipPayload[] ClipLines() => ReadLines().Where(l => l.kind == "clip").Select(l => JsonUtility.FromJson<ClipPayload>(l.payload)).ToArray();

        // ---- C1: when the button is there ----
        [UnityTest]
        public IEnumerator TheButton_ShowsAndEnables_LikeTheReplayButton()
        {
            yield return OpenResult(Phones[2]);
            Assert.That(Visible("match-result-clip"), Is.True, "best point and encoder");
            Assert.That(ClipButton.text, Is.EqualTo("Compartir video"));
            Assert.That(ClipButton.enabledSelf, Is.False, "the racket greeting has not ended");
            Assert.That(Find<Button>("match-result-replay").enabledSelf, Is.False);
            Click("match-result-clip"); yield return Settle();
            Assert.That(encoder.Begins, Is.Zero); Assert.That(exporter.State, Is.EqualTo(ClipState.Idle), "a disabled button does nothing");
            Greet(0f); Greet((float)RacketGreetingPose.Seconds + .1f);
            Assert.That(ClipButton.enabledSelf, Is.True);
            Assert.That(Find<Button>("match-result-replay").enabledSelf, Is.True);
            var replay = Find("match-result-replay").worldBound; var clip = ClipButton.worldBound;
            Assert.That(clip.width, Is.EqualTo(replay.width).Within(1f), "two equal halves");
            Assert.That(clip.yMin, Is.EqualTo(replay.yMin).Within(1f), "side by side");
            Assert.That(replay.yMin, Is.GreaterThan(Find("match-result-replay-kind").worldBound.yMax - 1f), "under the text: two rows");
            Assert.That(ClipButton.ClassListContains("sc-button--primary"), Is.False);
        }
        public enum Missing { Encoder, BestPoint, Autopilot, DemoOverTheResult }
        [UnityTest]
        public IEnumerator TheButton_IsNotThere([Values] Missing missing)
        {
            yield return OpenResult(Phones[2], autopilot: missing == Missing.Autopilot, recorderOn: missing != Missing.BestPoint, available: missing != Missing.Encoder);
            Greet(0f); Greet((float)RacketGreetingPose.Seconds + .1f);
            yield return Settle();
            if (missing == Missing.DemoOverTheResult)
            {
                Assert.That(Visible("match-result-clip"), Is.True, "not vacuous: it shows before");
                rally.Autopilot = true; yield return Settle();
            }
            var button = root.Q("match-result-clip");
            Assert.That(button, Is.Not.Null, "the button exists and is hidden");
            Assert.That(Shown(button), Is.False, missing.ToString());
            if (missing == Missing.Encoder) Assert.That(Visible("match-result-replay"), Is.True, "the replay does not need the encoder");
        }

        // ---- C2: the pill with two buttons ----
        private Transform FigureOf(bool human) => (human ? app.Players.Human : app.Players.Rival).GetComponentInChildren<CharacterView>(true).transform;
        private Vector2 ToPanel(Vector3 world)
        {
            var camera = UnityEngine.Camera.main; var viewport = camera.rect; var panel = root.worldBound; var p = camera.WorldToViewportPoint(world);
            return new Vector2(panel.xMin + (viewport.x + p.x * viewport.width) * panel.width, panel.yMin + (1 - viewport.y - p.y * viewport.height) * panel.height);
        }
        private Rect BodyBox(bool human)
        {
            float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
            foreach (var part in FigureOf(human).GetComponentsInChildren<MeshRenderer>().Where(m => m.name != "Contact shadow"))
            {
                var b = part.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var c = ToPanel(b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1)));
                    x0 = Mathf.Min(x0, c.x); x1 = Mathf.Max(x1, c.x); y0 = Mathf.Min(y0, c.y); y1 = Mathf.Max(y1, c.y);
                }
            }
            return Rect.MinMaxRect(x0, y0, x1, y1);
        }
        private void AssertPillIsFree(string context)
        {
            Refresh();
            AssertFits("match-result", context);
            var parts = new List<string> { "match-result-replay-row" };
            if (Visible("match-result-sides")) parts.Add("match-result-sides");
            foreach (var name in parts)
            {
                var box = Find(name).worldBound;
                Assert.That(box.Overlaps(Find("boot-header").worldBound), Is.False, context + ": " + name + " over the header");
                Assert.That(box.Overlaps(Find("match-result-card").worldBound), Is.False, context + ": " + name + " over the card");
                foreach (bool human in new[] { true, false })
                    Assert.That(box.Overlaps(BodyBox(human)), Is.False, context + ": " + name + " " + box + " over the " + (human ? "human" : "rival") + " " + BodyBox(human));
            }
            foreach (var name in new[] { "match-result-replay", "match-result-clip" })
                Assert.That(Find(name).worldBound.height, Is.GreaterThanOrEqualTo(44f), context + ": " + name);
        }
        [UnityTest]
        public IEnumerator ThePill_Fits([ValueSource(nameof(Phones))] PhoneScreen screen, [Values(Language.Spanish, Language.English)] Language language)
        {
            yield return Ready(screen);
            Loc.Current = language; yield return Settle();
            string where = phone + " " + language;
            Assert.That(ClipButton.text, Is.EqualTo(Loc.Get("clip.share")), where);
            Assert.That(Find<Button>("match-result-replay").text, Is.EqualTo(Loc.Get("replay.open")), where);
            AssertPillIsFree(where + " plain");
            // With «Puntos por lado» under the pill and the longest notice (disk full).
            var parts = SidePointTally.Parts(12, 14, language);
            string[] names = { "label", "forehand", "separator", "backhand" };
            for (int i = 0; i < 4; i++) Find<Label>("match-result-sides-" + names[i]).text = parts[i];
            Find("match-result-sides").style.display = DisplayStyle.Flex;
            yield return Settle();
            AssertPillIsFree(where + " sides");
            encoder.FailAtFrame = 2;
            Click("match-result-clip");
            yield return Run(() => exporter.State == ClipState.Failed, "failed");
            Assert.That(Visible("match-clip-notice"), Is.True, where + ": the notice");
            AssertPillIsFree(where + " sides and notice");
        }

        // ---- C3: the layer ----
        private void AssertLayer(string context)
        {
            AssertFits("match-clip", context);
            var preview = Find("match-clip-preview").worldBound;
            Assert.That(preview.width / preview.height, Is.EqualTo(9f / 16f).Within(9f / 16f * .01f), context + ": 9:16 " + preview);
            Assert.That(preview.height, Is.GreaterThan(200f), context + ": the preview takes the room there is");
            var layer = Find("match-clip").worldBound;
            Assert.That(layer.yMin, Is.GreaterThanOrEqualTo(Find("boot-header").worldBound.yMax - .5f), context + ": under the header");
            Assert.That(Find("match-clip").resolvedStyle.backgroundColor.a, Is.EqualTo(1f), context + ": opaque");
            Assert.That(Visible("match-result"), Is.False, context + ": the card gives way");
        }
        [UnityTest]
        public IEnumerator TheLayer_Fits([ValueSource(nameof(Phones))] PhoneScreen screen, [Values(Language.Spanish, Language.English)] Language language)
        {
            yield return Ready(screen);
            Loc.Current = language; yield return Settle();
            string where = phone + " " + language;
            encoder.FreeSlots = () => 0;
            yield return Tap("match-result-clip");
            yield return Run(() => exporter.State == ClipState.Rendering, "rendering");
            Assert.That(Find<Label>("match-clip-title").text, Is.EqualTo(Loc.Get("clip.creating")), where);
            Assert.That(Find<Button>("match-clip-cancel").text, Is.EqualTo(Loc.Get("clip.cancel")), where);
            Assert.That(Visible("match-clip-share"), Is.False);
            AssertLayer(where + " creating");
            encoder.FreeSlots = () => 4;
            yield return Run(() => exporter.State == ClipState.Ready, "ready");
            Assert.That(Visible("match-clip-cancel"), Is.False);
            AssertLayer(where + " ready");
        }

        // ---- C4: the whole flow ----
        [UnityTest]
        public IEnumerator Tap_Progress_Ready_Share_Back_AndReopenWithoutExportingAgain()
        {
            yield return Ready(Phones[2]);
            Screen.sleepTimeout = SleepTimeout.SystemSetting;
            Click("match-result-clip"); Refresh();
            Assert.That(Screen.sleepTimeout, Is.EqualTo(SleepTimeout.NeverSleep), "the screen does not sleep with the layer open");
            var seen = new List<int>();
            for (int i = 0; i < 3000 && exporter.State != ClipState.Ready; i++)
            {
                hud.Tick(Frame); Refresh(); yield return null;
                if (exporter.State != ClipState.Rendering) continue;
                var text = Find<Label>("match-clip-percent").text;
                seen.Add(int.Parse(text.Replace("%", "").Trim()));
            }
            yield return Settle();
            Assert.That(seen.Distinct().Count(), Is.GreaterThan(3), "the progress moves: " + string.Join(",", seen));
            Assert.That(seen, Is.Ordered);
            Assert.That(seen.Max(), Is.LessThanOrEqualTo(99));
            Assert.That(Screen.sleepTimeout, Is.EqualTo(SleepTimeout.NeverSleep), "still open in «Listo»");
            Assert.That(Find<Label>("match-clip-caption").text, Is.EqualTo(ClipText.Caption(rec.Tally.Kind, rec.Tally.Shots)));
            var share = Find<Button>("match-clip-share");
            Assert.That(share.text, Is.EqualTo("Compartir video"));
            Assert.That(share.ClassListContains("sc-button--primary"), Is.True, "the primary action of «Listo»");
            Assert.That(sharer.Shown, Is.Empty, "the sheet does not open by itself");
            yield return Tap("match-clip-share");
            Assert.That(sharer.Shown, Is.EqualTo(new[] { FakeClipEncoder.Fake }));
            Assert.That(exporter.State, Is.EqualTo(ClipState.Sharing));
            sharer.State = ClipShareState.Completed;
            yield return Run(() => exporter.State == ClipState.Ready, "back to ready");
            Assert.That(Visible("match-clip-share"), Is.True);
            yield return Tap("match-clip-back");
            Assert.That(Visible("match-clip"), Is.False);
            Assert.That(Visible("match-result"), Is.True, "the card is back");
            Assert.That(Screen.sleepTimeout, Is.EqualTo(SleepTimeout.SystemSetting), "restored");
            yield return Tap("match-result-clip");
            Assert.That(Visible("match-clip-share"), Is.True, "«Listo» at once");
            Assert.That(encoder.Begins, Is.EqualTo(1), "not exported again");
        }
        [UnityTest]
        public IEnumerator LeavingTheResult_ClosesTheLayer_AndDiscards([Values] bool whileCreating)
        {
            yield return Ready(Phones[2]);
            if (whileCreating) encoder.FreeSlots = () => 0;
            yield return Tap("match-result-clip");
            if (whileCreating) yield return Run(() => exporter.State == ClipState.Rendering, "rendering");
            else yield return Run(() => exporter.State == ClipState.Ready, "ready");
            Assert.That(Visible("match-clip"), Is.True, "not vacuous");
            rally.Rematch(); yield return Settle();
            Assert.That(Visible("match-clip"), Is.False);
            Assert.That(Visible("match-result"), Is.False, "the match is not over any more");
            Assert.That(exporter.State, Is.EqualTo(ClipState.Idle));
            Assert.That(player.Playing, Is.False);
            Assert.That(Screen.sleepTimeout, Is.EqualTo(SleepTimeout.SystemSetting));
            var lines = ClipLines();
            Assert.That(lines.Length, Is.EqualTo(1));
            Assert.That(lines[0].result, Is.EqualTo(whileCreating ? "cancelled" : "ready"));
        }
        [UnityTest]
        public IEnumerator DemoSwitchedOnUnderTheLayer_ClosesIt()
        {
            yield return Ready(Phones[2]);
            yield return Tap("match-result-clip");
            yield return Run(() => exporter.State == ClipState.Ready, "ready");
            rally.Autopilot = true; yield return Settle();
            Assert.That(Visible("match-clip"), Is.False);
            Assert.That(Visible("match-result"), Is.True);
            Assert.That(exporter.State, Is.EqualTo(ClipState.Idle));
        }
        [UnityTest]
        public IEnumerator DemoSwitchedOnWhileCreating_LetsTheScreenSleepAgain([Values(ClipState.Preparing, ClipState.Rendering, ClipState.Finishing)] ClipState at)
        {
            yield return Ready(Phones[2]);
            Screen.sleepTimeout = SleepTimeout.SystemSetting;
            Assert.That(Screen.sleepTimeout, Is.EqualTo(SleepTimeout.SystemSetting));
            if (at == ClipState.Rendering) encoder.FreeSlots = () => 0;
            if (at == ClipState.Finishing) encoder.Stuck = true;
            Click("match-result-clip");
            // Preparing lasts three frames: no yield before the Demo.
            if (at != ClipState.Preparing) yield return Run(() => exporter.State == at, at.ToString());
            Assert.That(exporter.State, Is.EqualTo(at), "not vacuous");
            // The inline style: there is no layout yet in the frame of the tap.
            Assert.That(Find("match-clip").style.display.value, Is.EqualTo(DisplayStyle.Flex), "not vacuous: the layer is open");
            Assert.That(Screen.sleepTimeout, Is.EqualTo(SleepTimeout.NeverSleep), "not vacuous: the screen is held awake");
            rally.Autopilot = true; yield return Settle();
            Assert.That(Screen.sleepTimeout, Is.EqualTo(SleepTimeout.SystemSetting), "the screen can sleep again after the Demo closes the layer at " + at);
            Assert.That(Visible("match-clip"), Is.False);
            Assert.That(Visible("match-result"), Is.True);
            Assert.That(exporter.State, Is.EqualTo(ClipState.Idle));
            Assert.That(player.Playing, Is.False);
            var lines = ClipLines();
            Assert.That(lines.Length, Is.EqualTo(1));
            Assert.That(lines[0].result, Is.EqualTo("cancelled"));
        }

        // ---- C5: notices ----
        public enum Failure { Disk, Interrupted, Other }
        private static string Notice(Failure failure, Language language) => Loc.Get(
            failure == Failure.Disk ? "clip.error.disk" : failure == Failure.Interrupted ? "clip.error.interrupted" : "clip.error.general", language);
        [UnityTest]
        public IEnumerator AFailure_LeavesItsNoticeInThePill([Values] Failure failure, [Values(Language.Spanish, Language.English)] Language language)
        {
            yield return Ready(Phones[2]);
            Loc.Current = language; yield return Settle();
            Assert.That(Visible("match-clip-notice"), Is.False, "no notice before");
            if (failure == Failure.Disk) encoder.FailAtFrame = 2;
            if (failure == Failure.Other) encoder.FailBegin = true;
            if (failure == Failure.Interrupted) encoder.FreeSlots = () => 0;
            Click("match-result-clip");
            if (failure == Failure.Interrupted)
            {
                yield return Run(() => exporter.State == ClipState.Rendering, "rendering");
                exporter.SendMessage("OnApplicationPause", true);
            }
            yield return Run(() => exporter.State == ClipState.Failed, "failed");
            Assert.That(Visible("match-clip"), Is.False, "the layer closes");
            Assert.That(Visible("match-result"), Is.True);
            Assert.That(Find<Label>("match-clip-notice").text, Is.EqualTo(Notice(failure, language)));
            Assert.That(Visible("match-clip-notice"), Is.True);
            Assert.That(Find("match-clip-notice").worldBound.yMin, Is.GreaterThanOrEqualTo(ClipButton.worldBound.yMax - .5f), "under the buttons");
            // The next attempt clears it.
            encoder.FailAtFrame = -1; encoder.FailBegin = false; encoder.FreeSlots = () => 4;
            yield return Tap("match-result-clip");
            Assert.That(Visible("match-clip"), Is.True);
            yield return Run(() => exporter.State == ClipState.Ready, "ready");
            yield return Tap("match-clip-back");
            Assert.That(Visible("match-clip-notice"), Is.False, "cleared");
        }
        [UnityTest]
        public IEnumerator Cancel_GivesTheCardBack_WithNoNotice()
        {
            yield return Ready(Phones[2]);
            encoder.FreeSlots = () => 0;
            yield return Tap("match-result-clip");
            yield return Run(() => exporter.State == ClipState.Rendering, "rendering");
            yield return Tap("match-clip-cancel");
            Assert.That(exporter.State, Is.EqualTo(ClipState.Cancelled));
            Assert.That(Visible("match-clip"), Is.False);
            Assert.That(Visible("match-result"), Is.True);
            Assert.That(Visible("match-clip-notice"), Is.False);
            Assert.That(ClipButton.enabledSelf, Is.True, "it can be tried again");
        }
        [UnityTest]
        public IEnumerator AShareSheetThatDoesNotOpen_SaysSoInReady()
        {
            yield return Ready(Phones[2]);
            yield return Tap("match-result-clip");
            yield return Run(() => exporter.State == ClipState.Ready, "ready");
            Assert.That(Visible("match-clip-share-notice"), Is.False);
            sharer.Works = false;
            yield return Tap("match-clip-share");
            Assert.That(exporter.State, Is.EqualTo(ClipState.Ready));
            Assert.That(Find<Label>("match-clip-share-notice").text, Is.EqualTo(Loc.Get("result.shareUnavailable")));
            Assert.That(Visible("match-clip-share-notice"), Is.True);
            AssertFits("match-clip", "share notice");
        }

        // ---- C6: the suggested text ----
        [UnityTest]
        public IEnumerator CopyText_CopiesTheSuggestedText_AndOnlyWhenAsked([Values(Language.Spanish, Language.English)] Language language)
        {
            yield return Ready(Phones[2]);
            Loc.Current = language; yield return Settle();
            yield return Tap("match-result-clip");
            yield return Run(() => exporter.State == ClipState.Ready, "ready");
            yield return Tap("match-clip-share");
            sharer.State = ClipShareState.Dismissed;
            yield return Run(() => exporter.State == ClipState.Ready, "back");
            Assert.That(copied, Is.Empty, "nothing is copied without a tap");
            var copy = Find<Button>("match-clip-copy");
            Assert.That(copy.text, Is.EqualTo(Loc.Get("clip.copy")));
            yield return Tap("match-clip-copy");
            string strokes = RallyHud.StrokesText(rec.Tally.Shots);
            string expected = language == Language.Spanish ? "Mi rally más largo en Squash Titans: " + strokes + ". @squashtitans"
                : "My longest rally in Squash Titans: " + strokes + ". @squashtitans";
            Assert.That(copied, Is.EqualTo(new[] { expected }));
            Assert.That(copy.text, Is.EqualTo(Loc.Get("clip.copied")));
            hud.Tick(2.6f); Refresh();
            Assert.That(copy.text, Is.EqualTo(Loc.Get("clip.copy")), "back after 2.5 s");
        }

        // ---- C7: the review prompt and the card ----
        [UnityTest]
        public IEnumerator WithTheLayerOpen_NoReviewIsRequested([Values] bool openTheLayer)
        {
            var review = new Requester();
            yield return Ready(Phones[2], review);
            if (openTheLayer) yield return Tap("match-result-clip");
            for (int i = 0; i < 40; i++) { hud.Tick(.1f); Refresh(); if (i % 5 == 0) yield return null; }
            Assert.That(review.Requests, Is.EqualTo(openTheLayer ? 0 : 1), openTheLayer ? "no review with the layer open" : "positive control: eligible");
        }
        private List<string> CardSnapshot() => Find("match-result-card").Query<VisualElement>().ToList()
            .Select(e => e.name + "|" + e.GetType().Name + "|" + ((e as TextElement)?.text ?? "") + "|" + e.resolvedStyle.display + "|" + e.enabledSelf + "|" +
                Math.Round(e.worldBound.x, 1) + "," + Math.Round(e.worldBound.y, 1) + "," + Math.Round(e.worldBound.width, 1) + "," + Math.Round(e.worldBound.height, 1)).ToList();
        [UnityTest]
        public IEnumerator ShareAndChallenge_AreTheSame_BeforeAndAfter()
        {
            yield return Ready(Phones[2]);
            yield return Settle();
            var before = CardSnapshot();
            Assert.That(before.Any(l => l.StartsWith("match-result-share|")), Is.True, "not vacuous: «Compartir» is on the card");
            Assert.That(before.Any(l => l.StartsWith("match-result-challenge|")), Is.True, "not vacuous: the challenge row");
            yield return Tap("match-result-clip");
            yield return Run(() => exporter.State == ClipState.Ready, "ready");
            yield return Tap("match-clip-back");
            Assert.That(CardSnapshot(), Is.EqualTo(before));
        }

        // ---- C8: the «clip» line ----
        public enum Outcome { Ready, Shared, Cancelled, Disk, Interrupted, Other }
        [UnityTest]
        public IEnumerator EachExport_WritesOneClipLine([Values] Outcome outcome)
        {
            yield return Ready(Phones[2]);
            if (outcome == Outcome.Disk) encoder.FailAtFrame = 2;
            if (outcome == Outcome.Other) encoder.FailBegin = true;
            if (outcome == Outcome.Cancelled || outcome == Outcome.Interrupted) encoder.FreeSlots = () => 0;
            int point = rec.Tally.PointNumber, shots = rec.Tally.Shots;
            yield return Tap("match-result-clip");
            if (outcome == Outcome.Cancelled || outcome == Outcome.Interrupted)
            {
                yield return Run(() => exporter.State == ClipState.Rendering, "rendering");
                if (outcome == Outcome.Cancelled) yield return Tap("match-clip-cancel");
                else exporter.SendMessage("OnApplicationPause", true);
            }
            var end = outcome == Outcome.Ready || outcome == Outcome.Shared ? ClipState.Ready : outcome == Outcome.Cancelled ? ClipState.Cancelled : ClipState.Failed;
            yield return Run(() => exporter.State == end, end.ToString());
            if (outcome == Outcome.Shared)
            {
                yield return Tap("match-clip-share");
                sharer.State = ClipShareState.Completed;
                yield return Run(() => exporter.State == ClipState.Ready, "back");
                yield return Tap("match-clip-back");
                yield return Tap("match-result-clip");
            }
            if (end == ClipState.Ready)
            {
                Assert.That(ClipLines(), Is.Empty, "a ready clip writes its line when the result is left, with whether it was shared");
                rally.Rematch(); yield return Settle();
            }
            var lines = ClipLines();
            Assert.That(lines.Length, Is.EqualTo(1), outcome.ToString());
            var line = lines[0];
            string result = outcome == Outcome.Ready || outcome == Outcome.Shared ? "ready" : outcome == Outcome.Disk ? "disk" : outcome.ToString().ToLowerInvariant();
            Assert.That(line.result, Is.EqualTo(result));
            Assert.That(line.shared, Is.EqualTo(outcome == Outcome.Shared));
            Assert.That(line.kind, Is.EqualTo("longest"));
            Assert.That((line.point, line.shots), Is.EqualTo((point, shots)));
            Assert.That(line.exportMs, Is.GreaterThan(0));
            var all = ReadLines();
            string ended = JsonUtility.FromJson<MatchPayload>(all.First(l => l.kind == "match-end").payload).matchId;
            Assert.That(line.matchId, Is.EqualTo(ended), "the match it was opened on");
        }
        [UnityTest]
        public IEnumerator AnOrderlyClose_WritesTheOpenClipLine()
        {
            yield return Ready(Phones[2]);
            yield return Tap("match-result-clip");
            yield return Run(() => exporter.State == ClipState.Ready, "ready");
            string path = app.Metrics.CurrentFilePath;
            UnityEngine.Object.Destroy(app.gameObject); yield return null; yield return null;
            var lines = File.ReadAllLines(path).Select(JsonUtility.FromJson<Line>).ToArray(); File.Delete(path);
            var clips = lines.Where(l => l.kind == "clip").Select(l => JsonUtility.FromJson<ClipPayload>(l.payload)).ToArray();
            Assert.That(clips.Length, Is.EqualTo(1));
            Assert.That(clips[0].result, Is.EqualTo("ready"));
            Assert.That(lines.Last().kind, Is.EqualTo("app-session"), "the end of the session is still the last line");
        }
    }
}

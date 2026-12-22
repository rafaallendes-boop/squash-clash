using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using SquashClash.Core.Config;
using SquashClash.Core.Court;
using SquashClash.Core.Localization;
using SquashClash.Core.Rally;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Ball;
using SquashClash.Runtime.Court;
using SquashClash.Runtime.Rally;
using SquashClash.Runtime.Shot;
using SquashClash.Runtime.Visual;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace SquashClash.Runtime.Tests
{
    // RAL-212 (spec 2026-12-21-best-point-vertical-share, section 7, B1 to B10): the drawing and the export, with a double encoder. The pixels read are
    // those of the bytes the encoder receives: BGRA, row 0 at the top.
    public sealed class ZClipExportTests
    {
        private const int W = 1080, H = 1920;
        private AppBootstrap app; private RallyDirector rally; private ShotController controller; private ReplayPlayer player; private ClipExporter exporter;
        private BallView ball; private LegibilityAids aids; private FakeClipEncoder encoder; private FakeClipSharer sharer;

        private IEnumerator Boot()
        {
            ReplayRecorder.Reset();
            yield return PlayModeTestWorld.ClearApp();
            yield return SceneManager.LoadSceneAsync("Main");
            yield return null; yield return null;
            app = AppBootstrap.Instance; app.GetComponent<ResumeOverlay>().Continue(); app.Clock.Paused = false;
            app.Tuning.LoadPreset(PresetCodec.FromSet(app.Tuning.Defaults, "Clip export fixture", app.Build.Label), new List<string>());
            app.Tuning.Set("launcher.repeatSeconds", 0); app.LaunchCurrent();
            rally = app.Rally; controller = app.GetComponent<ShotController>();
            player = app.GetComponent<ReplayPlayer>(); exporter = app.GetComponent<ClipExporter>();
            Assert.That(exporter, Is.Not.Null, "the app has a ClipExporter");
            ball = UnityEngine.Object.FindFirstObjectByType<BallView>(); aids = app.GetComponent<LegibilityAids>();
            app.GetComponent<ReplayRecorder>().enabled = false;
            app.Host.enabled = app.enabled = controller.enabled = rally.enabled = false;
            encoder = new FakeClipEncoder(); sharer = new FakeClipSharer();
            exporter.EncoderFactory = () => encoder; exporter.Sharer = sharer;
        }
        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if (exporter != null) exporter.Discard();
            if (player != null) player.Cut();
            ReplayRecorder.Reset(); Loc.Current = Language.Spanish; Screen.sleepTimeout = SleepTimeout.SystemSetting;
            return PlayModeTestWorld.ClearApp();
        }

        private static IEnumerator Until(Func<bool> done, int maxFrames = 3000, string what = "")
        {
            for (int i = 0; i < maxFrames && !done(); i++) yield return null;
            Assert.That(done(), Is.True, "timed out: " + what);
        }

        // ---- synthetic points ----
        private static ReplayBuffer Still(float seconds, Vector3 at, bool contacts = false)
        {
            int frames = Mathf.RoundToInt(seconds * 60f) + 1;
            var clip = new ReplayBuffer(frames + 8, 60f, 64);
            for (int k = 0; k < frames; k++)
            {
                clip.Append(k == 0 ? 0f : 1f / 60f, at, false);
                Pose(clip);
                if (contacts && (k == 30 || k == 60)) clip.AddContact((int)SurfaceId.Floor, 6f);
            }
            return clip;
        }
        private static void Pose(ReplayBuffer clip)
        {
            for (int f = 0; f < ReplayBuffer.Figures; f++)
            {
                clip.SetRoot(f, new Vector3(f == 0 ? 2f : 4.5f, 0f, 6.5f), Quaternion.identity);
                for (int p = 0; p < ReplayBuffer.Parts; p++) clip.SetPart(f, p, new Vector3(0f, .1f * p, 0f), Quaternion.identity, Vector3.one * .15f);
                clip.SetTrail(f, false, 0f);
            }
        }
        // A rally with front-wall contacts at the odd seconds and a human stroke before the point end: all three camera angles.
        private static ReplayBuffer Rally(float seconds)
        {
            int frames = Mathf.RoundToInt(seconds * 60f) + 1;
            var clip = new ReplayBuffer(frames + 8, 60f, 128);
            for (int k = 0; k < frames; k++)
            {
                float t = k / 60f;
                clip.Append(k == 0 ? 0f : 1f / 60f, new Vector3(3.2f + 2.4f * Mathf.Sin(1.3f * t), 1.2f + .5f * Mathf.Sin(3f * t), 4.1f - 3.6f * Mathf.Cos(Mathf.PI * (t - 1f))), false);
                Pose(clip);
                if (k % 120 == 60) clip.AddContact((int)SurfaceId.FrontWall, 12f);
                if (k == Mathf.RoundToInt((seconds - 2f) * 60f)) clip.AddHumanStroke(true, false, false);
                if (k == Mathf.RoundToInt((seconds - 1f) * 60f)) clip.AddPointEnd();
            }
            return clip;
        }

        // ---- the pixels ----
        private static Color32 PixelAt(byte[] bgra, int x, int y)
        {
            int i = (y * W + x) * 4;
            return new Color32(bgra[i + 2], bgra[i + 1], bgra[i], bgra[i + 3]);
        }
        private static void AssertPlateRed(byte[] bgra, int x, int y, string why)
        {
            var c = PixelAt(bgra, x, y);
            Assert.That((int)c.r, Is.EqualTo(0xA5).Within(6), why + " red at " + x + "," + y + ": " + c);
            Assert.That((int)c.g, Is.EqualTo(0x36).Within(6), why + " green at " + x + "," + y + ": " + c);
            Assert.That((int)c.b, Is.EqualTo(0x24).Within(6), why + " blue at " + x + "," + y + ": " + c);
        }
        private static bool Yellow(Color32 c) => c.r >= 140 && c.g >= 190 && c.b <= 140;
        private static Vector2 Project(ReplayCameraPose pose, Vector3 world)
        {
            var probe = new GameObject("probe").AddComponent<UnityEngine.Camera>();
            probe.enabled = false; probe.aspect = W / (float)H; probe.fieldOfView = pose.FieldOfView; probe.nearClipPlane = .05f;
            probe.transform.SetPositionAndRotation(pose.Position, pose.Rotation);
            var v = probe.WorldToViewportPoint(world);
            UnityEngine.Object.DestroyImmediate(probe.gameObject);
            return new Vector2(v.x * W, (1f - v.y) * H);
        }

        // ---- B1: the driven mode of ReplayPlayer ----
        [UnityTest]
        public IEnumerator DrivenMode_DoesNotAdvanceAlone_DoesNotSound_AndFollowsTheDirectorAtNineSixteenths()
        {
            yield return Boot();
            var clip = Rally(8f);
            var target = new RenderTexture(W, H, 24, RenderTextureFormat.BGRA32) { name = "B1 target" };
            int sounds = app.Scape.TotalRequests;
            Assert.That(player.OpenDriven(clip, target), Is.True, "opens");
            Assert.That(player.Playing, Is.True);
            for (int i = 0; i < 20; i++) yield return null;
            Assert.That(player.Head, Is.EqualTo(0f), "Update does not move the head");
            var camera = UnityEngine.Object.FindObjectsByType<UnityEngine.Camera>(FindObjectsSortMode.None).Single(c => c.name == "Replay camera");
            Assert.That(camera.targetTexture, Is.SameAs(target));
            Assert.That(camera.aspect, Is.EqualTo(.5625f).Within(1e-4f));
            var director = new ReplayDirector(clip, app.Config.Court, .5625f);
            foreach (float at in new[] { .5f, 3.2f, 5f, 7.5f })
            {
                player.ShowAt(at);
                var pose = director.Pose(at);
                Assert.That(player.Head, Is.EqualTo(at).Within(1e-4f));
                Assert.That(Vector3.Distance(camera.transform.position, pose.Position), Is.LessThan(1e-3f), "camera position at " + at);
                Assert.That(Quaternion.Angle(camera.transform.rotation, pose.Rotation), Is.LessThan(.05f), "camera rotation at " + at);
                Assert.That(camera.fieldOfView, Is.EqualTo(pose.FieldOfView).Within(.01f), "field of view at " + at);
            }
            Assert.That(app.Scape.TotalRequests, Is.EqualTo(sounds), "no contact sounds in driven mode");
            bool ended = false, completed = true;
            player.Ended += c => { ended = true; completed = c; };
            player.Cut();
            Assert.That(ended, Is.True); Assert.That(completed, Is.False);
            target.Release(); UnityEngine.Object.Destroy(target);
        }

        // ---- B2 ----
        [UnityTest]
        public IEnumerator Export_DeliversEveryFrameInOrder_EachAFullFrame()
        {
            yield return Boot();
            Assert.That(exporter.Export(Still(2f, new Vector3(3f, 1f, 4f)), BestPointKind.LongestRally, 3, 7), Is.True);
            yield return Until(() => exporter.State == ClipState.Ready, what: "ready");
            Assert.That(encoder.Frames, Is.EqualTo(Enumerable.Range(0, 108).ToArray()), "2 s + 1.6 s of closing at 30 fps");
            Assert.That(encoder.Sizes.Distinct().ToArray(), Is.EqualTo(new[] { W * H * 4 }));
            Assert.That(encoder.Finishes, Is.EqualTo(1));
            Assert.That(encoder.Format.FrameWidth, Is.EqualTo(W)); Assert.That(encoder.Format.FrameHeight, Is.EqualTo(H));
            Assert.That(exporter.Path, Is.EqualTo(FakeClipEncoder.Fake));
            Assert.That(exporter.Progress, Is.EqualTo(1f));
            Assert.That(exporter.Preview, Is.Not.Null, "the last frame stays for the layer");
        }

        // ---- B3 ----
        [UnityTest]
        public IEnumerator ASlowEncoder_LosesNoFrame_AndNeverMoreThanThreeReadsAreInFlight()
        {
            yield return Boot();
            int until = int.MaxValue, peak = 0;
            encoder.FreeSlots = () => Time.frameCount < until ? 0 : 4;
            Assert.That(exporter.Export(Still(2f, new Vector3(3f, 1f, 4f)), BestPointKind.LongestRally, 3, 7), Is.True);
            yield return Until(() => exporter.State == ClipState.Rendering, what: "rendering");
            until = Time.frameCount + 30;
            for (int i = 0; i < 30; i++) { peak = Mathf.Max(peak, exporter.InFlight); yield return null; }
            Assert.That(encoder.Frames, Is.Empty, "with no room, nothing is read");
            for (int i = 0; i < 3000 && exporter.State != ClipState.Ready; i++) { peak = Mathf.Max(peak, exporter.InFlight); yield return null; }
            Assert.That(encoder.Frames, Is.EqualTo(Enumerable.Range(0, 108).ToArray()), "none lost");
            Assert.That(ClipExporter.MaxInFlight, Is.EqualTo(3));
            Assert.That(peak, Is.InRange(1, 3), "not vacuous, and bounded");
        }

        // ---- B4: whatever way it ends, the court is as before and nothing is left over ----
        private sealed class World
        {
            public UnityEngine.Camera Camera; public int Mask, Cameras, Panels, Sleep; public Func<Vector3?> StandIn; public bool Reticle;
        }
        private World Snapshot()
        {
            var reticle = app.GetComponentInChildren<AimReticleView>(true);
            return new World
            {
                Camera = UnityEngine.Camera.main, Mask = UnityEngine.Camera.main.cullingMask, Cameras = UnityEngine.Camera.allCamerasCount,
                Panels = Resources.FindObjectsOfTypeAll<PanelSettings>().Length, Sleep = Screen.sleepTimeout, StandIn = aids.StandIn,
                Reticle = reticle != null && reticle.Hidden
            };
        }
        private static RenderTexture[] ClipTextures() => Resources.FindObjectsOfTypeAll<RenderTexture>().Where(r => r.name.StartsWith("Clip ")).ToArray();
        private void AssertCourtAsBefore(World before, string why)
        {
            Assert.That(UnityEngine.Camera.main, Is.SameAs(before.Camera), why + ": game camera");
            Assert.That(UnityEngine.Camera.main.cullingMask, Is.EqualTo(before.Mask), why + ": culling mask");
            Assert.That(UnityEngine.Camera.allCamerasCount, Is.EqualTo(before.Cameras), why + ": no extra camera");
            Assert.That(ball.Hidden, Is.False, why + ": ball");
            var figures = new[] { app.Players.Human, app.Players.Rival };
            foreach (var root in figures)
            {
                var capsule = root.GetComponent<MeshRenderer>();
                foreach (var r in root.GetComponentsInChildren<Renderer>(true).Where(r => r != capsule))
                    Assert.That(r.forceRenderingOff, Is.False, why + ": figure piece " + r.name);
            }
            var reticle = app.GetComponentInChildren<AimReticleView>(true);
            Assert.That(reticle != null && reticle.Hidden, Is.EqualTo(before.Reticle), why + ": reticle");
            Assert.That(aids.StandIn, Is.SameAs(before.StandIn), why + ": stand-in");
            Assert.That(player.Playing, Is.False, why + ": the player is closed");
            Assert.That(Screen.sleepTimeout, Is.EqualTo(before.Sleep), why + ": sleep timeout");
            Assert.That(Resources.FindObjectsOfTypeAll<PanelSettings>().Length, Is.EqualTo(before.Panels), why + ": no extra panel");
            var left = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(t => t.name.StartsWith("Clip ") || t.name.StartsWith("Replay ")).Select(t => t.name).ToArray();
            Assert.That(left, Is.Empty, why + ": no leftover object");
        }
        public enum Way { Finished, CancelPreparing, CancelRendering, CancelFinishing, DiskFull, BeginFails, NewPoint, ModeChange }

        [UnityTest]
        public IEnumerator HoweverItEnds_TheCourtComesBack([Values] Way way)
        {
            yield return Boot();
            Screen.sleepTimeout = SleepTimeout.SystemSetting;
            yield return null;
            var before = Snapshot();
            if (way == Way.DiskFull) encoder.FailAtFrame = 3;
            if (way == Way.BeginFails) encoder.FailBegin = true;
            if (way == Way.CancelFinishing) encoder.Stuck = true;
            Assert.That(exporter.Export(Still(1f, new Vector3(3f, 1f, 4f)), BestPointKind.LongestRally, 3, 7), Is.True, way + ": starts");
            Assert.That(Screen.sleepTimeout, Is.EqualTo(SleepTimeout.NeverSleep), way + ": the screen does not sleep while exporting");
            switch (way)
            {
                case Way.Finished:
                    yield return Until(() => exporter.State == ClipState.Ready, what: "ready");
                    break;
                case Way.CancelPreparing:
                    Assert.That(exporter.State, Is.EqualTo(ClipState.Preparing));
                    exporter.Cancel();
                    break;
                case Way.CancelRendering:
                    yield return Until(() => encoder.Frames.Count > 2, what: "frames");
                    Assert.That(exporter.State, Is.EqualTo(ClipState.Rendering));
                    exporter.Cancel();
                    break;
                case Way.CancelFinishing:
                    yield return Until(() => exporter.State == ClipState.Finishing, what: "finishing");
                    exporter.Cancel();
                    break;
                case Way.DiskFull:
                    yield return Until(() => exporter.State == ClipState.Failed, what: "failed");
                    Assert.That(exporter.Error, Is.EqualTo(ClipError.DiskFull));
                    break;
                case Way.BeginFails:
                    yield return Until(() => exporter.State == ClipState.Failed, what: "failed");
                    Assert.That(exporter.Error, Is.EqualTo(ClipError.Other));
                    break;
                case Way.NewPoint:
                case Way.ModeChange:
                    yield return Until(() => encoder.Frames.Count > 2, what: "frames");
                    Raise(way == Way.NewPoint ? "RallyStarted" : "ModeChanged", way == Way.NewPoint ? new object[0] : new object[] { false });
                    break;
            }
            for (int i = 0; i < 4; i++) yield return null;
            AssertCourtAsBefore(before, way.ToString());
            if (way == Way.Finished)
            {
                Assert.That(ClipTextures().Length, Is.EqualTo(1), "only the last frame stays, for the «Listo» layer");
                exporter.Discard();
                for (int i = 0; i < 3; i++) yield return null;
                Assert.That(exporter.State, Is.EqualTo(ClipState.Idle));
            }
            else if (way != Way.NewPoint && way != Way.ModeChange)
                Assert.That(exporter.State, Is.EqualTo(way == Way.DiskFull || way == Way.BeginFails ? ClipState.Failed : ClipState.Cancelled), way.ToString());
            else Assert.That(exporter.State, Is.EqualTo(ClipState.Idle), way + ": leaving the result discards the export");
            Assert.That(ClipTextures(), Is.Empty, way + ": no render texture left");
            if (way != Way.Finished && way != Way.BeginFails) Assert.That(encoder.Cancels, Is.GreaterThan(0), way + ": the file is deleted");
            Assert.That(encoder.Purges, Is.GreaterThan(0), way + ": the folder is purged");
        }
        private void Raise(string name, object[] args)
        {
            var field = typeof(RallyDirector).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, "event field " + name);
            var handler = (Delegate)field.GetValue(rally);
            Assert.That(handler, Is.Not.Null, name + " has subscribers");
            handler.DynamicInvoke(args);
        }

        // ---- the folder is emptied when the app starts (spec 6.4): a clip left by a closed or killed session does not stay ----
        [UnityTest]
        public IEnumerator AtBoot_TheClipFolderIsPurged()
        {
            yield return Boot();
            var host = new GameObject("boot purge");
            var fresh = host.AddComponent<ClipExporter>();
            var platform = new FakeClipEncoder();
            fresh.EncoderFactory = () => platform;
            fresh.Initialize(app, rally, app.GetComponent<ReplayRecorder>(), player);
            Assert.That(platform.Purges, Is.EqualTo(1), "purged when it starts");
            Assert.That(platform.Disposes, Is.EqualTo(1));
            Assert.That(platform.Begins, Is.Zero);
            UnityEngine.Object.Destroy(host);
        }

        // ---- B5: the app in the background ----
        private void Background(bool pause)
        {
            var method = typeof(ClipExporter).GetMethod(pause ? "OnApplicationPause" : "OnApplicationFocus", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(method, Is.Not.Null, "the exporter listens to the app");
            method.Invoke(exporter, new object[] { pause });
        }
        [UnityTest]
        public IEnumerator InTheBackground_AnExportIsInterrupted([Values(ClipState.Preparing, ClipState.Rendering, ClipState.Finishing)] ClipState at, [Values] bool pause)
        {
            yield return Boot();
            encoder.Stuck = true;
            Assert.That(exporter.Export(Still(1f, new Vector3(3f, 1f, 4f)), BestPointKind.LongestRally, 3, 7), Is.True);
            yield return Until(() => exporter.State == at, what: at.ToString());
            Background(pause);
            Assert.That(exporter.State, Is.EqualTo(ClipState.Failed));
            Assert.That(exporter.Error, Is.EqualTo(ClipError.Interrupted));
            Assert.That(encoder.Cancels, Is.GreaterThan(0));
        }
        [UnityTest]
        public IEnumerator InReadyAndSharing_TheBackgroundChangesNothing()
        {
            yield return Boot();
            Assert.That(exporter.Export(Still(1f, new Vector3(3f, 1f, 4f)), BestPointKind.LongestRally, 3, 7), Is.True);
            yield return Until(() => exporter.State == ClipState.Ready, what: "ready");
            Background(true); Background(false);
            Assert.That(exporter.State, Is.EqualTo(ClipState.Ready));
            Assert.That(exporter.Share(), Is.True);
            Assert.That(exporter.State, Is.EqualTo(ClipState.Sharing));
            Assert.That(sharer.Shown, Is.EqualTo(new[] { FakeClipEncoder.Fake }));
            Background(true); Background(false);
            Assert.That(exporter.State, Is.EqualTo(ClipState.Sharing));
            sharer.State = ClipShareState.Dismissed;
            yield return Until(() => exporter.State == ClipState.Ready, 30, "back to ready");
            Assert.That(exporter.Path, Is.EqualTo(FakeClipEncoder.Fake), "the file stays for a second share");
            Assert.That(encoder.Cancels, Is.Zero);
            sharer.Works = false;
            Assert.That(exporter.Share(), Is.False);
            Assert.That(exporter.State, Is.EqualTo(ClipState.Ready));
        }

        // ---- B6 ----
        [UnityTest]
        public IEnumerator AStuckEncoder_FailsAfterTenSecondsWithoutAdvancing([Values] bool finishing)
        {
            yield return Boot();
            double now = 100;
            exporter.Now = () => now;
            if (finishing) encoder.Stuck = true;
            else encoder.FreeSlots = () => 0;
            Assert.That(exporter.Export(Still(1f, new Vector3(3f, 1f, 4f)), BestPointKind.LongestRally, 3, 7), Is.True);
            var at = finishing ? ClipState.Finishing : ClipState.Rendering;
            yield return Until(() => exporter.State == at, what: at.ToString());
            for (int i = 0; i < 3; i++) yield return null;
            now += 9.5;
            for (int i = 0; i < 3; i++) yield return null;
            Assert.That(exporter.State, Is.EqualTo(at), "9.5 s is not stuck yet");
            now += 1;
            for (int i = 0; i < 3; i++) yield return null;
            Assert.That(exporter.State, Is.EqualTo(ClipState.Failed));
            Assert.That(exporter.Error, Is.EqualTo(ClipError.Other));
            Assert.That(ClipExporter.StallSeconds, Is.EqualTo(10f));
        }

        // ---- B7: orientation and composition ----
        [UnityTest]
        public IEnumerator TheFirstFrame_HasTheTinPlateOfTheLabel_AndTheLastOne_OfTheClosing()
        {
            yield return Boot();
            encoder.Keep = k => k == 0 || k == 77;
            Assert.That(exporter.Export(Still(1f, new Vector3(3f, 1f, 4f)), BestPointKind.LongestRally, 3, 7), Is.True);
            yield return Until(() => exporter.State == ClipState.Ready, what: "ready");
            var first = encoder.Kept[0];
            AssertPlateRed(first, 75, 420, "label plate");
            var mirrored = PixelAt(first, 75, H - 1 - 420);
            Assert.That(Mathf.Abs(mirrored.r - 0xA5) > 6 || Mathf.Abs(mirrored.g - 0x36) > 6 || Mathf.Abs(mirrored.b - 0x24) > 6, Is.True, "the vertical mirror is not the plate: " + mirrored);
            AssertPlateRed(encoder.Kept[77], 20, 660, "closing plate");
        }

        // ---- B8: safe zones ----
        [UnityTest]
        public IEnumerator TheLabelAndTheClosing_KeepTheSafeZones([Values(Language.Spanish, Language.English)] Language language,
            [Values(BestPointKind.HumanWon, BestPointKind.LongestRally)] BestPointKind kind)
        {
            yield return Boot();
            Loc.Current = language;
            var theme = app.GetComponent<UIDocument>().panelSettings.themeStyleSheet;
            using var overlay = ClipOverlay.Create(theme, kind, 99, 199);
            for (int i = 0; i < 5; i++) yield return null;
            Assert.That(overlay.Label, Is.Not.Null, "there is a label panel");
            var box = overlay.Label.Q("clip-label").worldBound;
            Assert.That(box.xMin, Is.GreaterThanOrEqualTo(64.5f), "left " + box);
            Assert.That(box.xMax, Is.LessThanOrEqualTo(1015.5f), "right " + box);
            Assert.That(box.yMin, Is.GreaterThanOrEqualTo(268.5f), "top " + box);
            Assert.That(box.yMax, Is.LessThanOrEqualTo(446.5f), "bottom " + box);
            Assert.That(box.height, Is.EqualTo(176f).Within(1f));
            Assert.That(box.width, Is.GreaterThan(400f), "not vacuous");
            var labels = overlay.Label.Query<Label>().ToList();
            Assert.That(labels.Select(l => l.text), Is.SupersetOf(new[] { ClipText.Title(kind), ClipText.Context(99, 199), ClipText.Plate }));
            foreach (var label in labels)
            {
                var need = label.MeasureTextSize(label.text, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined);
                Assert.That(need.x, Is.LessThanOrEqualTo(label.contentRect.width + 1.5f), "not cut: " + label.text);
                Assert.That(label.worldBound.xMax, Is.LessThanOrEqualTo(box.xMax + .5f), label.text);
            }
            var closing = overlay.Closing.Query<Label>().ToList();
            Assert.That(closing.Select(l => l.text), Is.SupersetOf(new[] { GameBrand.Wordmark, GameBrand.Handle }));
            foreach (var label in closing)
            {
                var need = label.MeasureTextSize(label.text, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined);
                var rect = label.worldBound;
                Assert.That(need.x, Is.LessThanOrEqualTo(950f), label.text);
                Assert.That(rect.center.x - need.x * .5f, Is.GreaterThanOrEqualTo(64.5f), label.text);
                Assert.That(rect.center.x + need.x * .5f, Is.LessThanOrEqualTo(1015.5f), label.text);
                Assert.That(rect.yMax, Is.LessThanOrEqualTo(1248f), label.text);
            }
        }

        // ---- B9: the ball passes in front of the label and behind the closing ----
        // A still ball whose picture in the clip falls inside the pixel window.
        private ReplayBuffer BallInWindow(Rect window, out Vector2 pixel)
        {
            // The camera stands behind the glass, so the court is mirrored on screen (AX-1): the left of the frame is the x = 6.4 wall.
            foreach (float z in new[] { 1.5f, 5f })
            for (float y = 6f; y >= .8f; y -= .1f)
                for (float x = 3.2f; x <= 6.35f; x += .05f)
                {
                    var at = new Vector3(x, y, z);
                    var clip = Still(1f, at);
                    var director = new ReplayDirector(clip, app.Config.Court, .5625f);
                    var p = Project(director.Pose(0f), at);
                    if (window.Contains(p)) { pixel = p; return clip; }
                }
            Assert.Fail("no ball position projects inside " + window);
            pixel = default;
            return null;
        }
        [UnityTest]
        public IEnumerator TheBall_IsDrawnOverTheLabel()
        {
            yield return Boot();
            var clip = BallInWindow(Rect.MinMaxRect(110, 300, 420, 430), out var at);
            encoder.Keep = k => k == 0;
            Assert.That(exporter.Export(clip, BestPointKind.LongestRally, 3, 7), Is.True);
            yield return Until(() => exporter.State == ClipState.Ready, what: "ready");
            var frame = encoder.Kept[0];
            AssertPlateRed(frame, 75, 420, "the label is there");
            var pixel = PixelAt(frame, Mathf.RoundToInt(at.x), Mathf.RoundToInt(at.y));
            Assert.That(Yellow(pixel), Is.True, "the ball over the label is yellow at " + at + ": " + pixel);
        }
        [UnityTest]
        public IEnumerator TheClosingPlate_CoversTheBall()
        {
            yield return Boot();
            var clip = BallInWindow(Rect.MinMaxRect(80, 660, 130, 840), out var at);
            encoder.Keep = k => k == 0 || k == 77;
            Assert.That(exporter.Export(clip, BestPointKind.LongestRally, 3, 7), Is.True);
            yield return Until(() => exporter.State == ClipState.Ready, what: "ready");
            int x = Mathf.RoundToInt(at.x), y = Mathf.RoundToInt(at.y);
            Assert.That(Yellow(PixelAt(encoder.Kept[0], x, y)), Is.True, "not vacuous: the ball is there before the closing " + at);
            Assert.That(Yellow(PixelAt(encoder.Kept[77], x, y)), Is.False, "covered by the closing");
        }

        // ---- B10: the ball is visible in every angle, and the trail only exists in the clip ----
        [UnityTest]
        public IEnumerator TheBall_Measures10PixelsOrMore_InEveryAngle_AndTheTrailIsOnlyInTheClip()
        {
            yield return Boot();
            var clip = Rally(9f);
            var timeline = ClipTimeline.For(clip, true);
            var director = new ReplayDirector(clip, app.Config.Court, .5625f);
            var frames = new Dictionary<int, ReplayAngle>();
            var seen = new HashSet<ReplayAngle>();
            for (int i = 0; i < director.Plan.Count; i++)
            {
                var shot = director.Plan.Shot(i);
                if (!seen.Add(shot.Angle)) continue;
                float mid = (shot.From + shot.To) * .5f;
                for (int k = 0; k < timeline.FrameCount; k++)
                    if (timeline.SourceAt(k) >= mid) { frames[k] = shot.Angle; break; }
            }
            Assert.That(seen.Count, Is.EqualTo(3), "not vacuous: all three angles");
            encoder.Keep = k => frames.ContainsKey(k);
            Assert.That(player.Play(clip), Is.True);
            yield return null;
            Assert.That(UnityEngine.Object.FindObjectsByType<LineRenderer>(FindObjectsSortMode.None).Any(l => l.name.StartsWith("Clip ")), Is.False, "the replay on screen has no clip trail");
            player.Cut(); yield return null;
            Assert.That(exporter.Export(clip, BestPointKind.HumanWon, 4, 9), Is.True);
            int longest = 0;
            for (int i = 0; i < 3000 && exporter.State != ClipState.Ready; i++)
            {
                foreach (var line in UnityEngine.Object.FindObjectsByType<LineRenderer>(FindObjectsSortMode.None).Where(l => l.name == "Clip ball trail"))
                    if (line.enabled) longest = Mathf.Max(longest, line.positionCount);
                yield return null;
            }
            Assert.That(exporter.State, Is.EqualTo(ClipState.Ready));
            Assert.That(longest, Is.GreaterThan(3), "the clip has a trail behind the ball");
            var pose = new ReplayPose();
            foreach (var pair in frames)
            {
                float source = timeline.SourceAt(pair.Key);
                clip.Sample(source, pose);
                var p = Project(director.Pose(source), pose.Ball);
                var bytes = encoder.Kept[pair.Key];
                int count = 0;
                for (int y = Mathf.Max(0, (int)p.y - 24); y < Mathf.Min(H, (int)p.y + 24); y++)
                    for (int x = Mathf.Max(0, (int)p.x - 24); x < Mathf.Min(W, (int)p.x + 24); x++)
                        if (Yellow(PixelAt(bytes, x, y))) count++;
                float diameter = 2f * Mathf.Sqrt(count / Mathf.PI);
                Assert.That(diameter, Is.GreaterThanOrEqualTo(10f), pair.Value + ": " + count + " yellow pixels at " + p);
            }
        }

        // ---- the scenery behind the clip's cameras ----
        // Rally with the ball sweeping nearly the whole width and the figures in opposite corners: the widest fields of view.
        private static ReplayBuffer Wide(float seconds)
        {
            int frames = Mathf.RoundToInt(seconds * 60f) + 1;
            var clip = new ReplayBuffer(frames + 8, 60f, 128);
            for (int k = 0; k < frames; k++)
            {
                float t = k / 60f;
                clip.Append(k == 0 ? 0f : 1f / 60f, new Vector3(3.2f + 3f * Mathf.Sin(1.3f * t), 1.2f + .5f * Mathf.Sin(3f * t), 4.1f - 3.6f * Mathf.Cos(Mathf.PI * (t - 1f))), false);
                Pose(clip);
                float sway = .3f * Mathf.Sin(2f * t);
                clip.SetRoot(0, new Vector3(1f + sway, 0f, 8.6f), Quaternion.identity);
                clip.SetRoot(1, new Vector3(5.4f - sway, 0f, 2.5f), Quaternion.identity);
                if (k % 120 == 60) clip.AddContact((int)SurfaceId.FrontWall, 12f);
                if (k == Mathf.RoundToInt((seconds - 2f) * 60f)) clip.AddHumanStroke(true, false, false);
                if (k == Mathf.RoundToInt((seconds - 1f) * 60f)) clip.AddPointEnd();
            }
            return clip;
        }

        // Magenta pixels of a whole frame (the void, when the game camera clears to magenta) and their bounding box, rows from the top.
        private static int VoidPixels(byte[] bgra, out RectInt box)
        {
            int count = 0, x0 = W, y0 = H, x1 = -1, y1 = -1;
            for (int y = 0, i = 0; y < H; y++)
                for (int x = 0; x < W; x++, i += 4)
                {
                    if (bgra[i] < 200 || bgra[i + 1] > 60 || bgra[i + 2] < 200) continue;
                    count++;
                    if (x < x0) x0 = x;
                    if (x > x1) x1 = x;
                    if (y < y0) y0 = y;
                    y1 = y;
                }
            box = count == 0 ? default : new RectInt(x0, y0, x1 - x0, y1 - y0);
            return count;
        }

        [UnityTest]
        public IEnumerator NoFrameShowsTheVoidBehindTheScenery([Values] CourtThemeId theme)
        {
            yield return Boot();
            UnityEngine.Object.FindFirstObjectByType<CourtView>().Build(app.Config.Court, theme);
            yield return null;
            var game = UnityEngine.Camera.main;
            Assert.That(game.clearFlags, Is.EqualTo(CameraClearFlags.SolidColor), "not vacuous: the void is the clear colour");
            game.backgroundColor = Color.magenta;
            var clip = Wide(9f);
            var timeline = ClipTimeline.For(clip, true);
            var director = new ReplayDirector(clip, app.Config.Court, .5625f);
            var frames = new SortedDictionary<int, ReplayAngle>();
            void Watch(int k) { if (timeline.ClosingAt(k) == 0f) frames[k] = director.AngleAt(timeline.SourceAt(k)); }
            for (int k = 0; k < timeline.FrameCount; k += 24) Watch(k);
            for (int i = 0; i < director.Plan.Count; i++)
            {
                var shot = director.Plan.Shot(i);
                float mid = (shot.From + shot.To) * .5f;
                for (int k = 0; k < timeline.FrameCount; k++)
                    if (timeline.SourceAt(k) >= mid) { Watch(k); break; }
            }
            Assert.That(frames.Values.Distinct().Count(), Is.EqualTo(3), "not vacuous: all three angles");
            encoder.Keep = k => frames.ContainsKey(k);
            Assert.That(exporter.Export(clip, BestPointKind.HumanWon, 4, 9), Is.True);
            yield return Until(() => exporter.State == ClipState.Ready, what: "ready");

            var worst = new SortedDictionary<ReplayAngle, (int count, int frame, RectInt box)>();
            foreach (var pair in frames)
            {
                int count = VoidPixels(encoder.Kept[pair.Key], out var box);
                if (!worst.TryGetValue(pair.Value, out var found) || count > found.count) worst[pair.Value] = (count, pair.Key, box);
            }
            var report = worst.Select(w => w.Key + ": frame " + w.Value.frame + ", " + w.Value.count + " void pixels (" + (100f * w.Value.count / (W * H)).ToString("0.00") + " %)" +
                (w.Value.count == 0 ? "" : ", x " + w.Value.box.xMin + ".." + w.Value.box.xMax + ", y " + w.Value.box.yMin + ".." + w.Value.box.yMax));
            Assert.That(worst.Values.Sum(w => w.count), Is.Zero, theme + "\n" + string.Join("\n", report));
        }

        private const string Backdrop = "Clip backdrop";
        private static void AssertBackdrop(int expected, string why)
        {
            int objects = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Count(t => t.name == Backdrop);
            Assert.That(objects, Is.EqualTo(expected), why + ": objects");
            Assert.That(Resources.FindObjectsOfTypeAll<Mesh>().Count(m => m.name == Backdrop), Is.EqualTo(expected), why + ": meshes");
        }

        [UnityTest]
        public IEnumerator TheBackdrop_IsOnlyThereWhileDrawing()
        {
            yield return Boot();
            var court = UnityEngine.Object.FindFirstObjectByType<CourtView>();
            AssertBackdrop(0, "before the export");
            encoder.FreeSlots = () => 0;
            Assert.That(exporter.Export(Still(1f, new Vector3(3f, 1f, 4f)), BestPointKind.LongestRally, 3, 7), Is.True);
            yield return Until(() => exporter.State == ClipState.Rendering, what: "rendering");
            yield return null;
            AssertBackdrop(1, "while rendering");
            Assert.That(court.GetComponentsInChildren<MeshRenderer>(true).Length, Is.EqualTo(2), "the court keeps its two renderers");
            encoder.FreeSlots = () => 4;
            yield return Until(() => exporter.State == ClipState.Ready, what: "ready");
            for (int i = 0; i < 4; i++) yield return null;
            AssertBackdrop(0, "ready");

            Assert.That(exporter.Export(Still(1f, new Vector3(3f, 1f, 4f)), BestPointKind.LongestRally, 3, 7), Is.True);
            // The double keeps the first export's frames until Begin.
            yield return Until(() => exporter.State == ClipState.Rendering && encoder.Frames.Count > 2, what: "frames");
            AssertBackdrop(1, "while rendering again");
            exporter.Cancel();
            for (int i = 0; i < 4; i++) yield return null;
            AssertBackdrop(0, "cancelled");
        }
    }
}

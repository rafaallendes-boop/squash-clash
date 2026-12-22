using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using SquashClash.Core.Court;
using SquashClash.Core.Localization;
using SquashClash.Core.Players;
using SquashClash.Core.Rally;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Players;
using SquashClash.Runtime.Rally;
using SquashClash.Runtime.Visual;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace SquashClash.Capture
{
    // RAL-212 (spec 2026-12-21-best-point-vertical-share, section 7, captures): the pill with «Compartir video», the export layer (Creating and Ready) at
    // SE and 16 Pro in both languages, and frames of the 1080x1920 clip itself (the bytes the encoder receives, with a double in place of the iOS encoder)
    // in the four courts, each with a copy that draws the safe zones of section 4.3. The match is played by the autopilot until a game point and then left
    // to end without it, so the card also offers «Compartir». Not a regression test:
    // scripts/capture.sh clip-share <dir> SquashClash.Capture.ZDeviceCapture.ClipLooks   (writes <dir>/clip-share/*.png)
    public sealed partial class ZDeviceCapture
    {
        private sealed class CaptureEncoder : IClipEncoder
        {
            public int Frames, FailAt = -1, StopAt = int.MaxValue;
            public readonly Dictionary<int, byte[]> Kept = new Dictionary<int, byte[]>();
            public Predicate<int> Keep = k => false;
            public bool Begin(ClipFormat format) { Frames = 0; Kept.Clear(); State = ClipEncoderState.Writing; Error = ClipError.None; return true; }
            public int Free => Frames < StopAt ? 4 : 0;
            public bool Append(byte[] bgra, int frame)
            {
                if (frame != Frames) return false;
                if (frame == FailAt) { State = ClipEncoderState.Failed; Error = ClipError.DiskFull; return false; }
                if (Keep(frame)) Kept[frame] = (byte[])bgra.Clone();
                Frames++;
                return true;
            }
            public void Finish() => State = ClipEncoderState.Done;
            public void Cancel() => State = ClipEncoderState.Cancelled;
            public void Purge() { }
            public ClipEncoderState State { get; private set; }
            public ClipError Error { get; private set; }
            public string Path => "/capture/squash-titans.mp4";
            public void Dispose() { }
        }

        private static Action clipLooksRestore;
        [TearDown]
        public void RestoreClipLooks()
        {
            var restore = clipLooksRestore; clipLooksRestore = null;
            restore?.Invoke();
        }

        [UnityTest, Timeout(2400000)]
        public IEnumerator ClipLooks()
        {
            string baseDir = Environment.GetEnvironmentVariable("SQUASH_CAPTURE_DIR") ?? Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Logs", "art");
            directory = Path.Combine(baseDir, Environment.GetEnvironmentVariable("SQUASH_CAPTURE_SET") ?? "clip-share");
            Directory.CreateDirectory(directory);
            written.Clear();
            var keys = new List<string>(FirstMatchHints.AllKeys()) {
                FirstRunFlow.TutorialSeenKey, FirstRunFlow.LevelKey, FirstRunFlow.RivalMatchesKey, FirstRunFlow.ReceivingPracticeSeenKey,
                LanguageSettings.Key, "sc.firstRun.guidedRally", MatchSetup.Key
            };
            var previous = keys.ConvertAll(key => PlayerPrefs.HasKey(key) ? (int?)PlayerPrefs.GetInt(key) : null);
            var textKeys = new[] { PlayerSelection.PublicPreferenceKey, CareerProgress.Key, CourtChoice.Key };
            var previousText = Array.ConvertAll(textKeys, key => PlayerPrefs.HasKey(key) ? PlayerPrefs.GetString(key) : null);
            var oldVs = VsPlate.Now; var oldLanguage = Loc.Current; bool records = PersonalRecords.Enabled; float oldDelta = Time.captureDeltaTime;
            bool oldGreeting = RacketGreetingPose.Enabled, oldRecorder = ReplayRecorder.Enabled, oldPilot = ReplayRecorder.IncludeAutopilot;
            var oldNow = ReplayRecorder.Now;
            clipLooksRestore = () =>
            {
                setupOn = false;
                Time.captureDeltaTime = oldDelta;
                FirstRunFlow.ResetOpenAtBoot(); SafeAreaLayout.StopSimulating();
                Loc.Current = oldLanguage; VsPlate.Now = oldVs; PersonalRecords.Enabled = records;
                RacketGreetingPose.Enabled = oldGreeting; ReplayRecorder.Enabled = oldRecorder; ReplayRecorder.IncludeAutopilot = oldPilot; ReplayRecorder.Now = oldNow;
                for (int i = 0; i < keys.Count; i++) { if (previous[i].HasValue) PlayerPrefs.SetInt(keys[i], previous[i].Value); else PlayerPrefs.DeleteKey(keys[i]); }
                for (int i = 0; i < textKeys.Length; i++) { if (previousText[i] == null) PlayerPrefs.DeleteKey(textKeys[i]); else PlayerPrefs.SetString(textKeys[i], previousText[i]); }
                PlayerPrefs.Save();
            };
            PersonalRecords.Enabled = false;
            try
            {
                Time.captureDeltaTime = 1f / 60f;
                // The screens, on two phones.
                foreach (var each in new[] { new Phone("se-375x667", 750, 1334, 0, 0, 1, false), new Phone("16pro-402x874", 1206, 2622, 186, 102, 1, true) })
                {
                    phone = each; index = 0;
                    ClipPrefs(keys, CourtThemeId.Show);
                    yield return PlayToResult();
                    var exporter = app.GetComponent<ClipExporter>();
                    var encoder = new CaptureEncoder();
                    exporter.EncoderFactory = () => encoder; exporter.Now = () => 0; exporter.Sharer = null;
                    Assert.That(root.Q<Button>("match-result-share")?.parent, Is.Not.Null, "the card offers «Compartir»");
                    foreach (var language in new[] { Language.Spanish, Language.English })
                    {
                        string tag = language == Language.Spanish ? "es" : "en";
                        Loc.Current = language;
                        Relabel(language);
                        exporter.Discard(); encoder.FailAt = -1; encoder.StopAt = int.MaxValue;
                        yield return Frames(4);
                        yield return Shoot("pill-" + tag);
                        // «Puntos por lado» under the pill and the disk-full notice.
                        encoder.FailAt = 3;
                        Click("match-result-clip");
                        yield return Until(() => exporter.State == ClipState.Failed);
                        var sides = root.Q("match-result-sides");
                        var parts = SidePointTally.Parts(6, 5, language);
                        string[] names = { "label", "forehand", "separator", "backhand" };
                        for (int i = 0; i < 4; i++) root.Q<Label>("match-result-sides-" + names[i]).text = parts[i];
                        sides.style.display = DisplayStyle.Flex;
                        yield return Frames(4);
                        yield return Shoot("pill-notice-" + tag);
                        // Creating, at about 45 %.
                        var tally = app.GetComponent<ReplayRecorder>().Tally;
                        var timeline = ClipTimeline.For(app.GetComponent<ReplayRecorder>().Best, tally.Kind == BestPointKind.HumanWon);
                        encoder.FailAt = -1; encoder.StopAt = Mathf.RoundToInt(timeline.FrameCount * .45f);
                        Click("match-result-clip");
                        yield return Until(() => encoder.Frames >= encoder.StopAt);
                        yield return Frames(4);
                        yield return Shoot("creating-" + tag);
                        encoder.StopAt = int.MaxValue;
                        yield return Until(() => exporter.State == ClipState.Ready);
                        yield return Frames(4);
                        yield return Shoot("ready-" + tag);
                        Click("match-clip-back");
                        yield return Frames(2);
                    }
                    exporter.Discard();
                    yield return Shutdown();
                }
                // The clip itself, 1080x1920, in the four courts: a frame of each camera angle and the closing.
                foreach (var theme in new[] { CourtThemeId.Barrio, CourtThemeId.Cobre, CourtThemeId.Noche, CourtThemeId.Show })
                {
                    phone = new Phone("se-375x667", 750, 1334, 0, 0, 1, false); index = 0;
                    ClipPrefs(keys, theme);
                    yield return PlayToResult();
                    var exporter = app.GetComponent<ClipExporter>();
                    var encoder = new CaptureEncoder();
                    exporter.EncoderFactory = () => encoder; exporter.Now = () => 0;
                    var best = app.GetComponent<ReplayRecorder>().Best;
                    var tally = app.GetComponent<ReplayRecorder>().Tally;
                    foreach (var language in new[] { Language.Spanish, Language.English })
                    {
                        Loc.Current = language;
                        var kind = language == Language.Spanish ? BestPointKind.HumanWon : BestPointKind.LongestRally;
                        var timeline = ClipTimeline.For(best, kind == BestPointKind.HumanWon);
                        var director = new ReplayDirector(best, app.Config.Court, 9f / 16f);
                        var frames = new Dictionary<int, string> { { timeline.FrameCount - 1, "closing" } };
                        var seen = new HashSet<ReplayAngle>();
                        for (int i = 0; i < director.Plan.Count; i++)
                        {
                            var shot = director.Plan.Shot(i);
                            float middle = (shot.From + shot.To) * .5f;
                            if (middle < timeline.From || !seen.Add(shot.Angle)) continue;
                            for (int k = 0; k < timeline.FrameCount; k++)
                                if (timeline.SourceAt(k) >= middle) { frames[k] = shot.Angle.ToString().ToLowerInvariant(); break; }
                        }
                        Debug.Log("[SquashClash] clip-share " + theme + " " + language + ": " + timeline.FrameCount + " frames, angles " + string.Join(", ", seen));
                        encoder.Keep = k => frames.ContainsKey(k);
                        Assert.That(exporter.Export(best, kind, tally.PointNumber, tally.Shots), Is.True, "export");
                        yield return Until(() => exporter.State == ClipState.Ready);
                        foreach (var pair in frames)
                        {
                            string name = "clip-" + CourtThemes.Key(theme) + "-" + (language == Language.Spanish ? "es" : "en") + "-" + pair.Value;
                            SaveFrame(encoder.Kept[pair.Key], name, false);
                            SaveFrame(encoder.Kept[pair.Key], name + "-guides", true);
                        }
                        exporter.Discard();
                        yield return null;
                    }
                    yield return Shutdown();
                }
                foreach (string file in written) Assert.That(new FileInfo(file).Length, Is.GreaterThan(2000), file);
                Debug.Log("[SquashClash] clip-share files=" + written.Count + " dir=" + directory);
            }
            finally { RestoreClipLooks(); }
        }

        private void ClipPrefs(List<string> keys, CourtThemeId theme)
        {
            Loc.Current = Language.Spanish;
            foreach (string key in keys) PlayerPrefs.DeleteKey(key);
            PlayerPrefs.SetInt(FirstRunFlow.TutorialSeenKey, 1); GuidedRallyProgress.Skip(null);
            PlayerPrefs.SetString(PlayerSelection.PublicPreferenceKey, PlayerCatalog.ReferenceId);
            CareerProgress.Save(new CareerLadder()); CourtChoice.Set(theme);
        }

        private IEnumerator Until(Func<bool> done)
        {
            for (int i = 0; i < 4000 && !done(); i++) yield return null;
            Assert.That(done(), Is.True, "timed out");
        }

        // What «Ajustes» does when the language changes: the texts already on screen that are entries of the table are relabeled.
        private void Relabel(Language to)
        {
            var from = to == Language.English ? Language.Spanish : Language.English;
            foreach (var text in root.Query<TextElement>().ToList())
                if (Loc.TryTranslate(text.text, from, to, out var translated)) text.text = translated;
        }

        private IEnumerator PlayToResult()
        {
            double vs = 0; VsPlate.Now = () => vs;
            RacketGreetingPose.Enabled = false; ReplayRecorder.Enabled = true; ReplayRecorder.IncludeAutopilot = true;
            setupOn = false; yield return Boot();
            Loc.Current = Language.Spanish;
            var recorder = app.GetComponent<ReplayRecorder>();
            rally.Autopilot = true; rally.AutopilotTimingSigmaMs = 30; rally.Seed = 9;
            Click("menu-play"); vs += RallyText.VsInSeconds + .01; hud.CloseVsPlateByTouch(root.worldBound.center);
            var seen = typeof(RallyHud).GetField("autopilotSeen", BindingFlags.NonPublic | BindingFlags.Instance);
            int perFrame = Mathf.Max(1, Mathf.RoundToInt(1f / 60f / (float)StepReal));
            for (int i = 0; i < 40000 && rally.Phase != RallyPhase.MatchOver; i++)
            {
                Step(perFrame); yield return null;
                var match = rally.Match;
                // At a game point the Demo goes off: the match counts, the card offers «Compartir» and the recorder keeps what it had.
                if (rally.Autopilot && rally.Phase == RallyPhase.PointOver && Mathf.Max(match.Human, match.Rival) >= match.Target - 1)
                {
                    rally.Autopilot = false;
                    seen.SetValue(hud, false);
                }
            }
            Assert.That(rally.Phase, Is.EqualTo(RallyPhase.MatchOver), "the match ends");
            for (int i = 0; i < 300 && recorder.Recording; i++) { Step(1); yield return null; }
            Assert.That(recorder.Best, Is.Not.Null, "the recorder kept a best point");
            hud.Tick(RallyHud.ResultInSeconds);
            yield return Frames(6);
            Debug.Log("[SquashClash] clip-share best point: " + recorder.Tally.Kind + " point " + recorder.Tally.PointNumber + ", " + recorder.Tally.Shots + " shots, " + recorder.Best.Duration + " s");
        }

        // BGRA, row 0 at the top (what the encoder receives). The guides are the zones other apps cover: 14 % at the top, 35 % at the bottom, 6 % at the sides.
        private void SaveFrame(byte[] bgra, string name, bool guides)
        {
            const int w = ClipFormat.Width, h = ClipFormat.Height;
            var pixels = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int i = (y * w + x) * 4;
                    var colour = new Color32(bgra[i + 2], bgra[i + 1], bgra[i], 255);
                    if (guides && (y == 269 || y == 270 || y == 1248 || y == 1249 || x == 65 || x == 66 || x == w - 66 || x == w - 67))
                        colour = new Color32(0, 230, 255, 255);
                    pixels[(h - 1 - y) * w + x] = colour;
                }
            var image = new Texture2D(w, h, TextureFormat.RGB24, false);
            image.SetPixels32(pixels); image.Apply();
            string path = Path.Combine(directory, name + ".png");
            File.WriteAllBytes(path, image.EncodeToPNG()); UnityEngine.Object.Destroy(image); written.Add(path);
        }
    }
}

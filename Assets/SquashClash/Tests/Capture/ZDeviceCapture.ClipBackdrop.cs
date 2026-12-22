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
using SquashClash.Runtime.Court;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Players;
using SquashClash.Runtime.Rally;
using SquashClash.Runtime.Visual;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace SquashClash.Capture
{
    // RAL-212, the scenery behind the clip. Not a regression test.
    public sealed partial class ZDeviceCapture
    {
        // The scenery around the panorama (ClipBackdrop): one match, then the same clips in the four courts without it («before») and with it («after»).
        // The match's best point, and a wide synthetic point at a late court-level frame.
        // scripts/capture.sh clip-backdrop <dir> SquashClash.Capture.ZDeviceCapture.ClipBackdropLooks   (writes <dir>/clip-backdrop/*.png)
        [UnityTest, Timeout(1800000)]
        public IEnumerator ClipBackdropLooks()
        {
            var keys = OpenClipSet("clip-backdrop");
            PersonalRecords.Enabled = false;
            try
            {
                Time.captureDeltaTime = 1f / 60f;
                phone = new Phone("se-375x667", 750, 1334, 0, 0, 1, false); index = 0;
                ClipPrefs(keys, CourtThemeId.Barrio);
                yield return PlayToResult(Language.Spanish);
                var exporter = app.GetComponent<ClipExporter>();
                var encoder = new CaptureEncoder();
                exporter.EncoderFactory = () => encoder; exporter.Now = () => 0;
                var best = app.GetComponent<ReplayRecorder>().Best;
                var tally = app.GetComponent<ReplayRecorder>().Tally;
                var timeline = ClipTimeline.For(best, true);
                var frames = AngleFrames(best, timeline, new HashSet<ReplayAngle>());

                // The wide point wears the figures the recorder saw.
                var figures = new ReplayPose();
                best.Sample(best.Duration * .5f, figures);
                var wide = Wide(9f, figures);
                var wideTimeline = ClipTimeline.For(wide, true);
                var director = new ReplayDirector(wide, app.Config.Court, 9f / 16f);
                int late = Mathf.Min(312, wideTimeline.FrameCount - 1);
                while (late > 0 && (wideTimeline.ClosingAt(late) > 0f || director.AngleAt(wideTimeline.SourceAt(late)) != ReplayAngle.CourtLevel)) late--;
                Assert.That(director.AngleAt(wideTimeline.SourceAt(late)), Is.EqualTo(ReplayAngle.CourtLevel), "a court-level frame");
                var wideFrames = new Dictionary<int, string> { { late, ReplayAngle.CourtLevel.ToString().ToLowerInvariant() } };

                foreach (var theme in new[] { CourtThemeId.Barrio, CourtThemeId.Cobre, CourtThemeId.Noche, CourtThemeId.Show })
                {
                    UnityEngine.Object.FindFirstObjectByType<CourtView>().Build(app.Config.Court, theme);
                    yield return null;
                    foreach (bool before in new[] { true, false })
                    {
                        string pass = before ? "before" : "after";
                        yield return ExportFrames(exporter, encoder, best, tally.PointNumber, tally.Shots, frames, "clip-" + CourtThemes.Key(theme), pass, before);
                        yield return ExportFrames(exporter, encoder, wide, tally.PointNumber, tally.Shots, wideFrames, "wide-" + CourtThemes.Key(theme), pass, before);
                    }
                }
                yield return Shutdown();
                foreach (string file in written) Assert.That(new FileInfo(file).Length, Is.GreaterThan(2000), file);
                Debug.Log("[SquashClash] clip-backdrop files=" + written.Count + " dir=" + directory);
            }
            finally { RestoreClipLooks(); }
        }

        // One export, saving its kept frames as <prefix>-<frame>-<pass>. Without the backdrop, it is switched off as soon as the exporter draws.
        private IEnumerator ExportFrames(ClipExporter exporter, CaptureEncoder encoder, ReplayBuffer clip, int point, int shots,
            Dictionary<int, string> frames, string prefix, string pass, bool withoutBackdrop)
        {
            encoder.Keep = k => frames.ContainsKey(k);
            Assert.That(exporter.Export(clip, BestPointKind.HumanWon, point, shots), Is.True, "export");
            for (int i = 0; i < 4000 && exporter.State != ClipState.Ready; i++)
            {
                if (withoutBackdrop && exporter.State == ClipState.Rendering)
                {
                    var backdrop = GameObject.Find("Clip backdrop");
                    if (backdrop != null) backdrop.SetActive(false);
                }
                yield return null;
            }
            Assert.That(exporter.State, Is.EqualTo(ClipState.Ready), prefix + " " + pass);
            foreach (var pair in frames) SaveFrame(encoder.Kept[pair.Key], prefix + "-" + pair.Value + "-" + pass, false);
            exporter.Discard();
            yield return null;
        }

        // ZClipExportTests' wide point: the ball sweeping nearly the whole width and the figures in opposite corners.
        private static ReplayBuffer Wide(float seconds, ReplayPose figures)
        {
            int count = Mathf.RoundToInt(seconds * 60f) + 1;
            var clip = new ReplayBuffer(count + 8, 60f, 128);
            for (int k = 0; k < count; k++)
            {
                float t = k / 60f;
                clip.Append(k == 0 ? 0f : 1f / 60f, new Vector3(3.2f + 3f * Mathf.Sin(1.3f * t), 1.2f + .5f * Mathf.Sin(3f * t), 4.1f - 3.6f * Mathf.Cos(Mathf.PI * (t - 1f))), false);
                float sway = .3f * Mathf.Sin(2f * t);
                clip.SetRoot(0, new Vector3(1f + sway, 0f, 8.6f), figures.RootRot[0]);
                clip.SetRoot(1, new Vector3(5.4f - sway, 0f, 2.5f), figures.RootRot[1]);
                for (int f = 0; f < ReplayBuffer.Figures; f++)
                {
                    for (int p = 0; p < ReplayBuffer.Parts; p++)
                    {
                        int i = f * ReplayBuffer.Parts + p;
                        clip.SetPart(f, p, figures.PartPos[i], figures.PartRot[i], figures.PartScale[i]);
                    }
                    clip.SetTrail(f, false, 0f);
                }
                if (k % 120 == 60) clip.AddContact((int)SurfaceId.FrontWall, 12f);
                if (k == Mathf.RoundToInt((seconds - 2f) * 60f)) clip.AddHumanStroke(true, false, false);
                if (k == Mathf.RoundToInt((seconds - 1f) * 60f)) clip.AddPointEnd();
            }
            return clip;
        }

        // As ClipLooks does (it is left as it was): the output folder, and the preferences and statics a capture changes, given back by RestoreClipLooks. Returns the preference keys ClipPrefs clears.
        private List<string> OpenClipSet(string defaultSet)
        {
            string baseDir = Environment.GetEnvironmentVariable("SQUASH_CAPTURE_DIR") ?? Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Logs", "art");
            directory = Path.Combine(baseDir, Environment.GetEnvironmentVariable("SQUASH_CAPTURE_SET") ?? defaultSet);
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
            return keys;
        }

        // The middle of the first shot of each angle from timeline.From on, and the closing.
        private Dictionary<int, string> AngleFrames(ReplayBuffer best, ClipTimeline timeline, HashSet<ReplayAngle> seen)
        {
            var director = new ReplayDirector(best, app.Config.Court, 9f / 16f);
            var frames = new Dictionary<int, string> { { timeline.FrameCount - 1, "closing" } };
            for (int i = 0; i < director.Plan.Count; i++)
            {
                var shot = director.Plan.Shot(i);
                float middle = (shot.From + shot.To) * .5f;
                if (middle < timeline.From || !seen.Add(shot.Angle)) continue;
                for (int k = 0; k < timeline.FrameCount; k++)
                    if (timeline.SourceAt(k) >= middle) { frames[k] = shot.Angle.ToString().ToLowerInvariant(); break; }
            }
            return frames;
        }
    }
}

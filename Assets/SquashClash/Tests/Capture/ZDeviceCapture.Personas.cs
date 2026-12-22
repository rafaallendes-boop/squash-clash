using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using SquashClash.Core.Court;
using SquashClash.Core.Localization;
using SquashClash.Core.Rally;
using SquashClash.Core.Simulation;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Rally;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
#if UNITY_EDITOR
using SquashClash.Core.Players;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Players;
using UnityEditor.Media;
#endif
using PlayerId = SquashClash.Core.Rally.PlayerId;
namespace SquashClash.Capture
{
    // Boss notices (spec 2026-12-22-jefes-personalidad, §4.3): the four kinds of note in the pause between points and the two result-card
    // lines, at 375x667 (SE) and 402x874 (16 Pro), in Spanish and English; and a short Spanish clip of stage 4 in real play.
    // Run: scripts/capture.sh <set> <dir> ZDeviceCapture.PersonaShots (stills) and ZDeviceCapture.PersonaClip (mp4).
    public sealed partial class ZDeviceCapture
    {
#if UNITY_EDITOR
        private static readonly Phone[] PersonaPhones =
        {
            new Phone("se-375x667", 750, 1334, 0, 0, 1, false),
            new Phone("pro-402x874", 1206, 2622, 186, 102, 2, true)
        };

        [UnityTest]
        public IEnumerator PersonaShots()
        {
            Application.targetFrameRate = 60;
            PersonaDirectory();
            written.Clear();
            var restore = PersonaPreferences();
            SceneManager.sceneLoaded += SelectCareerLanguage;
            try
            {
                foreach (var each in PersonaPhones)
                foreach (var language in new[] { Language.Spanish, Language.English })
                {
                    phone = each; careerLanguage = language; index = 0;
                    string tag = language == Language.English ? "en" : "es";

                    // 1. Santi's run, in the rival's serve pause.
                    yield return PersonaStage(4);
                    yield return PersonaPoint(PlayerId.Rival, false);
                    PersonaResume();
                    yield return PersonaPoint(PlayerId.Rival, false);
                    Assert.That(rally.RivalServePause, Is.True);
                    yield return PersonaNoteShot(tag + "-santi-run", "persona.santi.hot", "Santi Tongoy");
                    yield return Shutdown();

                    // 2. Nate reads the player, with the player's serve guide showing.
                    yield return PersonaStage(12);
                    var brain = (RivalAi)typeof(RallyDirector).GetField("rivalBrain", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(rally);
                    brain.OpponentRead = 1;
                    yield return PersonaPoint(PlayerId.Human, false);
                    Assert.That(rally.HumanServePause, Is.True);
                    yield return PersonaNoteShot(tag + "-nate-reading", "persona.nate.reading", "Nate Holloway");
                    yield return Shutdown();

                    // 3. Lucho's change of plan, in the pause between the first two games.
                    yield return PersonaStage(16);
                    for (int i = 0; i < 6; i++) { yield return PersonaPoint(PlayerId.Rival, false, 0); PersonaResume(); }
                    yield return PersonaPoint(PlayerId.Rival, false);
                    Assert.That(rally.Match.RivalGames, Is.EqualTo(1));
                    yield return PersonaNoteShot(tag + "-lucho-plan", "persona.lucho.attacking", "Lucho Paredes");
                    yield return Shutdown();

                    // 4. The weak spot.
                    yield return PersonaStage(4);
                    yield return PersonaPoint(PlayerId.Human, true);
                    yield return PersonaNoteShot(tag + "-weak-spot", "persona.weak.deep", "Santi Tongoy");
                    yield return Shutdown();

                    // 5. A win with enough deep points.
                    yield return PersonaStage(4);
                    yield return PersonaFinish(PlayerId.Human, 4);
                    PersonaResultLine(Loc.Format("persona.result.deep", 4));
                    yield return Shoot(tag + "-result-win");
                    yield return Shutdown();

                    // 6. A loss, with the stage's advice.
                    yield return PersonaStage(4);
                    yield return PersonaFinish(PlayerId.Rival, 0);
                    PersonaResultLine(Loc.Format("persona.result.rematch", CareerLadder.Stages[3].Scout));
                    yield return Shoot(tag + "-result-loss");
                    yield return Shutdown();
                }
            }
            finally
            {
                SceneManager.sceneLoaded -= SelectCareerLanguage;
                restore();
            }
            Assert.That(written.Count, Is.EqualTo(PersonaPhones.Length * 2 * 6));
            foreach (var path in written) Assert.That(new FileInfo(path).Length, Is.GreaterThan(2000), path);
            Debug.Log("[SquashClash] persona capture files=" + written.Count + " dir=" + directory);
        }

        // Stage 4 in real play, no autopilot and no crafted points: the player leaves Santi's balls alone until his run is announced, then
        // releases every stroke on time. The seed is the fresh save's match counter, so the run is the same every time.
        [UnityTest]
        public IEnumerator PersonaClip()
        {
            Application.targetFrameRate = 60;
            PersonaDirectory();
            var restore = PersonaPreferences();
            const int fps = 30, width = 804, height = 1748, frames = 14 * fps;
            string path = Path.Combine(directory, "personas-stage4-es.mp4");
            float delta = Time.captureDeltaTime;
            var pixels = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var small = RenderTexture.GetTemporary(width, height);
            SceneManager.sceneLoaded += SelectCareerLanguage;
            try
            {
                phone = PersonaPhones[1]; careerLanguage = Language.Spanish;
                yield return PersonaStage(4);
                Assert.That(rally.Autopilot, Is.False);
                // Up to Santi's first point, off camera.
                Assert.That(Until(() => rally.Phase == RallyPhase.PointOver && rally.RivalPoints > 0, 120), Is.True, "Santi scores");
                root.Q("dev-bar")?.RemoveFromHierarchy();
                foreach (var id in new[] { "dev-toggle", "dev-panel", "shot-overlay" })
                {
                    var overlay = root.Q(id);
                    if (overlay != null) { overlay.style.display = DisplayStyle.None; overlay.style.opacity = 0; }
                }
                foreach (var id in new[] { "capture-island", "capture-home" }) root.Q(id)?.BringToFront();
                Time.captureDeltaTime = 1f / fps;
                bool announced = false;
                string run = PersonaNotice.Text("persona.santi.hot", "Santi Tongoy");
                var video = new VideoTrackAttributes { width = width, height = height, frameRate = new MediaRational(fps), includeAlpha = false };
                using (var writer = new MediaEncoder(path, video))
                {
                    double clock = app.Host.ObservedRealTime;
                    for (int frame = 0; frame < frames; frame++)
                    {
                        clock += 1d / fps;
                        while (app.Host.ObservedRealTime + StepReal <= clock)
                        {
                            if (announced) PersonaStroke(clock);
                            Step(1);
                        }
                        DrawCue();
                        yield return null;
                        announced |= PersonaNoteText() == run;
                        var previous = RenderTexture.active;
                        Graphics.Blit(target, small);
                        RenderTexture.active = small;
                        pixels.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                        RenderTexture.active = previous;
                        Assert.That(writer.AddFrame(pixels), Is.True);
                    }
                }
                Assert.That(announced, Is.True, "the clip shows Santi's run note");
                yield return Shutdown();
            }
            finally
            {
                SceneManager.sceneLoaded -= SelectCareerLanguage;
                Time.captureDeltaTime = delta;
                RenderTexture.ReleaseTemporary(small);
                UnityEngine.Object.Destroy(pixels);
                restore();
            }
            Assert.That(new FileInfo(path).Length, Is.GreaterThan(100000), path);
            Debug.Log("[SquashClash] persona clip " + path);
        }

        // A stroke released at its ideal instant, once that instant falls within the frame being drawn.
        private void PersonaStroke(double frameEnd)
        {
            if (rally.Phase != RallyPhase.HumanReception || controller.AttemptConsumed || controller.VolleyShown) return;
            var plan = controller.Plan;
            if (!plan.Exists || plan.TStarStep < 0 || !app.Host.ClockMap.TrySimToReal(plan.TStarStep, 0, out double at)) return;
            if (at >= app.Host.ObservedRealTime && at <= frameEnd) Release(at);
        }

        private void PersonaDirectory()
        {
            string set = Environment.GetEnvironmentVariable("SQUASH_CAPTURE_SET");
            if (string.IsNullOrEmpty(set)) set = "personas";
            string dir = Environment.GetEnvironmentVariable("SQUASH_CAPTURE_DIR");
            if (string.IsNullOrEmpty(dir)) dir = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Logs", "capture");
            directory = Path.Combine(dir, set);
            Directory.CreateDirectory(directory);
        }

        // Saves every preference a stage match may touch, leaves a returning player who has seen the hints, and returns what puts it all back.
        private Action PersonaPreferences()
        {
            var strings = new[] { CareerProgress.Key, CourtChoice.Key, PlayerSelection.PublicPreferenceKey, "sc.review.progress" }
                .ToDictionary(k => k, k => PlayerPrefs.HasKey(k) ? PlayerPrefs.GetString(k) : null);
            float? fastest = PlayerPrefs.HasKey(PersonalRecords.FastestWinKey) ? PlayerPrefs.GetFloat(PersonalRecords.FastestWinKey) : (float?)null;
            var integers = FirstMatchHints.AllKeys().Concat(PersonalRecords.AllKeys().Where(k => k != PersonalRecords.FastestWinKey))
                .Concat(new[] { FirstRunFlow.TutorialSeenKey, FirstRunFlow.LevelKey, FirstRunFlow.RivalMatchesKey, FirstRunFlow.ReceivingPracticeSeenKey,
                    "sc.firstRun.guidedRally", MatchSetup.Key, "sc.firstRun.sound", "sc.music", "sc.hand", "sc.hints.stamina", AssistKey, AssistWinsKey })
                .Distinct().ToDictionary(k => k, k => PlayerPrefs.HasKey(k) ? (int?)PlayerPrefs.GetInt(k) : null);
            var language = Loc.Current;
            bool records = PersonalRecords.Enabled;
            PersonalRecords.Enabled = false;
            foreach (var key in integers.Keys) PlayerPrefs.DeleteKey(key);
            PlayerPrefs.DeleteKey("sc.review.progress");
            PlayerPrefs.SetString(PlayerSelection.PublicPreferenceKey, PlayerCatalog.ReferenceId);
            PlayerPrefs.SetInt(FirstRunFlow.TutorialSeenKey, 1);
            PlayerPrefs.SetInt(FirstMatchHints.WindowKey, 8);
            PlayerPrefs.SetInt("sc.hints.stamina", 2);
            GuidedRallyProgress.Complete(null);
            return () =>
            {
                FirstRunFlow.ResetOpenAtBoot();
                SafeAreaLayout.StopSimulating();
                Loc.Current = language;
                PersonalRecords.Enabled = records;
                foreach (var pair in strings)
                    if (pair.Value == null) PlayerPrefs.DeleteKey(pair.Key); else PlayerPrefs.SetString(pair.Key, pair.Value);
                foreach (var pair in integers)
                    if (!pair.Value.HasValue) PlayerPrefs.DeleteKey(pair.Key); else PlayerPrefs.SetInt(pair.Key, pair.Value.Value);
                if (fastest.HasValue) PlayerPrefs.SetFloat(PersonalRecords.FastestWinKey, fastest.Value);
                else PlayerPrefs.DeleteKey(PersonalRecords.FastestWinKey);
                PlayerPrefs.Save();
            };
        }

        // The match of one stage, started from the list and past the boss poster. The match counter is cleared: same seed every time.
        private IEnumerator PersonaStage(int number)
        {
            PlayerPrefs.DeleteKey(FirstRunFlow.RivalMatchesKey);
            PlayerPrefs.SetString(CareerProgress.Key, "4:" + new string('1', number - 1).PadRight(16, '0'));
            yield return Boot();
            Click("menu-career");
            yield return Frames(4);
            Click("career-stage-" + number);
            yield return Frames(8);
            var poster = root.Q("career-presentation");
            using (var tap = ClickEvent.GetPooled()) { tap.target = poster; poster.SendEvent(tap); }
            yield return Frames(4);
            Assert.That(flow.CareerStagePlaying, Is.EqualTo(number - 1), "the stage match started");
        }

        // Ends the point in play with a winner for that side (as ZPersonaNoticeTests does) and lets the pause be drawn.
        private IEnumerator PersonaPoint(PlayerId winner, bool longBall, int frames = 20)
        {
            var court = app.Host.ActiveConfig.Court;
            var rules = new PointRules(court, (float)rally.Params.FootprintRadius);
            rules.Begin(winner, winner.Other());
            var bounce = new Vector3(court.Width * .25f, 0, longBall ? court.Length - 1f : 2f);
            rules.OnBallContact(PersonaContact(SurfaceId.FrontWall, new Vector3(court.Width * .5f, 2f, 0), 1));
            rules.OnBallContact(PersonaContact(SurfaceId.Floor, bounce, 2));
            rules.OnBallContact(PersonaContact(SurfaceId.Floor, bounce, 3));
            Assert.That(rules.Winner, Is.EqualTo(winner), "the crafted point");
            controller.CloseReception();
            typeof(RallyDirector).GetProperty("Rules").SetValue(rally, rules);
            typeof(RallyDirector).GetMethod("EndPoint", BindingFlags.NonPublic | BindingFlags.Instance)
                .Invoke(rally, new object[] { ReceptionResult.NoSwing });
            // The HUD runs on its own update; a few host steps let the figures settle without ending the pause.
            if (frames > 0) yield return Frames(frames);
            else hud.Refresh();
        }

        private static ContactEvent PersonaContact(SurfaceId surface, Vector3 point, long step)
            => new ContactEvent(surface, point, default, default, step, 0, default, default, false);

        private void PersonaResume()
        {
            rally.SkipWait();
            rally.Tick();
            hud.Refresh();
            Assert.That(rally.Phase, Is.Not.EqualTo(RallyPhase.PointOver), "the next point started");
        }

        private IEnumerator PersonaFinish(PlayerId winner, int longPoints)
        {
            for (int point = 0; point < 7; point++)
            {
                yield return PersonaPoint(winner, point < longPoints, 0);
                if (rally.Phase == RallyPhase.MatchOver) break;
                PersonaResume();
            }
            Assert.That(rally.Phase, Is.EqualTo(RallyPhase.MatchOver));
            hud.Refresh();
            hud.Tick(RallyHud.ResultInSeconds);
            yield return Frames(24);
        }

        private string PersonaNoteText()
        {
            var note = root.Q<Label>("rally-persona-note");
            return note != null && note.resolvedStyle.display == DisplayStyle.Flex ? note.text : "";
        }

        private IEnumerator PersonaNoteShot(string name, string key, string rival)
        {
            // In the player's serve pause the guide fades in: wait for it, so the still shows the note beside the whole guide.
            if (rally.HumanServePause)
            {
                var guide = root.Q("serve-guide");
                for (int frame = 0; frame < 60 && guide.resolvedStyle.opacity < 1; frame++) yield return Frames(1);
                Assert.That(rally.HumanServePause, Is.True, name + ": still in the serve pause");
                Assert.That(guide.resolvedStyle.opacity, Is.GreaterThanOrEqualTo(1f), name + ": the serve guide faded in");
            }
            yield return Shoot(name);
            Assert.That(PersonaNoteText(), Is.EqualTo(PersonaNotice.Text(key, rival)), name);
        }

        private void PersonaResultLine(string expected)
        {
            var line = root.Q<Label>("match-result-persona");
            Assert.That(line, Is.Not.Null, "the card has the line");
            Assert.That(line.text, Is.EqualTo(expected));
            Assert.That(line.worldBound.height, Is.GreaterThan(0));
        }
#endif
    }
}

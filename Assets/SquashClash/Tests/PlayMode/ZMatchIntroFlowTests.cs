using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using SquashClash.Core.Localization;
using SquashClash.Core.Players;
using SquashClash.Core.Rally;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Players;
using SquashClash.Runtime.Rally;
using SquashClash.Runtime.Visual;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace SquashClash.Runtime.Tests
{
    // Match intro on the classic match (spec 2026-12-21-match-intro-vs-psa: §4.5, §5, §6 and criteria 1 to 9 and 14). The flow is
    // disabled by the fixture, so the intro advances only by the frames given here. Career rows with a «VS» belong to the career tests.
    public sealed class ZMatchIntroFlowTests : ZDeviceFixture
    {
        private const float Frame = 1f / 60f;
        [Serializable] private sealed class Line { public string kind, payload; }
        [Serializable] private sealed class Payload { public string action, screen; }
        private bool wasOn, booted;
        private int? format;

        [UnitySetUp]
        public IEnumerator Keep()
        {
            wasOn = MatchIntroView.On;
            booted = false;
            format = PlayerPrefs.HasKey("sc.match.format") ? PlayerPrefs.GetInt("sc.match.format") : (int?)null;
            ZCareerPrefs.SaveAndClear();
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            MatchIntroView.On = wasOn;
            if (booted) yield return Shutdown();
            ZCareerPrefs.Restore();
            if (format.HasValue) PlayerPrefs.SetInt("sc.match.format", format.Value); else PlayerPrefs.DeleteKey("sc.match.format");
        }

        private IEnumerator Begin(bool intro = true, int? guidedState = 2)
        {
            booted = true;
            yield return Boot(Phones[2], true, guidedState);
            MatchIntroView.On = intro;
            // The public build's profile rule: the saved player is the one that plays.
            app.DevTools = false;
            PlayerPrefs.SetInt(FirstRunFlow.TutorialSeenKey, 1);
            Refresh();
            yield return null;
        }

        private VisualElement Layer => root.Q("match-intro");
        private bool LayerUp => Layer != null && Layer.style.display.value != DisplayStyle.None;
        private void Tick(float dt = Frame) { flow.TickMatchIntro(dt); Refresh(); }
        private void TickFor(float seconds) { for (int i = 0; i < Mathf.RoundToInt(seconds / Frame); i++) Tick(); }

        private void TapIntro()
        {
            Assert.That(Layer, Is.Not.Null, "the intro layer");
            using (var tap = ClickEvent.GetPooled()) { tap.target = Layer; Layer.SendEvent(tap); }
            Refresh();
        }

        private void AssertPresenting(string context)
        {
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.MatchIntro), context + ": the intro is on screen");
            Assert.That(LayerUp, Is.True, context);
            Assert.That(rally.Active && rally.Match != null, Is.False, context + ": no match yet");
            Assert.That(app.Clock.Paused, Is.True, context);
        }

        private void Play(string context = "Jugar")
        {
            Click("menu-play");
            Refresh();
            AssertPresenting(context);
        }

        private void AssertStarted(string context)
        {
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.None), context + ": on court");
            Assert.That(rally.Active, Is.True, context);
            Assert.That(rally.Match, Is.Not.Null, context + ": the match exists");
            Assert.That(app.Clock.Paused, Is.False, context);
        }

        private IEnumerable<string> Lines(string screen) => File.ReadAllLines(app.Metrics.CurrentFilePath)
            .Select(JsonUtility.FromJson<Line>).Where(l => l.kind == "menu").Select(l => JsonUtility.FromJson<Payload>(l.payload))
            .Where(p => p.screen == screen).Select(p => p.action);
        private int MatchStarts() => File.ReadAllLines(app.Metrics.CurrentFilePath)
            .Select(JsonUtility.FromJson<Line>).Count(l => l.kind == "match-start");
        private static int Counter => PlayerPrefs.GetInt(FirstRunFlow.RivalMatchesKey, 0);
        private string Text(string name) => Find<Label>(name).text;

        [UnityTest]
        public IEnumerator TheIntroComesSwitchedOn()
        {
            yield return null;
            Assert.That(MatchIntroSuitePin.IntroWasOn, Is.True);
        }

        // Criterion 5.
        [UnityTest]
        public IEnumerator WhileItPresents_NothingOfTheMatchExists()
        {
            yield return Begin();
            PlayerPrefs.SetInt(FirstRunFlow.RivalMatchesKey, 7);
            long launch = app.Host.LaunchId; int starts = MatchStarts();
            Play();
            yield return null;
            TickFor(1.9f);
            AssertPresenting("1.9 s in");
            Assert.That(app.Host.LaunchId, Is.EqualTo(launch), "no serve");
            Assert.That(Counter, Is.EqualTo(7), "no rival consumed");
            Assert.That(MatchStarts(), Is.EqualTo(starts), "no match line");
            Assert.That(Shown(Layer), Is.True);
        }

        // Criterion 2.
        [UnityTest]
        public IEnumerator Untouched_ItLaunchesAtTwoSeconds_AndThenGoes()
        {
            yield return Begin();
            Play();
            float t = 0, launched = -1;
            while (LayerUp && t < 4)
            {
                Tick(); t += Frame;
                if (launched < 0 && rally.Active) { launched = t; AssertStarted("timeout"); Assert.That(LayerUp, Is.True, "the doors are opening"); }
            }
            Assert.That(launched, Is.InRange(2.0f - 1e-3f, 2.05f));
            Assert.That(t, Is.InRange(2.20f - 1e-3f, 2.50f), "the layer is gone");
        }

        // Criterion 3.
        [UnityTest]
        public IEnumerator ATapLaunchesInThatFrame_AndTheLayerGoesQuickly()
        {
            yield return Begin();
            Play();
            yield return null;
            TickFor(.5f);
            TapIntro();
            AssertStarted("tap");
            float t = 0;
            while (LayerUp && t < 1) { Tick(); t += Frame; }
            Assert.That(t, Is.InRange(.1f, .2f + 1e-3f));
        }

        // Criterion 4.
        [UnityTest]
        public IEnumerator ExactlyOneLaunch([Values("two taps", "tap and timeout in one frame", "a ten second jump")] string how)
        {
            yield return Begin();
            PlayerPrefs.SetInt(FirstRunFlow.RivalMatchesKey, 3);
            int started = 0;
            Play();
            rally.RallyStarted += () => started++;
            long launch = app.Host.LaunchId;
            switch (how)
            {
                case "two taps": TapIntro(); TapIntro(); break;
                case "tap and timeout in one frame":
                    TickFor(2f - Frame);
                    AssertPresenting("the last frame");
                    flow.TickMatchIntro(Frame); TapIntro();
                    break;
                default:
                    TickFor(1.99f);
                    Tick(10); Tick(10); TapIntro();
                    break;
            }
            for (int i = 0; i < 40; i++) Tick();
            AssertStarted(how);
            Assert.That(started, Is.EqualTo(1), "one rally");
            Assert.That(app.Host.LaunchId, Is.EqualTo(launch + 1), "one serve");
            Assert.That(Counter, Is.EqualTo(4), "one rival counted");
        }

        // Criterion 6 and §4.5: what the screen says is what plays.
        [UnityTest]
        public IEnumerator TheScreenShowsTheMatchThatStarts_ForTwoHundredCounters()
        {
            yield return Begin();
            string[] ids = { PlayerCatalog.ReferenceId, PlayerCatalog.RetrieverId, PlayerCatalog.FinisherId, PlayerCatalog.TacticianId };
            MatchFormat[] formats = { MatchFormat.Seven, MatchFormat.Eleven, MatchFormat.BestOfThree };
            string[] keys = { "matchSetup.seven", "matchSetup.eleven", "matchSetup.bestOfThree" };
            var styles = new HashSet<RivalStyleId>();
            for (int i = 0; i < 200; i++)
            {
                PlayerPrefs.SetInt(FirstRunFlow.RivalMatchesKey, i);
                PlayerPrefs.SetString(PlayerSelection.PublicPreferenceKey, ids[i % 4]);
                MatchSetup.Format = formats[i % 3];
                flow.SelectLevel((AiLevel)(i % 3 == 0 ? 2 : i % 2));
                Play("counter " + i);
                string rival = Text("match-intro-rival-detail"), mine = Text("match-intro-player-detail"), shape = Text("match-intro-format");
                TapIntro();
                AssertStarted("counter " + i);
                styles.Add(rally.Style);
                Assert.That(rival, Is.EqualTo(RivalStyle.DisplayName(rally.Style) + ", " + CareerLadder.LevelName(rally.Level)), "counter " + i);
                Assert.That(mine, Is.EqualTo(Loc.Get("picker." + rally.MatchProfileId + ".name")), "counter " + i);
                Assert.That(rally.MatchProfileId, Is.EqualTo(ids[i % 4]), "counter " + i);
                Assert.That(shape, Is.EqualTo(Loc.Get(keys[i % 3])), "counter " + i);
                var expected = MatchScore.ForFormat(formats[i % 3], PlayerId.Human);
                Assert.That((rally.Match.Target, rally.Match.GamesToWin), Is.EqualTo((expected.Target, expected.GamesToWin)), "counter " + i);
                flow.OpenMenu();
            }
            Assert.That(styles.Count, Is.EqualTo(3), "the counters covered the three styles");
        }

        private static string Format(PointResult r) => r.Winner + "/" + r.Cause + "/" + r.Shots + "/" + r.Reception + "/tin=" + r.TinTouched;

        private IEnumerator Run(bool intro, List<string> trace)
        {
            yield return Begin(intro);
            PlayerPrefs.SetInt(FirstRunFlow.RivalMatchesKey, 3);
            rally.SetNewServe(true);
            rally.Autopilot = true; rally.AutopilotTimingSigmaMs = 30; rally.Seed = 9;
            rally.PointEnded += r => trace.Add(Format(r));
            Click("menu-play"); Refresh();
            if (intro) { AssertPresenting("intro on"); TickFor(.5f); TapIntro(); }
            AssertStarted("run");
            trace.Add("seed=" + rally.MatchSeed + " style=" + rally.Style);
            for (int i = 0; i < 400000 && !rally.Match.Finished; i++)
            {
                if (intro && LayerUp) flow.TickMatchIntro((float)StepReal);
                app.Host.Advance(StepReal); controller.ProcessPending(); rally.Tick(); scape.Tick((float)StepReal); Refresh();
            }
            Assert.That(rally.Match.Finished, Is.True);
        }

        // Criterion 7.
        [UnityTest]
        public IEnumerator TheMatchIsTheSameWithTheIntroAndWithoutIt()
        {
            var on = new List<string>(); var off = new List<string>();
            yield return Run(true, on);
            yield return Shutdown();
            yield return Run(false, off);
            Assert.That(off.Count, Is.GreaterThan(7), "a whole match");
            Assert.That(on, Is.EqualTo(off));
        }

        // Criterion 8 and §5.5.
        [UnityTest]
        public IEnumerator InTheBackgroundItWaits_AndNeverLaunchesByItself([Values("OnApplicationPause", "OnApplicationFocus")] string message)
        {
            yield return Begin();
            Play();
            TickFor(1f);
            double held = flow.IntroElapsed;
            bool away = message == "OnApplicationPause";
            app.SendMessage(message, away);
            for (int i = 0; i < 300; i++) Tick();
            AssertPresenting("in the background");
            Assert.That(flow.IntroElapsed, Is.EqualTo(held).Within(1e-6));
            var resume = root.Q("resume-overlay");
            Assert.That(resume == null || resume.style.display.value == DisplayStyle.None, Is.True, "no «Toca para continuar»");
            app.SendMessage(message, !away);
            AssertPresenting("back");
            float t = 0;
            while (!rally.Active && t < 3) { Tick(); t += Frame; }
            Assert.That(t, Is.InRange(1f - 2 * Frame, 1f + 2 * Frame), "it goes on where it was");
        }

        // Criterion 9.
        [UnityTest]
        public IEnumerator OneShownLineAndOneClosingLine([Values("tapped", "timeout", "cancelled")] string reason)
        {
            yield return Begin();
            Play();
            switch (reason)
            {
                case "tapped": TickFor(.3f); TapIntro(); break;
                case "timeout": TickFor(2.1f); break;
                default: flow.OpenMenu(); Refresh(); break;
            }
            TickFor(1f);
            Assert.That(Lines("intro").ToArray(), Is.EqualTo(new[] { "shown", reason }));
        }

        [UnityTest]
        public IEnumerator LeavingBeforeTheLaunch_StartsNothing()
        {
            yield return Begin();
            PlayerPrefs.SetInt(FirstRunFlow.RivalMatchesKey, 5);
            Play();
            flow.OpenMenu();
            TickFor(3f);
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Menu));
            Assert.That(LayerUp, Is.False);
            Assert.That(rally.Active, Is.False);
            Assert.That(Counter, Is.EqualTo(5));
        }

        // §5.4.
        [UnityTest]
        public IEnumerator IfNoMatchCanStartAtTheLaunch_ItGoesBackToTheMenu()
        {
            yield return Begin();
            Play();
            app.Tuning.Set("practice.enabled", 0); app.LaunchCurrent();
            Assert.That(rally.CanStart, Is.False);
            TapIntro();
            TickFor(.3f);
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Menu));
            Assert.That(rally.Active, Is.False);
            Assert.That(LayerUp, Is.False);
            Assert.That(Lines("intro").ToArray(), Is.EqualTo(new[] { "shown", "cancelled" }));
        }

        // §5.6.
        [UnityTest]
        public IEnumerator PausingWhileTheDoorsOpen_RemovesThemAndLeavesThePauseCard()
        {
            yield return Begin();
            Play();
            TapIntro();
            AssertStarted("tap");
            Assert.That(LayerUp, Is.True);
            app.SendMessage("OnApplicationPause", true);
            Assert.That(LayerUp, Is.False, "gone in that frame");
            Assert.That(flow.PauseVisible, Is.True, "the normal pause card");
            app.SendMessage("OnApplicationPause", false);
            flow.Continue();
            Assert.That(LayerUp, Is.False, "Continuar brings no intro back");
            AssertStarted("continued");
        }

        // §5: while it presents the layer takes every touch; while the doors open, touches go to the court.
        [UnityTest]
        public IEnumerator TheLayerTakesTheTouchOnlyWhileItPresents()
        {
            yield return Begin();
            Play();
            yield return null;
            TickFor(1f);
            yield return null;
            var all = root.worldBound;
            var points = new[] { all.center, new Vector2(all.center.x, all.yMin + 80), new Vector2(all.xMin + 30, all.yMax - 40) };
            bool Ours(Vector2 at)
            {
                for (var e = root.panel.Pick(at); e != null; e = e.parent) if (e == Layer) return true;
                return false;
            }
            foreach (var at in points) Assert.That(Ours(at), Is.True, "picked at " + at);
            TapIntro();
            yield return null;
            Assert.That(LayerUp, Is.True);
            foreach (var at in points) Assert.That(Ours(at), Is.False, "through at " + at);
        }

        // Criterion 1, the «Sí» rows that are not plain Jugar.
        [UnityTest]
        public IEnumerator PreparaElPartido_PlayOrSkip_PresentsFirst([Values("match-setup-play", "match-setup-skip")] string button)
        {
            yield return Begin();
            MatchSetup.Show = true;
            Click("menu-play"); Refresh();
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.MatchSetup));
            Click(button); Refresh();
            AssertPresenting(button);
        }

        [UnityTest]
        public IEnumerator AfterTheFirstPlayerPick_PresentsFirst()
        {
            yield return Begin();
            PlayerPrefs.DeleteKey(PlayerSelection.PublicPreferenceKey);
            flow.OpenMenu();
            Click("menu-play"); Refresh();
            // The picker asks once; a fresh flow is needed only if it was already confirmed.
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Player));
            Click("picker-confirm"); Refresh();
            AssertPresenting("first pick");
        }

        [UnityTest]
        public IEnumerator AfterTheGuidedRally_PresentsFirst()
        {
            yield return Begin(guidedState: null);
            Click("menu-play"); Refresh();
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.GuidedRally));
            Assert.That(LayerUp, Is.False, "the guided rally has no intro");
            Click("guided-rally-skip"); Refresh();
            AssertPresenting("after the guided rally");
        }

        [UnityTest]
        public IEnumerator PlayAgainFromALinkedDrill_PresentsFirst()
        {
            yield return Begin();
            typeof(FirstRunFlow).GetProperty("Screen").GetSetMethod(true).Invoke(flow, new object[] { FirstRunScreen.DrillEnd });
            typeof(FirstRunFlow).GetField("practiceLinked", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(flow, true);
            app.Clock.Paused = true;
            typeof(FirstRunFlow).GetMethod("PlayAgainFromDrill", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(flow, null);
            Refresh();
            AssertPresenting("Volver a jugar");
        }

        private void AssertNoIntro(string context)
        {
            AssertStarted(context);
            Assert.That(LayerUp, Is.False, context);
            Assert.That(Lines("intro"), Is.Empty, context);
        }

        // Criterion 1, the «No» rows: the match starts in the same frame as before.
        [UnityTest]
        public IEnumerator ACareerStageWithoutAVsStartsAtOnce([Values(0, 1, 5)] int stage)
        {
            yield return Begin();
            ZCareerPrefs.Seed(stage);
            flow.OpenCareer(); flow.PlayStage(stage); Refresh();
            AssertNoIntro("stage " + (stage + 1));
        }

        [UnityTest]
        public IEnumerator AChallengeStartsAtOnce()
        {
            yield return Begin();
            Assert.That(ChallengeCode.TryCreate(AiLevel.Easy, RivalStyleId.Definidor, 7, 3, 12, out var code), Is.True);
            flow.OpenChallenge(); flow.AcceptChallenge(code.Encode()); Refresh();
            AssertNoIntro("challenge");
        }

        [UnityTest]
        public IEnumerator TheDailyChallengeStartsAtOnce()
        {
            yield return Begin();
            Click("menu-daily"); Refresh();
            Click("daily-play"); Refresh();
            AssertNoIntro("daily");
        }

        [UnityTest]
        public IEnumerator ARematchStartsAtOnce()
        {
            var trace = new List<string>();
            yield return Run(true, trace);
            TickFor(.5f);
            int shown = Lines("intro").Count();
            Refresh(); yield return null;
            Click("match-result-rematch"); Refresh();
            AssertStarted("rematch");
            Assert.That(LayerUp, Is.False);
            Assert.That(Lines("intro").Count(), Is.EqualTo(shown));
        }

        // The switch off is today's app, and P6: the small «vs» plate goes only where the intro was seen.
        [UnityTest]
        public IEnumerator TheSmallPlate_StaysOnlyWhenThereWasNoIntro([Values(true, false)] bool intro)
        {
            yield return Begin(intro);
            rally.SetNewServe(true);
            if (intro) { Play(); TapIntro(); }
            else { Click("menu-play"); Refresh(); AssertNoIntro("switched off"); }
            AssertStarted("plate");
            Assert.That(rally.Phase, Is.EqualTo(RallyPhase.RivalReception));
            Assert.That(hud.VsPlateVisible, Is.EqualTo(!intro));
        }

        // §5.7: without the 3D studio the screen keeps its texts and the match starts.
        [UnityTest]
        public IEnumerator WithoutAStudio_TheScreenStillShowsAndLaunches()
        {
            yield return Begin();
            var field = typeof(FirstRunFlow).GetField("openIntroStudio", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null);
            int asked = 0;
            Func<Transform, MatchIntroSide, MatchIntroSide, bool, int, int, MatchIntroStudio> broken =
                (a, b, c, d, e, f) => { asked++; throw new InvalidOperationException("no studio on this device"); };
            field.SetValue(flow, broken);
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("intro"));
            Play();
            yield return null;
            for (int i = 0; i < 30; i++) Tick();
            Assert.That(asked, Is.EqualTo(1), "it does not try again every frame");
            Assert.That(Text("match-intro-rival-detail"), Is.Not.Empty);
            TickFor(1.6f);
            AssertStarted("without a studio");
        }

        // §4.4 and criterion 14, through the flow.
        [UnityTest]
        public IEnumerator TheStudioLivesOnlyAsLongAsTheScreen()
        {
            yield return Begin();
            int Studios() => Resources.FindObjectsOfTypeAll<GameObject>().Count(g => g.name == "Match intro studio");
            int Textures() => Resources.FindObjectsOfTypeAll<RenderTexture>().Count(t => t.name == "Match intro scene");
            for (int round = 0; round < 3; round++)
            {
                Play("round " + round);
                yield return null;
                Tick();
                Assert.That(flow.IntroStudio, Is.Not.Null, "the studio opens once the scene has a size");
                var scene = Find("match-intro-scene").worldBound;
                float pixels = phone.Width / root.worldBound.width;
                Assert.That(flow.IntroStudio.Texture.width / (float)flow.IntroStudio.Texture.height,
                    Is.EqualTo(scene.width / scene.height).Within(.01f), "the texture has the scene's shape");
                Assert.That(flow.IntroStudio.Texture.height, Is.InRange(Mathf.Min(1440, scene.height * pixels) - 3, 1440));
                TapIntro();
                Assert.That(flow.IntroStudio.Camera.enabled, Is.False, "one scene drawn after the launch");
                TickFor(.3f);
                yield return null;
                Assert.That(flow.IntroStudio, Is.Null);
                Assert.That(Studios(), Is.Zero);
                Assert.That(Textures(), Is.Zero);
                flow.OpenMenu(); Refresh();
            }
        }
    }
}

using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using SquashClash.Core.Localization;
using SquashClash.Core.Rally;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Input;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Rally;
using SquashClash.Runtime.Shot;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace SquashClash.Runtime.Tests
{
    // RAL-211: the match, its cards and the drills (spec §4), and the real touches of T3 to T5.
    public sealed partial class ZTouchTargetTests
    {
        private const string Return = "match-result-challenge-return";
        [Serializable] private sealed class Line { public string kind, payload; }
        [Serializable] private sealed class MenuPayload { public string screen, action; }

        // A match of a player with the tutorial seen, from the menu (Jugar with «Prepara el partido» off).
        private IEnumerator StartMenuMatch(Language language, bool autopilot = false)
        {
            yield return BootSe(language);
            rally.SetNewServe(false);
            PlayerPrefs.SetInt(FirstRunFlow.TutorialSeenKey, 1);
            rally.Autopilot = autopilot; rally.AutopilotTimingSigmaMs = 30; rally.Seed = 9;
            yield return Tap("menu-play");
            Assert.That(rally.Match, Is.Not.Null, "the match must start");
        }
        // Fills the real score and lets the rally and the card finish.
        private IEnumerator Finish(int human, int rivalPoints)
        {
            var winner = human > rivalPoints ? PlayerId.Human : PlayerId.Rival;
            int low = Math.Min(human, rivalPoints);
            for (int i = 0; i < low; i++) { rally.Match.PointWon(PlayerId.Human); rally.Match.PointWon(PlayerId.Rival); }
            for (int i = low; i < Math.Max(human, rivalPoints); i++) rally.Match.PointWon(winner);
            Assert.That(Drive(() => rally.Phase == RallyPhase.MatchOver, 600), Is.True, "the match must end");
            hud.Tick(RallyHud.ResultInSeconds);
            yield return Settle();
        }
        private IEnumerator WinByTarget() => Finish(rally.Match.Target, 0);

        // ---- 6. Match header, pause, «Seguir» ----
        [UnityTest]
        public IEnumerator Match_HeaderPauseAndSeguir([Values(Language.Spanish, Language.English)] Language language)
        {
            yield return StartMenuMatch(language, autopilot: true);
            Assert.That(Drive(() => rally.Phase == RallyPhase.HumanReception, 300), Is.True);
            yield return Settle();
            Audit("boot-header", "match header", "rally-pause");
            yield return Tap("rally-pause");
            Audit("pause-layer", "pause card", "pause-continue", "pause-menu", "pause-sound", "pause-music", "pause-assisted-shot");
            Audit("boot-header", "header while paused", "rally-pause");
            yield return Tap("pause-continue");
            Assert.That(Drive(() => rally.Phase == RallyPhase.PointOver, 300), Is.True);
            hud.Tick(RallyHud.BannerInSeconds);
            yield return Settle();
            Audit("rally-next-layer", "point over", "rally-next");
            AssertNone();
        }

        // ---- Drill bar and end card ----
        [UnityTest]
        public IEnumerator Drill_BarAndEndCards([Values(Language.Spanish, Language.English)] Language language)
        {
            yield return BootSe(language);
            yield return Tap("menu-drill");
            yield return Tap("drills-start");
            Audit("boot-header", "drill bar", "drill-exit");
            var run = app.ShotDrill.Current;
            Assert.That(run, Is.Not.Null);
            double repeat = app.Tuning.Applied.Get("practice.repeatSeconds");
            while (!run.Finished)
            {
                Assert.That(Drive(() => !app.Host.IsRunning), Is.True, "the current flight stops");
                app.Practice.Tick(0);
                if (!run.Finished) app.Practice.Tick(repeat + .1);
            }
            flow.TickDrillEnd(0);
            flow.TickDrillEnd(repeat + .1);
            yield return Settle();
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.DrillEnd));
            Audit("drill-end-layer", "drill end", "drill-end-repeat", "drill-end-choose", "drill-end-menu");
            // The linked card only follows a practice offer of a match; its placement is what differs.
            typeof(FirstRunFlow).GetMethod("PlaceDrillEndActions", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(flow, new object[] { true });
            yield return Settle();
            Audit("drill-end-layer", "drill end linked", "drill-end-play", "drill-end-repeat", "drill-end-choose", "drill-end-menu");
            AssertNone();
        }

        // ---- 7. Result card ----
        [UnityTest]
        public IEnumerator Result_Plain([Values(Language.Spanish, Language.English)] Language language)
        {
            yield return BootSe(language, openAtBoot: false);
            rally.SetNewServe(false);
            Assert.That(rally.StartMatch(), Is.True);
            yield return WinByTarget();
            Audit("match-result", "result plain", "match-result-rematch", "match-result-menu");
            AssertNone();
        }

        [UnityTest]
        public IEnumerator Result_WithShareAndChallenge([Values(Language.Spanish, Language.English)] Language language)
        {
            yield return StartMenuMatch(language);
            yield return WinByTarget();
            Audit("match-result", "result share and challenge",
                "match-result-rematch", "match-result-menu", "match-result-share", "match-result-challenge");
            AssertNone();
        }

        [UnityTest]
        public IEnumerator Result_PracticeOffer([Values(Language.Spanish, Language.English)] Language language)
        {
            yield return StartMenuMatch(language);
            hud.ReceptionPracticeMatch = rally.Match;
            yield return WinByTarget();
            Audit("match-result", "result practice offer",
                "match-result-practice-reception", "match-result-rematch", "match-result-menu", "match-result-share", "match-result-challenge");
            AssertNone();
        }

        [UnityTest]
        public IEnumerator Result_NextStage([Values(Language.Spanish, Language.English)] Language language)
        {
            ZCareerPrefs.Seed(14);
            yield return BootSe(language);
            rally.SetNewServe(false);
            PlayerPrefs.SetInt(FirstRunFlow.TutorialSeenKey, 1);
            yield return Tap("menu-career");
            yield return Tap("career-stage-15");
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.CareerPoster));
            ZCareerPrefs.SkipPoster(root);
            yield return Settle();
            yield return WinByTarget();
            Audit("match-result", "result next stage", "match-result-next-stage", "match-result-rematch", "match-result-menu");
            AssertNone();
        }

        [UnityTest]
        public IEnumerator Result_ChallengePair([Values(Language.Spanish, Language.English)] Language language)
        {
            yield return BootSe(language);
            PlayerPrefs.SetInt(FirstRunFlow.TutorialSeenKey, 1);
            rally.SetNewServe(false);
            Assert.That(ChallengeCode.TryCreate(AiLevel.Medium, RivalStyleId.Completo, 28, 30, 1, out var friend), Is.True);
            yield return Tap("menu-challenge");
            Find<TextField>("challenge-input").value = friend.ShareText;
            yield return Tap("challenge-play");
            Assert.That(flow.ChallengePlaying.HasValue, Is.True, "the challenge match started");
            yield return Finish(31, 29);
            Audit("match-result", "result challenge pair", Return, "match-result-challenge", "match-result-rematch", "match-result-menu");
            AssertNone();
        }

        [UnityTest]
        public IEnumerator Result_Graduation([Values(Language.Spanish, Language.English)] Language language)
        {
            yield return StartMenuMatch(language);
            yield return WinByTarget();
            // The offer needs two assisted wins in a row (ZAssistedShotTests plays them); here the coach's mark is set and the card asked to show it.
            typeof(AssistedCoach).GetProperty("GraduationMatch").SetValue(app.GetComponent<AssistedCoach>(), rally.Match);
            typeof(RallyHud).GetMethod("ShowGraduation", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(hud, new object[] { true });
            yield return Settle();
            Audit("match-result", "result graduation", "match-result-assist-off", "match-result-rematch", "match-result-menu");
            AssertNone();
        }

        // ---- T3: a real touch in the added zone, 1.5 u under the painted button, acts once ----
        private int metricsBaseline;
        private int Logged(string screen, string action) => File.ReadAllLines(app.Metrics.CurrentFilePath).Skip(metricsBaseline)
            .Select(JsonUtility.FromJson<Line>).Where(l => l.kind == "menu").Select(l => JsonUtility.FromJson<MenuPayload>(l.payload))
            .Count(p => p.screen == screen && p.action == action);

        // False (and a failure) when the panel picks nothing of that button there, so nothing is touched.
        private bool TouchBelow(string name)
        {
            var button = Find<Button>(name);
            var point = new Vector2(button.worldBound.center.x, button.worldBound.yMax + 1.5f);
            var picked = root.panel.Pick(point);
            if (!Owns(button, picked))
            {
                failures.Add(Where("touch") + " " + name + ": 1.5 u below the drawing the panel picks " + Describe(picked));
                return false;
            }
            metricsBaseline = File.ReadAllLines(app.Metrics.CurrentFilePath).Length;
            var touch = new Touch { fingerId = 0, position = point, phase = UnityEngine.TouchPhase.Began, tapCount = 1 };
            using (var down = PointerDownEvent.GetPooled(touch, EventModifiers.None)) { down.target = picked; picked.SendEvent(down); }
            touch.phase = UnityEngine.TouchPhase.Ended;
            using (var up = PointerUpEvent.GetPooled(touch, EventModifiers.None)) { up.target = picked; picked.SendEvent(up); }
            return true;
        }

        [UnityTest]
        public IEnumerator ARealTouchInTheAddedZone_ActsOnce()
        {
            yield return BootSe(Language.Spanish);
            rally.SetNewServe(false);
            PlayerPrefs.SetInt(FirstRunFlow.TutorialSeenKey, 1);
            rally.Autopilot = true; rally.AutopilotTimingSigmaMs = 30; rally.Seed = 9;

            if (TouchBelow("menu-career"))
            {
                yield return Settle();
                if (flow.Screen != FirstRunScreen.Career) failures.Add("menu-career: the career screen did not open");
                if (Logged("menu", "menu-career") != 1) failures.Add("menu-career: " + Logged("menu", "menu-career") + " «menu» lines, expected 1");
                flow.CloseCareer();
                yield return Settle();
            }

            yield return Tap("menu-play");
            Assert.That(Drive(() => rally.Phase == RallyPhase.HumanReception, 300), Is.True);
            yield return Settle();
            if (TouchBelow("rally-pause"))
            {
                yield return Settle();
                if (!app.Clock.Paused || !Shown(Find("pause-layer"))) failures.Add("rally-pause: the pause card did not open");
                if (Logged("game", "rally-pause") != 1) failures.Add("rally-pause: " + Logged("game", "rally-pause") + " «menu» lines, expected 1");
                if (app.Clock.Paused) yield return Tap("pause-continue");
            }

            yield return WinByTarget();
            var finished = rally.Match;
            int started = 0;
            Action count = () => started++;
            rally.RallyStarted += count;
            if (TouchBelow("match-result-rematch"))
            {
                yield return Settle();
                if (ReferenceEquals(rally.Match, finished)) failures.Add("match-result-rematch: no new match");
                if (started != 1) failures.Add("match-result-rematch: " + started + " starts, expected 1");
                if (Logged("result", "match-result-rematch") != 1)
                    failures.Add("match-result-rematch: " + Logged("result", "match-result-rematch") + " «menu» lines, expected 1");
            }
            rally.RallyStarted -= count;
            AssertNone();
        }

        // ---- T4: the added zone of «Pausa» is filtered from gestures, 6 u past it is not ----
        private Vector2 ScreenOf(Vector2 panelPoint) => new Vector2(
            (panelPoint.x - root.worldBound.xMin) / root.worldBound.width * Screen.width,
            (1 - (panelPoint.y - root.worldBound.yMin) / root.worldBound.height) * Screen.height);

        [UnityTest]
        public IEnumerator TheAddedZoneOfPause_IsFilteredFromGestures()
        {
            yield return StartMenuMatch(Language.Spanish, autopilot: true);
            // HumanReception: the «vs» plate, which also takes touches, has closed.
            Assert.That(Drive(() => rally.Phase == RallyPhase.HumanReception, 300), Is.True);
            yield return Settle();
            Assert.That(app.Clock.Paused, Is.False);
            var input = app.GetComponent<TouchInputAdapter>();
            var box = Find("rally-pause").worldBound;
            var near = new Vector2(box.center.x, box.yMax + 1.5f);
            var far = new Vector2(box.center.x, box.yMax + 9f);
            var under = root.panel.Pick(far);
            Assert.That(under is Button || under?.GetFirstAncestorOfType<Button>() != null, Is.False, "fixture: no button at the far point");
            Assert.That(input.UiBlocker(ScreenOf(far)), Is.False, "9 u under the drawing is the court");
            Assert.That(input.UiBlocker(ScreenOf(near)), Is.True, "1.5 u under the drawing is still «Pausa»");
        }

        // ---- T5: a button that takes its width from its text still follows it. This passes today and guards the implementation. ----
        private static float Needed(TextElement element) =>
            element.MeasureTextSize(element.text, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined).x;

        [UnityTest]
        public IEnumerator ButtonsMeasuredByTheirText_FollowIt([Values(Language.Spanish, Language.English)] Language language)
        {
            yield return StartMenuMatch(language, autopilot: true);
            Assert.That(Drive(() => rally.Phase == RallyPhase.HumanReception, 300), Is.True);
            yield return Settle();
            var pause = Find<Button>("rally-pause");
            string before = pause.text;
            yield return Tap("rally-pause");
            Assert.That(pause.text, Is.Not.EqualTo(before), "the button changed its text");
            var style = pause.resolvedStyle;
            float wanted = Needed(pause) + style.paddingLeft + style.paddingRight + style.borderLeftWidth + style.borderRightWidth;
            Assert.That(pause.worldBound.width, Is.GreaterThanOrEqualTo(wanted - 1.5f), "«" + pause.text + "» fits");
            Assert.That(Needed(pause), Is.LessThanOrEqualTo(pause.contentRect.width + 1.5f), "«" + pause.text + "» is not cut");
            yield return Tap("pause-continue");
            rally.Autopilot = false;
            yield return WinByTarget();
            var card = Find("match-result-card").Query<Button>().ToList().Where(Shown).ToList();
            Assert.That(card, Is.Not.Empty);
            foreach (var button in card)
                Assert.That(Needed(button), Is.LessThanOrEqualTo(button.contentRect.width + 1.5f), button.name + " is not cut");
        }
    }
}

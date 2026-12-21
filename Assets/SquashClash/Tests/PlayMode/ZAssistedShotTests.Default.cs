using System.Collections;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Localization;
using SquashClash.Core.Rally;
using SquashClash.Runtime.Rally;
using SquashClash.Runtime.Shot;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Phase = UnityEngine.InputSystem.TouchPhase;

namespace SquashClash.Runtime.Tests
{
    // SP-98 (spec 2026-12-21-assisted-shot-default-pause-tutorial.md), authorised by Rafael on 21 dic 2026 at 09:02: «Activar modo asistido
    // por defecto + Pausa + Tutorial, y dejarlo en Pausa y Ajustes sin tocar el menú inicial.» The assist is on when no choice is stored,
    // the pause card carries its switch in step with Ajustes, a change made in the pause shows on resume, and the guided tutorial carries
    // the guide's three dots while the assist is on.
    public sealed partial class ZAssistedShotTests
    {
        private const string PauseSwitch = "pause-assisted-shot", PauseDots = "pause-assisted-dots", TutorialDots = "guided-rally-rhythm";

        private void OpenPause()
        {
            hud.TogglePause();
            Refresh();
            Assert.That(flow.PauseVisible, Is.True, "fixture: the player's pause card is up");
        }
        private int Lit(VisualElement row) => row.Query(className: "sc-rhythm-dot--on").ToList().Count;
        // The pause switch's dots carry their own classes: with the assist off no sc-rhythm-* piece may be in the tree (C2 of #262).
        private int LitPause() => Find(PauseDots).Query(className: "sc-pause-assist-dot--on").ToList().Count;
        // 44 pt in panel units on this phone: panel units per point = panel height / screen pixels * pixels per point.
        private float FortyFourPoints => 44f * root.worldBound.height / phone.Height * (phone.Width >= 1000 ? 3f : 2f);

        // §3.1: no stored choice, the assist is on (and the first reception is assisted); an explicit off is stored and kept, and on again
        // stores 1.
        [UnityTest] public IEnumerator FirstLaunch_WithoutAStoredChoice_TheAssistIsOn_AndAnExplicitOffSticks()
        {
            yield return Boot(Phones[2], false);
            PlayerPrefs.DeleteKey(Key);
            Assert.That(AssistedShot.Enabled, Is.True, "SP-98: the assist is on when nothing is stored");
            Assert.That(PlayerPrefs.HasKey(Key), Is.False, "reading the default stores nothing");
            app.Clock.Paused = false;
            Assert.That(rally.StartMode(), Is.True);
            Assert.That(controller.ServeReceptionEarlyMs, Is.EqualTo(AssistedShot.EarlyMs), "the first reception of a first launch is assisted");
            rally.StopMode();
            AssistedShot.Enabled = false;
            Assert.That(PlayerPrefs.GetInt(Key, -1), Is.Zero, "off is stored");
            Assert.That(AssistedShot.Enabled, Is.False, "an explicit off is kept");
            Assert.That(rally.StartMode(), Is.True);
            Assert.That(controller.ServeReceptionEarlyMs, Is.Zero, "the next reception is not assisted");
            rally.StopMode();
            AssistedShot.Enabled = true;
            Assert.That(PlayerPrefs.GetInt(Key, -1), Is.EqualTo(1), "on is stored");
        }

        // §3.2: the pause card says the state in words, in look and with the guide's dots, changes it, and stays in step with Ajustes.
        [UnityTest] public IEnumerator PauseSwitch_ShowsAndChangesTheAssist_InStepWithAjustes()
        {
            yield return Boot(Phones[0], true);
            rally.SetNewServe(false);
            PlayerPrefs.SetInt("sc.firstRun.tutorialSeen", 1);
            PlayerPrefs.DeleteKey(Key);
            rally.Autopilot = true; rally.AutopilotTimingSigmaMs = 30; rally.Seed = 9;
            Click("menu-play");
            yield return Settle();
            Click("rally-pause");
            yield return Settle();
            Assert.That(flow.PauseVisible, Is.True, "fixture: the player's pause card is up");
            var toggle = Find<Button>(PauseSwitch);
            var settings = Find<Button>("settings-assisted-shot");
            Assert.That(Contains(Find("pause-card"), toggle), Is.True, "the switch is on the pause card");
            Assert.That(toggle.text, Is.EqualTo("Golpe asistido: sí"), "a first launch shows it on");
            Assert.That(toggle.ClassListContains("sc-toggle--off"), Is.False);
            Assert.That(LitPause(), Is.EqualTo(3), "on: the three dots lit");
            Click(PauseSwitch);
            Assert.That(PlayerPrefs.GetInt(Key, -1), Is.Zero, "off is stored");
            Assert.That(toggle.text, Is.EqualTo("Golpe asistido: no"));
            Assert.That(toggle.ClassListContains("sc-toggle--off"), Is.True, "off is marked");
            Assert.That(LitPause(), Is.Zero, "off: the dots are only rings");
            Assert.That(settings.text, Is.EqualTo("Golpe asistido: no"), "Ajustes says the same");
            Assert.That(settings.ClassListContains("sc-toggle--off"), Is.True);
            Click(PauseSwitch);
            Assert.That(PlayerPrefs.GetInt(Key, -1), Is.EqualTo(1), "on is stored");
            Assert.That(toggle.text, Is.EqualTo("Golpe asistido: sí"));
            Assert.That(settings.text, Is.EqualTo("Golpe asistido: sí"));
            // And the other way round: Ajustes repaints the pause switch.
            Click("settings-assisted-shot");
            Assert.That(PlayerPrefs.GetInt(Key, -1), Is.Zero);
            Assert.That(toggle.text, Is.EqualTo("Golpe asistido: no"));
            Assert.That(toggle.ClassListContains("sc-toggle--off"), Is.True);
        }

        // §3.2: on the SE and on the Pro, in both languages, on and off: inside the card and the safe area, at least 44 pt, one line that
        // is not cut, under Sonido and Música, the dots clear of the words.
        [UnityTest] public IEnumerator PauseSwitch_FitsOnSEAndPro([Values(0, 2)] int phoneIndex,
            [Values(Language.Spanish, Language.English)] Language language, [Values(false, true)] bool assisted)
        {
            var previous = Loc.Current;
            try
            {
                yield return Boot(Phones[phoneIndex], true);
                rally.SetNewServe(false);
                PlayerPrefs.SetInt("sc.firstRun.tutorialSeen", 1);
                PlayerPrefs.SetInt(Key, assisted ? 1 : 0);
                yield return Settle();
                Click("menu-settings");
                Click(language == Language.English ? "settings-language-english" : "settings-language-spanish");
                Click("settings-back");
                yield return Settle();
                rally.Autopilot = true; rally.AutopilotTimingSigmaMs = 30; rally.Seed = 9;
                Click("menu-play");
                yield return Settle();
                Click("rally-pause");
                yield return Settle();
                string context = Phones[phoneIndex] + ", " + language + ", " + (assisted ? "on" : "off");
                AssertFits("pause-layer", context);
                var card = Find("pause-card");
                var toggle = Find<Button>(PauseSwitch);
                var dots = Find(PauseDots);
                Assert.That(Shown(toggle), Is.True, context + ": switch shown");
                Assert.That(Shown(dots), Is.True, context + ": dots shown");
                Assert.That(toggle.text, Is.EqualTo(Loc.Get(assisted ? "settings.assistedOn" : "settings.assistedOff", language)), context);
                Assert.That(toggle.ClassListContains("sc-toggle--off"), Is.EqualTo(!assisted), context);
                Assert.That(LitPause(), Is.EqualTo(assisted ? 3 : 0), context);
                var box = toggle.worldBound;
                Assert.That(box.height, Is.GreaterThanOrEqualTo(FortyFourPoints - .5f), context + ": at least 44 pt tall");
                Assert.That(box.width, Is.GreaterThanOrEqualTo(FortyFourPoints - .5f), context + ": at least 44 pt wide");
                var inside = card.worldBound;
                Assert.That(box.xMin >= inside.xMin - .5f && box.xMax <= inside.xMax + .5f && box.yMin >= inside.yMin - .5f && box.yMax <= inside.yMax + .5f,
                    Is.True, context + ": " + box + " inside the card " + inside);
                Assert.That(box.yMin, Is.GreaterThanOrEqualTo(Find("pause-audio").worldBound.yMax - .5f), context + ": under Sonido and Música");
                var need = toggle.MeasureTextSize(toggle.text, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined);
                Assert.That(need.x, Is.LessThanOrEqualTo(toggle.contentRect.width + 1.5f), context + ": the words are not cut");
                Assert.That(need.y, Is.LessThan(toggle.resolvedStyle.fontSize * 2f), context + ": one line");
                float textLeft = box.xMin + toggle.resolvedStyle.borderLeftWidth + toggle.resolvedStyle.paddingLeft;
                Assert.That(dots.worldBound.xMax, Is.LessThanOrEqualTo(textLeft + .5f), context + ": the dots sit before the words");
                Assert.That(dots.worldBound.xMin, Is.GreaterThanOrEqualTo(box.xMin - .5f), context + ": the dots are inside the switch");
                Assert.That(dots.worldBound.center.y, Is.EqualTo(box.center.y).Within(1.5f), context + ": the dots are centred on the row");
            }
            finally { Loc.Current = previous; }
        }

        // §3.3: switched off in the pause in the middle of a reception, the guide leaves the tree on resume; the launch keeps the
        // allowance it was launched with. Switched on again, the guide is back on that same reception.
        [UnityTest] public IEnumerator PauseSwitch_MidReception_HidesTheGuideOnResume_AndBringsItBack()
        {
            yield return Boot(Phones[2], false);
            PlayerPrefs.SetInt(Key, 1);
            app.Clock.Paused = false;
            Assert.That(rally.StartMode(), Is.True);
            Assert.That(Drive(() => ReceptionAhead(.3), 30), Is.True, "fixture: a reception with K-in well ahead");
            long launch = app.Host.LaunchId;
            Caption.Tick();
            Assert.That(Caption.GuideShown, Is.True, "fixture: the guide shows");
            Assert.That(controller.ServeReceptionEarlyMs, Is.EqualTo(AssistedShot.EarlyMs), "fixture: an assisted launch");
            OpenPause();
            Click(PauseSwitch);
            Assert.That(PlayerPrefs.GetInt(Key, -1), Is.Zero, "fixture: the assist is off");
            Click("pause-continue");
            Assert.That(flow.PauseVisible, Is.False, "fixture: play resumed");
            Caption.Tick();
            yield return Settle();
            Assert.That(app.Host.LaunchId, Is.EqualTo(launch), "fixture: the same reception");
            Assert.That(rally.Phase, Is.EqualTo(RallyPhase.HumanReception));
            Assert.That(Ring.Visible, Is.True, "fixture: the ring is still up");
            Assert.That(Caption.GuideShown, Is.False, "off in the pause: no guide on resume");
            AssertNoGuide("assist off in the pause");
            Assert.That(controller.ServeReceptionEarlyMs, Is.EqualTo(AssistedShot.EarlyMs), "the launch keeps the allowance it was launched with");
            OpenPause();
            Click(PauseSwitch);
            Assert.That(PlayerPrefs.GetInt(Key, -1), Is.EqualTo(1), "fixture: the assist is on");
            Click("pause-continue");
            Caption.Tick();
            yield return Settle();
            Assert.That(app.Host.LaunchId, Is.EqualTo(launch), "fixture: still the same reception");
            Assert.That(Caption.GuideShown, Is.True, "on in the pause: the guide is back on resume");
            Assert.That(Optional("rhythm-guide"), Is.Not.Null);
        }

        // §3.3: switched off in the pause between points, the diagnosis row leaves the banner.
        [UnityTest] public IEnumerator PauseSwitch_BetweenPoints_TakesTheDiagnosisOut()
        {
            yield return Boot(Phones[2], false);
            PlayerPrefs.SetInt(Key, 1);
            app.Clock.Paused = false;
            rally.AutoRestart = false;
            Assert.That(rally.StartMode(), Is.True);
            Assert.That(Drive(() => ReceptionAhead(.1), 30), Is.True, "fixture: a reception with K-in ahead");
            Swing(Real(controller.Plan.KIn) - .08);
            Assert.That(controller.LastRecord.Result, Is.EqualTo("Failed"), "fixture: an early miss");
            Assert.That(Drive(() => rally.Phase == RallyPhase.PointOver, 30), Is.True);
            hud.Refresh();
            hud.Tick(RallyHud.BannerInSeconds);
            yield return Settle();
            Assert.That(Shown(Find("rally-banner-assist")), Is.True, "fixture: the diagnosis shows between points");
            OpenPause();
            Click(PauseSwitch);
            yield return Settle();
            Assert.That(Optional("rally-banner-assist"), Is.Null, "off in the pause: the diagnosis leaves the banner");
        }

        // Codex r1, B1: «Jugar sin ayuda» on the result card, then «Revancha», then the pause without going through Ajustes. The pause
        // switch reads the stored choice when the card opens: «no», marked off, the dots only rings; the first tap turns it on and stores 1.
        [UnityTest] public IEnumerator PauseSwitch_AfterPlayWithoutHelpAndRematch_ShowsOff_AndTheFirstTapTurnsItOn()
        {
            yield return Boot(Phones[2], false);
            PlayerPrefs.SetInt(Key, 1);
            app.Clock.Paused = false;
            StartOnePointMatches();
            bool offered = false;
            for (int match = 0; match < 24 && !offered; match++)
            {
                if (match > 0) { rally.Rematch(); hud.Refresh(); }
                PlayerPrefs.SetInt(WinsKey, 1);
                PlayOnePointMatch();
                offered = rally.Match.Winner == PlayerId.Human;
            }
            Assert.That(offered, Is.True, "fixture: an assisted win after one stored win");
            hud.Tick(RallyHud.ResultInSeconds);
            yield return Settle();
            Assert.That(Optional("match-result-assist"), Is.Not.Null, "fixture: the card offers to play without help");
            Assert.That(Find<Button>(PauseSwitch).text, Is.EqualTo("Golpe asistido: sí"), "fixture: the pause switch was painted on");
            Click("match-result-assist-off");
            yield return Settle();
            Assert.That(PlayerPrefs.GetInt(Key, -1), Is.Zero, "fixture: «Jugar sin ayuda» stored off");
            Click("match-result-rematch");
            yield return Settle();
            Assert.That(rally.Phase, Is.Not.EqualTo(RallyPhase.MatchOver), "fixture: the rematch is on");
            OpenPause();
            var toggle = Find<Button>(PauseSwitch);
            Assert.That(toggle.text, Is.EqualTo("Golpe asistido: no"), "the pause reads the stored off when it opens");
            Assert.That(toggle.ClassListContains("sc-toggle--off"), Is.True, "off is marked");
            Assert.That(LitPause(), Is.Zero, "off: the dots are only rings");
            Click(PauseSwitch);
            Assert.That(PlayerPrefs.GetInt(Key, -1), Is.EqualTo(1), "the first tap turns it on and stores 1");
            Assert.That(toggle.text, Is.EqualTo("Golpe asistido: sí"));
            Assert.That(toggle.ClassListContains("sc-toggle--off"), Is.False);
            Assert.That(LitPause(), Is.EqualTo(3), "on: the three dots lit");
        }

        // Codex r1, B2a (spec 2026-12-20-assisted-rhythm-guide.md §3): every change of the switch starts the compact streak again, also off
        // and on again inside one pause, with no stroke, point or rally in between.
        [UnityTest] public IEnumerator PauseSwitch_OffAndOnInOnePause_StartsTheCompactStreakAgain()
        {
            yield return Boot(Phones[2], false);
            PlayerPrefs.SetInt(Key, 1);
            app.Clock.Paused = false;
            rally.AutoRestart = true;
            Assert.That(rally.StartMode(), Is.True);
            Good(); Good(); Good();
            Assert.That(Drive(ReceptionAhead, 60), Is.True, "fixture: the next human reception");
            Caption.Tick();
            Assert.That(Caption.GuideCompact, Is.True, "fixture: compact after three good strokes");
            long launch = app.Host.LaunchId;
            OpenPause();
            Click(PauseSwitch);
            Assert.That(PlayerPrefs.GetInt(Key, -1), Is.Zero, "fixture: off");
            Click(PauseSwitch);
            Assert.That(PlayerPrefs.GetInt(Key, -1), Is.EqualTo(1), "fixture: on again");
            Click("pause-continue");
            Assert.That(flow.PauseVisible, Is.False, "fixture: play resumed");
            Caption.Tick();
            yield return Settle();
            Assert.That(app.Host.LaunchId, Is.EqualTo(launch), "fixture: the same reception");
            Assert.That(Caption.GuideShown, Is.True, "fixture: the guide shows");
            Assert.That(Caption.GuideCompact, Is.False, "off and on in the pause starts the compact streak again");
            Assert.That(Caption.GuideText, Is.Not.Empty, "the words are back");
        }

        // Codex r1, B2b (spec 2026-12-21-assisted-shot-default-pause-tutorial.md §3.3): a match started with the assist off and switched on
        // in the pause during the player's own first serve, before any human reception, never counts toward the graduation run.
        [UnityTest] public IEnumerator PauseSwitch_OnDuringTheFirstOwnServe_OfAMatchStartedOff_NeverCountsTowardGraduation()
        {
            yield return Boot(Phones[2], false);
            app.Clock.Paused = false;
            AssistedShot.Enabled = false;
            StartOnePointMatches();
            bool checkedWin = false;
            for (int match = 0; match < 24 && !checkedWin; match++)
            {
                if (match > 0) { AssistedShot.Enabled = false; rally.Rematch(); hud.Refresh(); }
                Assert.That(AssistedShot.Enabled, Is.False, "fixture: the match starts with the assist off");
                Assert.That(PlayerPrefs.GetInt(WinsKey, 0), Is.Zero, "fixture: no stored run");
                bool received = false, switched = false;
                PlayOnePointMatch(() =>
                {
                    if (rally.Phase == RallyPhase.HumanReception) received = true;
                    if (switched || received || rally.Phase != RallyPhase.RivalReception || !rally.Rules.Serving || rally.Rules.ToHit != PlayerId.Rival) return;
                    OpenPause();
                    Click(PauseSwitch);
                    Assert.That(AssistedShot.Enabled, Is.True, "fixture: on in the pause during the player's own serve");
                    Click("pause-continue");
                    switched = true;
                });
                if (!switched || rally.Match.Winner != PlayerId.Human) continue;
                checkedWin = true;
                Assert.That(PlayerPrefs.GetInt(WinsKey, 0), Is.Zero, "a match started off and switched on midway does not add to the run");
                hud.Tick(RallyHud.ResultInSeconds);
                yield return Settle();
                Assert.That(Optional("match-result-assist"), Is.Null, "no offer after a match switched on midway");
            }
            Assert.That(checkedWin, Is.True, "fixture: a won match started off and switched on during the player's first serve");
        }

        // §3.4: the guided tutorial carries the guide's dots inside its instruction while the assist is on (aim 1, pull 2, wait for the
        // ring 2, release 3), clear of the words; with the assist off the tutorial is what it was.
        [UnityTest] public IEnumerator GuidedTutorial_CarriesTheRhythmDots_OnlyWithTheAssistOn([Values(0, 2)] int phoneIndex, [Values(false, true)] bool assisted)
        {
            yield return Boot(Phones[phoneIndex], true, guidedState: 0);
            PlayerPrefs.SetInt(Key, assisted ? 1 : 0);
            app.DevTools = false;
            yield return Settle();
            string context = Phones[phoneIndex] + ", " + (assisted ? "on" : "off");
            using var run = new ZGuidedRallyDriver(app, Refresh);
            Click(ZGuidedRallyDriver.Entry);
            yield return Settle();
            ZGuidedRallyDriver.AssertGuidedLayer(root);
            run.Until(() => run.Guide.Step == GuidedStep.Aim, "the first reception reaches the frontis");
            AssertTutorialDots(assisted ? 1 : 0, context + ", aim");
            var target = run.Guide.AimTargetPx;
            run.Send(Phase.Began, target);
            Assert.That(run.Guide.Step, Is.EqualTo(GuidedStep.Pull), "fixture: pull");
            AssertTutorialDots(assisted ? 2 : 0, context + ", pull");
            var pulled = run.PullPoint(target);
            run.Send(Phase.Moved, pulled);
            Assert.That(run.Guide.Step, Is.EqualTo(GuidedStep.Approach), "fixture: wait for the ring");
            AssertTutorialDots(assisted ? 2 : 0, context + ", wait for the ring");
            run.Until(() => run.Guide.Step == GuidedStep.Release, "the ring fits before the release");
            AssertTutorialDots(assisted ? 3 : 0, context + ", release");
            yield return Settle();
            Assert.That(run.Guide.Step, Is.EqualTo(GuidedStep.Release), "fixture: still the release");
            AssertFits(ZGuidedRallyDriver.Layer, context);
            var instruction = Find<Label>(ZGuidedRallyDriver.Instruction);
            Assert.That(instruction.text, Is.EqualTo(Loc.Get("guidedRally.releaseNow")), context + ": the tutorial's words are unchanged");
            if (!assisted) yield break;
            var dots = Find(TutorialDots);
            Assert.That(Shown(dots), Is.True, context + ": dots shown");
            var box = instruction.worldBound;
            Assert.That(dots.worldBound.xMin >= box.xMin - .5f && dots.worldBound.xMax <= box.xMax + .5f &&
                        dots.worldBound.yMin >= box.yMin - .5f && dots.worldBound.yMax <= box.yMax + .5f, Is.True,
                context + ": the dots " + dots.worldBound + " sit inside the instruction " + box);
            float textLeft = box.xMin + instruction.resolvedStyle.borderLeftWidth + instruction.resolvedStyle.paddingLeft;
            Assert.That(dots.worldBound.xMax, Is.LessThanOrEqualTo(textLeft + .5f), context + ": the dots sit before the words");
        }
        private void AssertTutorialDots(int lit, string context)
        {
            var instruction = Find<Label>(ZGuidedRallyDriver.Instruction);
            var dots = root.Q(TutorialDots);
            if (lit == 0)
            {
                Assert.That(dots, Is.Null, context + ": no dots in the tree with the assist off");
                Assert.That(instruction.ClassListContains("sc-guided-instruction--rhythm"), Is.False, context + ": the instruction keeps its look");
                return;
            }
            Assert.That(dots, Is.Not.Null, context + ": the dots are built");
            Assert.That(Contains(Find(ZGuidedRallyDriver.Layer), dots), Is.True, context + ": in the tutorial layer");
            Assert.That(dots.style.display.value, Is.Not.EqualTo(DisplayStyle.None), context + ": shown on this step");
            Assert.That(Lit(dots), Is.EqualTo(lit), context + ": lit dots");
        }
    }
}

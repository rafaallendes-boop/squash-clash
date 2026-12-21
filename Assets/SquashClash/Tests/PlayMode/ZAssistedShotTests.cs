using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Court;
using SquashClash.Core.Localization;
using SquashClash.Core.Rally;
using SquashClash.Core.Shot;
using SquashClash.Core.Simulation;
using SquashClash.Runtime.Input;
using SquashClash.Runtime.Rally;
using SquashClash.Runtime.Shot;
using SquashClash.Runtime.Visual;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace SquashClash.Runtime.Tests
{
    // «Golpe asistido» (#260) and its rhythm guide (spec 2026-12-20-assisted-rhythm-guide.md): the opt-in and its note, the live guide
    // (Apunta, Espera el bote, Carga, ¡Suelta!), the side accent, the compact mode, the diagnosis between points and the graduation offer.
    // The control with the assist off keeps the white-ring reminder and adds nothing. Since 21 dic 2026 (SP-98, Rafael 09:02) the assist is
    // on when no choice is stored; the off variants store 0 explicitly. The default, the pause switch and the tutorial dots are in
    // ZAssistedShotTests.Default.cs.
    public sealed partial class ZAssistedShotTests : ZDeviceFixture
    {
        private const string Key = "sc.shot.assisted", WinsKey = "sc.shot.assisted.wins";
        private int? saved, savedWins;
        private Touchscreen screen;

        [SetUp] public void Save()
        {
            saved = PlayerPrefs.HasKey(Key) ? PlayerPrefs.GetInt(Key) : (int?)null;
            savedWins = PlayerPrefs.HasKey(WinsKey) ? PlayerPrefs.GetInt(WinsKey) : (int?)null;
            PlayerPrefs.DeleteKey(Key);
            PlayerPrefs.DeleteKey(WinsKey);
        }

        [UnityTearDown] public IEnumerator Restore()
        {
            try
            {
                if (screen != null) { InputSystem.RemoveDevice(screen); screen = null; }
                PointEndFreeze.Reset();
                yield return Shutdown();
            }
            finally
            {
                if (saved.HasValue) PlayerPrefs.SetInt(Key, saved.Value);
                else PlayerPrefs.DeleteKey(Key);
                if (savedWins.HasValue) PlayerPrefs.SetInt(WinsKey, savedWins.Value);
                else PlayerPrefs.DeleteKey(WinsKey);
                PlayerPrefs.Save();
            }
        }

        private ReceptionCaptionView Caption => app.GetComponent<ReceptionCaptionView>();
        private IEnumerator Settle() { Refresh(); yield return null; yield return null; Refresh(); yield return null; }
        private double Real(SimTime time)
        {
            Assert.That(app.Host.ClockMap.TrySimToReal(time.Step, time.Fraction, out double real), Is.True);
            return real;
        }
        private void StepOnce(double seconds) { app.Host.Advance(seconds); controller.ProcessPending(); rally.Tick(); }
        private void At(double time)
        {
            while (app.Host.ObservedRealTime + StepReal < time) StepOnce(StepReal);
            double left = time - app.Host.ObservedRealTime;
            if (left > 0) StepOnce(left);
        }
        private ShotRecord Swing(double at)
        {
            At(at);
            controller.Enqueue(new ClosedGesture(app.Host.LaunchId, "assisted", 1, Math.Max(app.Host.LaunchRealTime, at - .05), at, true,
                GestureOutcome.Swing, new Vector2(3.2f, 2.2f), .5f, controller.Snapshot.Reception, "fixture", at));
            controller.ProcessPending();
            return controller.LastRecord;
        }
        // A human reception with a mapped bounce plan whose K-in is still at least lead seconds ahead.
        private bool ReceptionAhead() => ReceptionAhead(StepReal * 2);
        private bool ReceptionAhead(double lead)
        {
            if (rally.Phase != RallyPhase.HumanReception || controller.AttemptConsumed || controller.VolleyShown) return false;
            var plan = controller.Plan;
            return plan.Exists && plan.TStarStep >= 0 && app.Host.ClockMap.TrySimToReal(plan.KIn.Step, plan.KIn.Fraction, out double kin) &&
                   kin - lead > app.Host.ObservedRealTime;
        }
        // A perfect release at T*, then until the contact is applied (or the record settles otherwise).
        private ShotRecord Good()
        {
            Assert.That(Drive(ReceptionAhead, 60), Is.True, "a reachable human reception");
            var r = Swing(Real(new SimTime(controller.Plan.TStarStep, 0)));
            Assert.That(r.Result, Is.EqualTo("Perfect").Or.EqualTo("Valid"), r.Reason);
            Drive(() => r.Applied || r.Result == "SystemFault" || r.Result == "NotEvaluable", 5);
            return r;
        }
        // A release well before K-in minus the 50 ms allowance: failed early.
        private ShotRecord Early()
        {
            Assert.That(Drive(() => ReceptionAhead(.1), 60), Is.True, "a reachable human reception");
            var r = Swing(Real(controller.Plan.KIn) - .08);
            Assert.That(r.Result, Is.EqualTo("Failed"), r.Reason);
            Assert.That(r.Fail, Is.EqualTo("Air"));
            return r;
        }
        private void Touch(UnityEngine.InputSystem.TouchPhase phase)
        {
            if (screen == null)
            {
                var input = app.GetComponent<TouchInputAdapter>();
                input.InputAreaOverride = new Rect(0, 0, 10000, 10000);
                input.UiBlocker = _ => false;
                input.ReadRealTime = () => app.Host.ObservedRealTime;
                screen = InputSystem.AddDevice<Touchscreen>();
            }
            // On the front wall (z = 0), centred and high above the tin: an M2-4 aim, as a player holds it.
            var court = app.Host.ActiveConfig.Court;
            Vector2 at = UnityEngine.Camera.main.WorldToScreenPoint(new Vector3(court.Width / 2, 2.5f, 0));
            InputSystem.QueueStateEvent(screen, new TouchState { touchId = 1, phase = phase, position = at }, app.Host.ObservedRealTime);
            InputSystem.Update();
        }
        private VisualElement Optional(string name) => root.Q(name);
        private TimingRingView Ring => app.GetComponent<TimingRingView>();
        // The first floor contact of the prediction, on the real clock through ClockMap (spec §2): what «Espera el bote» waits for.
        private bool PredictedBounce(out double real)
        {
            foreach (var e in app.Host.Prediction.Contacts)
                if (e.Surface == SurfaceId.Floor && !e.Persistent)
                    return app.Host.ClockMap.TrySimToReal(e.Step - 1, e.TimeInStep * app.Clock.StepHz, out real);
            real = 0;
            return false;
        }
        // The first step of the guide as the spec defines it: «Espera el bote» while a serve or a rival lob has its bounce still ahead.
        private RhythmStep FirstStep() =>
            rally.AssistedBounceFirst && !controller.VolleyShown && PredictedBounce(out double bounce) && app.Host.ObservedRealTime < bounce
                ? RhythmStep.WaitBounce : RhythmStep.Aim;
        // No piece of the guide or of the diagnosis row anywhere in the HUD tree (spec §1, C2).
        private static readonly string[] GuideNames = { "rhythm-guide", "rhythm-guide-dots", "rhythm-guide-dot", "rhythm-guide-verb", "rally-banner-assist", "rally-banner-assist-text" };
        private void AssertNoGuide(string context)
        {
            foreach (var name in GuideNames) Assert.That(Optional(name), Is.Null, context + ": " + name + " is still in the tree");
            foreach (var cls in new[] { "sc-rhythm", "sc-rhythm-dots", "sc-rhythm-dot", "sc-rhythm-verb", "sc-banner-assist" })
                Assert.That(root.Query(className: cls).ToList(), Is.Empty, context + ": ." + cls + " is still in the tree");
        }
        // Matches to one point, as the graduation test plays them.
        private void StartOnePointMatches()
        {
            rally.Autopilot = false; rally.RandomStyles = false; rally.Seed = 3; rally.Level = AiLevel.Medium; rally.StyleOverride = RivalStyleId.Fondista;
            rally.SetNewServe(false);
            rally.SetParams(new RallyParams { MatchTarget = 1, MatchMargin = 1 });
            Assert.That(rally.StartMatch(), Is.True);
        }
        // One match, perfect releases at T*, the guide drawn every step; true if the guide showed at some point. step runs before each swing.
        private bool PlayOnePointMatch(Action step = null)
        {
            bool guided = false;
            bool over = Drive(() =>
            {
                Caption.Tick(); guided |= Caption.GuideShown;
                if (rally.Phase == RallyPhase.MatchOver) return true;
                step?.Invoke();
                if (ReceptionAhead()) Swing(Real(new SimTime(controller.Plan.TStarStep, 0)));
                return false;
            }, 120);
            Assert.That(over, Is.True, "the match must finish");
            return guided;
        }

        [UnityTest] public IEnumerator SettingsOptIn()
        {
            yield return Boot(Phones[0], true);
            Click("menu-settings");
            yield return null;
            const string id = "settings-assisted-shot";
            // SP-98 (Rafael, 21 dic 2026 09:02): with no stored choice the assist starts on.
            Assert.That(PlayerPrefs.HasKey(Key), Is.False, "fixture: a first launch, no stored choice");
            Assert.That(Find<Button>(id).text, Is.EqualTo("Golpe asistido: sí"));
            Assert.That(Find<Label>("settings-assisted-note").text, Is.EqualTo("Te marca cuándo apuntar, cargar y soltar"));
            PlayerPrefs.SetInt(WinsKey, 1);
            Click(id);
            Assert.That(PlayerPrefs.GetInt(Key), Is.Zero);
            Assert.That(Find<Button>(id).text, Is.EqualTo("Golpe asistido: no"));
            Assert.That(PlayerPrefs.HasKey(WinsKey), Is.False, "switching the assist off clears the win run");
            Click(id);
            Assert.That(PlayerPrefs.GetInt(Key), Is.EqualTo(1));
            Assert.That(Find<Button>(id).text, Is.EqualTo("Golpe asistido: sí"));
        }

        // The note fits under its row on the SE (the whole screen) and on the Pro (the switch and its note), in both languages.
        [UnityTest] public IEnumerator SettingsNote_FitsOnSEAndPro([Values(0, 2)] int phoneIndex, [Values(Language.Spanish, Language.English)] Language language)
        {
            var previous = Loc.Current;
            try
            {
                yield return Boot(Phones[phoneIndex], true);
                PlayerPrefs.SetInt("sc.firstRun.tutorialSeen", 1);
                yield return Settle();
                Click("menu-settings");
                Click(language == Language.English ? "settings-language-english" : "settings-language-spanish");
                yield return Settle();
                string context = Phones[phoneIndex] + ", " + language;
                var note = Find<Label>("settings-assisted-note");
                Assert.That(note.text, Is.EqualTo(Loc.Get("settings.assistedNote", language)), context);
                Assert.That(Shown(note), Is.True, context + ": note shown");
                var safe = Safe;
                foreach (var e in new VisualElement[] { note, Find<Button>("settings-assisted-shot") })
                {
                    var box = e.worldBound;
                    Assert.That(box.xMin >= safe.xMin - .5f && box.xMax <= safe.xMax + .5f && box.yMin >= safe.yMin - .5f && box.yMax <= safe.yMax + .5f, Is.True, context + ": " + e.name + " " + box + " inside " + safe);
                }
                foreach (var other in Find("settings-layer").Query<Button>().ToList().Where(Shown))
                    Assert.That(other.worldBound.Overlaps(note.worldBound), Is.False, context + ": the note overlaps " + other.name);
                Assert.That(note.worldBound.height, Is.GreaterThanOrEqualTo(note.resolvedStyle.fontSize), context + ": note not squashed");
                if (phoneIndex == 0) AssertFits("settings-layer", context);
            }
            finally { Loc.Current = previous; }
        }
        private static bool Contains(VisualElement outer, VisualElement inner) { for (var e = inner; e != null; e = e.parent) if (e == outer) return true; return false; }

        // The 50 ms of #260 are intact and the guide follows the window. Off, the caption stays hidden here and no guide exists.
        [UnityTest] public IEnumerator EarlyReleaseAndSide([Values(false, true)] bool assisted)
        {
            yield return Boot(Phones[2], false);
            PlayerPrefs.SetInt(Key, assisted ? 1 : 0);
            app.Clock.Paused = false;
            Handedness.Left = false;
            Assert.That(rally.StartMode(), Is.True);
            Assert.That(controller.ServeReceptionEarlyMs, Is.EqualTo(assisted ? 50d : 0d));
            Assert.That(controller.Snapshot.Timing.AssistMs, Is.EqualTo(40));
            var plan = controller.Plan;
            Assert.That(plan.Exists, Is.True);
            var ring = app.GetComponent<TimingRingView>();
            ring.SetTint(Color.white);
            ring.Show(plan, Time.realtimeSinceStartupAsDouble + 1, true, controller.Snapshot.Timing);
            var caption = Caption;
            caption.Tick();
            Assert.That(caption.IsShown, Is.EqualTo(assisted));
            Assert.That(caption.GuideShown, Is.EqualTo(assisted));
            Assert.That(Find<Label>("ring-caption").style.display.value, Is.EqualTo(DisplayStyle.None), "the text caption never says Drive or Revés here");
            if (assisted)
            {
                Assert.That(caption.GuideStep, Is.EqualTo(RhythmStep.Aim));
                Assert.That(caption.GuideDots, Is.EqualTo(1));
                Assert.That(caption.GuideText, Is.EqualTo("Apunta"));
                Assert.That(Find<Label>("rhythm-guide-verb").text, Is.EqualTo("Apunta"));
                Assert.That(caption.GuideSideRight, Is.EqualTo(plan.Side == StrokeSide.Drive), "drive on the right for the right hand");
                Assert.That(Find("rhythm-guide").ClassListContains(plan.Side == StrokeSide.Drive ? "sc-rhythm--right" : "sc-rhythm--left"), Is.True);
                Handedness.Left = true;
                caption.Tick();
                Assert.That(caption.GuideSideRight, Is.EqualTo(plan.Side != StrokeSide.Drive), "mirrored for the left hand");
                Handedness.Left = false;
            }
            else Assert.That(Optional("rhythm-guide"), Is.Null, "no guide element with the assist off");

            double kin = Real(plan.KIn);
            double release = kin - .035;
            At(kin - .06);
            caption.Tick();
            if (assisted) Assert.That(caption.GuideStep, Is.EqualTo(RhythmStep.Aim), "60 ms before K-in the window is still closed");
            At(release);
            caption.Tick();
            if (assisted)
            {
                Assert.That(caption.GuideStep, Is.EqualTo(RhythmStep.Release), "35 ms before K-in is inside the 50 ms allowance");
                Assert.That(caption.GuideDots, Is.EqualTo(3));
                Assert.That(caption.GuideText, Is.EqualTo("¡Suelta!"));
            }
            else Assert.That(Optional("rhythm-guide"), Is.Null);
            controller.Enqueue(new ClosedGesture(app.Host.LaunchId, "early", 1, release - .05, release, true,
                GestureOutcome.Swing, new Vector2(3.2f, 2.2f), .5f, controller.Snapshot.Reception, "fixture", release));
            controller.ProcessPending();
            Assert.That(controller.LastRecord.Result, Is.EqualTo(assisted ? "Valid" : "Failed"));
            Assert.That(controller.LastRecord.EarlyGeometry, Is.EqualTo(assisted));
            rally.StopMode();
            Assert.That(controller.ServeReceptionEarlyMs, Is.Zero);
        }

        // «Carga» while the finger is on the glass, before the window opens.
        [UnityTest] public IEnumerator Guide_ChargesWhileTheFingerIsDown()
        {
            yield return Boot(Phones[2], false);
            PlayerPrefs.SetInt(Key, 1);
            app.Clock.Paused = false;
            Assert.That(rally.StartMode(), Is.True);
            Assert.That(Drive(() => ReceptionAhead(.1), 30), Is.True, "fixture: a reception with K-in ahead");
            double kin = Real(controller.Plan.KIn);
            At(Math.Max(app.Host.ObservedRealTime, kin - .09));
            Caption.Tick();
            Assert.That(Caption.GuideStep, Is.EqualTo(RhythmStep.Aim));
            Touch(UnityEngine.InputSystem.TouchPhase.Began);
            Assert.That(app.GetComponent<GesturePreview>().Active, Is.True, "fixture: the finger is down");
            Caption.Tick();
            Assert.That(Caption.GuideStep, Is.EqualTo(RhythmStep.Charge));
            Assert.That(Caption.GuideDots, Is.EqualTo(2));
            Assert.That(Caption.GuideText, Is.EqualTo("Carga"));
        }

        // The rival's serve asks for the bounce: «Espera el bote» first with the assist on; the white-ring reminder, unchanged, with it off.
        [UnityTest] public IEnumerator Guide_WaitsForTheBounceOnTheRivalServe([Values(false, true)] bool assisted)
        {
            yield return Boot(Phones[2], false);
            PlayerPrefs.SetInt(Key, assisted ? 1 : 0);
            app.Clock.Paused = false;
            rally.Autopilot = false; rally.RandomStyles = false; rally.Seed = 1; rally.Level = AiLevel.Medium; rally.StyleOverride = RivalStyleId.Fondista;
            rally.SetParams(new RallyParams { HumanServeEarlyMs = 25 });
            Assert.That(rally.StartMatch(), Is.True);
            Assert.That(Drive(() => rally.Phase == RallyPhase.HumanReception && rally.Rules.Serving && controller.ServeReception && !controller.VolleyShown &&
                                    app.GetComponent<TimingRingView>().Visible, 60), Is.True, "the rival's serve reaches the human with the white ring");
            Assert.That(rally.Rules.FloorBounces, Is.Zero);
            var caption = Caption;
            caption.Tick();
            Assert.That(caption.IsShown, Is.True);
            if (assisted)
            {
                Assert.That(caption.GuideShown, Is.True);
                Assert.That(caption.GuideStep, Is.EqualTo(RhythmStep.WaitBounce));
                Assert.That(caption.GuideText, Is.EqualTo("Espera el bote"));
                Assert.That(caption.GuideDots, Is.EqualTo(1));
                Assert.That(Find<Label>("ring-caption").style.display.value, Is.EqualTo(DisplayStyle.None), "the guide replaces the reminder");
                Assert.That(Drive(() => rally.Rules.FloorBounces >= 1 || controller.VolleyShown, 10), Is.True);
                caption.Tick();
                if (!controller.VolleyShown && caption.GuideShown && caption.GuideStep != RhythmStep.Release)
                    Assert.That(caption.GuideStep, Is.EqualTo(RhythmStep.Aim), "after the bounce it says Apunta");
            }
            else
            {
                Assert.That(caption.Text, Is.EqualTo(ReceptionRule.White));
                Assert.That(Find<Label>("ring-caption").text, Is.EqualTo(ReceptionRule.White));
                Assert.That(caption.GuideShown, Is.False);
                Assert.That(Optional("rhythm-guide"), Is.Null);
            }
        }

        // Three good strokes in a row make it compact (dots only, the word comes back at ¡Suelta!); two misses bring the words back.
        [UnityTest] public IEnumerator Guide_GoesCompactAfterThreeGood_AndBackAfterTwoMisses()
        {
            yield return Boot(Phones[2], false);
            PlayerPrefs.SetInt(Key, 1);
            app.Clock.Paused = false;
            rally.AutoRestart = true;
            Assert.That(rally.StartMode(), Is.True);
            Good(); Good();
            Assert.That(Drive(ReceptionAhead, 60), Is.True);
            Caption.Tick();
            Assert.That(Caption.GuideCompact, Is.False, "two good strokes are not enough");
            Good();
            Assert.That(Drive(ReceptionAhead, 60), Is.True);
            Caption.Tick();
            Assert.That(Caption.GuideCompact, Is.True, "three good strokes in a row");
            Assert.That(Caption.GuideStep, Is.EqualTo(FirstStep()), "the first step: «Espera el bote» before the bounce of a serve or a rival lob, «Apunta» otherwise");
            Assert.That(Caption.GuideText, Is.Empty, "compact: no word before the window");
            Assert.That(Find("rhythm-guide-verb").style.display.value, Is.EqualTo(DisplayStyle.None));
            Assert.That(Find("rhythm-guide").ClassListContains("sc-rhythm--compact"), Is.True);
            Assert.That(Caption.GuideDots, Is.EqualTo(1));
            At(Real(new SimTime(controller.Plan.TStarStep, 0)) - .01);
            Caption.Tick();
            Assert.That(Caption.GuideStep, Is.EqualTo(RhythmStep.Release));
            Assert.That(Caption.GuideText, Is.EqualTo("¡Suelta!"), "the word returns at the release");
            Assert.That(Find("rhythm-guide-verb").style.display.value, Is.EqualTo(DisplayStyle.Flex));
            var r = Swing(Real(new SimTime(controller.Plan.TStarStep, 0)));
            Assert.That(r.Result, Is.EqualTo("Perfect").Or.EqualTo("Valid"), r.Reason);
            Drive(() => r.Applied || r.Result == "SystemFault" || r.Result == "NotEvaluable", 5);
            Early();
            Assert.That(Drive(ReceptionAhead, 60), Is.True);
            Caption.Tick();
            Assert.That(Caption.GuideCompact, Is.True, "one miss keeps it compact");
            Early();
            Assert.That(Drive(ReceptionAhead, 60), Is.True);
            Caption.Tick();
            Assert.That(Caption.GuideCompact, Is.False, "two misses bring the words back");
            Assert.That(Caption.GuideText, Is.EqualTo(FirstStep() == RhythmStep.WaitBounce ? "Espera el bote" : "Apunta"));
        }

        // The one-line diagnosis appears only in the pause after a point lost on timing, and never with the assist off.
        [UnityTest] public IEnumerator Diagnosis_OnlyInThePauseAfterALostPoint([Values("early", "late", "none")] string miss, [Values(false, true)] bool assisted)
        {
            yield return Boot(Phones[2], false);
            PlayerPrefs.SetInt(Key, assisted ? 1 : 0);
            app.Clock.Paused = false;
            rally.AutoRestart = false;
            Assert.That(rally.StartMode(), Is.True);
            Assert.That(Drive(() => ReceptionAhead(.1), 30), Is.True, "fixture: a reception with K-in ahead");
            hud.Refresh();
            Assert.That(Optional("rally-banner-assist"), Is.Null, "nothing during the rally");
            if (miss == "early") Swing(Real(controller.Plan.KIn) - .08);
            else if (miss == "late") Swing(Real(controller.Plan.KOut) + .005);
            if (miss != "none")
            {
                Assert.That(controller.LastRecord.Result, Is.EqualTo("Failed"));
                Assert.That(controller.LastRecord.Fail, Is.EqualTo(miss == "early" ? "Air" : "Late"));
                hud.Refresh();
                Assert.That(rally.Phase, Is.EqualTo(RallyPhase.HumanReception));
                Assert.That(Optional("rally-banner-assist"), Is.Null, "never in the middle of the rally");
            }
            Assert.That(Drive(() => rally.Phase == RallyPhase.PointOver, 30), Is.True);
            Assert.That(rally.LastPoint.Value.Winner, Is.EqualTo(PlayerId.Rival));
            hud.Refresh();
            hud.Tick(RallyHud.BannerInSeconds);
            yield return Settle();
            if (!assisted)
            {
                Assert.That(Optional("rally-banner-assist"), Is.Null, "nothing with the assist off");
                yield break;
            }
            var row = Find("rally-banner-assist");
            Assert.That(Shown(row), Is.True);
            string expected = miss == "early" ? "Soltaste antes" : miss == "late" ? "Soltaste tarde" : "Faltó cargar";
            Assert.That(Find<Label>("rally-banner-assist-text").text, Is.EqualTo(expected));
            Assert.That(row.Query(className: "sc-rhythm-dot--on").ToList().Count, Is.EqualTo(miss == "none" ? 1 : miss == "early" ? 2 : 3));
            Assert.That(Contains(Find("rally-banner-card"), row), Is.True, "inside the point banner");
            rally.SkipWait(); rally.AutoRestart = true;
            Assert.That(Drive(() => rally.Phase == RallyPhase.HumanReception, 10), Is.True);
            hud.Refresh();
            Assert.That(Optional("rally-banner-assist") == null || !Shown(Find("rally-banner-assist")), Is.True, "gone when play resumes");
        }

        // Two assisted wins in a row offer to play without help on the result card; one tap switches the assist off.
        [UnityTest] public IEnumerator Graduation_InviteAfterTwoAssistedWins_AndOneTapTurnsItOff([Values(0, 2)] int phoneIndex)
        {
            yield return Boot(Phones[phoneIndex], false);
            PlayerPrefs.SetInt(Key, 1);
            app.Clock.Paused = false;
            rally.Autopilot = false; rally.RandomStyles = false; rally.Seed = 3; rally.Level = AiLevel.Medium; rally.StyleOverride = RivalStyleId.Fondista;
            rally.SetNewServe(false);
            rally.SetParams(new RallyParams { MatchTarget = 1, MatchMargin = 1 });
            Assert.That(rally.StartMatch(), Is.True);
            int run = 0;
            for (int match = 0; match < 24 && run < 2; match++)
            {
                if (match > 0) { rally.Rematch(); hud.Refresh(); }
                bool over = Drive(() =>
                {
                    if (rally.Phase == RallyPhase.MatchOver) return true;
                    if (ReceptionAhead()) Swing(Real(new SimTime(controller.Plan.TStarStep, 0)));
                    return false;
                }, 120);
                Assert.That(over, Is.True, "the match must finish");
                bool won = rally.Match.Winner == PlayerId.Human;
                run = won ? run + 1 : 0;
                Assert.That(PlayerPrefs.GetInt(WinsKey, 0), Is.EqualTo(run), "the stored run follows the results");
                hud.Tick(RallyHud.ResultInSeconds);
                yield return Settle();
                if (run < 2) Assert.That(Optional("match-result-assist"), Is.Null, "no offer before two assisted wins in a row");
            }
            Assert.That(run, Is.EqualTo(2), "two assisted wins in a row");
            var line = Find<Label>("match-result-assist-text");
            Assert.That(line.text, Is.EqualTo("Ya dominas el ritmo. ¿Pruebas sin ayuda?"));
            Assert.That(Find<Button>("match-result-assist-off").text, Is.EqualTo("Jugar sin ayuda"));
            Assert.That(Contains(Find("match-result-card"), Find("match-result-assist")), Is.True);
            AssertFits("match-result", Phones[phoneIndex] + ", offer");
            Click("match-result-assist-off");
            yield return Settle();
            Assert.That(PlayerPrefs.GetInt(Key), Is.Zero, "the assist is off");
            Assert.That(PlayerPrefs.HasKey(WinsKey), Is.False);
            // r2: the offer row leaves this card (C2) and the card confirms it on its own row (§7).
            Assert.That(Optional("match-result-assist"), Is.Null, "the offer row goes once used");
            Assert.That(Find<Label>("match-result-assist-done-text").text, Is.EqualTo("Golpe asistido: no"));
            Assert.That(Optional("match-result-assist-off"), Is.Null, "the button goes once used");
            AssertFits("match-result", Phones[phoneIndex] + ", offer taken");
        }

        // With the assist off a won match never carries the offer, whatever run is stored.
        [UnityTest] public IEnumerator Graduation_NeverWithTheAssistOff()
        {
            yield return Boot(Phones[0], true);
            rally.SetNewServe(false);
            PlayerPrefs.SetInt("sc.firstRun.tutorialSeen", 1);
            PlayerPrefs.SetInt(WinsKey, 5);
            PlayerPrefs.SetInt(Key, 0);
            rally.Autopilot = true; rally.AutopilotTimingSigmaMs = 30; rally.Seed = 9;
            Click("menu-play");
            yield return Settle();
            Assert.That(Drive(() => rally.Phase == RallyPhase.MatchOver, 1500), Is.True);
            hud.Tick(RallyHud.ResultInSeconds);
            yield return Settle();
            Assert.That(Optional("match-result-assist"), Is.Null);
            Assert.That(Optional("rhythm-guide"), Is.Null);
            Assert.That(Optional("rally-banner-assist"), Is.Null);
        }

        // C2 after use: the guide was built in a match, then the assist goes off in Ajustes. Nothing of the guide stays in the tree, there or
        // in the next match.
        [UnityTest] public IEnumerator AssistOffInSettings_AfterTheGuideWasUsed_LeavesNoGuideInTheTree()
        {
            yield return Boot(Phones[2], true);
            PlayerPrefs.SetInt("sc.firstRun.tutorialSeen", 1);
            PlayerPrefs.SetInt(Key, 1);
            yield return Settle();
            Click("menu-play");
            yield return Settle();
            Assert.That(Drive(() => { Caption.Tick(); return Caption.GuideShown; }, 60), Is.True, "fixture: the guide shows in the match");
            Assert.That(Optional("rhythm-guide"), Is.Not.Null, "fixture: the guide was built");
            flow.OpenMenu();
            yield return Settle();
            Click("menu-settings");
            Click("settings-assisted-shot");
            Assert.That(PlayerPrefs.GetInt(Key), Is.Zero, "fixture: the assist is off");
            yield return Settle();
            AssertNoGuide("assist off in Ajustes");
            Click("settings-back");
            yield return Settle();
            Click("menu-play");
            yield return Settle();
            Assert.That(Drive(() => { Caption.Tick(); return rally.Phase == RallyPhase.HumanReception && Ring.Visible; }, 60), Is.True,
                "fixture: a human reception with the ring in the next match");
            Caption.Tick();
            yield return Settle();
            AssertNoGuide("next match with the assist off");
        }

        // C2 after use: «Jugar sin ayuda» on the result card switches the assist off; the card keeps its «Golpe asistido: no» line (§7), and
        // no piece of the guide stays in the tree, there or in the rematch.
        [UnityTest] public IEnumerator AssistOffFromTheResultCard_AfterTheGuideWasUsed_LeavesNoGuideInTheTree()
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
                bool guided = PlayOnePointMatch();
                offered = guided && rally.Match.Winner == PlayerId.Human;
            }
            Assert.That(offered, Is.True, "fixture: an assisted win, with the guide used, after one stored win");
            hud.Tick(RallyHud.ResultInSeconds);
            yield return Settle();
            Click("match-result-assist-off");
            yield return Settle();
            Assert.That(PlayerPrefs.GetInt(Key), Is.Zero, "fixture: the assist is off");
            Assert.That(Optional("match-result-assist"), Is.Null, "C2: the offer leaves this same card at the tap");
            Assert.That(Find<Label>("match-result-assist-done-text").text, Is.EqualTo("Golpe asistido: no"), "§7: this card confirms it");
            AssertNoGuide("assist off from «Jugar sin ayuda»");
            rally.Rematch(); hud.Refresh();
            Assert.That(Drive(() => { Caption.Tick(); return rally.Phase == RallyPhase.HumanReception && Ring.Visible; }, 60), Is.True,
                "fixture: a human reception with the ring in the rematch");
            Caption.Tick();
            yield return Settle();
            AssertNoGuide("rematch with the assist off");
            Assert.That(Optional("match-result-assist"), Is.Null, "no offer row once the card is gone");
        }

        // C2 and §7 on the card itself, right after the tap: the offer row (its text and its button) leaves the tree of this same card, and
        // in its place the card confirms «Golpe asistido: no» / «Shot assist: off», inside the card, above the action row, overlapping
        // nothing. The card stays up on the same finished match.
        [UnityTest] public IEnumerator ResultCard_PlayWithoutHelp_SwapsTheOfferForTheConfirmation_OnTheSameCard(
            [Values(Language.Spanish, Language.English)] Language language)
        {
            var previous = Loc.Current;
            try
            {
                yield return Boot(Phones[2], false);
                Loc.Current = language;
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
                var card = Find("match-result-card");
                var finished = rally.Match;
                Assert.That(Optional("match-result-assist"), Is.Not.Null, "fixture: the card offers to play without help");
                Click("match-result-assist-off");
                yield return Settle();
                string context = language.ToString();
                Assert.That(PlayerPrefs.GetInt(Key), Is.Zero, context + ": the assist is off");
                Assert.That(rally.Phase, Is.EqualTo(RallyPhase.MatchOver), context + ": still the result card");
                Assert.That(rally.Match, Is.SameAs(finished), context + ": the same match");
                Assert.That(Shown(Find("match-result")), Is.True, context + ": the card is still up");
                Assert.That(Optional("match-result-assist"), Is.Null, context + ": the offer row left this card");
                Assert.That(Optional("match-result-assist-text"), Is.Null, context + ": the offer line left this card");
                Assert.That(Optional("match-result-assist-off"), Is.Null, context + ": the button left this card");
                var done = Find("match-result-assist-done");
                Assert.That(Contains(card, done), Is.True, context + ": the confirmation is on this card");
                var text = Find<Label>("match-result-assist-done-text");
                Assert.That(text.text, Is.EqualTo(language == Language.English ? "Shot assist: off" : "Golpe asistido: no"), context);
                Assert.That(Shown(text), Is.True, context + ": the confirmation shows");
                Assert.That(text.worldBound.height, Is.GreaterThanOrEqualTo(text.resolvedStyle.fontSize), context + ": not squashed");
                var box = done.worldBound;var inside = card.worldBound;
                Assert.That(box.xMin >= inside.xMin - .5f && box.xMax <= inside.xMax + .5f && box.yMin >= inside.yMin - .5f && box.yMax <= inside.yMax + .5f,
                    Is.True, context + ": " + box + " inside the card " + inside);
                foreach (var other in card.Query<Button>().ToList().Where(Shown))
                    Assert.That(other.worldBound.Overlaps(box), Is.False, context + ": the confirmation overlaps " + other.name);
                Assert.That(box.yMax, Is.LessThanOrEqualTo(Find("match-result-rematch").parent.worldBound.yMin + .5f), context + ": above the action row");
            }
            finally { Loc.Current = previous; }
        }

        // §7: a match that went through Demo at any moment never counts, even when Demo was switched on during the rival's reception and
        // off again before the next human reception.
        [UnityTest] public IEnumerator Graduation_AMatchThatWentThroughDemo_NeverCounts()
        {
            yield return Boot(Phones[2], false);
            PlayerPrefs.SetInt(Key, 1);
            app.Clock.Paused = false;
            StartOnePointMatches();
            bool checkedWin = false;
            for (int match = 0; match < 24 && !checkedWin; match++)
            {
                if (match > 0) { rally.Rematch(); hud.Refresh(); }
                PlayerPrefs.SetInt(WinsKey, 1);
                bool demo = false;
                PlayOnePointMatch(() =>
                {
                    if (demo || rally.Phase != RallyPhase.RivalReception) return;
                    // One step of Demo while the rival receives: no human launch is snapshotted under it.
                    rally.Autopilot = true; StepOnce(StepReal); rally.Autopilot = false; demo = true;
                });
                if (!demo || rally.Match.Winner != PlayerId.Human) continue;
                checkedWin = true;
                Assert.That(PlayerPrefs.GetInt(WinsKey, 0), Is.Zero, "a won match that went through Demo resets the run");
                hud.Tick(RallyHud.ResultInSeconds);
                yield return Settle();
                Assert.That(Optional("match-result-assist"), Is.Null, "no offer after a match that went through Demo");
            }
            Assert.That(checkedWin, Is.True, "fixture: a won match with Demo during the rival's reception");
        }

        // A rival lob (ShotHeight.High) asks for the bounce too: «Espera el bote» until the first floor contact of the prediction.
        [UnityTest] public IEnumerator Guide_WaitsForTheBounceOnARivalLob()
        {
            yield return Boot(Phones[2], false);
            PlayerPrefs.SetInt(Key, 1);
            app.Clock.Paused = false;
            rally.Autopilot = false; rally.RandomStyles = false; rally.Seed = 1; rally.Level = AiLevel.Medium; rally.StyleOverride = RivalStyleId.Fondista;
            rally.AutoRestart = true;
            Assert.That(rally.StartMode(), Is.True);
            bool lob = Drive(() =>
            {
                if (rally.Phase == RallyPhase.HumanReception && !controller.ServeReception && rally.AssistedBounceFirst && !controller.VolleyShown &&
                    Ring.Visible && Ring.Tint != ShotController.VolleyTint && PredictedBounce(out double bounce) && bounce > app.Host.ObservedRealTime + StepReal)
                    return true;
                if (ReceptionAhead()) Swing(Real(new SimTime(controller.Plan.TStarStep, 0)));
                return false;
            }, 240);
            Assert.That(lob, Is.True, "fixture: a rival lob reaches the human with its bounce ahead");
            Caption.Tick();
            Assert.That(Caption.GuideShown, Is.True);
            Assert.That(Caption.GuideStep, Is.EqualTo(RhythmStep.WaitBounce));
            Assert.That(Caption.GuideText, Is.EqualTo("Espera el bote"));
            Assert.That(Find<Label>("rhythm-guide-verb").text, Is.EqualTo("Espera el bote"));
            // Past the fractional instant of the bounce, inside its step, before the step that raises it to the rules: the wait is over.
            Assert.That(PredictedBounce(out double at), Is.True);
            long bounceStep = app.Host.Prediction.Contacts.First(e => e.Surface == SurfaceId.Floor && !e.Persistent).Step;
            double raised = Real(new SimTime(bounceStep, 0)), inside = (at + raised) / 2;
            Assert.That(inside, Is.GreaterThan(at).And.LessThan(raised), "fixture: an instant between the bounce and its step");
            At(inside);
            Assert.That(app.Host.Current.Step, Is.LessThan(bounceStep), "fixture: the step that raises the bounce is still ahead");
            Assert.That(rally.Rules.FloorBounces, Is.Zero, "fixture: the rules have not counted the bounce");
            Caption.Tick();
            Assert.That(Caption.GuideShown, Is.True, "fixture: the guide still shows");
            Assert.That(Caption.GuideStep, Is.Not.EqualTo(RhythmStep.WaitBounce), "after the fractional bounce, before the rules count it");
            Assert.That(Caption.GuideText, Is.Not.EqualTo("Espera el bote"));
        }
    }
}

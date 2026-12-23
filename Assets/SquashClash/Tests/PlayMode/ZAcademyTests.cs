using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Localization;
using SquashClash.Core.Shot;
using SquashClash.Core.Simulation;
using SquashClash.Runtime.Input;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Shot;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace SquashClash.Runtime.Tests
{
    // «Academia de golpes» (spec 2026-12-23) on the real court: every ball can be won, what counts, what is drawn, the stars and the way in and out.
    public sealed class ZAcademyTests : ZFirstRunFixture
    {
        private const string LaunchKey = "practice.launch";
        private static readonly string[] Ids = { "academy-drop", "academy-lob", "academy-straight", "academy-cross" };
        private ShotController controller;
        private readonly (bool has, int value)[] stars = new (bool, int)[4];
        private ShotDrillMode Mode => app.ShotDrill;
        private double Repeat => app.Tuning.Applied.Get("practice.repeatSeconds");
        private AcademyZoneView View => app.GetComponent<AcademyZoneView>();
        private string Note => app.GetComponent<ShotNoteView>().Text;

        [UnitySetUp]
        public IEnumerator Setup()
        {
            for (int i = 0; i < 4; i++)
            {
                string key = PersonalRecords.AcademyKey(Ids[i]);
                stars[i] = (PlayerPrefs.HasKey(key), PlayerPrefs.GetInt(key, 0)); PlayerPrefs.DeleteKey(key);
            }
            yield return Boot(true, guidedState: 2);
            controller = app.GetComponent<ShotController>();
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            for (int i = 0; i < 4; i++)
                if (stars[i].has) PlayerPrefs.SetInt(PersonalRecords.AcademyKey(Ids[i]), stars[i].value); else PlayerPrefs.DeleteKey(PersonalRecords.AcademyKey(Ids[i]));
            PlayerPrefs.Save();
            yield return Shutdown();
        }

        private void OpenAcademy()
        {
            Click("menu-drill"); Refresh();
            Assert.That(Find("drills-academy"), Is.Not.Null, "the way in, under «Entrena tu golpe»");
            Click("drills-academy"); Refresh();
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Academy));
        }

        private void Begin(string id)
        {
            OpenAcademy(); Click("academy-item-" + id); Refresh();
            Assert.That(Mode.Active, Is.True); Assert.That(Mode.Current.Drill.Id, Is.EqualTo(id));
        }

        // A stroke that does what each drill asks for, from each of its balls.
        private static (Vector2 aim, float power) Good(AcademyStroke stroke, int launch)
        {
            bool low = launch % 2 == 0;
            float Side(float fromOwnWall) => low ? fromOwnWall : 6.4f - fromOwnWall;
            switch (stroke)
            {
                case AcademyStroke.Drop: return (new Vector2(Side(1.2f), 1f), .15f);
                case AcademyStroke.Lob: return (new Vector2(Side(launch < 2 ? 5.2f : 1.2f), 3.6f), launch < 2 ? 1f : .7f);
                case AcademyStroke.Straight: return (new Vector2(Side(launch < 2 ? 1.2f : .6f), 3.6f), .7f);
                default: return (new Vector2(Side(launch < 2 ? 5.2f : 4.4f), 3.6f), .7f);
            }
        }

        private double Real(double steps)
        {
            var time = SimTime.FromSteps(steps);
            Assert.That(app.Host.ClockMap.TrySimToReal(time.Step, time.Fraction, out double real), Is.True);
            return real;
        }

        private void Strike(Vector2 aim, float power, double late = 0)
        {
            double release = Real(controller.Plan.TStarStep) + late;
            for (int i = 0; i < 3000 && app.Host.ObservedRealTime + StepReal < release - 1e-10; i++) { app.Host.Advance(StepReal); controller.ProcessPending(); }
            double left = release - app.Host.ObservedRealTime; if (left > 0) app.Host.Advance(left);
            controller.Enqueue(new ClosedGesture(app.Host.LaunchId, Guid.NewGuid().ToString("N"), 1, app.Host.LaunchRealTime + .01, release, true,
                GestureOutcome.Swing, aim, power, app.Host.ActiveConfig.Source, "academy-test", release));
            controller.ProcessPending();
            for (int i = 0; i < 1200 && controller.WaitingForContact && app.Host.IsRunning; i++) app.Host.Advance(StepReal);
            Assert.That(controller.WaitingForContact, Is.False);
        }

        private void Drain()
        {
            for (int i = 0; i < 6000 && app.Host.IsRunning; i++) app.Host.Advance(StepReal);
            app.Practice.Tick(0);
        }

        private void Next() { long before = app.Host.LaunchId; app.Practice.Tick(Repeat + .1); Assert.That(app.Host.LaunchId, Is.EqualTo(before + 1)); }

        // Plays the whole run: `zone` good strokes, then `timed` in time but far from the zone, the rest without a swing.
        private void Play(int zone, int timed)
        {
            var run = Mode.Current;
            for (int i = 0; i < 8; i++)
            {
                if (i < zone) { var (aim, power) = Good(run.Drill.Stroke.Value, Mode.BallLaunch); Strike(aim, power); }
                else if (i < zone + timed) Strike(new Vector2(3.2f, run.Drill.Stroke == AcademyStroke.Drop ? 3.6f : 1.4f), run.Drill.Stroke == AcademyStroke.Drop ? .8f : 0);
                Drain();
                if (i < 7) Next();
            }
            Assert.That(run.Finished, Is.True);
            flow.TickDrillEnd(0); flow.TickDrillEnd(Repeat + .1); Refresh();
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.DrillEnd));
        }

        [Test]
        public void EveryBallOfEveryDrill_CanBeWon([ValueSource(nameof(Ids))] string id)
        {
            Begin(id); var run = Mode.Current;
            for (int i = 0; i < 8; i++)
            {
                Assert.That(Mode.BallLaunch, Is.EqualTo(run.Drill.Launches[i]));
                var (aim, power) = Good(run.Drill.Stroke.Value, Mode.BallLaunch); Strike(aim, power);
                Assert.That(controller.LastRecord.Result, Is.EqualTo("Perfect"));
                Assert.That(Mode.LastLanding, Is.EqualTo(AcademyLanding.Zone), "ball " + i + ", recipe " + run.Drill.Launches[i]);
                Assert.That(run.InZone, Is.EqualTo(i + 1));
                Drain(); if (i < 7) Next();
            }
        }

        [Test]
        public void AMistimedStroke_NeverCountsInTheZone()
        {
            Begin("academy-drop"); var (aim, power) = Good(AcademyStroke.Drop, 4);
            Strike(aim, power, -.6);
            Assert.That(controller.LastRecord.Result, Is.EqualTo("Failed"));
            Assert.That(Mode.LastLanding, Is.EqualTo(AcademyLanding.None)); Assert.That(Mode.Current.InZone, Is.Zero); Assert.That(Mode.Current.InTime, Is.Zero);
            Drain(); Next(); Strike(aim, power);
            Assert.That(Mode.Current.InZone, Is.EqualTo(1));
        }

        [Test]
        public void TheZoneAndTheHint_ShowFromTheFirstBall_AndTheNoteTellsWhereItWent()
        {
            Begin("academy-drop"); View.Tick();
            Assert.That(View.Shown, Is.True); Assert.That(View.Zone.ZMax, Is.EqualTo(Academy.DropDepth)); Assert.That(Note, Is.EqualTo("Bajo y suave"));
            var (aim, power) = Good(AcademyStroke.Drop, 4); Strike(aim, power); View.Tick();
            Assert.That(Note, Is.EqualTo("Perfecto"), "the timing first");
            Assert.That(Mode.LastLandingStep, Is.GreaterThan(app.Host.Current.Step));
            while (app.Host.IsRunning && app.Host.Current.Step < Mode.LastLandingStep) app.Host.Advance(StepReal);
            View.Tick(); Assert.That(Note, Is.EqualTo("¡En la zona!"), "then where it bounced");
            Drain(); Next(); View.Tick(); Assert.That(Note, Is.EqualTo("Bajo y suave"));
            Strike(new Vector2(3.2f, 3.6f), .8f); Drain(); View.Tick();
            Assert.That(Mode.LastLanding, Is.Not.EqualTo(AcademyLanding.Zone)); Assert.That(Note, Is.Not.EqualTo("Bajo y suave").And.Not.EqualTo("Perfecto").And.Not.Empty);
            Click("drill-exit"); View.Tick(); Assert.That(View.Shown, Is.False, "it goes with the drill");
        }

        [UnityTest]
        public IEnumerator TheHint_IsOnTheScreen_WhileTheBallComes()
        {
            Begin("academy-lob"); controller.enabled = true; app.Clock.Paused = true;
            yield return null; yield return null; yield return null;
            controller.enabled = false;
            var note = Find<Label>("shot-note");
            Assert.That(note.text, Is.EqualTo("Alto y al fondo")); Assert.That(Shown(note), Is.True);
        }

        [Test]
        public void TheDrillsOfToday_DrawNoZone_AndKeepTheirNote()
        {
            Click("menu-drill"); Refresh(); Click("drills-start"); View.Tick();
            Assert.That(Mode.Active, Is.True); Assert.That(View.Shown, Is.False);
            Strike(new Vector2(3.2f, 2.2f), .5f); Drain(); View.Tick();
            Assert.That(Note, Is.EqualTo("Perfecto")); Assert.That(View.Shown, Is.False);
        }

        [TestCase(6, 0, 3)] [TestCase(3, 2, 2)] [TestCase(1, 4, 1)] [TestCase(3, 1, 0)]
        public void TheEndCard_ShowsTheStars_AndKeepsTheBest(int zone, int timed, int expected)
        {
            Begin("academy-drop"); Play(zone, timed);
            Assert.That(Find("drill-end-stars"), Is.Not.Null); Assert.That(Shown(Find("drill-end-stars")) || Find("drill-end-stars").parent != null, Is.True);
            Assert.That(Find<Label>("drill-end-title").text, Is.EqualTo("Dejada"));
            Assert.That(Find<Label>("drill-end-row-intime-count").text, Is.EqualTo((zone + timed) + " de 8"));
            Assert.That(Find<Label>("drill-end-row-inzone-count").text, Is.EqualTo(zone + " de 8"));
            Assert.That(PersonalRecords.AcademyStars("academy-drop"), Is.EqualTo(expected));
            Assert.That(PersonalRecords.DrillBest("academy-drop"), Is.Null, "no «Perfecto» record for these");
            // A worse run keeps the best.
            Click("drill-end-repeat"); Refresh(); Assert.That(Mode.Current.Drill.Id, Is.EqualTo("academy-drop")); Play(0, 0);
            Assert.That(PersonalRecords.AcademyStars("academy-drop"), Is.EqualTo(expected));
            Click("drill-end-choose"); Refresh(); Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Academy), "back to the four strokes");
            Assert.That(Find<AcademyStars>("academy-stars-academy-drop").Count, Is.EqualTo(expected));
            Click("academy-back"); Refresh(); Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Drills));
        }

        [Test]
        public void ACutRun_KeepsNoStars_AndTheOldDrillsStillEndAsBefore()
        {
            Begin("academy-drop"); var (aim, power) = Good(AcademyStroke.Drop, 4); Strike(aim, power);
            Click("drill-exit"); Refresh();
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Menu)); Assert.That(PlayerPrefs.HasKey(PersonalRecords.AcademyKey("academy-drop")), Is.False);
            Click("menu-drill"); Refresh(); Click("drills-item-volley"); Click("drills-start"); Refresh();
            Assert.That(Mode.Current.Drill.Id, Is.EqualTo("volley"));
            for (int i = 0; i < 8; i++) { Drain(); if (i < 7) Next(); }
            flow.TickDrillEnd(0); flow.TickDrillEnd(Repeat + .1); Refresh();
            Assert.That(Find<Label>("drill-end-text").text, Is.EqualTo("8 pelotas jugadas.")); Assert.That(root.Q("drill-end-stars"), Is.Null);
            Assert.That(Find("drill-end-row-perfect"), Is.Not.Null);
            Click("drill-end-choose"); Refresh(); Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Drills));
        }

        [Test]
        public void ARefusedStart_StaysInTheAcademy_AndSaysSo()
        {
            OpenAcademy(); app.Tuning.Set("practice.enabled", 0);
            Click("academy-item-academy-lob"); Refresh();
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Academy)); Assert.That(app.Clock.Paused, Is.True);
            Assert.That(Find("academy-error").style.display.value, Is.EqualTo(DisplayStyle.Flex));
            app.Tuning.Set("practice.enabled", 1); Click("academy-item-academy-lob"); Refresh();
            Assert.That(Mode.Active, Is.True); Assert.That(Mode.Current.Drill.Id, Is.EqualTo("academy-lob"));
        }

        [Test]
        public void ClearingTheRecords_ClearsTheStars()
        {
            Assert.That(PersonalRecords.ApplyAcademy("academy-lob", 2), Is.EqualTo((true, 2))); Assert.That(PersonalRecords.ApplyAcademy("academy-lob", 1), Is.EqualTo((false, 2)));
            Assert.That(PersonalRecords.AcademyStars("academy-lob"), Is.EqualTo(2)); Assert.That(PersonalRecords.AllKeys(), Does.Contain(PersonalRecords.AcademyKey("academy-lob")));
        }
    }

    // The three screens at every phone size of the suite, in both languages.
    public sealed class ZAcademyLayoutTests : ZDeviceFixture
    {
        private static readonly Language[] Languages = { Language.Spanish, Language.English };
        private Language before, wanted;

        [SetUp] public void Remember() => before = Loc.Current;
        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            SceneManager.sceneLoaded -= Speak; Loc.Current = before;
            yield return Shutdown();
        }

        // The texts are read as the screens are built, right after the scene loads.
        private void Speak(Scene scene, LoadSceneMode mode) => Loc.Current = wanted;

        private IEnumerator Settle() { Refresh(); yield return null; yield return null; Refresh(); yield return null; }

        [UnityTest]
        public IEnumerator TheScreen_ThePlayAndTheEndCard_Fit([ValueSource(nameof(Phones))] PhoneScreen screen, [ValueSource(nameof(Languages))] Language language)
        {
            wanted = language; SceneManager.sceneLoaded += Speak;
            yield return Boot(screen, true);
            string context = phone + " " + language;
            Click("menu-drill"); yield return Settle(); AssertFits("drills-layer", context);
            Assert.That(Find("drills-academy"), Is.Not.Null); Click("drills-academy"); yield return Settle();
            AssertFits("academy-layer", context);
            var buttons = Find("academy-layer").Query<Button>().ToList().Where(Shown).ToList();
            Assert.That(buttons.Count, Is.EqualTo(5));
            foreach (var button in buttons) { Assert.That(button.worldBound.height, Is.GreaterThanOrEqualTo(44), context + button.name); Assert.That(button.worldBound.width, Is.GreaterThanOrEqualTo(44), context + button.name); }
            app.Tuning.Set("practice.enabled", 0); Click("academy-item-academy-cross"); yield return Settle(); AssertFits("academy-layer", context + " error"); app.Tuning.Set("practice.enabled", 1);
            Click("academy-item-academy-cross"); yield return Settle(); AssertFits("boot-header", context);
            var run = app.ShotDrill.Current; double repeat = app.Tuning.Applied.Get("practice.repeatSeconds");
            while (!run.Finished)
            {
                Assert.That(Drive(() => !app.Host.IsRunning), Is.True); app.Practice.Tick(0);
                if (!run.Finished) app.Practice.Tick(repeat + .1);
            }
            flow.TickDrillEnd(0); flow.TickDrillEnd(repeat + .1); yield return Settle();
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.DrillEnd)); AssertFits("drill-end-layer", context);
        }
    }
}

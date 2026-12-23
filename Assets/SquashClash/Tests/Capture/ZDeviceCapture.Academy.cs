using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using SquashClash.Core.Localization;
using SquashClash.Core.Shot;
using SquashClash.Core.Simulation;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Shot;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
namespace SquashClash.Capture
{
    // «Academia de golpes» (spec 2026-12-23): the way in, the four strokes, each zone with a ball on its way, a ball that landed and the end
    // card, at 375x667 and 402x874. The screen and the end card also in English.
    // Run: scripts/capture.sh <set> <dir> ZDeviceCapture.AcademyShots
    public sealed partial class ZDeviceCapture
    {
#if UNITY_EDITOR
        [UnityTest]
        public IEnumerator AcademyShots()
        {
            Application.targetFrameRate = 60;
            PersonaDirectory(); written.Clear();
            var restore = PersonaPreferences();
            var kept = new (bool has, int value)[Academy.Drills.Count];
            for (int i = 0; i < kept.Length; i++) { string key = PersonalRecords.AcademyKey(Academy.Drills[i].Id); kept[i] = (PlayerPrefs.HasKey(key), PlayerPrefs.GetInt(key, 0)); }
            SceneManager.sceneLoaded += SelectCareerLanguage;
            try
            {
                foreach (var each in PersonaPhones)
                    foreach (var language in new[] { Language.Spanish, Language.English })
                    {
                        phone = each; careerLanguage = language; index = language == Language.Spanish ? 0 : 20;
                        for (int i = 0; i < kept.Length; i++) PlayerPrefs.SetInt(PersonalRecords.AcademyKey(Academy.Drills[i].Id), 3 - i);
                        PlayerPrefs.SetInt("sc.firstRun.guidedRally", 2);
                        yield return Boot();
                        flow.enabled = app.Practice.enabled = false;
                        Click("menu-drill"); flow.Refresh();
                        if (language == Language.Spanish) yield return Shoot("entrena");
                        Click("drills-academy"); flow.Refresh(); yield return Shoot("academia");
                        for (int i = 0; i < Academy.Drills.Count; i++)
                        {
                            var drill = Academy.Drills[i];
                            if (language == Language.English && i > 0) break;
                            Click("academy-item-" + drill.Id); flow.Refresh();
                            yield return AcademyUntil(controller.Plan.TStarStep - 60); AcademyNote(); yield return null; yield return Shoot("zona-" + drill.Id);
                            if (i == 0)
                            {
                                yield return AcademyStroke(new Vector2(1.2f, 1f), .15f); yield return null; AcademyNote(); yield return null;
                                yield return Shoot("cayo");
                                yield return AcademyFinish(4, 2);
                                yield return Shoot("cierre");
                                Click("drill-end-choose"); flow.Refresh();
                            }
                            else { Click("drill-exit"); flow.Refresh(); Click("menu-drill"); flow.Refresh(); Click("drills-academy"); flow.Refresh(); }
                        }
                        yield return Shutdown();
                    }
            }
            finally
            {
                SceneManager.sceneLoaded -= SelectCareerLanguage;
                for (int i = 0; i < kept.Length; i++) { string key = PersonalRecords.AcademyKey(Academy.Drills[i].Id); if (kept[i].has) PlayerPrefs.SetInt(key, kept[i].value); else PlayerPrefs.DeleteKey(key); }
                restore();
            }
            Assert.That(written.Count, Is.EqualTo(PersonaPhones.Length * 12));
            foreach (var path in written) Assert.That(new FileInfo(path).Length, Is.GreaterThan(2000), path);
        }

        // The controller, which these captures switch off to drive the ball by hand, is what shows the note every frame.
        private void AcademyNote() => app.GetComponent<ShotNoteView>().SetVisible(app.Tuning.Applied.GetBool("timing.showNotes"));

        private IEnumerator AcademyUntil(double step)
        {
            for (int i = 0; i < 3000 && app.Host.Current.Step < step; i++) { app.Host.Advance(StepReal); controller.ProcessPending(); if (i % 8 == 0) yield return null; }
        }

        // One stroke in time, and the ball until it landed.
        private IEnumerator AcademyStroke(Vector2 aim, float power)
        {
            var time = SimTime.FromSteps(controller.Plan.TStarStep);
            Assert.That(app.Host.ClockMap.TrySimToReal(time.Step, time.Fraction, out double release), Is.True);
            for (int i = 0; i < 3000 && app.Host.ObservedRealTime < release; i++) { app.Host.Advance(Math.Min(StepReal, release - app.Host.ObservedRealTime)); controller.ProcessPending(); }
            controller.Enqueue(new ClosedGesture(app.Host.LaunchId, Guid.NewGuid().ToString("N"), 1, app.Host.LaunchRealTime + .01, release, true,
                GestureOutcome.Swing, aim, power, app.Host.ActiveConfig.Source, "academy-capture", release));
            controller.ProcessPending();
            for (int i = 0; i < 1200 && controller.WaitingForContact && app.Host.IsRunning; i++) app.Host.Advance(StepReal);
            for (int i = 0; i < 6000 && app.Host.IsRunning && app.Host.Current.Step < app.ShotDrill.LastLandingStep + 4; i++) { app.Host.Advance(StepReal); if (i % 8 == 0) yield return null; }
        }

        private IEnumerator AcademyFinish(int zone, int timed)
        {
            double repeat = app.Tuning.Applied.Get("practice.repeatSeconds");
            for (int i = 0; i < 7; i++)
            {
                for (int k = 0; k < 6000 && app.Host.IsRunning; k++) app.Host.Advance(StepReal);
                app.Practice.Tick(0); app.Practice.Tick(repeat + .1);
                bool low = app.ShotDrill.BallLaunch % 2 == 0;
                if (i < zone) yield return AcademyStroke(new Vector2(low ? 1.2f : 5.2f, 1f), .15f);
                else if (i < zone + timed) yield return AcademyStroke(new Vector2(3.2f, 3.6f), .8f);
            }
            for (int k = 0; k < 6000 && app.Host.IsRunning; k++) app.Host.Advance(StepReal);
            app.Practice.Tick(0);
            Assert.That(app.ShotDrill.Current.Finished, Is.True);
            flow.TickDrillEnd(0); flow.TickDrillEnd(repeat + .1); flow.Refresh();
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.DrillEnd));
        }
#endif
    }
}

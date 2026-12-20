using System.Collections;
using NUnit.Framework;
using SquashClash.Core.Rally;
using SquashClash.Core.Shot;
using SquashClash.Runtime.Shot;
using SquashClash.Runtime.Visual;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace SquashClash.Runtime.Tests
{
    public sealed class ZAssistedShotTests : ZDeviceFixture
    {
        private const string Key = "sc.shot.assisted";
        private int? saved;

        [SetUp] public void Save()
        {
            saved = PlayerPrefs.HasKey(Key) ? PlayerPrefs.GetInt(Key) : (int?)null;
            PlayerPrefs.DeleteKey(Key);
        }

        [UnityTearDown] public IEnumerator Restore()
        {
            try { yield return Shutdown(); }
            finally
            {
                if (saved.HasValue) PlayerPrefs.SetInt(Key, saved.Value);
                else PlayerPrefs.DeleteKey(Key);
                PlayerPrefs.Save();
            }
        }

        [UnityTest] public IEnumerator SettingsOptIn()
        {
            yield return Boot(Phones[0], true);
            Click("menu-settings");
            yield return null;
            const string id = "settings-assisted-shot";
            Assert.That(Find<Button>(id).text, Is.EqualTo("Golpe asistido: no"));
            Click(id);
            Assert.That(PlayerPrefs.GetInt(Key), Is.EqualTo(1));
            Assert.That(Find<Button>(id).text, Is.EqualTo("Golpe asistido: sí"));
            Click(id);
            Assert.That(PlayerPrefs.GetInt(Key), Is.Zero);
        }

        [UnityTest] public IEnumerator EarlyReleaseAndSide([Values(false, true)] bool assisted)
        {
            yield return Boot(Phones[2], false);
            if (assisted) PlayerPrefs.SetInt(Key, 1);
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
            var caption = app.GetComponent<ReceptionCaptionView>();
            caption.Tick();
            Assert.That(caption.IsShown, Is.EqualTo(assisted));
            if (assisted)
            {
                Assert.That(Find<Label>("ring-caption").text, Is.EqualTo(plan.Side == StrokeSide.Drive ? "Drive" : "Revés"));
                Handedness.Left = true;
                caption.Tick();
                Assert.That(Find<Label>("ring-caption").text, Is.EqualTo(plan.Side == StrokeSide.Drive ? "Revés" : "Drive"));
            }

            Assert.That(app.Host.ClockMap.TrySimToReal(plan.KIn.Step, plan.KIn.Fraction, out double kin), Is.True);
            double release = kin - .035;
            while (app.Host.ObservedRealTime + StepReal < release)
            {
                app.Host.Advance(StepReal);
                controller.ProcessPending();
                rally.Tick();
            }
            app.Host.Advance(release - app.Host.ObservedRealTime);
            controller.Enqueue(new ClosedGesture(app.Host.LaunchId, "early", 1, release - .05, release, true,
                GestureOutcome.Swing, new Vector2(3.2f, 2.2f), .5f, controller.Snapshot.Reception, "fixture", release));
            controller.ProcessPending();
            Assert.That(controller.LastRecord.Result, Is.EqualTo(assisted ? "Valid" : "Failed"));
            Assert.That(controller.LastRecord.EarlyGeometry, Is.EqualTo(assisted));
            rally.StopMode();
            Assert.That(controller.ServeReceptionEarlyMs, Is.Zero);
        }
    }
}

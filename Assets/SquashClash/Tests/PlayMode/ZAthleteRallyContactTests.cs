using System.Collections;
using NUnit.Framework;
using SquashClash.Core.Rally;
using SquashClash.Runtime.Shot;
using SquashClash.Runtime.Visual;
using UnityEngine;
using UnityEngine.TestTools;

namespace SquashClash.Runtime.Tests
{
    public sealed class ZAthleteRallyContactTests : ZFirstRunFixture
    {
        private bool left, savedHand;

        [UnitySetUp]
        public IEnumerator Setup()
        {
            left = Handedness.Left;
            savedHand = PlayerPrefs.HasKey(Handedness.Key);
            yield return Boot(false);
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            Handedness.Left = left;
            if (!savedHand) PlayerPrefs.DeleteKey(Handedness.Key);
            yield return Shutdown();
        }

        [TestCase(false)]
        [TestCase(true)]
        public void RacketMeetsTheDeliveredBallAndWristInTheExistingContactKey(bool leftHand)
        {
            Handedness.Left = leftHand;
            app.Clock.Paused = false;
            rally.Autopilot = true;
            rally.AutopilotTimingSigmaMs = 0;
            rally.Seed = 9;
            rally.RandomStyles = true;
            rally.StyleCounter = 1;
            rally.StyleOverride = RivalStyleId.Fondista;
            Assert.That(rally.StartMatch(), Is.True);
            var swing = app.GetComponent<SwingView>();
            var actor = app.Players.Human.Find("Figure").GetComponent<CharacterView>();
            var fx = app.GetComponent<StrokeFx>();

            // Reach a real return. As in ZDeviceCapture, hold the simulation on delivery
            // while the presentation advances through the existing 60 ms reach.
            for (int i = 0; i < 12000; i++)
            {
                app.Host.Advance(StepReal);
                controller.ProcessPending();
                rally.Tick();
                if (controller.LastPresentation?.HasContact == true) break;
                swing.Tick(StepReal);
                fx.Tick((float)StepReal);
                actor.Animate((float)StepReal);
            }
            Assert.That(controller.LastPresentation?.HasContact, Is.True);
            var delivery = controller.LastPresentation.Value;
            Assert.That(app.Host.TryGetHistoricalState(delivery.ContactStep, out var ball), Is.True);
            Assert.That(delivery.ContactPosition, Is.EqualTo(ball.Position));
            var world = app.Players.Human.position;
            var body = rally.Human.Position;
            var rendered = app.Host.RenderPosition;
            var racket = actor.transform.Find("Racket");
            var arm = actor.transform.Find(leftHand ? "ForearmR" : "ForearmL");
            actor.Animate(0);
            const int samples = 6;
            float dt = SwingView.ReachSeconds / samples;
            for (int i = 0; i < samples; i++)
            {
                swing.Tick(dt);
                fx.Tick(dt);
                actor.Animate(dt);
            }

            Assert.That(swing.Phase, Is.EqualTo(SwingPhase.Impact));
            Assert.That(Vector3.Distance(racket.position, ball.Position), Is.LessThanOrEqualTo(.005f));
            Assert.That(Vector3.Distance(racket.position, swing.Rig.Find("Racket").position), Is.LessThanOrEqualTo(.005f));
            Assert.That(actor.RacketHand, Is.EqualTo(leftHand ? -1 : 1));
            var grip = racket.position - racket.forward * .32f;
            Assert.That(Vector3.Distance(arm.TransformPoint(Vector3.up), grip), Is.LessThanOrEqualTo(.005f));
            Assert.That(app.Players.Human.position, Is.EqualTo(world));
            Assert.That(rally.Human.Position, Is.EqualTo(body));
            Assert.That(app.Host.RenderPosition, Is.EqualTo(rendered));
        }
    }
}

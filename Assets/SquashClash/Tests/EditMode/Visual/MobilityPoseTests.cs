using NUnit.Framework;
using SquashClash.Runtime.Visual;
using UnityEngine;

namespace SquashClash.Core.Tests.Visual
{
    // SP-94 player mobility (spec 2026-12-21-player-mobility-animations, section 7, criteria 1-5): the pure curves.
    // RED-first: the skeleton returns zeros.
    public sealed class MobilityPoseTests
    {
        private const float Tick = 1f / 120;
        private static MobilityInput Idle(float front = 5.5f) => new MobilityInput { Waiting = true, FrontDistance = front };
        private static MobilityInput Running(float front = 5.5f) => new MobilityInput { OwnReception = true, Approaching = true, FrontDistance = front };

        // ---- criterion 1: split step ----
        [Test] public void SplitStep_RisesThenLandsLowAndWide_ThenSettlesToZero()
        {
            var pose = new MobilityPose();
            pose.TriggerSplit();
            float t = 0, atRise = float.NaN, lowest = 0, widest = 0, previous = 0, largestStep = 0;
            bool stepping = false;
            while (t < MobilityPose.SplitSeconds + MobilityPose.SplitSettleSeconds + .05f)
            {
                pose.Step(Tick, Idle());
                t += Tick;
                stepping |= pose.SplitStepping;
                if (float.IsNaN(atRise) && t >= .2f * MobilityPose.SplitSeconds) atRise = pose.SplitHip;
                lowest = Mathf.Min(lowest, pose.SplitHip);
                widest = Mathf.Max(widest, pose.SplitOpen);
                largestStep = Mathf.Max(largestStep, Mathf.Abs(pose.SplitHip - previous));
                previous = pose.SplitHip;
            }
            Assert.That(stepping, Is.True, "the split step is reported while it runs");
            Assert.That(atRise, Is.GreaterThan(.03f), "it unweights first: the hip rises");
            Assert.That(lowest, Is.LessThan(-.05f), "then it lands low, knees bent");
            Assert.That(widest, Is.GreaterThanOrEqualTo(.9f), "with the feet wide open at the landing");
            Assert.That(largestStep, Is.LessThanOrEqualTo(.012f), "continuous: no 120 Hz step moves the hip more than 1.2 cm");
            Assert.That(pose.SplitHip, Is.EqualTo(0).Within(1e-5f));
            Assert.That(pose.SplitOpen, Is.EqualTo(0).Within(1e-5f));
            Assert.That(pose.SplitStepping, Is.False);
        }

        // ---- criterion 2: early preparation ----
        [Test] public void EarlyPrep_ArmsWithinAQuarterSecondOfRunningToTheBall_AndReleasesWithoutRising()
        {
            var pose = new MobilityPose();
            for (int i = 0; i < 30; i++) pose.Step(Tick, Running());
            Assert.That(pose.EarlyPrep, Is.GreaterThanOrEqualTo(.95f), "armed within 0.25 s of the run");
            float previous = pose.EarlyPrep;
            for (int i = 0; i < 42; i++)
            {
                pose.Step(Tick, Idle());
                Assert.That(pose.EarlyPrep, Is.LessThanOrEqualTo(previous + 1e-6f), "it only goes down once the run ends");
                previous = pose.EarlyPrep;
            }
            Assert.That(pose.EarlyPrep, Is.EqualTo(0).Within(1e-5f), "released within 0.35 s");
        }

        [Test] public void EarlyPrep_StaysAtZero_WhileTheOpponentReceives()
        {
            var pose = new MobilityPose();
            var input = new MobilityInput { OwnReception = false, Approaching = true, FrontDistance = 5.5f };
            float highest = 0;
            for (int i = 0; i < 60; i++) { pose.Step(Tick, input); highest = Mathf.Max(highest, pose.EarlyPrep); }
            Assert.That(highest, Is.EqualTo(0), "a run while the other player is to hit is a recovery, not a preparation");
            // Guard: it does arm on the player's own reception (so the zero above is not a dead property).
            for (int i = 0; i < 60; i++) pose.Step(Tick, Running());
            Assert.That(pose.EarlyPrep, Is.GreaterThan(.9f));
        }

        // ---- criterion 3: how far forward ----
        [Test] public void Frontness_IsFullNearTheFrontWall_HalfAtTwoPointNine_AndZeroAtTheT()
        {
            Assert.That(MobilityPose.Frontness(1.5f), Is.EqualTo(1).Within(1e-6f));
            Assert.That(MobilityPose.Frontness(2.9f), Is.EqualTo(.5f).Within(.01f));
            Assert.That(MobilityPose.Frontness(5.5f), Is.EqualTo(0).Within(1e-6f));
        }

        // ---- criterion 4: lunge ----
        [Test] public void Lunge_PeaksQuicklyOnAShortBall_AndIsGoneAfterThreeQuartersOfASecond()
        {
            var pose = new MobilityPose();
            pose.TriggerStroke();
            float t = 0, peakBy = 0, previous = 0, largestStep = 0;
            while (t < .76f)
            {
                pose.Step(Tick, Idle(1.8f));
                t += Tick;
                if (t <= .16f) peakBy = Mathf.Max(peakBy, pose.Lunge);
                largestStep = Mathf.Max(largestStep, Mathf.Abs(pose.Lunge - previous));
                previous = pose.Lunge;
            }
            Assert.That(peakBy, Is.GreaterThanOrEqualTo(.95f), "a full lunge by 0.16 s on a short ball");
            Assert.That(largestStep, Is.LessThanOrEqualTo(.2f), "no 120 Hz step changes the weight by more than 0.2");
            Assert.That(pose.Lunge, Is.EqualTo(0).Within(1e-5f), "released by 0.75 s");
        }

        [Test] public void Lunge_StaysFlat_OnABallAtTheBack()
        {
            var pose = new MobilityPose();
            pose.TriggerStroke();
            float highest = 0;
            for (int i = 0; i < 90; i++) { pose.Step(Tick, Idle(6f)); highest = Mathf.Max(highest, pose.Lunge); }
            Assert.That(highest, Is.LessThanOrEqualTo(.01f));
            // Guard: the same stroke near the front wall does lunge.
            pose.TriggerStroke();
            for (int i = 0; i < 24; i++) pose.Step(Tick, Idle(1.8f));
            Assert.That(pose.Lunge, Is.GreaterThan(.9f));
        }

        // ---- criterion 5: recovery ----
        [Test] public void Recover_RisesWhileReturningToTheT_FallsContinuously_AndAPauseFreezesEverything()
        {
            var pose = new MobilityPose();
            var back = new MobilityInput { Recovering = true, FrontDistance = 4f };
            for (int i = 0; i < 36; i++) pose.Step(Tick, back);
            Assert.That(pose.Recover, Is.EqualTo(1).Within(1e-5f), "fully in the recovery within 0.3 s");
            pose.TriggerSplit();
            pose.TriggerStroke();
            pose.Step(Tick, Running(1.8f));
            float hip = pose.SplitHip, lunge = pose.Lunge, prep = pose.EarlyPrep, recover = pose.Recover, ready = pose.Ready;
            for (int i = 0; i < 20; i++) pose.Step(0, Idle(1.8f));
            Assert.That(pose.SplitHip, Is.EqualTo(hip));
            Assert.That(pose.Lunge, Is.EqualTo(lunge));
            Assert.That(pose.EarlyPrep, Is.EqualTo(prep));
            Assert.That(pose.Recover, Is.EqualTo(recover));
            Assert.That(pose.Ready, Is.EqualTo(ready));
            float previous = pose.Recover;
            for (int i = 0; i < 36; i++)
            {
                pose.Step(Tick, Idle());
                Assert.That(previous - pose.Recover, Is.LessThanOrEqualTo(Tick / MobilityPose.RecoverSeconds + 1e-5f), "no cut");
                previous = pose.Recover;
            }
            Assert.That(pose.Recover, Is.EqualTo(0).Within(1e-5f));
        }

        [Test] public void Ready_EasesIntoTheWaitingStance_InsteadOfSnapping()
        {
            var pose = new MobilityPose();
            pose.Step(Tick, Idle());
            Assert.That(pose.Ready, Is.GreaterThan(0).And.LessThan(.1f), "one tick in, the waiting stance has only begun");
            for (int i = 0; i < 36; i++) pose.Step(Tick, Idle());
            Assert.That(pose.Ready, Is.EqualTo(1).Within(1e-5f));
        }

        // ---- fix 1 (PlayMode 4be1de4b, ZPointSummaryTests): a trigger never drawn before the point ended does not play ----
        [Test] public void AfterThePointIsOver_ASplitStepOrLungeNeverDrawn_IsDropped()
        {
            var pose = new MobilityPose();
            pose.TriggerSplit();
            pose.TriggerStroke();
            var over = new MobilityInput { PointOver = true, Waiting = true, FrontDistance = 1.8f };
            for (int i = 0; i < 60; i++)
            {
                pose.Step(Tick, over);
                Assert.That(pose.SplitStepping, Is.False, "tick " + i + ": the point is over before the split step was ever drawn");
                Assert.That(pose.SplitHip, Is.EqualTo(0), "tick " + i);
                Assert.That(pose.SplitOpen, Is.EqualTo(0), "tick " + i);
                Assert.That(pose.Lunge, Is.EqualTo(0), "tick " + i + ": nor the lunge");
            }
        }

        [Test] public void AfterThePointIsOver_ASplitStepOrLungeAlreadyUnderway_FinishesItsCurveWithoutACut()
        {
            var pose = new MobilityPose();
            pose.TriggerSplit();
            pose.TriggerStroke();
            for (int i = 0; i < 12; i++) pose.Step(Tick, Idle(1.8f)); // 0.1 s drawn while the point is live
            float hip = pose.SplitHip, open = pose.SplitOpen, lunge = pose.Lunge, largestHip = 0, largestLunge = 0;
            Assert.That(open, Is.GreaterThan(.5f), "precondition: the split step is underway");
            Assert.That(lunge, Is.GreaterThan(.5f), "precondition: the lunge is underway");
            var over = new MobilityInput { PointOver = true, Waiting = true, FrontDistance = 1.8f };
            pose.Step(Tick, over);
            Assert.That(pose.SplitOpen, Is.GreaterThan(.5f), "the point ending does not cut a split step that is showing");
            Assert.That(pose.Lunge, Is.GreaterThan(.5f), "nor a lunge that is showing");
            Assert.That(Mathf.Abs(pose.SplitHip - hip), Is.LessThanOrEqualTo(.012f));
            hip = pose.SplitHip; lunge = pose.Lunge;
            for (int i = 0; i < 90; i++)
            {
                pose.Step(Tick, over);
                largestHip = Mathf.Max(largestHip, Mathf.Abs(pose.SplitHip - hip));
                largestLunge = Mathf.Max(largestLunge, Mathf.Abs(pose.Lunge - lunge));
                hip = pose.SplitHip; lunge = pose.Lunge;
            }
            Assert.That(largestHip, Is.LessThanOrEqualTo(.012f));
            Assert.That(largestLunge, Is.LessThanOrEqualTo(.2f));
            Assert.That(pose.SplitOpen + pose.Lunge, Is.EqualTo(0).Within(1e-5f), "both have finished by 0.85 s");
        }

        [Test] public void Serving_ClearsEveryMobilityState()
        {
            var pose = new MobilityPose();
            pose.TriggerSplit();
            pose.TriggerStroke();
            for (int i = 0; i < 6; i++) pose.Step(Tick, Running(1.8f));
            Assert.That(pose.Lunge + pose.EarlyPrep, Is.GreaterThan(.1f), "precondition: something is posed");
            pose.Step(Tick, new MobilityInput { Serving = true, FrontDistance = 1.8f });
            Assert.That(pose.SplitHip, Is.EqualTo(0));
            Assert.That(pose.SplitOpen, Is.EqualTo(0));
            Assert.That(pose.Lunge, Is.EqualTo(0));
            Assert.That(pose.EarlyPrep, Is.EqualTo(0));
            Assert.That(pose.SplitStepping, Is.False);
        }
    }
}

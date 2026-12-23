using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using SquashClash.Core.Config;
using SquashClash.Core.Rally;
using SquashClash.Core.Shot;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Shot;
using SquashClash.Runtime.Visual;
using UnityEngine;
using UnityEngine.TestTools;
using Shape = SquashClash.Runtime.Visual.CharacterView.StrokeShape;

namespace SquashClash.Runtime.Tests
{
    // One figure over one stroke, frame by frame, from the contact on.
    internal sealed class StrokeTrace
    {
        public readonly List<float> Age = new List<float>(), Yaw = new List<float>(), Grip = new List<float>();
        public readonly List<Vector3> Hip = new List<Vector3>(), Racket = new List<Vector3>(), BackShoe = new List<Vector3>();
        public readonly List<Quaternion> Trunk = new List<Quaternion>();
        public readonly List<FollowThrough> Follow = new List<FollowThrough>();
        public float Sign, Power;
        public Shape Shape;

        public void Read(CharacterView figure, float age)
        {
            Age.Add(age); Yaw.Add(figure.Yaw); Grip.Add(figure.GripGap); Follow.Add(figure.Follow);
            var torso = figure.transform.Find("Torso");
            Hip.Add(torso.localPosition); Trunk.Add(torso.localRotation);
            Racket.Add(figure.transform.Find("Racket").localPosition);
            // The foot that does not step into the stroke.
            BackShoe.Add(figure.ShoeLocal(figure.RacketSign < 0 ? 1 : 0));
            Sign = figure.RacketSign; Power = figure.StrokePower; Shape = figure.Shape;
        }

        public int At(float age) { int best = 0; for (int i = 0; i < Age.Count; i++) if (Mathf.Abs(Age[i] - age) < Mathf.Abs(Age[best] - age)) best = i; return best; }
        public float Heading(int i) { var f = Trunk[i] * Vector3.forward; return Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg; }
    }

    // The human's stroke on a real accepted and delivered order (spec 2026-12-21-pase-pro-3d-show-court, section 2.4, criteria 20, 21 and 23).
    public sealed class ZFollowThroughTests : ZFirstRunFixture
    {
        private const float Frame = 1f / 60;
        private SwingView swing;
        private StrokeFx fx;
        private CharacterView human;
        private bool wasLeft;

        [UnitySetUp]
        public IEnumerator Setup()
        {
            wasLeft = Handedness.Left;
            FollowThroughPose.Enabled = true;
            yield return Boot(false);
            swing = app.GetComponent<SwingView>(); fx = app.GetComponent<StrokeFx>();
            human = app.Players.Human.Find("Figure").GetComponent<CharacterView>();
            yield return null; yield return null;
            swing.enabled = fx.enabled = human.enabled = false;
            app.Players.Rival.Find("Figure").GetComponent<CharacterView>().enabled = false;
            app.Clock.Paused = false;
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            FollowThroughPose.Enabled = true;
            yield return Shutdown();
            Handedness.Left = wasLeft;
        }

        private void Deliver(StrokeSide side, float height, float power)
        {
            bool found = false;
            foreach (double x in new[] { 3.2, 1.0, .6, .4, 5.0, 5.8, 2.0, 4.0, .8, 1.5, 2.6, 3.8, 4.6 })
            {
                app.Tuning.Set("human.x", x); app.LaunchCurrent();
                if (controller.Plan.Exists && controller.Plan.Side == side) { found = true; break; }
            }
            Assert.That(found, Is.True, "a practice position on the side " + side);
            Assert.That(app.Host.ClockMap.TrySimToReal(controller.Plan.TStarStep, 0, out double release), Is.True);
            for (int i = 0; i < 1500 && app.Host.ObservedRealTime + StepReal < release - 1e-10; i++) app.Host.Advance(StepReal);
            double rest = release - app.Host.ObservedRealTime;
            if (rest > 0) app.Host.Advance(rest);
            controller.Enqueue(new ClosedGesture(app.Host.LaunchId, "follow-" + app.Host.LaunchId, 1, app.Host.LaunchRealTime + .01, release, true,
                GestureOutcome.Swing, new Vector2(3.2f, height), power, app.Host.ActiveConfig.Source, "follow-through fixture", release));
            controller.ProcessPending();
            Assert.That(controller.LastRecord, Is.Not.Null);
            Assert.That(controller.LastRecord.Applied, Is.True, controller.LastRecord.Reason);
            Assert.That(swing.Phase, Is.EqualTo(SwingPhase.Impact));
        }

        private StrokeTrace Strike(bool left, bool backhand, float height, float power, float seconds = .62f)
        {
            Handedness.Left = left;
            for (int i = 0; i < 90; i++) { swing.Tick(Frame); fx.Tick(Frame); human.Animate(Frame); } // whatever came before is over
            Deliver(left == backhand ? StrokeSide.Drive : StrokeSide.Backhand, height, power);
            var trace = new StrokeTrace();
            human.Animate(0); trace.Read(human, 0);
            for (float age = Frame; age <= seconds + 1e-4f; age += Frame) { swing.Tick(Frame); fx.Tick(Frame); human.Animate(Frame); trace.Read(human, age); }
            return trace;
        }

        // The pose each finish aims for, as E1 and SP-63 drew it: this pass does not move it.
        private static Vector3 Finish(StrokeTrace t, bool left)
        {
            bool across = (left ? 1 : -1) != t.Sign;
            float s = t.Sign, p = Mathf.Clamp01(t.Power);
            if (t.Shape == Shape.Lob) return new Vector3(-s * (across ? .35f : .18f), 1.84f + .13f * p, -.40f);
            return across ? CharacterView.BackhandFinishPose(s, p) : new Vector3(-s * .28f, 1.40f, -.52f) + new Vector3(-s * .22f, .36f, -.14f) * (p - .35f);
        }

        [TestCase(false, false, false)]
        [TestCase(false, true, false)]
        [TestCase(true, false, false)]
        [TestCase(true, true, false)]
        [TestCase(false, false, true)]
        [TestCase(false, true, true)]
        [TestCase(true, false, true)]
        [TestCase(true, true, true)]
        public void TheRacket_ReachesItsFinish_BeforeItComesBack(bool left, bool backhand, bool lob)
        {
            var trace = Strike(left, backhand, lob ? 3.65f : 1.7f, .65f);
            Assert.That(trace.Shape, Is.EqualTo(lob ? Shape.Lob : Shape.Drive));
            Vector3 finish = Finish(trace, left), exit = trace.Racket[trace.At(.12f)];
            float nearest = float.MaxValue;
            for (int i = trace.At(.12f); i < trace.Age.Count; i++) nearest = Mathf.Min(nearest, Vector3.Distance(trace.Racket[i], finish));
            float reached = 1 - nearest / Vector3.Distance(exit, finish);
            TestContext.WriteLine($"FINISH left={left} backhand={backhand} lob={lob} reached={reached:F3}");
            Assert.That(reached, Is.GreaterThanOrEqualTo(.85f), "the stroke is finished, not cut short");
        }

        [TestCase(false, false)]
        [TestCase(false, true)]
        [TestCase(true, false)]
        [TestCase(true, true)]
        public void TheTrunk_GoesOnTurningWithTheStroke_AndYawKeepsItsMeaning(bool left, bool backhand)
        {
            FollowThroughPose.Enabled = false; var before = Strike(left, backhand, 1.7f, 1);
            FollowThroughPose.Enabled = true; var after = Strike(left, backhand, 1.7f, 1);
            int peak = after.At(FollowThroughPose.PeakSeconds), window = after.At(.12f);
            for (int i = 0; i <= window; i++)
            {
                Assert.That(Quaternion.Angle(before.Trunk[i], after.Trunk[i]), Is.LessThan(.6f), "the contact window keeps its trunk, at " + after.Age[i]);
                Assert.That(after.Follow[i].Twist, Is.Zero, "at " + after.Age[i]);
            }
            float extra = Mathf.DeltaAngle(before.Heading(peak), after.Heading(peak)) * Mathf.Sign(before.Yaw[peak]);
            Assert.That(extra, Is.InRange(6f, 13f), "the shoulders pass the turn they had, the same way");
            for (int i = 0; i < after.Age.Count; i++) Assert.That(after.Yaw[i], Is.EqualTo(before.Yaw[i]).Within(.6f), "Yaw is the turn it always was, at " + after.Age[i]);
            Assert.That(before.Hip[peak].z - after.Hip[peak].z, Is.InRange(.02f, .06f), "the hip goes through the ball, toward the front wall");
            Assert.That(after.BackShoe[peak].y - before.BackShoe[peak].y, Is.GreaterThan(.015f), "and the back heel comes off the floor");
            int last = after.Age.Count - 1;
            Assert.That(Quaternion.Angle(before.Trunk[last], after.Trunk[last]), Is.LessThan(1f), "back to the pose of always");
        }

        [Test]
        public void TheHand_KeepsTheGrip_ThroughTheWholeStroke()
        {
            foreach (bool backhand in new[] { false, true })
            {
                FollowThroughPose.Enabled = false; var before = Strike(false, backhand, 1.7f, 1);
                FollowThroughPose.Enabled = true; var after = Strike(false, backhand, 1.7f, 1);
                Assert.That(after.Follow[after.At(FollowThroughPose.PeakSeconds)].Twist, Is.GreaterThan(6), "the trunk is turning");
                for (int i = 0; i < after.Age.Count; i++)
                    Assert.That(after.Grip[i], Is.LessThanOrEqualTo(Mathf.Max(.01f, before.Grip[i] + .005f)), (backhand ? "backhand" : "forehand") + " at " + after.Age[i]);
            }
        }

        [Test]
        public void APausedStroke_StaysStill()
        {
            Strike(false, false, 1.7f, 1, .3f);
            Assert.That(human.Follow.Twist, Is.GreaterThan(6), "stopped in the middle of the follow-through");
            var figure = human.transform;
            var held = new List<(Vector3, Quaternion)>();
            foreach (Transform part in figure) held.Add((part.localPosition, part.localRotation));
            for (int i = 0; i < 30; i++) human.Animate(0);
            for (int i = 0; i < figure.childCount; i++)
            {
                Assert.That(Vector3.Distance(figure.GetChild(i).localPosition, held[i].Item1), Is.LessThan(1e-5f), figure.GetChild(i).name);
                Assert.That(Quaternion.Angle(figure.GetChild(i).localRotation, held[i].Item2), Is.LessThan(.05f), figure.GetChild(i).name);
            }
        }
    }

    // The rival gets the same finish, without a game around it.
    public sealed class ZRivalFollowThroughTests
    {
        private const float Frame = 1f / 60;
        private GameObject root;

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            FollowThroughPose.Enabled = true;
            if (root != null) Object.Destroy(root);
            yield return null;
        }

        private StrokeTrace Swing(StrokeSide side, bool contact, bool enabled)
        {
            if (root != null) Object.DestroyImmediate(root);
            FollowThroughPose.Enabled = enabled;
            root = new GameObject("Rival follow-through");
            var players = root.AddComponent<PlaceholderPlayers>();
            players.Apply(PresetCodec.LoadDefault(Resources.Load<TextAsset>("DefaultPreset").text));
            var figure = players.Rival.Find("Figure").GetComponent<CharacterView>();
            figure.enabled = false;
            for (int i = 0; i < 60; i++) figure.Animate(Frame);
            figure.ShowRivalSwing(side, contact, false, 0);
            var trace = new StrokeTrace();
            for (int i = 1; i <= 38; i++) { figure.Animate(Frame); trace.Read(figure, i * Frame); }
            return trace;
        }

        [Test]
        public void TheRival_FollowsThroughToo_OnBothSides()
        {
            foreach (var side in new[] { StrokeSide.Drive, StrokeSide.Backhand })
            {
                var before = Swing(side, true, false); var after = Swing(side, true, true);
                int peak = after.At(FollowThroughPose.PeakSeconds);
                float extra = Mathf.DeltaAngle(before.Heading(peak), after.Heading(peak)) * Mathf.Sign(before.Yaw[peak]);
                Assert.That(extra, Is.InRange(4f, 13f), side.ToString());
                Assert.That(after.Yaw[peak], Is.EqualTo(before.Yaw[peak]).Within(1e-3f), side.ToString());
            }
        }

        [Test]
        public void ARivalMiss_KeepsItsOwnGesture()
        {
            Assert.That(Swing(StrokeSide.Drive, true, true).Follow[20].Twist, Is.GreaterThan(4), "a stroke that met the ball");
            var before = Swing(StrokeSide.Drive, false, false); var after = Swing(StrokeSide.Drive, false, true);
            for (int i = 0; i < after.Age.Count; i++) Assert.That(Quaternion.Angle(before.Trunk[i], after.Trunk[i]), Is.LessThan(.05f), "at " + after.Age[i]);
        }
    }
}

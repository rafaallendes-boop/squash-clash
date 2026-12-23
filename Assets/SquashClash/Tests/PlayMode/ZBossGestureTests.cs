using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using SquashClash.Core.Court;
using SquashClash.Core.Players;
using SquashClash.Core.Rally;
using SquashClash.Core.Simulation;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Players;
using SquashClash.Runtime.Rally;
using SquashClash.Runtime.Visual;
using UnityEngine;
using UnityEngine.TestTools;

namespace SquashClash.Runtime.Tests
{
    // Santi Tongoy's gestures (spec 2026-12-22-jefes-personalidad, §3 and §6): waiting for the serve, a point won and the match won. View
    // only. The figures and every pose are driven by hand, as ZMatchCelebrationTests does, and points are ended on purpose, without luck.
    public sealed class ZBossGestureTests : ZFirstRunFixture
    {
        private static readonly string[] Still = { "Torso", "ThighL", "ThighR", "ShinL", "ShinR", "ShoeL", "ShoeR", "Contact shadow" };
        private const int Human = 0, Rival = 1;
        private double now;
        private GreetingFigures figures;
        private PointReactionPose[] reactions;
        private BossGesturePose gesture;
        private MatchCelebrationPose celebration;
        private bool celebrationWas;
        private readonly Dictionary<string, GreetingFigures.Part>[] neutral = new Dictionary<string, GreetingFigures.Part>[2];
        private Dictionary<string, GreetingFigures.Part> before, after;

        [UnitySetUp] public IEnumerator Setup()
        {
            celebrationWas = MatchCelebrationPose.On; MatchCelebrationPose.On = true; BossGestures.Enabled = true;
            yield return Boot(false);
            app.Clock.Paused = false; app.DevTools = false;
            PointEndFreeze.Reset(); RivalServeRitual.Reset(); PointReactionPose.Enabled = true; RacketGreetingPose.Enabled = true;
            now = 1000; PointEndFreeze.Now = () => now;
            yield return null;
            figures = new GreetingFigures(app);
            reactions = new[] { app.Players.Human, app.Players.Rival }.Select(p => p.GetComponentInChildren<PointReactionPose>(true)).ToArray();
            gesture = app.GetComponent<BossGesturePose>(); Assert.That(gesture, Is.Not.Null, "the flow's object carries it"); gesture.enabled = false;
            celebration = app.GetComponent<MatchCelebrationPose>(); celebration.enabled = false;
        }
        [UnityTearDown] public IEnumerator Cleanup()
        {
            PointEndFreeze.Reset(); RivalServeRitual.Reset(); BossGestures.Enabled = true; MatchCelebrationPose.On = celebrationWas;
            return Shutdown();
        }

        // ---- harness ----
        private Dictionary<string, GreetingFigures.Part> Snap(int i) => GreetingFigures.Parts.ToDictionary(n => n, n =>
        { var t = figures.Of(i, n); return new GreetingFigures.Part { P = t.localPosition, Q = t.localRotation }; });
        // One render frame, in the order of the game: CharacterView, reaction (50), gesture, greeting (60), celebration (70).
        private void Step()
        {
            app.Host.Advance(StepReal); controller.ProcessPending(); rally.Tick(); now += StepReal;
            float dt = app.Clock.Paused ? 0 : (float)StepReal;
            if (!PointEndFreeze.Active) foreach (var v in figures.Views) v.Animate(dt);
            for (int i = 0; i < 2; i++) neutral[i] = Snap(i);
            before = neutral[Rival];
            foreach (var r in reactions) r.Apply();
            gesture.Apply();
            after = Snap(Rival);
            foreach (var g in figures.Greets) g.Apply(dt);
            celebration.Apply(dt);
        }
        private bool Until(Func<bool> done, double seconds)
        {
            for (int i = 0, n = (int)(seconds / StepReal); i < n && !done(); i++) Step();
            return done();
        }
        private void StartStage(int number, int target = 7)
        {
            var stage = CareerLadder.Stages[number - 1];
            flow.ClosePractice(); rally.Autopilot = false; rally.Level = stage.Level; rally.Seed = 3; rally.RandomStyles = false;
            rally.StyleOverride = stage.Style; rally.SetParams(new RallyParams { MatchTarget = target, MatchMargin = 1 });
            Assert.That(rally.StartMatch(null, null, stage), Is.True);
        }
        // The point in play ends here with a winner for that side.
        private void EndPoint(PlayerId winner)
        {
            var court = app.Host.ActiveConfig.Court; var rules = new PointRules(court, (float)rally.Params.FootprintRadius);
            ContactEvent Contact(SurfaceId s, Vector3 p, long step) => new ContactEvent(s, p, default, default, step, 0, default, default, false);
            rules.Begin(winner, winner.Other());
            rules.OnBallContact(Contact(SurfaceId.FrontWall, new Vector3(court.Width * .5f, 2, 0), 1));
            for (long k = 2; k < 4; k++) rules.OnBallContact(Contact(SurfaceId.Floor, new Vector3(court.Width * .25f, 0, 2), k));
            Assert.That(rules.Winner, Is.EqualTo(winner), "the crafted point");
            controller.CloseReception();
            typeof(RallyDirector).GetProperty("Rules").SetValue(rally, rules);
            typeof(RallyDirector).GetMethod("EndPoint", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(rally, new object[] { ReceptionResult.NoSwing });
        }
        private void NextPoint() => Assert.That(Until(() => rally.Phase != RallyPhase.PointOver, 4), Is.True, "the next point starts");
        // Runs what is left of the pause and returns the gesture's highest weight.
        private float Pause(Action<double> each = null)
        {
            float peak = 0;
            while (rally.Phase == RallyPhase.PointOver)
            {
                Step();
                if (rally.Phase != RallyPhase.PointOver) break;
                peak = Mathf.Max(peak, gesture.Weight); each?.Invoke(rally.PauseElapsed);
            }
            return peak;
        }
        private static bool Same(GreetingFigures.Part a, GreetingFigures.Part b) => a.P.Equals(b.P) && a.Q.Equals(b.Q);
        private bool RivalUntouched => GreetingFigures.Parts.All(n => Same(before[n], after[n]));
        private void AssertStill(string why)
        { foreach (var n in Still) Assert.That(Same(before[n], after[n]), Is.True, why + ": " + n + " does not move"); }
        private int RacketArm => figures.Views[Rival].RacketHand < 0 ? 1 : 0;
        private Vector3 Wrist(int arm)
        {
            var f = figures.Of(Rival, "Forearm" + (arm == 0 ? "L" : "R"));
            return f.localPosition + f.localRotation * Vector3.up * f.localScale.y;
        }
        // The grip end of the racket, in the figure's space.
        private Vector3 Grip { get { var r = figures.Of(Rival, "Racket"); return r.localPosition - r.localRotation * Vector3.forward * .32f; } }
        private Vector3 RacketAim => figures.Of(Rival, "Racket").localRotation * Vector3.forward;
        private void AssertGrip(string why) => Assert.That(Vector3.Distance(Grip, Wrist(RacketArm)), Is.LessThan(.02f), why + ": the hand keeps the racket");
        private float Lowest(string part) => figures.Of(Rival, part).GetComponent<MeshFilter>().sharedMesh.vertices
            .Min(v => figures.Of(Rival, part).TransformPoint(v).y);

        // ---- waiting for your serve ----
        [Test] public void Waiting_HePointsAtTheFloorHeStandsOn_OnceAGame()
        {
            StartStage(4); EndPoint(PlayerId.Human);
            Assert.That(rally.HumanServePause, Is.True, "premise: your serve");
            bool pointed = false;
            float peak = Pause(t =>
            {
                if (t <= BossGestures.WaitFrom || t >= BossGestures.WaitUntil) { Assert.That(gesture.Weight, Is.Zero, "at " + t); return; }
                AssertStill("at " + t);
                Assert.That(Lowest("Racket"), Is.GreaterThan(0f), "over the floor, at " + t);
                if (gesture.Weight < 1) return;
                pointed = true; AssertGrip("at " + t);
                Assert.That(RacketAim.y, Is.LessThan(-.8f), "the racket points down");
                Assert.That(Lowest("Racket"), Is.LessThan(.45f), "near the floor");
            });
            Assert.That(peak, Is.EqualTo(1f)); Assert.That(pointed, Is.True);
            Assert.That(rally.Phase, Is.Not.EqualTo(RallyPhase.PointOver)); Assert.That(gesture.Weight, Is.Zero, "in play");
            for (int i = 0; i < 3; i++) { EndPoint(PlayerId.Human); Assert.That(Pause(), Is.Zero, "same game, pause " + (i + 2)); }
        }
        [Test] public void Waiting_NothingBeforeHisOwnServe()
        {
            StartStage(4); EndPoint(PlayerId.Rival);
            Assert.That(rally.RivalServePause, Is.True, "premise: his serve"); Assert.That(Pause(), Is.Zero);
        }
        [Test] public void Waiting_TheServeCutsIt()
        {
            StartStage(4); EndPoint(PlayerId.Human);
            Assert.That(Until(() => gesture.Weight >= 1, 2.5), Is.True);
            rally.SkipWait(); Step();
            Assert.That(rally.Phase, Is.Not.EqualTo(RallyPhase.PointOver)); Assert.That(gesture.Weight, Is.Zero); Assert.That(RivalUntouched, Is.True);
        }
        [Test] public void Waiting_ThePauseAndTheMenuCutIt()
        {
            StartStage(4); EndPoint(PlayerId.Human);
            Assert.That(Until(() => gesture.Weight >= 1, 2.5), Is.True);
            app.Clock.Paused = true; Step(); Assert.That(gesture.Weight, Is.Zero, "paused"); Assert.That(RivalUntouched, Is.True);
            app.Clock.Paused = false; Assert.That(Pause(), Is.Zero, "it does not come back");
            StartStage(4); EndPoint(PlayerId.Human);
            Assert.That(Until(() => gesture.Weight >= 1, 2.5), Is.True);
            flow.OpenMenu(); Step(); Assert.That(gesture.Weight, Is.Zero, "menu"); Assert.That(RivalUntouched, Is.True);
        }

        // ---- a point won ----
        // The same frame drawn three times over the pose CharacterView left: neutral, with the common reaction and with the gestures on.
        private Dictionary<string, GreetingFigures.Part>[] SameFrame(int i, int stage, PlayerId winner)
        {
            StartStage(stage); EndPoint(winner); Step();
            Assert.That(Until(() => reactions[i].Weight >= .999f, 1), Is.True, "premise: the reaction is up");
            Dictionary<string, GreetingFigures.Part> Draw(bool on)
            {
                foreach (var n in GreetingFigures.Parts) figures.Of(i, n).SetLocalPositionAndRotation(neutral[i][n].P, neutral[i][n].Q);
                BossGestures.Enabled = on; reactions[i].Apply(); return Snap(i);
            }
            return new[] { neutral[i], Draw(false), Draw(true) };
        }
        private static bool Equal(Dictionary<string, GreetingFigures.Part> a, Dictionary<string, GreetingFigures.Part> b) => GreetingFigures.Parts.All(n => Same(a[n], b[n]));

        [Test] public void PointWon_TheRacketGoesUpUpright_AndTheBodyTurnsNoMoreThanInTheCommonOne()
        {
            var frame = SameFrame(Rival, 4, PlayerId.Rival); var plain = frame[0]; var common = frame[1]; var his = frame[2];
            Assert.That(Vector3.Angle(RacketAim, Vector3.up), Is.LessThan(8f), "upright");
            Assert.That(his["Racket"].P.y, Is.GreaterThan(his["Head"].P.y), "the racket is over his head");
            Assert.That(his["Racket"].P.y, Is.GreaterThan(common["Racket"].P.y + .1f), "higher than in the common one");
            AssertGrip("point won");
            foreach (var part in new[] { "Torso", "Head", "ThighL", "ThighR", "ShinL", "ShinR", "ShoeL", "ShoeR" }) Assert.That(Same(common[part], his[part]), Is.True, part);
            // Rule 4 of §3, for the body. The forearm and the racket turn more than the common one's: upright is over 90 degrees from the
            // racket at rest, so the table and the rule cannot both hold for them (spec §3, note of 23 Dec).
            float largest = GreetingFigures.Parts.Max(n => Quaternion.Angle(plain[n].Q, common[n].Q));
            foreach (var arm in new[] { "UpperArmL", "UpperArmR" })
                Assert.That(Quaternion.Angle(plain[arm].Q, his[arm].Q), Is.LessThanOrEqualTo(largest), arm + ", the common one's largest turn is " + largest);
        }
        [Test] public void PointLost_AndTheHumansOwn_StayCommon()
        {
            foreach (int i in new[] { Human, Rival }) foreach (var winner in new[] { PlayerId.Human, PlayerId.Rival })
            {
                if (i == Rival && winner == PlayerId.Rival) continue;
                var frame = SameFrame(i, 4, winner);
                Assert.That(Equal(frame[0], frame[1]), Is.False, "premise: it reacts"); Assert.That(Equal(frame[1], frame[2]), Is.True, "figure " + i + ", won by " + winner);
            }
        }

        // ---- the match ----
        [Test] public void MatchWon_HeRaisesTheRacketWithBothHands_FacingTheGallery()
        {
            StartStage(4, 1); EndPoint(PlayerId.Rival);
            Assert.That(rally.Phase, Is.EqualTo(RallyPhase.MatchOver), "premise");
            Assert.That(Until(() => celebration.Active && celebration.Elapsed >= 1, 30), Is.True, "he celebrates");
            int free = 1 - RacketArm;
            AssertGrip("raised");
            Assert.That(Vector3.Distance(Wrist(free), Grip), Is.LessThan(.12f), "both hands on the handle");
            Assert.That(Vector3.Angle(RacketAim, Vector3.up), Is.LessThan(12f), "upright");
            Assert.That(figures.RacketOverHead(Rival), Is.GreaterThan(.1f), "over his head");
            Assert.That(Vector3.Angle(Vector3.ProjectOnPlane(-figures.Of(Rival, "Torso").forward, Vector3.up), Vector3.forward), Is.LessThan(5f), "to the gallery");
            Assert.That(Until(() => celebration.Elapsed >= MatchCelebration.Seconds, 2), Is.True);
            Assert.That(figures.RacketOverHead(Rival), Is.LessThan(0f), "the racket came down");
            Assert.That(figures.Views[Rival].transform.childCount, Is.EqualTo(ReplayBuffer.Parts), "no new pieces on the figure");
        }

        // ---- everyone else ----
        [Test] public void OtherRivals_LookAsTheyDidWithTheGesturesOff([Values(1, 8, 16)] int stage)
        {
            StartStage(stage); EndPoint(PlayerId.Human);
            Assert.That(Pause(t => { if (t > BossGestures.WaitFrom) Assert.That(RivalUntouched, Is.True, "waiting"); }), Is.Zero);
            var frame = SameFrame(Rival, stage, PlayerId.Rival);
            Assert.That(Equal(frame[0], frame[1]), Is.False, "premise: he reacts"); Assert.That(Equal(frame[1], frame[2]), Is.True, "point won");
        }

        // Spec §6, 5: the same crafted match with the gestures on and off gives the same bodies, score, serves and pauses, step by step.
        [Test] public void TheRallyDoesNotKnow()
        {
            List<string> Trace(bool on)
            {
                BossGestures.Enabled = on; var trace = new List<string>(); StartStage(4);
                foreach (var winner in new[] { PlayerId.Human, PlayerId.Rival, PlayerId.Rival, PlayerId.Human })
                {
                    EndPoint(winner);
                    while (rally.Phase == RallyPhase.PointOver)
                    {
                        Step(); var h = rally.Human.Position; var r = rally.Rival.Position;
                        trace.Add(rally.Phase + "|" + h.ToString("F4") + r.ToString("F4") + "|" + rally.HumanPoints + "-" + rally.RivalPoints + "|" + rally.Match.Server + rally.LastServeType);
                    }
                }
                return trace;
            }
            var off = Trace(false);
            Assert.That(Trace(true), Is.EqualTo(off));
        }
    }

    // Santi's stance in the «VS» (spec 2026-12-22-jefes-personalidad §3; limits of 2026-12-21-match-intro-vs-psa, criterion 13).
    public sealed class ZBossIntroStanceTests
    {
        private GameObject spawned;
        [UnityTearDown] public IEnumerator TearDown() { UnityEngine.Object.Destroy(spawned); yield return null; }

        [UnityTest] public IEnumerator HePointsAtTheFloor_WithTheOtherHandOnHisHip()
        {
            yield return null;
            spawned = new GameObject("Intro stance test"); var figure = spawned.AddComponent<CharacterView>(); figure.InitializePortrait(PlayerCatalog.ReferenceId, true);
            var pose = spawned.AddComponent<MatchIntroPose>(); pose.Initialize(figure, MatchIntroStance.OwnsTheT, false);
            Transform Part(string n) => figure.transform.Find(n);
            Vector3 In(Transform part, Vector3 local) => figure.transform.InverseTransformPoint(part.TransformPoint(local));
            var foot = Vector3.zero; float lowest = 9, highest = 0;
            for (int i = 0; i <= 144; i++)
            {
                float t = i / 60f; pose.Apply(t);
                var racket = Part("Racket"); var aim = racket.localRotation * Vector3.forward;
                Assert.That(aim.y, Is.LessThan(-.8f), "down, at " + t);
                Assert.That(Vector3.Distance(racket.localPosition - aim * .32f, In(Part("ForearmL"), Vector3.up)), Is.LessThan(.02f), "grip at " + t);
                Assert.That(Vector3.Distance(In(Part("ForearmR"), Vector3.up), Part("Torso").localPosition), Is.LessThan(.30f), "hand on the hip at " + t);
                Assert.That(Mathf.Abs(Part("Torso").localPosition.x), Is.LessThanOrEqualTo(.04f));
                Assert.That(Quaternion.Angle(Quaternion.identity, Part("Torso").localRotation), Is.LessThanOrEqualTo(6f), "trunk at " + t);
                float tip = racket.GetComponent<MeshFilter>().sharedMesh.vertices.Min(v => In(racket, v).y);
                Assert.That(tip, Is.GreaterThan(0f), "over the floor at " + t); lowest = Mathf.Min(lowest, tip); highest = Mathf.Max(highest, tip);
                if (i == 0) foot = Part("ShoeL").localPosition;
                Assert.That(Vector3.Distance(Part("ShoeL").localPosition, foot), Is.LessThan(.005f), "feet at " + t);
            }
            Assert.That(lowest, Is.LessThan(.35f), "near the floor"); Assert.That(highest - lowest, Is.GreaterThan(.03f), "it taps");
        }
    }
}

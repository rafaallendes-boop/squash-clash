using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using SquashClash.Core.Config;
using SquashClash.Core.Rally;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Rally;
using SquashClash.Runtime.Shot;
using SquashClash.Runtime.Visual;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SquashClash.Runtime.Tests
{
    // The point is celebrated with the trunk (spec 2026-12-21-pase-pro-3d-show-court, section 2.4 D3, criteria 24 and 25). Driven by hand as
    // ZPointReactionPoseTests: Animate, then Apply, on a fake freeze clock.
    public sealed class ZPointCelebrationTests : ZFirstRunFixture
    {
        private static readonly string[] Still = { "ThighL", "ThighR", "ShinL", "ShinR", "ShoeL", "ShoeR", "Contact shadow" };
        private double now;
        private CharacterView[] views;
        private PointReactionPose[] poses;
        private SwingView swing;
        private Dictionary<string, (Vector3 P, Quaternion Q)>[] drawn = new Dictionary<string, (Vector3, Quaternion)>[2];

        [UnitySetUp]
        public IEnumerator Setup()
        {
            yield return Boot(false);
            app.Clock.Paused = false;
            PointEndFreeze.Reset(); RivalServeRitual.Reset(); PointReactionPose.Enabled = true;
            now = 1000; PointEndFreeze.Now = () => now;
            yield return null;
            views = new[] { app.Players.Human.GetComponentInChildren<CharacterView>(true), app.Players.Rival.GetComponentInChildren<CharacterView>(true) };
            poses = new[] { app.Players.Human.GetComponentInChildren<PointReactionPose>(true), app.Players.Rival.GetComponentInChildren<PointReactionPose>(true) };
            swing = UnityEngine.Object.FindFirstObjectByType<SwingView>();
            foreach (var v in views) v.enabled = false;
            foreach (var p in poses) p.enabled = false;
        }

        [UnityTearDown]
        public IEnumerator Cleanup() { PointEndFreeze.Reset(); RivalServeRitual.Reset(); PointReactionPose.Enabled = true; return Shutdown(); }

        private static Dictionary<string, (Vector3, Quaternion)> Snap(CharacterView view)
        {
            var parts = new Dictionary<string, (Vector3, Quaternion)>();
            foreach (Transform part in view.transform) parts[part.name] = (part.localPosition, part.localRotation);
            return parts;
        }

        private void Step()
        {
            app.Host.Advance(StepReal); controller.ProcessPending(); rally.Tick(); scape.Tick((float)StepReal); swing.Tick(StepReal); now += StepReal;
            if (!PointEndFreeze.Active) foreach (var v in views) v.Animate((float)StepReal);
            for (int i = 0; i < 2; i++) { drawn[i] = Snap(views[i]); poses[i].Apply(); }
        }

        private bool Until(Func<bool> done, int guard = 600000) { for (int i = 0; i < guard; i++) { if (done()) return true; Step(); } return done(); }

        private void Play(AiLevel level = AiLevel.Easy, long seed = 3)
        {
            flow.ClosePractice();
            rally.Autopilot = true; rally.AutopilotTimingSigmaMs = 0; rally.Level = level; rally.Seed = seed; rally.AutoRestart = true;
            Assert.That(rally.StartMatch(), Is.True);
        }

        private bool NextPoint()
        {
            if (rally.Phase == RallyPhase.PointOver && !Until(() => rally.Phase != RallyPhase.PointOver, 200000)) return false;
            return Until(() => rally.Phase == RallyPhase.PointOver);
        }

        // Both figures at full weight in a pause that starts with this result (`shots` strokes); false if a swing got in the way.
        private bool Celebrate(PlayerId winner, int shots)
        {
            Assert.That(NextPoint(), Is.True);
            foreach (var p in poses) p.OnPointEnded(new PointResult(winner, PointEndCause.DoubleBounce, shots, null));
            while (rally.Phase == RallyPhase.PointOver)
            {
                Step();
                if (poses[0].Weight >= .99f && poses[1].Weight >= .99f) return true;
            }
            return false;
        }

        private void Celebration(PlayerId winner, int shots)
        {
            for (int i = 0; i < 12; i++) if (Celebrate(winner, shots)) return;
            Assert.Fail("no pause with both figures at full weight in 12 points");
        }

        private float TrunkTurn(int i) => Quaternion.Angle(drawn[i]["Torso"].Q, views[i].transform.Find("Torso").localRotation);

        [Test]
        public void TheTrunkTakesPart_AndTheLegsStayPlanted()
        {
            Play();
            foreach (var winner in new[] { PlayerId.Human, PlayerId.Rival })
            {
                Celebration(winner, 5);
                for (int i = 0; i < 2; i++)
                {
                    bool won = (winner == PlayerId.Human) == (i == 0);
                    Assert.That(TrunkTurn(i), won ? Is.InRange(9f, 16f) : Is.InRange(7f, 14f), (won ? "winner " : "loser ") + i);
                    var figure = views[i].transform;
                    foreach (string name in Still)
                    {
                        Assert.That(figure.Find(name).localPosition, Is.EqualTo(drawn[i][name].P), name);
                        Assert.That(figure.Find(name).localRotation, Is.EqualTo(drawn[i][name].Q), name);
                    }
                    Assert.That(Vector3.Distance(figure.Find("Torso").localPosition, drawn[i]["Torso"].P), Is.LessThan(.001f), "the hips stay over the feet");
                    // The chest (local +Y of the trunk leans with it): the winner opens it back, the loser sinks it forward, toward the front wall (-z).
                    float before = (drawn[i]["Torso"].Q * Vector3.up).z, after = (figure.Find("Torso").localRotation * Vector3.up).z;
                    if (won) Assert.That(after, Is.GreaterThan(before + .05f), "chest open"); else Assert.That(after, Is.LessThan(before - .05f), "chest sunk");
                }
            }
        }

        [Test]
        public void TheWinnersHead_KeepsItsOrientation_OnTheMovingTrunk()
        {
            Play();
            Celebration(PlayerId.Human, 5);
            var head = views[0].transform.Find("Head"); var torso = views[0].transform.Find("Torso");
            Assert.That(TrunkTurn(0), Is.GreaterThan(9));
            Assert.That(Quaternion.Angle(head.localRotation, drawn[0]["Head"].Q), Is.LessThan(.05f));
            float neck = Vector3.Distance(head.localPosition, torso.localPosition), was = Vector3.Distance(drawn[0]["Head"].P, drawn[0]["Torso"].P);
            Assert.That(neck, Is.EqualTo(was).Within(.001f), "the head stays on the neck");
        }

        [Test]
        public void TheArms_StayInTheirShoulders()
        {
            Play();
            foreach (var winner in new[] { PlayerId.Human, PlayerId.Rival })
            {
                Celebration(winner, 14);
                for (int i = 0; i < 2; i++)
                {
                    Assert.That(TrunkTurn(i), Is.GreaterThan(7));
                    var torso = views[i].transform.Find("Torso");
                    foreach (string side in new[] { "L", "R" })
                    {
                        // Where the shoulder sits in the trunk, before and after.
                        var was = Quaternion.Inverse(drawn[i]["Torso"].Q) * (drawn[i]["UpperArm" + side].P - drawn[i]["Torso"].P);
                        var held = Quaternion.Inverse(torso.localRotation) * (views[i].transform.Find("UpperArm" + side).localPosition - torso.localPosition);
                        Assert.That(Vector3.Distance(was, held), Is.LessThan(.05f), "shoulder " + side + " of figure " + i);
                    }
                }
            }
        }

        [Test]
        public void ALongRally_IsCelebratedMore_ThanAnOrdinaryPoint()
        {
            Play();
            Celebration(PlayerId.Human, 5); float ordinary = TrunkTurn(0), sunk = TrunkTurn(1);
            Assert.That(poses[0].Intensity, Is.EqualTo(1f)); Assert.That(poses[1].Intensity, Is.EqualTo(1f));
            Celebration(PlayerId.Human, LongRally.ApplauseShots); float great = TrunkTurn(0), crushed = TrunkTurn(1);
            Assert.That(poses[0].Intensity, Is.EqualTo(1.3f).Within(1e-5f)); Assert.That(poses[1].Intensity, Is.EqualTo(1.3f).Within(1e-5f));
            Assert.That(great, Is.EqualTo(ordinary * 1.3f).Within(.6f));
            Assert.That(crushed, Is.EqualTo(sunk * 1.3f).Within(.6f));
        }

        [Test]
        public void ThePointThatClosesAGame_IsCelebratedMore_AndTheNextOneIsNot()
        {
            flow.ClosePractice();
            rally.Autopilot = true; rally.AutopilotTimingSigmaMs = 0; rally.Level = AiLevel.Easy; rally.Seed = 3; rally.AutoRestart = true;
            rally.SetParams(new RallyParams { MatchTarget = 2, MatchMargin = 1 });
            Assert.That(rally.StartMatch(null, null, CareerLadder.Stages[CareerLadder.Stages.Count - 1]), Is.True, "a best of three");
            int closed = 0, ordinary = 0, games = 0;
            for (int point = 0; point < 6 && rally.Phase != RallyPhase.MatchOver; point++)
            {
                if (!NextPoint() || rally.Phase != RallyPhase.PointOver) break;
                bool game = rally.Match.CompletedGames.Count != games, extended = rally.LastPoint is PointResult p && LongRally.IsLong(p.Winner, p.Shots);
                games = rally.Match.CompletedGames.Count;
                Assert.That(poses[0].Intensity, Is.EqualTo(game || extended ? 1.3f : 1f).Within(1e-5f), $"point {point}: game {game}, long {extended}");
                if (game) closed++; else ordinary++;
            }
            Assert.That(closed, Is.GreaterThan(0), "a point closed a game with the match still on");
            Assert.That(ordinary, Is.GreaterThan(0));
        }

        [Test]
        public void TheRivalsLevel_DoesNotChangeTheGesture()
        {
            var turns = new List<float>();
            foreach (var level in new[] { AiLevel.Easy, AiLevel.Hard })
            {
                Play(level);
                Celebration(PlayerId.Rival, 5);
                turns.Add(TrunkTurn(1));
                rally.StopMode();
            }
            Assert.That(turns[0], Is.GreaterThan(9));
            Assert.That(turns[1], Is.EqualTo(turns[0]).Within(.6f));
        }

        [Test]
        public void EveryPart_IsNeutral_OutsideTheReaction()
        {
            Play();
            Assert.That(NextPoint(), Is.True);
            float most = 0; int neutral = 0;
            while (rally.Phase == RallyPhase.PointOver)
            {
                Step();
                for (int i = 0; i < 2; i++)
                {
                    most = Mathf.Max(most, TrunkTurn(i));
                    if (poses[i].Weight > 0) continue;
                    neutral++;
                    foreach (Transform part in views[i].transform)
                        Assert.That(part.localPosition == drawn[i][part.name].P && part.localRotation.Equals(drawn[i][part.name].Q), Is.True, part.name + " with no weight");
                }
            }
            Assert.That(neutral, Is.GreaterThan(10));
            Assert.That(most, Is.GreaterThan(7), "and the trunk did move in between");
        }
    }

    // Criterion 26: a whole match with the new animations and one without them give the same simulation.
    public sealed class ZProPassSimulationTests
    {
        private AppBootstrap app;
        private ShotController controller;
        private RallyDirector rally;
        private double StepReal => 1d / app.Config.Physics.StepHz / app.Config.Tempo;

        private static void ClearPrefs()
        {
            foreach (var key in new[] { "sc.firstRun.tutorialSeen", "sc.firstRun.sound", "sc.firstRun.level", "sc.firstRun.rivalMatches" }) PlayerPrefs.DeleteKey(key);
            foreach (var key in PersonalRecords.AllKeys()) PlayerPrefs.DeleteKey(key);
            foreach (var key in FirstMatchHints.AllKeys()) PlayerPrefs.DeleteKey(key);
        }

        private IEnumerator Boot()
        {
            ClearPrefs();
            yield return PlayModeTestWorld.ClearApp(); yield return SceneManager.LoadSceneAsync("Main"); yield return null; yield return null;
            app = AppBootstrap.Instance; app.GetComponent<ResumeOverlay>().Continue(); app.Clock.Paused = false;
            app.Tuning.LoadPreset(PresetCodec.FromSet(app.Tuning.Defaults, "Pro pass fixture", app.Build.Label), new List<string>());
            app.Tuning.Set("fatigue.enabled", 0); app.Tuning.Set("launcher.repeatSeconds", 0);
            controller = app.GetComponent<ShotController>(); rally = app.Rally; app.LaunchCurrent();
            app.Host.enabled = app.enabled = controller.enabled = rally.enabled = false;
            if (app.Scape != null) app.Scape.enabled = false;
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            FollowThroughPose.Enabled = PointReactionPose.Enabled = true;
            PointEndFreeze.Reset(); ClearPrefs();
            return PlayModeTestWorld.ClearApp();
        }

        private List<string> Run(bool animations, out float moved)
        {
            FollowThroughPose.Enabled = PointReactionPose.Enabled = animations;
            var views = new[] { app.Players.Human.GetComponentInChildren<CharacterView>(true), app.Players.Rival.GetComponentInChildren<CharacterView>(true) };
            var poses = new[] { app.Players.Human.GetComponentInChildren<PointReactionPose>(true), app.Players.Rival.GetComponentInChildren<PointReactionPose>(true) };
            var swing = UnityEngine.Object.FindFirstObjectByType<SwingView>(); var fx = app.GetComponent<StrokeFx>();
            swing.enabled = fx.enabled = false;
            foreach (var v in views) v.enabled = false;
            foreach (var p in poses) p.enabled = false;
            double now = 1000; PointEndFreeze.Now = () => now;
            rally.Autopilot = true; rally.AutopilotTimingSigmaMs = 25; rally.Level = AiLevel.Easy; rally.Seed = 3; rally.AutoRestart = true;
            rally.RandomStyles = false; rally.StyleOverride = RivalStyleId.Fondista;
            Assert.That(rally.StartMatch(), Is.True);
            var trace = new List<string>(); moved = 0;
            for (int i = 0; i < 700000 && rally.Phase != RallyPhase.MatchOver; i++)
            {
                app.Host.Advance(StepReal); controller.ProcessPending(); rally.Tick(); swing.Tick(StepReal); fx.Tick((float)StepReal); now += StepReal;
                for (int k = 0; k < 2; k++)
                {
                    if (!PointEndFreeze.Active) views[k].Animate((float)StepReal);
                    var trunk = views[k].transform.Find("Torso"); var before = trunk.localRotation;
                    poses[k].Apply();
                    moved = Mathf.Max(moved, Quaternion.Angle(before, trunk.localRotation), views[k].Follow.Twist);
                }
                Vector2 h = rally.Human.Position, r = rally.Rival.Position; var ball = app.Host.RenderPosition;
                trace.Add(app.Host.Current.Step + "|" + rally.Phase + "|" + ball.x.ToString("R") + "," + ball.y.ToString("R") + "," + ball.z.ToString("R") + "|" + h.x.ToString("R") + "," + h.y.ToString("R")
                    + "|" + r.x.ToString("R") + "," + r.y.ToString("R") + "|" + rally.HumanPoints + "-" + rally.RivalPoints);
            }
            Assert.That(rally.Phase, Is.EqualTo(RallyPhase.MatchOver), "the whole match was played");
            return trace;
        }

        [UnityTest]
        public IEnumerator AWholeMatch_IsTheSame_WithAndWithoutTheAnimations()
        {
            // Both runs in the same power-of-two bin of the real-time clock, as ZReplayRecorderTests explains.
            while (true)
            {
                double t = Time.realtimeSinceStartupAsDouble, next = Math.Pow(2, Math.Floor(Math.Log(t, 2)) + 1);
                if (next - t >= 60) break;
                while (Time.realtimeSinceStartupAsDouble < next) yield return null;
            }
            yield return Boot(); var on = Run(true, out float moved);
            yield return Boot(); var off = Run(false, out float still);
            Assert.That(moved, Is.GreaterThan(9), "the bodies did follow through and celebrate");
            Assert.That(still, Is.Zero, "and with both switched off they did not");
            for (int i = 0; i < Math.Min(on.Count, off.Count); i++) Assert.That(on[i], Is.EqualTo(off[i]), "step " + i);
            Assert.That(on.Count, Is.EqualTo(off.Count));
        }
    }
}

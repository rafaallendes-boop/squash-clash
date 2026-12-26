using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Rally;
using SquashClash.Core.Court;
using SquashClash.Core.Shot;
using SquashClash.Runtime.Court;
using SquashClash.Runtime.Rally;
using SquashClash.Runtime.Visual;
using UnityEngine;
using UnityEngine.TestTools;
namespace SquashClash.Runtime.Tests
{
    // Between two points of a match: the players walk to where the next one starts, one bounces the ball and serves it with the racket, and the
    // way they carry themselves says who won.
    public sealed partial class ZTitanMotionTests
    {
        private sealed class Serve { public int At, Who; public Vector3 Ball; }
        private readonly List<Serve> serves = new List<Serve>();
        private readonly List<float> pause = new List<float>();
        // A match of short points, because nobody plays for the human: every serve but the first, which has no pause before it. The score is
        // told that the human won every other point, so that both of them serve.
        private IEnumerator PlayMatch(long seed, float seconds, bool left = false)
        {
            Handedness.Left = left; yield return Boot(seed, 100, 0, 11); rally.Autopilot = false;
            serves.Clear(); pause.Clear();
            for (int i = 0; i < (int)(seconds * 60); i++)
            {
                var before = rally.Phase; Advance();
                if (before != RallyPhase.PointOver && rally.Phase == RallyPhase.PointOver && rally.Match.Server == PlayerId.Rival && rally.PointsPlayed % 2 == 1) rally.Match.PointWon(PlayerId.Human);
                bool over = rally.Phase == RallyPhase.PointOver; pause.Add(over ? (float)(rally.WaitBetweenPoints - rally.PauseElapsed) : -1);
                if (before == RallyPhase.PointOver && !over) serves.Add(new Serve { At = drawn[0].Count - 1, Who = rally.Phase == RallyPhase.RivalReception ? 0 : 1, Ball = app.Host.Current.Position });
                if (i % 120 == 0) yield return null;
            }
            Assert.That(serves.Count, Is.GreaterThanOrEqualTo(3), "points in the match");
        }

        [UnityTest] public IEnumerator BetweenPoints_ThePlayersWalkToTheirPlaces_AndNobodyJumps([Values(5, 9)] long seed)
        {
            yield return PlayMatch(seed, 30);
            for (int f = 0; f < 2; f++)
            {
                float fast = 0, slide = 0; int when = 0, where = 0;
                for (int i = pause.FindIndex(left => left >= 0); i < drawn[f].Count; i++)
                {
                    Drawn a = drawn[f][i - 1], b = drawn[f][i]; float speed = Flat(b.Waist - a.Waist).magnitude / Frame;
                    if (speed > fast) { fast = speed; when = i; }
                    if (pause[i] < 0 && pause[i - 1] < 0) continue;
                    for (int side = 0; side < 2; side++)
                        if (a.Down[side] && b.Down[side]) { float gone = Mathf.Min(Flat(b.Toe[side] - a.Toe[side]).magnitude, Flat(b.Heel[side] - a.Heel[side]).magnitude); if (gone > slide) { slide = gone; where = i; } }
                }
                string who = f == 0 ? "human" : "rival"; Debug.Log($"pause {seed} {who}: hips {fast:F1} m/s at frame {when}, a planted foot slides {slide * 1000:F1} mm at frame {where}");
                Assert.That(fast, Is.LessThan(8), $"{who}: the hips at frame {when}");
                Assert.That(slide, Is.LessThan(.006f), $"{who}: a planted foot at frame {where}");
            }
        }

        [UnityTest] public IEnumerator AServe_IsHitWithTheRacket([Values(5, 9)] long seed, [Values(false, true)] bool left)
        {
            yield return PlayMatch(seed, 30, left);
            var seen = new int[2];
            foreach (var serve in serves)
            {
                var now = drawn[serve.Who][serve.At]; var before = drawn[serve.Who][serve.At - 1]; seen[serve.Who]++;
                string what = $"{(serve.Who == 0 ? "human" : "rival")} at frame {serve.At}: racket {Vector3.Distance(now.Racket, serve.Ball) * 100:F0} cm from the ball, {(now.Racket - before.Racket).magnitude / Frame:F1} m/s, hips {Flat(now.Waist - serve.Ball).magnitude * 100:F0} cm";
                Debug.Log("serve " + what);
                Assert.That(Vector3.Distance(now.Racket, serve.Ball), Is.LessThan(.10f), what);
                Assert.That((before.Racket.z - now.Racket.z) / Frame, Is.GreaterThan(4), "it goes through the ball to the front wall: " + what);
                Assert.That(Flat(now.Waist - serve.Ball).magnitude, Is.InRange(.28f, .75f), "the player stands beside the ball: " + what);
                Assert.That(now.Grip, Is.LessThan(.03f), "the hand is on the racket: " + what);
            }
            Assert.That(seen[0], Is.GreaterThan(0), "the player served"); Assert.That(seen[1], Is.GreaterThan(0), "and the rival");
        }

        // The last reception was a backhand and its plan outlives the point: the one who waits for the serve does not take the racket back for it.
        [UnityTest] public IEnumerator BeforeTheRivalServes_TheRacketWaitsInFront([Values(5, 9)] long seed, [Values(false, true)] bool left)
        {
            yield return PlayMatch(seed, 30, left); int waited = 0; float high = 0; string where = "";
            foreach (var serve in serves)
            {
                if (serve.Who != 1) continue; waited++;
                for (int n = serve.At - 45; n <= serve.At; n++)
                {
                    var d = drawn[0][n]; float up = d.Racket.y;
                    if (up > high) { high = up; where = $"{up:F2} m high, {d.Racket.z - d.Waist.z:F2} m behind the waist, {serve.At - n} frames before the serve at {serve.At}"; }
                }
            }
            Debug.Log($"waiting for the serve, seed {seed} {(left ? "left" : "right")}: {where}");
            Assert.That(waited, Is.GreaterThan(0), "a serve of the rival"); Assert.That(high, Is.LessThan(1.3f), where);
        }

        // A new match in the middle of the walk (the button of the DEV panel): its first serve has no pause, and it is somewhere else.
        [UnityTest] public IEnumerator ANewMatch_InTheMiddleOfTheWalk_StartsWithBothOnTheirPlaces()
        {
            yield return Boot(9, 100, 0, 11); rally.Autopilot = false; float worst = 0; int tried = 0;
            for (int i = 0; i < 40 * 60 && tried < 4; i++)
            {
                var before = rally.Phase; Advance(); if (i % 120 == 0) yield return null;
                // Told that it won the last two points, the player serves from the box on the left; a match starts from the one on the right.
                if (before != RallyPhase.PointOver && rally.Phase == RallyPhase.PointOver && rally.Match.Server == PlayerId.Rival) { rally.Match.PointWon(PlayerId.Human); rally.Match.PointWon(PlayerId.Human); }
                if (!rally.HumanServePause || rally.PauseElapsed < 1.2 || Mathf.Abs(drawn[0][drawn[0].Count - 1].Waist.x - 5.3f) > .6f) continue;
                Assert.That(rally.StartMatch(), Is.True); tried++; Advance();
                for (int f = 0; f < 2; f++) worst = Mathf.Max(worst, Flat(drawn[f][drawn[f].Count - 1].Waist - figures[f].transform.position).magnitude);
            }
            Debug.Log($"new match in the walk: {tried} tried, {worst:F2} m from the body");
            Assert.That(tried, Is.GreaterThan(0), "a walk to the box on the left"); Assert.That(worst, Is.LessThan(1), "metres from where gameplay has the player");
        }

        // The replay frames the players where they are drawn, also while they walk away from the point.
        [UnityTest] public IEnumerator TheReplay_FramesThePlayersWhereTheyWalk()
        {
            yield return Boot(9, 100, 0, 11); rally.Autopilot = false; var recorder = app.GetComponent<ReplayRecorder>(); recorder.enabled = false; ReplayRecorder.Now = () => now;
            int tail = 0; float worst = 0, apart = 0;
            try
            {
                Assert.That(rally.StartMatch(), Is.True);
                for (int i = 0; i < 20 * 60; i++)
                {
                    Advance(); bool was = recorder.Recording; recorder.Tick(Frame); if (i % 120 == 0) yield return null;
                    if (!was || !recorder.Recording) continue;
                    recorder.Current.ReadPositions(recorder.Current.Count - 1, out _, out var human, out var rival);
                    for (int f = 0; f < 2; f++)
                    {
                        if (rally.Phase != RallyPhase.PointOver) continue; var d = drawn[f][drawn[f].Count - 1]; tail++;
                        worst = Mathf.Max(worst, Flat((f == 0 ? human : rival) - d.Waist).magnitude); apart = Mathf.Max(apart, Flat(d.Waist - figures[f].transform.position).magnitude);
                    }
                }
            }
            finally { ReplayRecorder.Reset(); }
            Debug.Log($"replay: {tail} frames after a point, drawn up to {apart:F2} m from the body, framed up to {worst:F2} m from the drawing");
            Assert.That(tail, Is.GreaterThan(60)); Assert.That(apart, Is.GreaterThan(1), "somebody walked"); Assert.That(worst, Is.LessThan(.75f), "metres from the drawn player");
        }

        // The finger chooses the serve before the pause is over: the ball leaves at once, and the racket goes through it right after.
        [UnityTest] public IEnumerator AServeOfTheFinger_FindsTheRacketReady([Values(.7f, 1.2f, 2f)] float after, [Values(false, true)] bool left)
        {
            Handedness.Left = left; yield return Boot(9, 100, 0, 11); rally.Autopilot = false; int served = 0;
            for (int i = 0; i < 24 * 60 && served < 2; i++)
            {
                var before = rally.Phase; Advance();
                if (before != RallyPhase.PointOver && rally.Phase == RallyPhase.PointOver && rally.Match.Server == PlayerId.Rival) rally.Match.PointWon(PlayerId.Human);
                if (rally.HumanServePause && rally.PauseElapsed > after)
                {
                    Assert.That(rally.ChooseHumanServe(new ClosedGesture(app.Host.LaunchId, "serve", 1, now - .2, now, true, GestureOutcome.Swing, new Vector2(3.2f, served == 0 ? 3.6f : 1f), .5f, app.Tuning.Applied)), Is.True);
                    var ball = app.Host.Current.Position; float nearest = float.MaxValue; int frame = -1; served++;
                    for (int n = 0; n < 8; n++)
                    {
                        Advance(); var d = drawn[0]; float gap = Vector3.Distance(d[d.Count - 1].Racket, ball); if (gap < nearest) { nearest = gap; frame = n; }
                        Assert.That(d[d.Count - 1].Grip, Is.LessThan(.03f), "the hand is on the racket");
                    }
                    Debug.Log($"finger {after} {left}: {nearest * 100:F1} cm, {frame + 1} frames after the ball");
                    Assert.That(nearest, Is.LessThan(.12f), "the racket goes through the place of the ball"); Assert.That(frame, Is.LessThan(5), "at once");
                }
                if (i % 120 == 0) yield return null;
            }
            Assert.That(served, Is.EqualTo(2));
        }

        [UnityTest] public IEnumerator TheRival_BouncesTheBallWithItsFreeHand()
        {
            yield return Boot(5, 100, 0, 11); rally.Autopilot = false; int high = 0, pauses = 0; float worst = 0; string where = "";
            for (int i = 0; i < 20 * 60; i++)
            {
                var before = rally.Phase; Advance(); if (before != RallyPhase.PointOver && rally.Phase == RallyPhase.PointOver) pauses++;
                double left = rally.WaitBetweenPoints - rally.PauseElapsed;
                if (rally.RivalServeRitualBall(out var ball) && ball.y > .92f && left > .2 && left < 1.3)
                {
                    high++; var t = figures[1].transform; var hand = t.TransformPoint(arms[1].Wrist(figures[1].RacketHand < 0 ? 0 : 1)); float gap = Vector3.Distance(hand, ball);
                    if (gap > worst) { worst = gap; where = $"{gap * 100:F0} cm at frame {i}, {left:F2} s before the serve, ball at {ball}, hand at {hand}"; }
                }
                if (i % 120 == 0) yield return null;
            }
            Debug.Log($"bounce: {high} frames, worst {where}");
            Assert.That(high, Is.GreaterThan(20)); Assert.That(worst, Is.LessThan(.17f), where);
        }

        [UnityTest] public IEnumerator BetweenPoints_TheOneWhoLostItLooksDown_AndTheOneWhoWonItStandsTall()
        {
            yield return PlayMatch(5, 30); int seen = 0;
            for (int i = 1; i < pause.Count; i++)
            {
                // A second and a quarter after the point, on the way to the next one.
                if (pause[i] < 0 || pause[i - 1] >= 0) continue; int at = i + 75; if (at >= pause.Count || pause[at] < .7f) continue;
                Drawn human = drawn[0][at], rival = drawn[1][at]; seen++;
                float Lean(Drawn d) => Vector3.Angle(d.Trunk * Vector3.up, Vector3.up); float Tall(Drawn d) => d.Neck.y - Mathf.Min(d.Shoe[0].y, d.Shoe[1].y);
                Debug.Log($"after a point at {i}: human (lost) leans {Lean(human):F0}, neck {Tall(human):F2}; rival (won) leans {Lean(rival):F0}, neck {Tall(rival):F2}");
                Assert.That(Lean(human), Is.GreaterThan(Lean(rival) + 6), "the loser is bent"); Assert.That(Tall(human), Is.LessThan(Tall(rival) - .03f), "and lower");
                Assert.That(human.Racket.y, Is.LessThan(rival.Racket.y - .3f), "with the racket hanging");
            }
            Assert.That(seen, Is.GreaterThanOrEqualTo(2));
        }

        [UnityTest] public IEnumerator APausedWalk_HoldsEveryPart()
        {
            yield return Boot(9, 100, 0, 11); rally.Autopilot = false; int held = 0;
            for (int i = 0; i < 14 * 60; i++)
            {
                Advance(); if (i % 120 == 0) yield return null;
                if (rally.Phase != RallyPhase.PointOver && !(i > 0 && pauseBefore) || i % 7 != 0) { pauseBefore = rally.Phase == RallyPhase.PointOver; continue; }
                pauseBefore = rally.Phase == RallyPhase.PointOver; held++;
                foreach (var figure in figures)
                {
                    var parts = figure.GetComponentsInChildren<Transform>(); var at = System.Array.ConvertAll(parts, p => p.position); var turn = System.Array.ConvertAll(parts, p => p.rotation);
                    for (int n = 0; n < 5; n++) figure.Animate(0);
                    for (int p = 0; p < parts.Length; p++)
                    {
                        Assert.That((parts[p].position - at[p]).magnitude, Is.LessThan(1e-4f), $"{figure.transform.parent.name}/{parts[p].name} at frame {i}");
                        Assert.That(Quaternion.Angle(parts[p].rotation, turn[p]), Is.LessThan(.1f), $"{figure.transform.parent.name}/{parts[p].name} turns at frame {i}");
                    }
                }
            }
            Assert.That(held, Is.GreaterThan(20));
        }
        private bool pauseBefore;

        // The varnish of the Show Court shows the players where they are drawn.
        [UnityTest] public IEnumerator BetweenPoints_TheFloorReflectsThePlayersWhereTheyWalk()
        {
            yield return Boot(9, 100, 0, 11); rally.Autopilot = false; app.SetCourtTheme(CourtThemeId.Show); yield return null; yield return null;
            var court = Object.FindAnyObjectByType<CourtView>(); float apart = 0;
            var floor = court.GetComponentsInChildren<MeshRenderer>().Select(r => r.sharedMaterial).First(m => m != null && m.HasProperty("_FloorFigure0"));
            for (int i = 0; i < 12 * 60; i++)
            {
                Advance(); court.TrackFigures(); if (i % 120 == 0) yield return null;
                for (int f = 0; f < 2; f++)
                {
                    var stain = floor.GetVector(f == 0 ? "_FloorFigure0" : "_FloorFigure1"); var d = drawn[f][drawn[f].Count - 1];
                    apart = Mathf.Max(apart, Flat(d.Waist - figures[f].transform.position).magnitude);
                    Assert.That((new Vector2(stain.x, stain.y) - Flat(d.Waist)).magnitude, Is.LessThan(.75f), $"player {f} at frame {i}");
                }
            }
            Assert.That(apart, Is.GreaterThan(1.2f), "one of them walked on its own");
        }

        private static Vector2 Flat(Vector3 way) => new Vector2(way.x, way.z);
    }
}

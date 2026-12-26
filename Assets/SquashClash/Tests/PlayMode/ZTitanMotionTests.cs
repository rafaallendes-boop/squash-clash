using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using NUnit.Framework;
using SquashClash.Core.Config;
using SquashClash.Core.Rally;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Rally;
using SquashClash.Runtime.Shot;
using SquashClash.Runtime.Visual;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
namespace SquashClash.Runtime.Tests
{
    // Titan Motion on the real figures in a seeded rally at 60 frames a second: feet that stay on the court, a stroke that is
    // prepared, a racket that meets the ball, a hand that keeps the grip, and a match that never notices.
    public sealed partial class ZTitanMotionTests
    {
        private const float Frame = 1f / 60; private float perFrame = Frame;
        private sealed class Shot { public int At, Who; public bool Missed; public Vector3 Contact, Met, Leaves; }
        private sealed class Drawn
        {
            public Vector3[] Shoe = new Vector3[2], ShoeUp = new Vector3[2], Toe = new Vector3[2], Heel = new Vector3[2]; public bool[] Down = new bool[2]; public RallyPhase Phase; public Vector3 Racket, Hip, Waist, Neck, Head, Face, Hand, Shoulder, Ball; public Quaternion Trunk; public bool Forehand; public int Lead; public float Yaw, Grip, Side, Speed, Split, Size, Coming, Crossed; public float[] Knee = new float[2];
        }
        private AppBootstrap app; private ShotController controller; private SwingView swing; private StrokeFx fx; private RallyDirector rally;
        private readonly CharacterView[] figures = new CharacterView[2]; private readonly FigureArms[] arms = new FigureArms[2];
        private readonly List<Drawn>[] drawn = { new List<Drawn>(), new List<Drawn>() };
        private readonly List<Shot> shots = new List<Shot>();
        private readonly StringBuilder trace = new StringBuilder(); private double now;

        private IEnumerator Boot(long seed, double energy = 100, double missMs = 0, int match = 0, ShotLine line = ShotLine.Straight, AiLevel level = AiLevel.Medium)
        {
            // A match that ended in the freeze of a point would hold the figures of this one before they find the game.
            PointEndFreeze.Reset();
            yield return PlayModeTestWorld.ClearApp(); yield return SceneManager.LoadSceneAsync("Main"); yield return null; yield return null;
            app = AppBootstrap.Instance; app.GetComponent<ResumeOverlay>().Continue(); app.Clock.Paused = false;
            app.Tuning.LoadPreset(PresetCodec.FromSet(app.Tuning.Defaults, "Titan Motion fixture", app.Build.Label), new List<string>());
            bool tired = energy < 100; TiredPose.Enabled = tired; app.Tuning.Set("fatigue.enabled", tired ? 1 : 0); app.Tuning.Set("launcher.repeatSeconds", 0); app.LaunchCurrent();
            controller = app.GetComponent<ShotController>(); swing = app.GetComponent<SwingView>(); fx = app.GetComponent<StrokeFx>(); rally = app.Rally;
            yield return null; yield return null;
            app.Host.enabled = app.enabled = controller.enabled = swing.enabled = fx.enabled = rally.enabled = false;
            for (int f = 0; f < 2; f++) { figures[f] = (f == 0 ? app.Players.Human : app.Players.Rival).Find("Figure").GetComponent<CharacterView>(); figures[f].enabled = false; }
            rally.Autopilot = true; rally.AutopilotLine = line; rally.AutopilotTimingSigmaMs = missMs; rally.Level = level; rally.Seed = seed; if (tired) rally.SetTestEnergy(energy);
            if (match > 0) { rally.SetParams(new RallyParams { MatchTarget = match, MatchMargin = 1 }); Assert.That(rally.StartMatch(), Is.True); }
            else Assert.That(rally.StartMode(), Is.True);
            arms[0] = arms[1] = null; foreach (var list in drawn) list.Clear(); shots.Clear(); trace.Clear(); PointEndFreeze.Now = () => now;
        }
        [UnitySetUp] public IEnumerator Setup() { AthleteMotion.Enabled = true; perFrame = Frame; yield return null; }
        [UnityTearDown] public IEnumerator Cleanup() { AthleteMotion.Enabled = true; AthleteMotion.RacketMeetsTheBall = false; Handedness.Left = false; PlayerPrefs.DeleteKey(Handedness.Key); TiredPose.Enabled = false; PointReactionPose.Enabled = true; PointEndFreeze.Reset(); yield return PlayModeTestWorld.ClearApp(); }

        private void Advance()
        {
            bool ahead = rally.RivalStrokeAhead(out long step, out _); var contact = Vector3.zero;
            if (ahead && app.Host.Prediction != null) { var states = app.Host.Prediction.States; long i = step - states[0].Step; if (i >= 0 && i < states.Count) contact = states[(int)i].Position; }
            if (rally.Phase == RallyPhase.HumanReception && controller.ShownPlan.Exists) contact = controller.ShownPlan.PStar;
            int human = fx.HumanStrokes, rival = fx.RivalStrokes;
            app.Host.Advance(perFrame); controller.ProcessPending(); rally.Tick(); swing.Tick(perFrame); fx.Tick(perFrame); now += perFrame;
            if (fx.HumanStrokes > human) { var hit = controller.LastRecord; shots.Add(new Shot { At = drawn[0].Count, Who = 0, Contact = contact, Met = new Vector3(hit.ContactX, hit.ContactY, hit.ContactZ), Missed = !hit.Applied }); }
            if (fx.RivalStrokes > rival) shots.Add(new Shot { At = drawn[0].Count, Who = 1, Contact = contact, Missed = !ahead });
            if (shots.Count > 0 && shots[shots.Count - 1].At == drawn[0].Count) shots[shots.Count - 1].Leaves = app.Host.Current.Velocity;
            for (int f = 0; f < 2; f++)
            {
                var figure = figures[f]; figure.Animate(perFrame); var t = figure.transform; var d = new Drawn();
                for (int i = 0; i < 2; i++)
                {
                    string side = i == 0 ? "L" : "R"; var shoe = t.Find("Shoe" + side);
                    d.Shoe[i] = shoe.position; d.ShoeUp[i] = shoe.up; d.Down[i] = figure.Motion.OnTheFloor(i);
                    // What it rolls over: the ball of the foot and the back of the heel.
                    d.Toe[i] = shoe.position + shoe.rotation * new Vector3(0, -.05f, -.145f); d.Heel[i] = shoe.position + shoe.rotation * new Vector3(0, -.05f, .135f);
                    d.Knee[i] = Vector3.Angle(t.Find("Thigh" + side).up, t.Find("Shin" + side).up);
                }
                // The hips from the point gameplay gives the body.
                var torso = t.Find("Torso"); d.Hip = torso.position - t.position;
                d.Waist = torso.position; d.Trunk = torso.rotation; d.Neck = torso.position + torso.up * .5f; d.Head = t.Find("Head").position; d.Face = t.Find("Head").rotation * Vector3.back; d.Ball = app.Host.RenderPosition;
                int arm = figure.RacketHand < 0 ? 1 : 0; d.Hand = t.TransformPoint((arms[f] ??= new FigureArms(t)).Wrist(arm)); d.Shoulder = t.TransformPoint(arms[f].Shoulder(arm));
                d.Phase = rally.Phase; var body = f == 0 ? rally.Human : rally.Rival; d.Speed = body == null ? 0 : body.Velocity.magnitude;
                d.Split = figure.SplitOpen; d.Size = t.Find("Racket").localScale.magnitude;
                var cue = figure.Stroke; d.Coming = cue.Exists ? cue.Seconds : 9; d.Crossed = cue.Crossed; d.Forehand = cue.Exists && !cue.Across && cue.Shape == CharacterView.StrokeShape.Drive; d.Racket = t.TransformPoint(figure.RacketLocalPosition); d.Yaw = figure.Yaw; d.Grip = figure.GripGap; d.Side = figure.RacketSign;
                d.Lead = figure.LeadFootLocal == figure.ShoeLocal(0) ? 0 : 1; drawn[f].Add(d);
            }
            var h = rally.Human; var r = rally.Rival; var ball = app.Host.Current;
            trace.Append(ball.Step).Append('|').Append(rally.Phase).Append('|').Append(h.Position.x.ToString("R")).Append(',').Append(h.Position.y.ToString("R")).Append('|')
                .Append(r.Position.x.ToString("R")).Append(',').Append(r.Position.y.ToString("R")).Append('|').Append(ball.Position.x.ToString("R")).Append(',')
                .Append(ball.Position.y.ToString("R")).Append(',').Append(ball.Position.z.ToString("R")).Append('|').Append(rally.HumanPoints).Append('-').Append(rally.RivalPoints).Append('\n');
        }
        private IEnumerator Play(long seed, float seconds, double missMs = 0, int match = 0)
        {
            yield return Boot(seed, 100, missMs, match);
            for (int i = 0; i < Mathf.RoundToInt(seconds / perFrame); i++) { Advance(); if (i % 120 == 0) yield return null; }
        }
        // Strokes of a rally in course, with time to prepare for them.
        private IEnumerable<Shot> Prepared(int who)
        {
            int last = -999;
            foreach (var shot in shots) { if (shot.Who == who && !shot.Missed && shot.At - last > 45 && shot.At > 100 && shot.At + 12 < drawn[who].Count) yield return shot; last = shot.At; }
        }

        // The player at the T watches the opponent hit behind it, over the shoulder, with the chest open to that side: the eyes do the rest, except
        // for a ball straight behind, where it turns as far as a neck goes.
        [UnityTest] public IEnumerator AtTheT_ThePlayerWatchesTheBallBehindIt([Values(5, 9, 11)] long seed)
        {
            yield return Play(seed, 20); int behind = 0;
            foreach (var shot in shots)
            {
                int who = 1 - shot.Who; if (shot.At < 60 || shot.At >= drawn[who].Count) continue;
                // A moment before the hit; the watcher stands still, well ahead of the ball.
                var d = drawn[who][shot.At - 4]; if (d.Phase == RallyPhase.PointOver || d.Speed > .6f || d.Ball.z - d.Head.z < 1.2f) continue;
                Vector3 to = d.Ball - d.Head, face = d.Face; to.y = face.y = 0; float off = Vector3.Angle(to, face), open = Vector3.Angle(Vector3.back, to); behind++;
                float chest = Mathf.Abs(Mathf.DeltaAngle(0, d.Yaw)); string which = $"{(who == 0 ? "human" : "rival")} at {shot.At}: the ball is {open:F0} degrees round, the face {off:F0} away from it, the chest at {chest:F0}";
                Debug.Log("watch " + which);
                Assert.That(chest, Is.InRange(25, 60), which); Assert.That(off < 40 || open - off > 108, Is.True, which);
            }
            Assert.That(behind, Is.GreaterThanOrEqualTo(2), "strokes behind somebody who stands at the T");
        }

        [UnityTest] public IEnumerator AFootOnTheFloor_StaysWhereItIs([Values(5, 9)] long seed)
        {
            yield return Play(seed, 14);
            for (int f = 0; f < 2; f++)
                for (int i = 0; i < 2; i++)
                {
                    int planted = 0; float worst = 0; int at = 0;
                    for (int n = 1; n < drawn[f].Count; n++)
                    {
                        // Flat on the floor in both frames.
                        var a = drawn[f][n - 1]; var b = drawn[f][n];
                        if (a.Shoe[i].y > .0505f || b.Shoe[i].y > .0505f || a.ShoeUp[i].y < .9999f || b.ShoeUp[i].y < .9999f) continue;
                        planted++; float slid = (b.Shoe[i] - a.Shoe[i]).magnitude; if (slid > worst) { worst = slid; at = n; }
                    }
                    Assert.That(planted, Is.GreaterThan(200), "it does stand on the floor");
                    Assert.That(worst, Is.LessThanOrEqualTo(.004f), (f == 0 ? "human" : "rival") + " foot " + i + " slides at frame " + at);
                }
        }

        // Flat or not: it rolls over its toes or its heel, and that part of it does not move. The heel comes up as fast as a body that goes
        // away takes it, or slowly; it does not jump up.
        [UnityTest] public IEnumerator AFootThatStands_RollsOverItsToes_AndNeverPops([Values(5, 9)] long seed, [Values(0, 60)] int missMs)
        {
            yield return Play(seed, 24, missMs);
            for (int f = 0; f < 2; f++)
                for (int i = 0; i < 2; i++)
                {
                    int planted = 0, slidAt = 0, popAt = 0; float slid = 0, pop = 0;
                    for (int n = 1; n < drawn[f].Count; n++)
                    {
                        var a = drawn[f][n - 1]; var b = drawn[f][n];
                        // A new place at the start of a point is not a step.
                        if (!a.Down[i] || !b.Down[i] || (b.Waist - a.Waist).magnitude > .6f) continue;
                        planted++; float moved = Mathf.Min((b.Toe[i] - a.Toe[i]).magnitude, (b.Heel[i] - a.Heel[i]).magnitude), jumped = (b.Shoe[i] - a.Shoe[i]).magnitude - Mathf.Max(0, b.Speed / 60 - .055f);
                        if (moved > slid) { slid = moved; slidAt = n; }
                        if (jumped > pop) { pop = jumped; popAt = n; }
                    }
                    string all = $"{(f == 0 ? "human" : "rival")} {(i == 0 ? "left" : "right")}: {planted} frames planted, slid {slid * 1000:F1} mm at {slidAt}, jumped {pop:F3} m at {popAt};" + Soles(f, i, slidAt) + Soles(f, i, popAt); Debug.Log(all);
                    Assert.That(planted, Is.GreaterThan(400), all); Assert.That(slid, Is.LessThanOrEqualTo(.006f), all); Assert.That(pop, Is.LessThanOrEqualTo(.055f), all);
                }
        }

        // How the sole lies on the floor around a frame, in degrees: toes up is negative, heel up is positive.
        private string Soles(int f, int i, int at)
        {
            var text = new StringBuilder($" [{at}:");
            for (int n = Mathf.Max(0, at - 2); n <= Mathf.Min(at + 1, drawn[f].Count - 1); n++)
            {
                var d = drawn[f][n]; var along = d.Heel[i] - d.Toe[i]; float roll = Mathf.Asin(Mathf.Clamp(along.y / along.magnitude, -1, 1)) * Mathf.Rad2Deg;
                text.Append($" {(d.Down[i] ? "" : "air ")}{roll:F1}/{Mathf.Atan2(-along.x, along.z) * Mathf.Rad2Deg:F0} y{d.Shoe[i].y:F3}");
            }
            return text.Append(']').ToString();
        }

        // Review of a6d79f1b: the shoulders used to turn to the side of the last stroke, or of the ball as it is now, and whirl round at the end.
        [UnityTest] public IEnumerator APlayer_NeverTurnsItsBack_OnTheBallThatComes([Values(5, 9, 11)] long seed, [Values(0, 5)] int match)
        {
            yield return Play(seed, 24, match > 0 ? 60 : 0, match);
            var log = new StringBuilder(); int strokes = 0; float worst = 0; string which = "";
            foreach (var shot in shots)
            {
                if (shot.Missed || shot.At >= drawn[shot.Who].Count) continue;
                var d = drawn[shot.Who]; var phase = shot.Who == 0 ? RallyPhase.HumanReception : RallyPhase.RivalReception; float side = d[shot.At].Side, away = 0; int at = 0, from = shot.At - 1;
                while (from > 0 && d[from - 1].Phase == phase) from--;
                // A fifth of a second to leave the stroke before.
                for (int n = from + 12; n < shot.At; n++) { float turned = d[n].Yaw * side; if (turned > away) { away = turned; at = n; } }
                strokes++; log.Append($"[{(shot.Who == 0 ? "human" : "rival")} {shot.At}: {away:F0} at {at}] "); if (away > worst) { worst = away; which = log.ToString(); }
            }
            Debug.Log("back turned, degrees: " + log); Assert.That(strokes, Is.GreaterThan(8)); Assert.That(worst, Is.LessThan(40), which);
        }

        // The finger lets go late: the ball is hit from where it is, over the foot that was already on the floor.
        [UnityTest] public IEnumerator ALateHit_DoesNotLiftTheFrontFootAgain([Values(5, 11)] long seed, [Values(60, 110)] int missMs)
        {
            yield return Play(seed, 24, missMs, 5);
            var log = new StringBuilder(); int strokes = 0; var d = drawn[0];
            foreach (var shot in shots)
            {
                if (shot.Who != 0 || shot.At + 9 >= d.Count || shot.At < 40) continue;
                int lead = d[shot.At].Lead, landed = -1, lifted = -1;
                for (int n = shot.At - 14; n <= shot.At + 8; n++)
                {
                    if (d[n].Down[lead] && !d[n - 1].Down[lead]) landed = n;
                    if (landed > 0 && !d[n].Down[lead] && d[n - 1].Down[lead]) lifted = n;
                }
                strokes++; if (lifted > 0) log.Append($"[hit {shot.At}, foot down {landed}, up again {lifted}] ");
            }
            Assert.That(strokes, Is.GreaterThan(3)); Assert.That(log.Length, Is.Zero, log.ToString());
        }

        [UnityTest] public IEnumerator AFootInTheAir_NeverTwitchesBack([Values(5, 9)] long seed)
        {
            yield return Play(seed, 14);
            for (int f = 0; f < 2; f++)
                for (int i = 0; i < 2; i++)
                    for (int n = 2; n < drawn[f].Count; n++)
                    {
                        var came = drawn[f][n - 1].Shoe[i] - drawn[f][n - 2].Shoe[i]; var goes = drawn[f][n].Shoe[i] - drawn[f][n - 1].Shoe[i]; came.y = goes.y = 0;
                        if (came.magnitude < .03f || goes.magnitude < .03f || goes.magnitude > Footwork.Teleport || came.magnitude > Footwork.Teleport) continue;
                        Assert.That(Vector3.Angle(came, goes), Is.LessThanOrEqualTo(100), (f == 0 ? "human" : "rival") + " foot " + i + " turns back at frame " + n);
                    }
        }

        [UnityTest] public IEnumerator EveryStroke_IsPrepared_AndPlayedOverAPlantedFrontLeg([Values(5, 9)] long seed)
        {
            yield return Play(seed, 14);
            for (int f = 0; f < 2; f++)
            {
                int count = 0;
                foreach (var shot in Prepared(f))
                {
                    count++; string which = (f == 0 ? "human" : "rival") + " stroke at frame " + shot.At + ": ";
                    var before = drawn[f][shot.At - 15]; var hit = drawn[f][shot.At + 1];
                    Assert.That(-before.Yaw * before.Side, Is.GreaterThanOrEqualTo(45), which + "a quarter of a second before, the shoulders are turned to the ball");
                    Assert.That((hit.Shoe[0] - hit.Shoe[1]).magnitude, Is.GreaterThanOrEqualTo(.45f), which + "a real step into the ball");
                    Assert.That(hit.Shoe[hit.Lead].y, Is.LessThanOrEqualTo(.075f), which + "the front foot is down");
                    Assert.That(hit.Knee[hit.Lead], Is.GreaterThanOrEqualTo(45), which + "its knee bends");
                    Assert.That(hit.Knee[1 - hit.Lead], Is.LessThanOrEqualTo(75), which + "and the back leg stretches behind it");
                }
                Assert.That(count, Is.GreaterThanOrEqualTo(2), "strokes to look at");
            }
        }

        // A forehand drive comes from above: a fifth of a second before the hit the hand is up by the head and the elbow at 115 degrees or less.
        [UnityTest] public IEnumerator AForehandDrive_IsPrepared_WithTheElbowBent_AndTheHandUp()
        {
            int count = 0; var low = new StringBuilder();
            foreach (long seed in new long[] { 5, 9, 11 })
            {
                // Across the court the player finds the other side of the rival.
                yield return Boot(seed, line: ShotLine.Cross);
                for (int i = 0; i < 1200; i++) { Advance(); if (i % 120 == 0) yield return null; }
                foreach (var shot in Prepared(1))
                {
                    var d = drawn[1][shot.At - 12]; if (!d.Forehand) continue;
                    float up = d.Hand.y - d.Neck.y, reach = Vector3.Distance(d.Hand, d.Shoulder); string which = $"[seed {seed}, hit at {shot.At}: hand {up:F2} m above the neck, {reach:F2} m from the shoulder] ";
                    count++; Debug.Log("forehand " + which); if (up < .10f || reach > .45f) low.Append(which);
                }
            }
            Assert.That(count, Is.GreaterThan(2), "forehand drives to look at"); Assert.That(low.ToString(), Is.Empty);
        }

        // Down its own side wall the player stays side on and the racket finishes in front; across the court the chest opens and the racket goes
        // round. It shows once the ball has left: before that it would tell the opponent where to run.
        [UnityTest] public IEnumerator ACrossCourtStroke_OpensTheBody_AndTakesTheRacketAcross([Values(0, 1)] int who)
        {
            var open = new float[2, 2]; var far = new float[2, 2]; var many = new int[2, 2]; int waits = 0;
            foreach (long seed in new long[] { 5, 9, 11 })
            foreach (var line in who == 0 ? new[] { ShotLine.Straight, ShotLine.Cross } : new[] { ShotLine.Straight })
            {
                yield return Boot(seed, line: line);
                for (int i = 0; i < 20 * 60; i++) { Advance(); if (i % 120 == 0) yield return null; }
                // Until the ball has left nothing tells where it goes, and where the last one went is no hint.
                for (int n = 0; n < drawn[who].Count; n++) if (drawn[who][n].Coming > 0) { waits++; Assert.That(drawn[who][n].Crossed, Is.Zero, $"seed {seed}, frame {n}, {drawn[who][n].Coming:F2} s before the ball"); }
                foreach (var shot in Prepared(who))
                {
                    if (shot.At + 16 >= drawn[who].Count || shot.Leaves.z > -2) continue;
                    var hit = drawn[who][shot.At]; float side = hit.Side, off = Mathf.Atan2(-shot.Leaves.x * side, -shot.Leaves.z) * Mathf.Rad2Deg;
                    int kind = off > 11 ? 1 : off < 4 ? 0 : -1, hand = figures[who].RacketHand * side < 0 ? 0 : 1;
                    // How far the chest has opened away from the ball's side, and how far across it the racket is.
                    float Opened(int at) => Mathf.DeltaAngle(0, drawn[who][at].Yaw) * side;
                    float Across(int at) => (drawn[who][at].Racket.x - drawn[who][at].Waist.x) * -side;
                    Debug.Log($"cross {(who == 0 ? "human" : "rival")} seed {seed} at {shot.At}: {(hand == 0 ? "forehand" : "backhand")}, the ball leaves {off:F0} degrees across, chest {Opened(shot.At + 14):F0}, racket {Across(shot.At + 14):F2}, at the hit {Opened(shot.At):F0}");
                    if (kind < 0) continue;
                    open[hand, kind] += Opened(shot.At + 14); far[hand, kind] += Across(shot.At + 14); many[hand, kind]++;
                }
            }
            int compared = 0;
            for (int hand = 0; hand < 2; hand++)
            {
                string all = $"{(hand == 0 ? "forehand" : "backhand")}: {many[hand, 0]} straight, {many[hand, 1]} across"; if (many[hand, 0] < 2 || many[hand, 1] < 2) { Debug.Log("cross, too few: " + all); continue; }
                float Mean(float[,] of, int kind) => of[hand, kind] / many[hand, kind];
                all += $"; chest {Mean(open, 0):F0} and {Mean(open, 1):F0}, racket {Mean(far, 0):F2} and {Mean(far, 1):F2}"; Debug.Log("cross, " + all); compared++;
                Assert.That(Mean(open, 1) - Mean(open, 0), Is.GreaterThan(18), all); Assert.That(Mean(far, 1) - Mean(far, 0), Is.GreaterThan(.18f), all);
            }
            Assert.That(compared, Is.GreaterThanOrEqualTo(1), "strokes of both kinds to compare"); Assert.That(waits, Is.GreaterThan(500), "frames before a stroke");
        }

        [UnityTest] public IEnumerator TheRivalRacket_MeetsTheBall_AndNeverJumps([Values(5, 9)] long seed)
        {
            yield return Play(seed, 14);
            int count = 0;
            foreach (var shot in Prepared(1))
            {
                count++; var a = drawn[1][shot.At - 1].Racket; var b = drawn[1][shot.At].Racket; var way = b - a;
                float t = Mathf.Clamp01(Vector3.Dot(shot.Contact - a, way) / Mathf.Max(1e-6f, way.sqrMagnitude));
                Assert.That(Vector3.Distance(a + way * t, shot.Contact), Is.LessThanOrEqualTo(.12f), "the head goes through the ball at frame " + shot.At);
                Assert.That(Vector3.Distance(b, shot.Contact), Is.LessThanOrEqualTo(.12f), "and the frame of the hit shows it there, at " + shot.At);
                for (int n = shot.At - 30; n <= shot.At + 10; n++)
                    Assert.That(Vector3.Distance(drawn[1][n].Racket, drawn[1][n - 1].Racket), Is.LessThanOrEqualTo(.45f), "no jump at frame " + n);
            }
            Assert.That(count, Is.GreaterThanOrEqualTo(2), "strokes to look at");
        }

        // A phone that drops to 30 frames, or a screen of 120: the feet hold the floor, the body does not jump and the racket is on the ball all the same.
        [UnityTest] public IEnumerator AtAnyFrameRate_TheFeetHold_AndTheRacketMeetsTheBall([Values(30, 60, 120)] int fps)
        {
            perFrame = 1f / fps; yield return Play(5, 14);
            float slid = 0, fast = 0, off = 0, narrow = 9; string slides = "", runs = "", away = "", stands = ""; int strokes = 0;
            for (int f = 0; f < 2; f++)
                for (int n = fps; n < drawn[f].Count; n++)
                {
                    var a = drawn[f][n - 1]; var b = drawn[f][n]; string which = $"{(f == 0 ? "human" : "rival")} at {n * perFrame:F2} s"; float speed = Flat(b.Waist - a.Waist).magnitude / perFrame;
                    if (speed > fast) { fast = speed; runs = which; }
                    for (int i = 0; i < 2; i++)
                        if (a.Down[i] && b.Down[i]) { float moved = Mathf.Min((b.Toe[i] - a.Toe[i]).magnitude, (b.Heel[i] - a.Heel[i]).magnitude); if (moved > slid) { slid = moved; slides = which; } }
                }
            foreach (var shot in shots)
            {
                if (shot.Missed || shot.At * perFrame < 1.7f || shot.At + 1 >= drawn[0].Count) continue;
                strokes++; var hit = drawn[shot.Who][shot.At]; string which = $"{(shot.Who == 0 ? "human" : "rival")} at {shot.At * perFrame:F2} s"; float wide = (hit.Shoe[0] - hit.Shoe[1]).magnitude;
                if (wide < narrow) { narrow = wide; stands = which; }
                // Rule E1: the player's racket gets there later.
                if (shot.Who == 1 && Vector3.Distance(hit.Racket, shot.Contact) > off) { off = Vector3.Distance(hit.Racket, shot.Contact); away = which; }
            }
            Debug.Log($"{fps} frames per second, {strokes} strokes: a planted foot slides {slid * 1000:F1} mm ({slides}), the hips run at {fast:F1} m/s ({runs}), the rival's racket is {off * 100:F0} cm off the ball ({away}), the feet {narrow:F2} m apart ({stands})");
            Assert.That(strokes, Is.GreaterThan(5)); Assert.That(slid, Is.LessThanOrEqualTo(.006f), "metres, " + slides); Assert.That(fast, Is.LessThan(6), "metres per second, " + runs);
            Assert.That(off, Is.LessThanOrEqualTo(.12f), "metres from the ball, " + away); Assert.That(narrow, Is.GreaterThanOrEqualTo(.45f), "a real step into the ball, " + stands);
        }

        // From the side of the ball to the other one the racket goes past the chest, whatever the side: behind the back there is no arm for it.
        [UnityTest] public IEnumerator TheFinish_GoesRoundTheFront([Values(false, true)] bool left)
        {
            var crossings = new int[2]; string behind = "";
            foreach (long seed in new long[] { 5, 9, 11 })
            {
                Handedness.Left = left; yield return Play(seed, 20);
                for (int f = 0; f < 2; f++)
                    foreach (var shot in shots)
                    {
                        if (shot.Who != f || shot.Missed || shot.At + 24 >= drawn[f].Count) continue;
                        // The player's racket gets to the ball 60 ms after it leaves (rule E1): its finish starts there.
                        for (int n = shot.At + (f == 0 ? 5 : 1); n <= shot.At + 24; n++)
                        {
                            // As the trunk sees it: a backhand is hit with the back half turned to the front wall.
                            Vector3 Seen(Drawn d) => Quaternion.Inverse(d.Trunk) * (d.Racket - d.Waist);
                            Vector3 a = Seen(drawn[f][n - 1]), b = Seen(drawn[f][n]); if (a.x * b.x >= 0) continue;
                            var middle = Vector3.Lerp(a, b, a.x / (a.x - b.x)); if (middle.y > .75f) continue; // over the head
                            crossings[f]++; if (middle.z > 0) behind += $"[{(f == 0 ? "human" : "rival")} seed {seed}, hit at {shot.At}, frame {n}: {middle.z:F2} m behind, {middle.y:F2} up] ";
                        }
                    }
            }
            Debug.Log($"finish, {(left ? "left" : "right")}: from one side of the trunk to the other {crossings[0]} times the player and {crossings[1]} the rival, behind the back: {behind}");
            Assert.That(behind, Is.Empty); Assert.That(Mathf.Min(crossings[0], crossings[1]), Is.GreaterThanOrEqualTo(4), "finishes to look at");
        }

        // The opponent is about to hit: the player is off the floor just before the contact and lands on both feet right after it.
        [UnityTest] public IEnumerator TheSplitStep_LandsWithTheOpponentsContact([Values(5, 9)] long seed)
        {
            yield return Play(seed, 14);
            int count = 0;
            for (int f = 0; f < 2; f++)
                foreach (var shot in Prepared(1 - f))
                {
                    // Still on its way back to the T, it runs.
                    if (drawn[f][shot.At - 8].Speed > .5f || drawn[f][shot.At].Speed > .5f) continue;
                    count++; bool up = false; int landed = -1; string which = (f == 0 ? "human" : "rival") + " waiting for the contact at frame " + shot.At;
                    for (int n = shot.At - 9; n <= shot.At + 1; n++) up |= drawn[f][n].Shoe[0].y > .06f && drawn[f][n].Shoe[1].y > .06f;
                    for (int n = shot.At + 1; n <= shot.At + 12 && landed < 0; n++) if (drawn[f][n].Shoe[0].y < .056f && drawn[f][n].Shoe[1].y < .056f) landed = n;
                    Assert.That(up, Is.True, which + ": it hops before it");
                    Assert.That(landed, Is.InRange(shot.At + 1, shot.At + 8), which + ": it lands with it");
                    Assert.That(Mathf.Abs(drawn[f][landed].Shoe[0].x - drawn[f][landed].Shoe[1].x), Is.GreaterThanOrEqualTo(.45f), which + ": feet apart");
                }
            Assert.That(count, Is.GreaterThanOrEqualTo(2), "waits to look at");
        }

        // Nobody jumps with straight legs: the knees give first, and the hop is pushed from there.
        [UnityTest] public IEnumerator TheHop_IsPushedFromTheFloor([Values(5, 9)] long seed)
        {
            yield return Play(seed, 20);
            int count = 0; var flat = new StringBuilder();
            for (int f = 0; f < 2; f++)
                for (int n = 40; n + 12 < drawn[f].Count; n++)
                {
                    var d = drawn[f]; if (d[n - 1].Split > 0 || d[n].Split <= 0 || d[n].Speed > .3f || d[n - 26].Speed > .3f) continue;
                    float before = d[n - 26].Waist.y, low = 9, top = 0;
                    for (int i = n - 12; i <= n + 2; i++) low = Mathf.Min(low, d[i].Waist.y);
                    for (int i = n; i <= n + 9; i++) top = Mathf.Max(top, d[i].Waist.y);
                    string which = $"[{(f == 0 ? "human" : "rival")} at {n}: the hips go {(before - low) * 100:F1} cm down and {(top - low) * 100:F1} cm up] ";
                    count++; Debug.Log("hop " + which); if (before - low < .03f || top - low < .06f) flat.Append(which);
                }
            Assert.That(count, Is.GreaterThanOrEqualTo(3), "hops to look at"); Assert.That(flat.ToString(), Is.Empty);
        }

        // Most volleys on offer are left to bounce: a split step spent on one is missing when the ball is hit.
        [UnityTest] public IEnumerator TheSplitStep_IsForTheHit_NotForAVolleyThatIsOnlyOffered([Values(9, 11)] long seed)
        {
            // The volleys of seed 11 that the human lets go come after the first half minute.
            yield return Play(seed, seed == 11 ? 90 : 24);
            int count = 0; var early = new StringBuilder();
            for (int f = 0; f < 2; f++)
                for (int n = 1; n < drawn[f].Count; n++)
                {
                    var d = drawn[f]; if (d[n - 1].Split > 0 || d[n].Split <= 0) continue;
                    var hit = shots.Find(shot => shot.Who == 1 - f && shot.At >= n); if (hit == null || d[n].Phase != d[hit.At - 1].Phase) continue;
                    count++; if (hit.At - n > 20) early.Append($"[{(f == 0 ? "human" : "rival")} hops at {n}, the hit is at {hit.At}] ");
                }
            Assert.That(count, Is.GreaterThan(6), "split steps to look at"); Assert.That(early.Length, Is.Zero, early.ToString());
        }

        // The hand is part of the racket: a racket that swells with the hit would take it off the arm.
        [UnityTest] public IEnumerator TheRacket_KeepsItsSize_SoTheHandStaysOnTheArm()
        {
            yield return Play(5, 14);
            for (int f = 0; f < 2; f++) foreach (var d in drawn[f]) Assert.That(d.Size, Is.EqualTo(drawn[f][0].Size).Within(1e-4f), f == 0 ? "human" : "rival");
            Assert.That(shots.Exists(shot => shot.Who == 1 && !shot.Missed), Is.True, "the rival did hit");
        }

        // Seed 11 has balls met more than a metre from the body, on both sides.
        [UnityTest] public IEnumerator TheBody_GoesToAFarBall_WithoutLeaping()
        {
            yield return Play(11, 32);
            for (int f = 0; f < 2; f++)
            {
                float worst = 0; int at = 0;
                for (int n = 30; n < drawn[f].Count; n++)
                {
                    float moved = (drawn[f][n].Hip - drawn[f][n - 1].Hip).magnitude;
                    if (moved > worst) { worst = moved; at = n; }
                }
                Assert.That(worst * 60, Is.LessThanOrEqualTo(3.6f), (f == 0 ? "human" : "rival") + " hips, metres a second at frame " + at);
            }
        }

        // The finger lets go late, with the ball already past the point where it was going to be hit: the body has gone after it meanwhile,
        // and the racket does not have to pull it there in the two frames it has left.
        private static readonly int[][] LateFingers = { new[] { 5, 60 }, new[] { 9, 110 } };
        [UnityTest] public IEnumerator ABallThatGoesPast_IsFollowedByTheBody([ValueSource(nameof(LateFingers))] int[] seedAndMiss)
        {
            yield return Play(seedAndMiss[0], 24, seedAndMiss[1], 5);
            var log = new StringBuilder(); int late = 0; var d = drawn[0];
            foreach (var shot in shots)
            {
                if (shot.Who != 0 || shot.Missed || shot.At + 9 >= d.Count || shot.At < 40) continue;
                float past = Vector3.Dot(shot.Met - shot.Contact, (d[shot.At - 1].Ball - d[shot.At - 2].Ball).normalized);
                if (past < .3f) continue;
                late++;
                for (int n = shot.At - 8; n <= shot.At + 8; n++)
                {
                    float speed = (d[n].Hip - d[n - 1].Hip).magnitude * 60;
                    if (speed > 6) log.Append($"[hit {shot.At}, {past:F2} m past: {speed:F1} m/s at {n - shot.At:+0;-0}] ");
                }
            }
            Assert.That(late, Is.GreaterThan(0)); Assert.That(log.Length, Is.Zero, log.ToString());
        }

        // The court camera looks down from behind the players: a trunk that leans toward it is seen from over the head, lying flat, and
        // hips under the height of a bent knee are those of somebody sitting on the floor. Only a lunge at the front wall goes lower, with the back
        // leg stretched out (SP-94 asks for 12 cm under any other stroke). Seed 11 has the low balls behind the body, and one of those lunges.
        [UnityTest] public IEnumerator TheTrunk_NeverLiesDown_AndTheHipsStayOverTheKnees([Values(5, 11)] long seed, [Values(0, 60)] int missMs)
        {
            yield return Play(seed, 24, missMs);
            for (int f = 0; f < 2; f++)
            {
                float lean = 0, back = 0, low = 9, spare = 9; int leanAt = 0, backAt = 0, lowAt = 0;
                for (int n = 30; n < drawn[f].Count; n++)
                {
                    var trunk = drawn[f][n].Neck - drawn[f][n].Waist; float all = Vector3.Angle(trunk, Vector3.up), toward = Mathf.Atan2(trunk.z, trunk.y) * Mathf.Rad2Deg;
                    if (all > lean) { lean = all; leanAt = n; }
                    if (toward > back) { back = toward; backAt = n; }
                    float over = drawn[f][n].Hip.y - Mathf.Lerp(.47f, .41f, AthleteMotion.Frontness(drawn[f][n].Waist.z - drawn[f][n].Hip.z));
                    if (over < spare) { spare = over; low = drawn[f][n].Hip.y; lowAt = n; }
                }
                string who = f == 0 ? "human" : "rival", all3 = $"{who}: lean {lean:F0} at {leanAt}, toward the camera {back:F0} at {backAt}, hips {low:F2} at {lowAt}";
                Debug.Log(all3);
                Assert.That(lean, Is.LessThanOrEqualTo(47), all3); Assert.That(back, Is.LessThanOrEqualTo(29), all3); Assert.That(spare, Is.GreaterThanOrEqualTo(0), all3);
            }
        }

        // From the hand to the strings, around the player's own head; and the hand, around the player's own trunk. Rule E1 takes the player's strings
        // through the trunk right after some hits, and behind the back from one side to the other: the hand crosses it then, in two frames at most.
        [UnityTest] public IEnumerator TheRacketArm_GoesAroundTheBody_NeverThroughIt([Values(5, 9, 11)] long seed, [Values(false, true)] bool left)
        {
            Handedness.Left = left; yield return Play(seed, 14);
            for (int f = 0; f < 2; f++)
            {
                float near = 9, deep = 9; int nearAt = 0, deepAt = 0, through = 0, inside = 0, forced = -9, row = 0, longest = 0;
                for (int n = 30; n < drawn[f].Count; n++)
                {
                    var d = drawn[f][n]; var shaft = d.Racket - d.Hand; float t = Mathf.Clamp01(Vector3.Dot(d.Head - d.Hand, shaft) / Mathf.Max(1e-6f, shaft.sqrMagnitude)), gap = (d.Hand + shaft * t - d.Head).magnitude;
                    if (gap < near) { near = gap; nearAt = n; }
                    if (gap < .16f) through++;
                    var strings = Quaternion.Inverse(d.Trunk) * (d.Racket - d.Waist);
                    if (f == 0 && strings.y > 0 && strings.y < .5f && Mathf.Abs(strings.x) < .17f && strings.z > -.13f) forced = n;
                    float skin = Skin(d, d.Hand); row = skin < 1 ? row + 1 : 0; longest = Mathf.Max(longest, row); if (skin < 1) inside++;
                    if (n - forced > 1 && skin < deep) { deep = skin; deepAt = n; }
                }
                string who = f == 0 ? "human" : "rival", all = $"{who}: racket {near:F2} from the head at {nearAt} ({through} frames through it), hand {deep:F2} of the trunk at {deepAt} ({inside} frames inside, {longest} in a row)";
                Debug.Log(all);
                Assert.That(near, Is.GreaterThanOrEqualTo(.16f), all); Assert.That(deep, Is.GreaterThanOrEqualTo(1), all); Assert.That(longest, Is.LessThanOrEqualTo(2), all);
            }
        }

        // The trunk as an oval, wider than deep: 1 on its skin.
        private static float Skin(Drawn d, Vector3 point)
        {
            var at = Quaternion.Inverse(d.Trunk) * (point - d.Waist);
            return at.y < 0 || at.y > .5f ? 9 : Mathf.Sqrt(at.x * at.x / (.17f * .17f) + at.z * at.z / (.13f * .13f));
        }

        // It arrives, puts its feet where they belong and stands: not on one spot, not crossed. A foot that comes beside the other is
        // only passing: the other one leaves at once.
        [UnityTest] public IEnumerator APlayerWhoWaits_StandsWithTheFeetApart([Values(5, 9, 11)] long seed)
        {
            yield return Play(seed, 14);
            for (int f = 0; f < 2; f++)
            {
                int still = 0, waits = 0, narrow = 0, row = 0, longest = 0, at = -1; float least = 9;
                for (int n = 30; n < drawn[f].Count; n++)
                {
                    var d = drawn[f][n]; still = d.Speed < .05f ? still + 1 : 0;
                    // A quarter of a second to bring the last foot.
                    if (still < 15) { row = 0; continue; }
                    var apart = d.Shoe[0] - d.Shoe[1]; bool standing = Mathf.Max(d.Shoe[0].y, d.Shoe[1].y) < .09f; apart.y = 0; waits++;
                    if (!standing || apart.magnitude >= .36f) { row = 0; continue; }
                    narrow++; row++; least = Mathf.Min(least, apart.magnitude); if (row > longest) { longest = row; at = n; }
                }
                string all = $"{(f == 0 ? "human" : "rival")}: {waits} frames waiting, {narrow} standing with the feet together, {longest} in a row at {at}, {least:F2} m at the least"; Debug.Log(all);
                Assert.That(waits, Is.GreaterThan(100), all); Assert.That(longest, Is.LessThanOrEqualTo(6), all); Assert.That(narrow, Is.LessThan(waits * .03f), all);
            }
        }

        [UnityTest] public IEnumerator TheHand_NeverLetsGoOfTheRacket([Values(5, 9)] long seed)
        {
            yield return Play(seed, 14);
            for (int f = 0; f < 2; f++)
            {
                float worst = 0; int at = 0;
                for (int n = 30; n < drawn[f].Count; n++) if (drawn[f][n].Grip > worst) { worst = drawn[f][n].Grip; at = n; }
                Assert.That(worst, Is.LessThanOrEqualTo(.03f), (f == 0 ? "human" : "rival") + " at frame " + at);
            }
        }

        // The open hand has a thumb and a palm: it goes with the arm it hangs from, thumb to the inside of the elbow, and never spins.
        [UnityTest] public IEnumerator TheOpenHand_TurnsWithItsArm([Values(false, true)] bool left)
        {
            Handedness.Left = left; yield return Boot(5);
            var arms = new[] { new FigureArms(figures[0].transform), new FigureArms(figures[1].transform) };
            var last = new Vector3[2]; var before = new Vector3[2]; var held = new Vector3[2]; float inside = 1, spin = 0, fast = 0; string where = "", when = "";
            for (int i = 0; i < 900; i++)
            {
                Advance();
                for (int f = 0; f < 2; f++)
                {
                    int free = figures[f].RacketHand < 0 ? 0 : 1; var forearm = figures[f].transform.Find(free == 0 ? "ForearmL" : "ForearmR");
                    if (f == 0 && i > 30) Assert.That(free, Is.EqualTo(left ? 0 : 1), "the racket is in the hand of the setting");
                    Assert.That(forearm.GetComponent<MeshFilter>().sharedMesh.name, Is.EqualTo("Athlete open hand"), "the hand without a racket is the open one");
                    Vector3 along = forearm.localRotation * Vector3.up, thumb = forearm.localRotation * Vector3.back, bend = arms[f].Shoulder(free) - forearm.localPosition;
                    bend -= along * Vector3.Dot(bend, along);
                    if (bend.magnitude > .08f) inside = Mathf.Min(inside, Vector3.Dot(bend.normalized, thumb));
                    // The hand as the trunk sees it: what the arm itself does.
                    var torso = figures[f].transform.Find("Torso"); var hand = Quaternion.Inverse(torso.localRotation) * (arms[f].Wrist(free) - torso.localPosition);
                    float speed = (hand - held[f]).magnitude / Frame; held[f] = hand;
                    if (i > 30 && speed > fast) { fast = speed; when = (f == 0 ? "human" : "rival") + " at frame " + i; }
                    if (i > 30)
                    {
                        // What is left of the turn of the thumb after following the forearm.
                        float turned = Vector3.Angle(Quaternion.FromToRotation(before[f], along) * last[f], thumb);
                        if (turned > spin) { spin = turned; where = (f == 0 ? "human" : "rival") + " at frame " + i; }
                    }
                    last[f] = thumb; before[f] = along;
                }
            }
            Debug.Log($"open hand: inside {inside:F2}, spin {spin:F1} {where}, fastest {fast:F1} m/s {when}");
            Assert.That(fast, Is.LessThan(8), "the arm swings, it never jumps (" + when + ")");
            Assert.That(inside, Is.GreaterThan(.8f), "the thumb is on the inside of the elbow");
            Assert.That(spin, Is.LessThan(35), "it never spins about its arm (" + where + ")");
        }

        // In the red zone of the energy bar, with a moment to breathe before the opponent hits: bent over, a hand on the leg, the
        // shoulders going up and down. When the ball is about to be hit the player is up again.
        [UnityTest] public IEnumerator ATiredPlayer_LeansOnTheLeg_AndBreathesHard()
        {
            yield return Boot(5, 4);
            var t = figures[0].transform; int free = figures[0].RacketHand < 0 ? 0 : 1; var arms = new FigureArms(t); var torso = t.Find("Torso");
            var thigh = t.Find(free == 0 ? "ThighL" : "ThighR"); var knee = t.Find(free == 0 ? "ShinL" : "ShinR");
            float least = 180, off = 0, low = 9, high = 0, late = 0; int waited = 0, seen = 0;
            for (int i = 0; i < 900; i++)
            {
                Advance(); var body = rally.Human; var clock = app.Clock;
                bool waiting = rally.RivalStrokeAhead(out long step, out _) && body != null && body.Phase == BodyPhase.Waiting && rally.Phase == RallyPhase.RivalReception;
                float left = waiting ? (float)((step - app.Host.Current.Step) / (clock.StepHz * clock.Tempo)) : 0;
                waited = waiting ? waited + 1 : 0; if (waited < 30) continue;
                Vector3 hand = arms.Wrist(free), from = thigh.localPosition, leg = knee.localPosition - from;
                float gap = (hand - from - leg * Mathf.Clamp01(Vector3.Dot(hand - from, leg) / leg.sqrMagnitude)).magnitude;
                if (left < .13f && left > .05f) { late = Mathf.Max(late, .3f - gap); continue; }
                if (left < .5f) continue;
                seen++; least = Mathf.Min(least, Vector3.Angle(torso.up, Vector3.up)); off = Mathf.Max(off, gap);
                float top = (torso.localPosition + torso.localRotation * new Vector3(0, .5f, 0)).y; low = Mathf.Min(low, top); high = Mathf.Max(high, top);
            }
            Debug.Log($"tired: {seen} frames, lean {least:F1}, hand off {off:F3}, shoulders {low:F3}-{high:F3}, late {late:F3}");
            Assert.That(seen, Is.GreaterThanOrEqualTo(40), "frames with time to breathe");
            Assert.That(off, Is.LessThan(.13f), "the free hand rests on the leg");
            Assert.That(least, Is.GreaterThan(20), "bent over"); Assert.That(high - low, Is.InRange(.03f, .10f), "the shoulders go with the breath");
            Assert.That(late, Is.LessThan(.12f), "up again before the ball is hit");
        }
        // The same end of a point drawn with and without the reaction: the winner's knees give and push the body up, the loser's
        // give way, and nobody's feet are anywhere else.
        [UnityTest] public IEnumerator ThePointEnds_InTheKneesToo()
        {
            const int Window = 66; var hips = new float[2, 2, Window]; var feet = new Vector3[2, 2, Window, 2]; int winner = -1;
            for (int on = 0; on < 2; on++)
            {
                PointReactionPose.Enabled = on == 1; yield return Boot(5, 100, 70);
                var reactions = new[] { figures[0].GetComponent<PointReactionPose>(), figures[1].GetComponent<PointReactionPose>() };
                rally.PointEnded += end => winner = end.Winner == PlayerId.Human ? 0 : 1;
                int guard = 0; while (rally.Phase != RallyPhase.PointOver && guard++ < 4000) Advance();
                Assert.That(rally.Phase, Is.EqualTo(RallyPhase.PointOver), "a point ended");
                for (int i = 0; i < Window; i++)
                {
                    Advance(); foreach (var reaction in reactions) reaction.Apply();
                    for (int f = 0; f < 2; f++) { var d = drawn[f][drawn[f].Count - 1]; hips[on, f, i] = d.Hip.y; feet[on, f, i, 0] = d.Shoe[0]; feet[on, f, i, 1] = d.Shoe[1]; }
                }
            }
            float up = 0, down = 0, sunk = 0, risen = 0, moved = 0;
            for (int i = 0; i < Window; i++)
            {
                float won = hips[1, winner, i] - hips[0, winner, i], lost = hips[1, 1 - winner, i] - hips[0, 1 - winner, i];
                up = Mathf.Max(up, won); down = Mathf.Max(down, -won); sunk = Mathf.Max(sunk, -lost); risen = Mathf.Max(risen, lost);
                for (int f = 0; f < 2; f++) for (int s = 0; s < 2; s++) { var way = feet[1, f, i, s] - feet[0, f, i, s]; moved = Mathf.Max(moved, new Vector2(way.x, way.z).magnitude); }
            }
            Debug.Log($"point end: winner {winner} up {up:F3} down {down:F3}, loser down {sunk:F3} up {risen:F3}, feet {moved:F3}");
            Assert.That(down, Is.InRange(.02f, .12f), "the winner's knees give first"); Assert.That(up, Is.InRange(.05f, .16f), "and push the body up");
            Assert.That(sunk, Is.InRange(.03f, .12f), "the loser's give way"); Assert.That(risen, Is.LessThan(.012f));
            Assert.That(moved, Is.LessThan(.06f), "the feet turn on their toes at most");
        }
        [UnityTest] public IEnumerator TheMatch_IsTheSame_WithAndWithoutIt()
        {
            yield return Play(5, 14); string with = trace.ToString();
            AthleteMotion.Enabled = false;
            yield return Play(5, 14); string without = trace.ToString();
            Assert.That(with.Length, Is.GreaterThan(10000));
            Assert.That(with == without, Is.True, "ball, bodies, phases and score, step by step");
        }

        // Where a run ends is worked out on a copy of the body, made once for each player and written over in every frame after that.
        [UnityTest] public IEnumerator ThePlayers_AskForNoMemory_WhileTheyPlay()
        {
            yield return Boot(5);
            for (int i = 0; i < 300; i++) Advance();
            Assert.That(shots.Exists(s => s.Who == 0) && shots.Exists(s => s.Who == 1), Is.True, "both have played a stroke");
            using var counter = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "GC.Alloc", 64, ProfilerRecorderOptions.CollectOnlyOnCurrentThread);
            GC.KeepAlive(new byte[64]); counter.Stop(); Assert.That(counter.Count, Is.EqualTo(1), "control: it sees one allocation");
            int human = fx.HumanStrokes, rival = fx.RivalStrokes, asked = 0;
            for (int i = 0; i < 540; i++)
            {
                app.Host.Advance(Frame); controller.ProcessPending(); rally.Tick(); swing.Tick(Frame); fx.Tick(Frame); now += Frame;
                counter.Reset(); counter.Start(); foreach (var figure in figures) figure.Animate(Frame); counter.Stop(); asked += counter.Count;
            }
            Assert.That(fx.HumanStrokes, Is.GreaterThan(human)); Assert.That(fx.RivalStrokes, Is.GreaterThan(rival));
            Assert.That(asked, Is.Zero, "allocations in 540 frames of a rally");
        }

        // The proposal about rule E1 (AthleteMotion.RacketMeetsTheBall, off until the PO decides).
        [UnityTest] public IEnumerator TheProposedRacket_GoesThroughTheBall_AsItIsHit([Values(0, 25)] int missMs, [Values(false, true)] bool left)
        {
            AthleteMotion.RacketMeetsTheBall = true; Handedness.Left = left; yield return Boot(5, 100, missMs);
            for (int i = 0; i < 840; i++) { Advance(); if (i % 120 == 0) yield return null; }
            var d = drawn[0]; int count = 0; var log = new StringBuilder("proposed racket: ");
            foreach (var shot in Prepared(0))
            {
                count++; string which = "stroke at frame " + shot.At + ": "; float nearest = 9, jump = 0;
                nearest = (d[shot.At].Racket - shot.Met).magnitude; // in the very frame of the hit
                for (int n = shot.At - 30; n <= Mathf.Min(shot.At + 30, d.Count - 1); n++) jump = Mathf.Max(jump, (d[n].Racket - d[n - 1].Racket).magnitude);
                Vector3 back = d[shot.At - 15].Racket - shot.Met, wait = d[shot.At - 1].Racket - shot.Met, gone = d[shot.At + 6].Racket - shot.Met;
                log.Append($"[{shot.At} near {nearest:F2} back {back:F2} wait {wait:F2} gone {gone:F2} jump {jump:F2}] ");
                // A deep ball is met behind the body: the racket is taken up, not farther back than the ball.
                if (nearest <= .12f && back.y > .4f && wait.z > .05f && wait.magnitude < .75f && gone.z < -.05f && jump < .62f) continue;
                Assert.Fail(which + "up by the shoulder, waiting close behind the ball, through it as it is hit. " + log);
            }
            Debug.Log(log); Assert.That(count, Is.GreaterThanOrEqualTo(2), "strokes to look at");
            for (int n = 30; n < d.Count; n++)
            {
                Assert.That(d[n].Grip, Is.LessThanOrEqualTo(.03f), "the hand keeps the grip at frame " + n);
                Assert.That((d[n].Hip - d[n - 1].Hip).magnitude * 60, Is.LessThanOrEqualTo(3.6f), "the hips do not leap at frame " + n);
            }
        }

        [UnityTest] public IEnumerator TheProposedRacket_WaitsBehindTheBall_ForAFingerThatNeverLetsGo()
        {
            AthleteMotion.RacketMeetsTheBall = true; yield return Boot(5);
            int guard = 0; while (!(shots.Exists(s => s.Who == 1) && rally.Phase == RallyPhase.HumanReception) && guard++ < 1200) Advance();
            rally.Autopilot = false; int strokes = fx.HumanStrokes, around = 0; float nearest = 9, farthest = 0, ahead = 9, jump = 0;
            for (int i = 0; i < 300; i++)
            {
                var plan = controller.ShownPlan; bool own = rally.Phase == RallyPhase.HumanReception && plan.Exists && !controller.VolleyShown;
                float left = own ? (float)((plan.TStarStep - app.Host.Current.Step) / (app.Clock.StepHz * app.Clock.Tempo)) : 9;
                var before = drawn[0][drawn[0].Count - 1].Racket; Advance(); var now = drawn[0][drawn[0].Count - 1].Racket;
                jump = Mathf.Max(jump, (now - before).magnitude);
                if (left > .04f || left < -.08f) continue;
                around++; var from = now - plan.PStar; nearest = Mathf.Min(nearest, from.magnitude); farthest = Mathf.Max(farthest, from.magnitude); ahead = Mathf.Min(ahead, from.z);
            }
            Debug.Log($"nobody hits: {around} frames, racket {nearest:F2}-{farthest:F2} from the ball, {ahead:F2} behind, fastest {jump:F2}");
            Assert.That(fx.HumanStrokes, Is.EqualTo(strokes), "nobody hit it"); Assert.That(around, Is.GreaterThanOrEqualTo(5));
            Assert.That(nearest, Is.GreaterThan(.2f), "it never hits the ball on its own"); Assert.That(farthest, Is.LessThan(.75f), "it waits close to it");
            Assert.That(ahead, Is.GreaterThan(.05f), "behind it"); Assert.That(jump, Is.LessThan(.35f), "and comes back without a stroke");
        }

        [UnityTest] public IEnumerator TheMatch_IsTheSame_WithTheProposedRacket()
        {
            yield return Play(5, 14); string without = trace.ToString();
            AthleteMotion.RacketMeetsTheBall = true; yield return Play(5, 14);
            Assert.That(trace.ToString() == without, Is.True, "ball, bodies, phases and score, step by step");
        }

        // When the stroke is over the racket goes home with the body. Held on a point of the court it would shake against hips that are drawn
        // between two steps of the simulation: a few times a second the hand would turn back on itself.
        [UnityTest] public IEnumerator AfterAStroke_TheHandDoesNotTremble([Values(5, 9, 11)] long seed)
        {
            yield return Play(seed, 40, 30, 5); int back = 0, seen = 0; var d = drawn[1]; var log = new StringBuilder();
            foreach (var shot in shots)
                if (shot.Who == 1 && !shot.Missed)
                    for (int n = shot.At + 18; n < Mathf.Min(shot.At + 54, d.Count - 1); n++)
                    {
                        Vector3 from = d[n - 1].Hand - d[n - 1].Waist, at = d[n].Hand - d[n].Waist, one = at - from, two = d[n + 1].Hand - d[n + 1].Waist - at; seen++;
                        if (one.magnitude > .004f && two.magnitude > .004f && Vector3.Angle(one, two) > 120) { back++; log.Append($"{n - shot.At} after the hit at {shot.At}, "); }
                    }
            Assert.That(seen, Is.GreaterThan(200)); Assert.That(back, Is.LessThanOrEqualTo(seen / 60), $"in {seen} frames: {log}");
        }

        // Stopped at every frame: running, in the air, going down into a lunge, at the hit, with the racket by the head, on the way back, walking
        // to the next point and serving.
        [UnityTest] public IEnumerator APausedStroke_HoldsEveryPart([Values(8, 10, 12)] long seed, [Values(false, true)] bool proposed)
        {
            // The first and the last of these matches go through a serve of the rival, the other one through a serve of the player.
            AthleteMotion.RacketMeetsTheBall = proposed; yield return Boot(seed, 100, 110, 5); int between = 0;
            for (int stop = 0; stop < 18 * 60; stop++)
            {
                Advance(); if (stop % 300 == 0) yield return null;
                if (rally.Phase == RallyPhase.PointOver) between++;
                foreach (var figure in figures)
                {
                    var held = new List<(Vector3, Quaternion)>(); foreach (Transform part in figure.transform) held.Add((part.localPosition, part.localRotation));
                    for (int i = 0; i < 6; i++) figure.Animate(0);
                    string moved = "";
                    for (int i = 0; i < held.Count; i++)
                    {
                        var part = figure.transform.GetChild(i); float far = Vector3.Distance(part.localPosition, held[i].Item1), turned = Quaternion.Angle(part.localRotation, held[i].Item2);
                        if (far >= 1e-5f || turned >= .05f) moved += $"{part.name} {far * 1000:F2} mm {turned:F2} deg, ";
                    }
                    Assert.That(moved, Is.Empty, $"{(figure == figures[0] ? "human" : "rival")}, frame {drawn[0].Count}, {drawn[0][drawn[0].Count - 1].Phase}");
                }
            }
            Assert.That(shots.Count, Is.GreaterThan(4), "strokes on the way"); Assert.That(between, Is.GreaterThan(120), "frames between two points");
        }
    }
}

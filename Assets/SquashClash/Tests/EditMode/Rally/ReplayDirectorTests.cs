using System;
using System.Collections.Generic;
using NUnit.Framework;
using SquashClash.Core.Court;
using SquashClash.Core.Rally;
using SquashClash.Runtime.Visual;
using UnityEngine;
using Lens = UnityEngine.Camera;

namespace SquashClash.Core.Tests.Rally
{
    // RAL-210 (spec 2026-12-21-psa-replay-angles, section 7, criteria 1 to 10): the replay director's cuts, framing and smoothness on a synthetic rally.
    public sealed class ReplayDirectorTests
    {
        private static readonly float[] NoTimes = new float[0];
        private static readonly float[] AspectBoth = { .46f, .5625f };

        // A deterministic rally: the ball shuttles between the front wall (z .25, at t = period/2 + k period, a FrontWall contact) and the back
        // court (z 8, at t = k period, a BackWall contact), drifting across the width; both players move around the T. Every frame is fully filled.
        private static ReplayBuffer Rally(float seconds, float period, float[] human, float[] rival, float pointEnd, int fps = 60, float hideFrom = -1, float hideTo = -1)
        {
            int frames = Mathf.RoundToInt(seconds * fps) + 1;
            var clip = new ReplayBuffer(frames + 8, 60f, 128);
            float dt = 1f / fps;
            for (int k = 0; k < frames; k++)
            {
                float t = k / (float)fps;
                var ball = new Vector3(3.2f + 2.4f * Mathf.Sin(1.3f * t), 1f + .6f * Mathf.Sin(Mathf.PI * (t - period * .5f) * 2f / period),
                    4.125f - 3.875f * Mathf.Cos(2f * Mathf.PI * (t - period * .5f) / period));
                clip.Append(k == 0 ? 0f : dt, ball, t >= hideFrom && t < hideTo);
                clip.SetRoot(0, new Vector3(3.2f + 1.4f * Mathf.Sin(.7f * t), 0, 5f + 1.2f * Mathf.Cos(.5f * t)), Quaternion.identity);
                clip.SetRoot(1, new Vector3(3.2f - 1.4f * Mathf.Sin(.9f * t + 1f), 0, 4.2f + 1f * Mathf.Sin(.6f * t)), Quaternion.identity);
                for (int f = 0; f < ReplayBuffer.Figures; f++)
                {
                    for (int p = 0; p < ReplayBuffer.Parts; p++) clip.SetPart(f, p, Vector3.zero, Quaternion.identity, Vector3.one);
                    clip.SetTrail(f, false, 0f);
                }
                float phase = (t - period * .5f) / period;
                if (Mathf.Abs(phase - Mathf.Round(phase)) < .25f / (period * fps)) clip.AddContact((int)SurfaceId.FrontWall, 12f);
                float back = t / period;
                if (k > 0 && Mathf.Abs(back - Mathf.Round(back)) < .25f / (period * fps)) clip.AddContact((int)SurfaceId.BackWall, 8f);
                if (At(human, k, fps)) clip.AddHumanStroke(false, false, false);
                if (At(rival, k, fps)) clip.AddRivalSwing();
                if (!float.IsNaN(pointEnd) && k == Mathf.RoundToInt(pointEnd * fps)) clip.AddPointEnd();
            }
            return clip;
        }
        private static bool At(float[] times, int frame, int fps) { foreach (float time in times) if (Mathf.RoundToInt(time * fps) == frame) return true; return false; }
        // The rally of the criteria: front contacts at 1, 3, 5... (the one at 13 comes after the point ended), human strokes up to 12 and a rival swing
        // after it, the point ends at 12.9, the buffer lasts 14 s.
        private static ReplayBuffer Main(int fps = 60) => Rally(14f, 2f, new[] { 2f, 6f, 10f, 12f }, new[] { 4f, 8f, 12.5f }, 12.9f, fps);
        private static ReplayDirector Direct(ReplayBuffer clip, float aspect = .5625f) => new ReplayDirector(clip, CourtDimensions.Standard(), aspect);
        private static void AssertShots(ReplayPlan plan, string why, params (float from, float to, ReplayAngle angle)[] expected)
        {
            Assert.That(plan.Count, Is.EqualTo(expected.Length), why + ": number of shots");
            for (int i = 0; i < expected.Length; i++)
            {
                var shot = plan.Shot(i);
                Assert.That(shot.From, Is.EqualTo(expected[i].from).Within(.01f), why + ": shot " + i + " from");
                Assert.That(shot.To, Is.EqualTo(expected[i].to).Within(.01f), why + ": shot " + i + " to");
                Assert.That(shot.Angle, Is.EqualTo(expected[i].angle), why + ": shot " + i + " angle");
            }
        }

        // ---- (1) a short buffer is one BackGlass shot ----
        [Test]
        public void ABufferShorterThanTwoMinDwells_IsOneBackGlassShot_EvenWhenAFinaleWouldFit()
        {
            Assert.That(ReplayPlan.MinDwell, Is.EqualTo(1.6f), "not vacuous: the constant of the spec");
            var plain = Rally(3f, 3.2f, NoTimes, NoTimes, float.NaN);
            Assert.That(plain.Duration, Is.LessThan(2 * ReplayPlan.MinDwell), "not vacuous: it is a short buffer");
            Assert.That(plain.EventCount, Is.GreaterThan(0), "not vacuous: it has front contacts");
            var one = ReplayPlan.For(plain);
            Assert.That(one.Count, Is.EqualTo(1));
            Assert.That(one.Shot(0).Angle, Is.EqualTo(ReplayAngle.BackGlass));
            Assert.That(one.Shot(0).From, Is.Zero);
            Assert.That(one.Shot(0).To, Is.EqualTo(plain.Duration).Within(1e-5f));
            // Anchor at 2.3 s: the finale rule alone would give F = 1.8 >= MinDwell and 3 - F >= FinaleMin, but the buffer is too short for two shots.
            var anchored = Rally(3f, 3.2f, new[] { 2.3f }, NoTimes, 2.8f);
            var plan = ReplayPlan.For(anchored);
            Assert.That(plan.Count, Is.EqualTo(1), "a short buffer stays one shot");
            Assert.That(plan.Shot(0).Angle, Is.EqualTo(ReplayAngle.BackGlass));
            Assert.That(plan.Shot(0).To, Is.EqualTo(anchored.Duration).Within(1e-5f));
        }

        // ---- (2) the cuts of the synthetic rally, worked out by hand ----
        // Front contacts at 1, 3, 5, 7, 9, 11 (13 is after the point end at 12.9; the back-wall contacts at 2, 4, 6... are not cuts). Anchor: the last human
        // stroke before the point end, at 12.0 (the rival swing at 12.5 comes later and does not count), so F = 11.5 and Duration = 14.
        //   1: 1 - 0 < 1.6, rejected.   3: 3 >= 1.6 and 11.5 - 3 >= 1.6, cut -> GlassCorner.   5: 5 - 3 = 2, cut -> BackGlass.
        //   7: cut -> GlassCorner.      9: cut -> BackGlass.      11: 11 - 9 = 2 but 11.5 - 11 = .5 < 1.6, rejected.   Finale: [11.5, 14) CourtLevel.
        [Test]
        public void TheSyntheticRally_CutsAtTheHandWorkedTimes_AndTheFinaleStartsWhereTheSlowMotionDoes()
        {
            var clip = Main();
            var plan = ReplayPlan.For(clip);
            AssertShots(plan, "main rally",
                (0f, 3f, ReplayAngle.BackGlass), (3f, 5f, ReplayAngle.GlassCorner), (5f, 7f, ReplayAngle.BackGlass),
                (7f, 9f, ReplayAngle.GlassCorner), (9f, 11.5f, ReplayAngle.BackGlass), (11.5f, 14f, ReplayAngle.CourtLevel));
            Assert.That(ReplaySlowWindow.Find(clip, ReplayPlayer.AutoSlowBefore, ReplayPlayer.AutoSlowMaxAfter, out float from, out float to), Is.True, "not vacuous: there is an automatic slow motion");
            Assert.That(plan.Shot(5).From, Is.EqualTo(from).Within(1e-6f), "the finale begins exactly where the slow motion does");
            Assert.That(ReplayPlan.FinaleLead, Is.EqualTo(ReplayPlayer.AutoSlowBefore));
            var director = Direct(clip);
            Assert.That(director.Plan.Count, Is.EqualTo(6), "the director plans the same shots");
        }

        // ---- (3) the properties of any plan ----
        [TestCase(14f, 2f, 12f)]
        [TestCase(20f, 2f, 0f)]
        [TestCase(12f, 1f, 11f)]
        [TestCase(9.3f, 2.4f, 8.5f)]
        public void EveryCut_IsAFrontWallContact_NoShotIsShorterThanMinDwell_AndTheShotsTileTheClip(float seconds, float period, float lastHuman)
        {
            var human = lastHuman > 0 ? new[] { lastHuman } : NoTimes;
            var clip = Rally(seconds, period, human, NoTimes, lastHuman > 0 ? lastHuman + .4f : float.NaN);
            var plan = ReplayPlan.For(clip);
            Assert.That(plan.Count, Is.GreaterThan(2), "not vacuous: the rally is cut more than once");
            Assert.That(plan.Shot(0).From, Is.Zero, "starts at zero");
            Assert.That(plan.Shot(plan.Count - 1).To, Is.EqualTo(clip.Duration), "ends at the duration");
            int pointEnd = -1;
            for (int i = 0; i < clip.EventCount && pointEnd < 0; i++) if (clip.EventKind(i) == ReplayEventKind.PointEnd) pointEnd = i;
            int cuts = 0;
            for (int i = 0; i < plan.Count; i++)
            {
                var shot = plan.Shot(i);
                bool finale = i == plan.Count - 1 && shot.Angle == ReplayAngle.CourtLevel;
                if (i > 0) Assert.That(plan.Shot(i - 1).To, Is.EqualTo(shot.From), "shots " + (i - 1) + " and " + i + " are contiguous");
                if (finale) Assert.That(shot.To - shot.From, Is.GreaterThanOrEqualTo(ReplayPlan.FinaleMin - 1e-4f), "the finale lasts FinaleMin or more");
                else Assert.That(shot.To - shot.From, Is.GreaterThanOrEqualTo(ReplayPlan.MinDwell - 1e-4f), "shot " + i + " lasts MinDwell or more");
                if (i == 0 || finale) continue;
                bool onAContact = false;
                for (int e = 0; e < clip.EventCount; e++)
                    if (clip.EventKind(e) == ReplayEventKind.Contact && clip.EventSurface(e) == (int)SurfaceId.FrontWall
                        && Mathf.Abs(clip.EventTime(e) - shot.From) < 1e-5f && (pointEnd < 0 || e < pointEnd)) onAContact = true;
                Assert.That(onAContact, Is.True, "the cut at " + shot.From + " is a front-wall contact before the point end");
                cuts++;
            }
            Assert.That(cuts, Is.GreaterThan(1), "not vacuous: several cuts were checked");
        }

        // ---- (4) the finale rules ----
        [Test]
        public void WithoutAnAnchor_ThereIsNoFinale_AndTheCutsRunToTheEnd()
        {
            var clip = Rally(14f, 2f, NoTimes, NoTimes, 12.9f);
            var plan = ReplayPlan.For(clip);
            // limit = Duration: cuts at 3, 5, 7, 9, 11 (13 is after the point end).
            AssertShots(plan, "no anchor", (0f, 3f, ReplayAngle.BackGlass), (3f, 5f, ReplayAngle.GlassCorner), (5f, 7f, ReplayAngle.BackGlass),
                (7f, 9f, ReplayAngle.GlassCorner), (9f, 11f, ReplayAngle.BackGlass), (11f, 14f, ReplayAngle.GlassCorner));
            for (int i = 0; i < plan.Count; i++) Assert.That(plan.Shot(i).Angle, Is.Not.EqualTo(ReplayAngle.CourtLevel), "no CourtLevel without an anchor");
        }
        [Test]
        public void WithOnlyRivalSwings_TheAnchorIsTheLastOneBeforeThePointEnd()
        {
            // A human stroke after the point end (13.5) does not count; the last rival swing before it is at 12.0.
            var clip = Rally(14f, 2f, new[] { 13.5f }, new[] { 4f, 8f, 12f }, 12.9f);
            var plan = ReplayPlan.For(clip);
            Assert.That(plan.Count, Is.EqualTo(6));
            Assert.That(plan.Shot(5).Angle, Is.EqualTo(ReplayAngle.CourtLevel));
            Assert.That(plan.Shot(5).From, Is.EqualTo(11.5f).Within(.01f), "F = 12.0 - FinaleLead");
            Assert.That(plan.Shot(5).To, Is.EqualTo(clip.Duration));
        }
        [Test]
        public void AFinaleWithFLessThanMinDwell_OrWithLessThanFinaleMinLeft_IsNotCreated()
        {
            var early = ReplayPlan.For(Rally(14f, 2f, new[] { 1.8f }, NoTimes, 12.9f));      // F = 1.3 < MinDwell
            Assert.That(early.Count, Is.GreaterThan(2), "not vacuous: the rally is still cut");
            for (int i = 0; i < early.Count; i++) Assert.That(early.Shot(i).Angle, Is.Not.EqualTo(ReplayAngle.CourtLevel), "F < MinDwell: no finale");
            var late = ReplayPlan.For(Rally(14f, 2f, new[] { 13.7f }, NoTimes, 13.8f));      // F = 13.2, only 0.8 s left
            Assert.That(late.Count, Is.GreaterThan(2), "not vacuous: the rally is still cut");
            for (int i = 0; i < late.Count; i++) Assert.That(late.Shot(i).Angle, Is.Not.EqualTo(ReplayAngle.CourtLevel), "less than FinaleMin left: no finale");
            var fits = ReplayPlan.For(Rally(14f, 2f, new[] { 13.4f }, NoTimes, 13.8f));      // F = 12.9, 1.1 s left: it fits
            Assert.That(fits.Shot(fits.Count - 1).Angle, Is.EqualTo(ReplayAngle.CourtLevel), "1.1 s left is enough");
            Assert.That(fits.Shot(fits.Count - 1).From, Is.EqualTo(12.9f).Within(.01f));
        }

        // ---- (5) determinism, whatever the aspect or the frame rate ----
        [Test]
        public void ThePlan_IsDeterministic_AndDoesNotDependOnTheAspectOrTheFrameRate()
        {
            var a = ReplayPlan.For(Main());
            var b = ReplayPlan.For(Main());
            Assert.That(a.Count, Is.EqualTo(6), "not vacuous: the plan has shots");
            var narrow = Direct(Main(), .46f).Plan;
            var wide = Direct(Main(), .5625f).Plan;
            Assert.That(narrow.Count, Is.EqualTo(a.Count)); Assert.That(wide.Count, Is.EqualTo(a.Count)); Assert.That(b.Count, Is.EqualTo(a.Count));
            for (int i = 0; i < a.Count; i++)
                foreach (var other in new[] { b, narrow, wide })
                {
                    Assert.That(other.Shot(i).From, Is.EqualTo(a.Shot(i).From), "from of shot " + i);
                    Assert.That(other.Shot(i).To, Is.EqualTo(a.Shot(i).To), "to of shot " + i);
                    Assert.That(other.Shot(i).Angle, Is.EqualTo(a.Shot(i).Angle), "angle of shot " + i);
                }
            foreach (int fps in new[] { 30, 120 })
            {
                var other = ReplayPlan.For(Main(fps));
                Assert.That(other.Count, Is.EqualTo(a.Count), fps + " fps: number of shots");
                for (int i = 0; i < a.Count; i++)
                {
                    Assert.That(other.Shot(i).From, Is.EqualTo(a.Shot(i).From).Within(.02f), fps + " fps: from of shot " + i);
                    Assert.That(other.Shot(i).Angle, Is.EqualTo(a.Shot(i).Angle), fps + " fps: angle of shot " + i);
                }
            }
        }

        // ---- (6) legibility: the ball and both players inside the viewport, every recorded frame, every angle ----
        [Test]
        public void Legibility_TheBallAndBothPlayersStayInsideTheFrame_InEveryShotAtBothAspects([ValueSource(nameof(AspectBoth))] float aspect, [Values(2f, 1f)] float period)
        {
            var clip = Rally(period == 2f ? 14f : 12f, period, period == 2f ? new[] { 2f, 6f, 10f, 12f } : new[] { 3f, 7f, 11f }, new[] { 4f, 8f }, period == 2f ? 12.9f : 11.9f, 60, 5f, 5.2f);
            var director = Direct(clip, aspect);
            var seen = new HashSet<ReplayAngle>();
            var root = new GameObject("Replay director lens", typeof(Lens));
            try
            {
                var lens = root.GetComponent<Lens>();
                lens.aspect = aspect;
                int balls = 0, hidden = 0;
                for (int i = 0; i < clip.Count; i++)
                {
                    float t = clip.FrameTime(i);
                    var shot = director.Plan.Shot(director.Plan.IndexAt(t));
                    seen.Add(shot.Angle);
                    Assert.That(director.AngleAt(t), Is.EqualTo(shot.Angle), "AngleAt names the shot of frame " + i);
                    var pose = director.Pose(t);
                    lens.transform.SetPositionAndRotation(pose.Position, pose.Rotation);
                    lens.fieldOfView = pose.FieldOfView;
                    clip.ReadPositions(i, out var ball, out var human, out var rival);
                    string where = shot.Angle + " aspect " + aspect + " frame " + i + " t " + t;
                    void Inside(Vector3 point, string what)
                    {
                        var panel = lens.WorldToViewportPoint(point);
                        Assert.That(panel.z, Is.Positive, where + ": " + what + " is in front of the lens");
                        Assert.That(panel.x, Is.InRange(.01f, .99f), where + ": " + what + " x");
                        Assert.That(panel.y, Is.InRange(.15f, .85f), where + ": " + what + " y");
                    }
                    if (ball.HasValue) { Inside(ball.Value, "ball"); balls++; } else hidden++;
                    Inside(human + Vector3.up, "human");
                    Inside(rival + Vector3.up, "rival");
                }
                Assert.That(balls, Is.GreaterThan(clip.Count / 2), "not vacuous: the ball was checked");
                Assert.That(hidden, Is.GreaterThan(0), "not vacuous: frames with a hidden ball were skipped");
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
            Assert.That(seen, Is.EquivalentTo(new[] { ReplayAngle.BackGlass, ReplayAngle.GlassCorner, ReplayAngle.CourtLevel }), "not vacuous: all three angles were checked");
        }

        // ---- (7) where the three cameras are ----
        [Test]
        public void Positions_AreBehindTheBackGlass_TheCornerIsOffCentre_AndCourtLevelIsLowerThanBackGlass([ValueSource(nameof(AspectBoth))] float aspect)
        {
            var court = CourtDimensions.Standard();
            var clip = Main();
            var director = Direct(clip, aspect);
            float levelTop = float.MinValue, backBottom = float.MaxValue;
            var seen = new HashSet<ReplayAngle>();
            for (int i = 0; i < director.Plan.Count; i++)
            {
                var shot = director.Plan.Shot(i);
                seen.Add(shot.Angle);
                for (float t = shot.From; t < shot.To; t += .05f)
                {
                    var pose = director.Pose(t);
                    string where = shot.Angle + " at " + t;
                    Assert.That(pose.Position.z, Is.GreaterThan(court.Length), where + ": behind the back glass");
                    Assert.That(pose.FieldOfView, Is.InRange(10f, 119.99f), where + ": a finite field of view under 120 degrees");
                    if (shot.Angle == ReplayAngle.GlassCorner) Assert.That(Mathf.Abs(pose.Position.x - court.Width * .5f), Is.GreaterThanOrEqualTo(court.Width * .25f), where + ": from a back corner");
                    if (shot.Angle == ReplayAngle.CourtLevel) levelTop = Mathf.Max(levelTop, pose.Position.y);
                    if (shot.Angle == ReplayAngle.BackGlass) backBottom = Mathf.Min(backBottom, pose.Position.y);
                }
            }
            Assert.That(seen, Is.EquivalentTo(new[] { ReplayAngle.BackGlass, ReplayAngle.GlassCorner, ReplayAngle.CourtLevel }), "not vacuous: all three angles were checked");
            Assert.That(backBottom - levelTop, Is.GreaterThanOrEqualTo(1.5f), "CourtLevel is at least 1.5 m lower than BackGlass");
        }

        // ---- (8) BackGlass over the whole buffer is today's lens ----
        [Test]
        public void BackGlassOverTheWholeBuffer_IsTheSamePoseAsReplayLensCompose([ValueSource(nameof(AspectBoth))] float aspect, [Values(-1, 1)] int side)
        {
            var court = CourtDimensions.Standard();
            float mid = court.Width / 2;
            var buffers = new List<ReplayBuffer> { Rally(2.5f, 3.2f, NoTimes, NoTimes, float.NaN) };
            var corners = new ReplayBuffer(3, 1, 1);
            var points = new[] { new Vector3(mid - side * mid, .05f, court.Length), new Vector3(mid + side * mid, .05f, court.Length) };
            foreach (var p in points) { corners.Append(.05f, p, false); corners.SetRoot(0, new Vector3(2.2f, 0, 5), Quaternion.identity); corners.SetRoot(1, new Vector3(4.2f, 0, 5), Quaternion.identity); }
            corners.Append(.05f, points[0], true); corners.SetRoot(0, new Vector3(2.2f, 0, 5), Quaternion.identity); corners.SetRoot(1, new Vector3(4.2f, 0, 5), Quaternion.identity);
            buffers.Add(corners);
            foreach (var clip in buffers)
            {
                var plan = ReplayPlan.For(clip);
                Assert.That(plan.Count, Is.EqualTo(1), "not vacuous: the whole buffer is one BackGlass shot");
                Assert.That(plan.Shot(0).Angle, Is.EqualTo(ReplayAngle.BackGlass));
                var director = new ReplayDirector(clip, court, aspect);
                var root = new GameObject("Replay compose", typeof(Lens));
                try
                {
                    var lens = root.GetComponent<Lens>();
                    lens.aspect = aspect;
                    ReplayLens.Compose(lens, court, clip);
                    foreach (float t in new[] { 0f, clip.Duration * .5f, clip.Duration })
                    {
                        var pose = director.Pose(t);
                        Assert.That(Vector3.Distance(pose.Position, lens.transform.position), Is.LessThan(1e-4f), "position at " + t);
                        Assert.That(Quaternion.Angle(pose.Rotation, lens.transform.rotation), Is.LessThan(.01f), "rotation at " + t);
                        Assert.That(pose.FieldOfView, Is.EqualTo(lens.fieldOfView).Within(1e-3f), "field of view at " + t);
                    }
                    Assert.That(lens.transform.position.z, Is.EqualTo(court.Length + 6.4f).Within(1e-4f), "not vacuous: Compose placed the lens");
                }
                finally { UnityEngine.Object.DestroyImmediate(root); }
            }
        }

        // ---- (9) smoothness ----
        // The angle between where two cameras look. Quaternion.Angle rounds anything under about 0.04 degrees to zero; this one does not.
        private static float Turn(Quaternion a, Quaternion b)
        {
            var from = a * Vector3.forward; var to = b * Vector3.forward;
            return Mathf.Atan2(Vector3.Cross(from, to).magnitude, Vector3.Dot(from, to)) * Mathf.Rad2Deg;
        }
        [Test]
        public void CourtLevel_MovesSmoothly_WhateverTheRecordingRate([Values(60, 120)] int fps)
        {
            var clip = Main(fps);
            var director = Direct(clip);
            int index = -1;
            for (int i = 0; i < director.Plan.Count; i++) if (director.Plan.Shot(i).Angle == ReplayAngle.CourtLevel) index = i;
            Assert.That(index, Is.GreaterThanOrEqualTo(0), "not vacuous: the rally has a CourtLevel shot");
            var shot = director.Plan.Shot(index);
            int steps = 0;
            float widest = 0, farthest = 0;
            foreach (float offset in new[] { 0f, .003f, .0097f })
                for (float t = shot.From + offset; t + 1f / 60f < shot.To; t += 1f / 60f)
                {
                    var a = director.Pose(t);
                    var b = director.Pose(t + 1f / 60f);
                    widest = Mathf.Max(widest, Turn(a.Rotation, b.Rotation));
                    farthest = Mathf.Max(farthest, Vector3.Distance(a.Position, b.Position));
                    steps++;
                }
            Assert.That(steps, Is.GreaterThan(100), "not vacuous: many steps were measured");
            // The lens slides along the back with the play (its x follows the centre of play, so it mostly translates and only tilts a little).
            var first = director.Pose(shot.From);var last = director.Pose(shot.To - .01f);
            Assert.That(Vector3.Distance(first.Position, last.Position) > .1f || Turn(first.Rotation, last.Rotation) > .1f, Is.True, "not vacuous: over the whole finale the lens follows the play");
            Assert.That(widest, Is.GreaterThan(0f), "not vacuous: and it moves from one step to the next");
            Assert.That(widest, Is.LessThanOrEqualTo(2f), "turns at most 2 degrees per 1/60 s");
            Assert.That(farthest, Is.LessThanOrEqualTo(.05f), "moves at most 5 cm per 1/60 s");
        }
        [Test]
        public void TheFieldOfView_IsConstantInsideEachShot_AndThePoseDoesNotDependOnTheOrderOfTheQueries()
        {
            var director = Direct(Main());
            for (int i = 0; i < director.Plan.Count; i++)
            {
                var shot = director.Plan.Shot(i);
                float first = director.Pose(shot.From).FieldOfView;
                Assert.That(first, Is.GreaterThan(10f), "not vacuous: a real field of view");
                for (float t = shot.From; t < shot.To; t += .1f) Assert.That(director.Pose(t).FieldOfView, Is.EqualTo(first), "field of view of shot " + i + " at " + t);
            }
            var times = new List<float>();
            for (float t = 0; t <= 14f; t += .37f) times.Add(t);
            var inOrder = new List<ReplayCameraPose>();
            foreach (float t in times) inOrder.Add(director.Pose(t));
            var shuffled = new List<int>();
            for (int i = 0; i < times.Count; i++) shuffled.Add(i);
            var random = new System.Random(12345);
            for (int i = shuffled.Count - 1; i > 0; i--) { int j = random.Next(i + 1); (shuffled[i], shuffled[j]) = (shuffled[j], shuffled[i]); }
            Assert.That(inOrder[0].Position, Is.Not.EqualTo(inOrder[inOrder.Count - 1].Position), "not vacuous: the poses differ along the replay");
            foreach (int i in shuffled)
            {
                var again = director.Pose(times[i]);
                Assert.That(again.Position, Is.EqualTo(inOrder[i].Position), "position at " + times[i]);
                Assert.That(again.Rotation, Is.EqualTo(inOrder[i].Rotation), "rotation at " + times[i]);
                Assert.That(again.FieldOfView, Is.EqualTo(inOrder[i].FieldOfView), "field of view at " + times[i]);
            }
            Assert.That(new ReplayDirector(Main(), CourtDimensions.Standard(), .5625f).Pose(7.3f).Position, Is.EqualTo(director.Pose(7.3f).Position), "a second director gives the same pose");
        }


        // ---- RAL-210 Codex r1: the follow window is a mean over TIME, clipped (not moved) at the ends of the clip ----
        // Every figure and the ball at the same x (so the centre is that x), z fixed, frames every `step` seconds; a human stroke near the end gives a CourtLevel finale.
        private static ReplayBuffer Lateral(float seconds, float step, Func<float, float> x, float strokeAt, float pointEndAt)
        {
            int frames = Mathf.RoundToInt(seconds / step) + 1;
            var clip = new ReplayBuffer(frames + 4, 60f, 16);
            for (int k = 0; k < frames; k++)
            {
                float t = k * step, px = x(t);
                clip.Append(k == 0 ? 0f : step, new Vector3(px, 1f, 5f), false);
                clip.SetRoot(0, new Vector3(px, 0, 5f), Quaternion.identity);
                clip.SetRoot(1, new Vector3(px, 0, 5f), Quaternion.identity);
                for (int f = 0; f < ReplayBuffer.Figures; f++)
                {
                    for (int p = 0; p < ReplayBuffer.Parts; p++) clip.SetPart(f, p, Vector3.zero, Quaternion.identity, Vector3.one);
                    clip.SetTrail(f, false, 0f);
                }
                if (k == Mathf.RoundToInt(strokeAt / step)) clip.AddHumanStroke(false, false, false);
                if (k == Mathf.RoundToInt(pointEndAt / step)) clip.AddPointEnd();
            }
            return clip;
        }
        private static int FinaleOf(ReplayDirector director)
        {
            for (int i = 0; i < director.Plan.Count; i++) if (director.Plan.Shot(i).Angle == ReplayAngle.CourtLevel) return i;
            return -1;
        }
        [Test]
        public void CourtLevel_NearTheEndOfTheClip_FollowsTheTimeMeanOfTheClippedWindow()
        {
            // x(t) = 1.7 + .3 t over 8 s at 60 fps: at 7.9 s the window [7.5, 8.0] has the analytic mean x(7.75) = 4.025 (a window moved to fit would give 3.995).
            var clip = Lateral(8f, 1f / 60f, t => 1.7f + .3f * t, 7.4f, 7.8f);
            var director = Direct(clip);
            int finale = FinaleOf(director);
            Assert.That(finale, Is.GreaterThanOrEqualTo(0), "not vacuous: the clip has a CourtLevel finale");
            Assert.That(director.Plan.Shot(finale).From, Is.LessThan(7.9f), "not vacuous: 7.9 s is inside the finale");
            Assert.That(director.Pose(7.9f).Position.x, Is.EqualTo(1.7f + .3f * 7.75f).Within(1e-3f), "camera x at 0.1 s from the end");
        }
        [Test]
        public void CourtLevel_WithAGapRecording_MovesSmoothly_EvenWithFramesEveryQuarterSecond()
        {
            // The recorder keeps up to MaxFrameSeconds (0.25 s) per frame: the centre moves sideways at up to 2 m/s between sparse frames.
            var clip = Lateral(12f, .25f, t => 3.2f + 1.2f * Mathf.Sin(t * 1.6667f), 11.3f, 11.7f);
            var director = Direct(clip);
            int finale = FinaleOf(director);
            Assert.That(finale, Is.GreaterThanOrEqualTo(0), "not vacuous: the clip has a CourtLevel finale");
            var shot = director.Plan.Shot(finale);
            int steps = 0;
            float widest = 0, farthest = 0;
            foreach (float offset in new[] { 0f, .004f, .011f })
                for (float t = shot.From + offset; t + 1f / 60f < shot.To; t += 1f / 60f)
                {
                    var a = director.Pose(t);
                    var b = director.Pose(t + 1f / 60f);
                    widest = Mathf.Max(widest, Turn(a.Rotation, b.Rotation));
                    farthest = Mathf.Max(farthest, Vector3.Distance(a.Position, b.Position));
                    steps++;
                }
            Assert.That(steps, Is.GreaterThan(100), "not vacuous: many steps were measured");
            Assert.That(farthest, Is.GreaterThan(0f), "not vacuous: the lens moves");
            Assert.That(farthest, Is.LessThanOrEqualTo(.05f), "moves at most 5 cm per 1/60 s");
            Assert.That(widest, Is.LessThanOrEqualTo(2f), "turns at most 2 degrees per 1/60 s");
        }


        // ---- (8, Codex r1) the seat of main 88a404d7 as an oracle: ReplayLens.Compose and Fit, copied literally (private to this test) ----
        private static void OracleCompose(Lens view, CourtDimensions court, ReplayBuffer clip)
        {
            float middle = court.Width * .5f;
            float offset = 0;
            for (int i = clip.Count - 1; i >= 0; --i)
            {
                clip.ReadPositions(i, out var ball, out _, out _);
                if (!ball.HasValue) continue;
                offset = (ball.Value.x - middle) * .45f;
                break;
            }
            offset = Mathf.Clamp(offset, -middle * .45f, middle * .45f);
            view.transform.position = new Vector3(middle + offset, 3.8f, court.Length + 6.4f);
            view.transform.LookAt(new Vector3(middle, 1.32f, court.Length * .52f));
            view.fieldOfView = OracleFit(view, clip, court.Width);
        }
        private static float OracleFit(Lens replay, ReplayBuffer clip, float width)
        {
            var worldToLens = replay.transform.worldToLocalMatrix;
            float tangent = .52f;
            float aspect = replay.aspect;
            void Include(Vector3 point, float margin)
            {
                var v = worldToLens.MultiplyPoint3x4(point);
                float depth = Mathf.Max(1, v.z);
                tangent = Mathf.Max(tangent, (Mathf.Abs(v.x) + margin) / (depth * aspect));
                tangent = Mathf.Max(tangent, (Mathf.Abs(v.y) + margin) / (depth * .68f));
            }
            Include(new Vector3(0, 4.57f, 0), .12f);
            Include(new Vector3(width, 4.57f, 0), .12f);
            for (int frame = 0; frame < clip.Count; ++frame)
            {
                clip.ReadPositions(frame, out var ball, out var human, out var rival);
                if (ball.HasValue) Include(ball.Value, .24f);
                Include(human + Vector3.up, .69f);
                Include(rival + Vector3.up, .69f);
            }
            return 2 * Mathf.Rad2Deg * Mathf.Atan(tangent);
        }
        // Characterization: today's behaviour, so it may already pass in RED. The lens has scale 1, as Replay camera does.
        [Test]
        public void TodaysSeatOracle_AgreesWithComposeAndWithBackGlassOverTheWholeBuffer([ValueSource(nameof(AspectBoth))] float aspect)
        {
            var court = CourtDimensions.Standard();
            float mid = court.Width / 2;
            var corners = new ReplayBuffer(3, 1, 1);
            var points = new[] { new Vector3(0, .05f, court.Length), new Vector3(court.Width, .05f, court.Length) };
            foreach (var p in points) { corners.Append(.05f, p, false); corners.SetRoot(0, new Vector3(2.2f, 0, 5), Quaternion.identity); corners.SetRoot(1, new Vector3(4.2f, 0, 5), Quaternion.identity); }
            corners.Append(.05f, points[0], true); corners.SetRoot(0, new Vector3(2.2f, 0, 5), Quaternion.identity); corners.SetRoot(1, new Vector3(4.2f, 0, 5), Quaternion.identity);
            var buffers = new Dictionary<string, ReplayBuffer>
            {
                { "short", Rally(2.5f, 3.2f, NoTimes, NoTimes, float.NaN) },
                { "back corners with a hidden tail", corners },
                { "hidden ball tail", Rally(6f, 2f, NoTimes, NoTimes, float.NaN, 60, 3f, 6.1f) },
                { "main rally", Main() },
            };
            foreach (var entry in buffers)
            {
                var clip = entry.Value;
                var oracle = new GameObject("Oracle", typeof(Lens));
                var lens = new GameObject("Compose", typeof(Lens));
                try
                {
                    var truth = oracle.GetComponent<Lens>(); truth.aspect = aspect;
                    var composed = lens.GetComponent<Lens>(); composed.aspect = aspect;
                    OracleCompose(truth, court, clip);
                    ReplayLens.Compose(composed, court, clip);
                    var back = ReplayDirector.BackGlass(clip, court, aspect, 0f, clip.Duration);
                    Assert.That(truth.transform.position.z, Is.EqualTo(court.Length + 6.4f).Within(1e-4f), entry.Key + ": not vacuous: the oracle placed its lens");
                    Assert.That(Vector3.Distance(composed.transform.position, truth.transform.position), Is.LessThan(1e-4f), entry.Key + ": Compose position");
                    Assert.That(Quaternion.Angle(composed.transform.rotation, truth.transform.rotation), Is.LessThan(1e-2f), entry.Key + ": Compose rotation");
                    Assert.That(composed.fieldOfView, Is.EqualTo(truth.fieldOfView).Within(1e-4f), entry.Key + ": Compose field of view");
                    Assert.That(Vector3.Distance(back.Position, truth.transform.position), Is.LessThan(1e-4f), entry.Key + ": BackGlass position");
                    Assert.That(Quaternion.Angle(back.Rotation, truth.transform.rotation), Is.LessThan(1e-2f), entry.Key + ": BackGlass rotation");
                    Assert.That(back.FieldOfView, Is.EqualTo(truth.fieldOfView).Within(1e-4f), entry.Key + ": BackGlass field of view");
                }
                finally { UnityEngine.Object.DestroyImmediate(oracle); UnityEngine.Object.DestroyImmediate(lens); }
            }
        }


        // Moved from ZReplayAnglesTests (a [Test] in that ZDeviceFixture class ran Shutdown without a Boot and switched the music off for later tests).
        [Test]
        public void TheCameraNames_AreInTheTable_InBothLanguages()
        {
            var previous = SquashClash.Core.Localization.Loc.Current;
            try
            {
                var names = new Dictionary<ReplayAngle, string[]>
                {
                    { ReplayAngle.BackGlass, new[] { "Vidrio trasero", "Back glass" } },
                    { ReplayAngle.GlassCorner, new[] { "Esquina de vidrio", "Glass corner" } },
                    { ReplayAngle.CourtLevel, new[] { "A ras de cancha", "Court level" } },
                };
                foreach (var language in new[] { SquashClash.Core.Localization.Language.Spanish, SquashClash.Core.Localization.Language.English })
                {
                    SquashClash.Core.Localization.Loc.Current = language;
                    foreach (var entry in names)
                        Assert.That(SquashClash.Runtime.Rally.RallyHud.ReplayCameraText(entry.Key), Is.EqualTo(entry.Value[(int)language]), language + " " + entry.Key);
                }
            }
            finally { SquashClash.Core.Localization.Loc.Current = previous; }
        }

        // ---- (10) ReplayBuffer.FrameTime ----
        [Test]
        public void FrameTime_IsTheTimeSinceTheOldestFrame_AlsoAfterTheRingDropsFrames()
        {
            var clip = new ReplayBuffer(5, 100f, 4);
            for (int k = 0; k < 8; k++) clip.Append(k == 0 ? 0f : .1f, Vector3.zero, false);
            Assert.That(clip.Count, Is.EqualTo(5), "not vacuous: the ring dropped three frames");
            for (int i = 0; i < clip.Count; i++) Assert.That(clip.FrameTime(i), Is.EqualTo(i * .1f).Within(1e-5f), "frame " + i);
            Assert.That(clip.FrameTime(clip.Count - 1), Is.EqualTo(clip.Duration), "the newest frame is at the duration");
            var seconds = new ReplayBuffer(100, .35f, 4);
            for (int k = 0; k < 10; k++) seconds.Append(k == 0 ? 0f : .1f, Vector3.zero, false);
            Assert.That(seconds.Count, Is.LessThan(10), "not vacuous: the seconds cap dropped frames");
            Assert.That(seconds.FrameTime(0), Is.Zero, "the oldest frame held is time zero");
            Assert.That(seconds.FrameTime(seconds.Count - 1), Is.EqualTo(seconds.Duration));
        }
    }
}

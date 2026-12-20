using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Config;
using SquashClash.Core.Court;
using SquashClash.Core.Rally;
using SquashClash.Core.Shot;
using SquashClash.Core.Simulation;
using UnityEngine;

namespace SquashClash.Experiments.EditMode
{
    // Descriptive baseline only. The reflected prediction never enters the running match.
    public sealed class StrokeSideDiagnosis
    {
        private sealed class Observer : IRallyBrain
        {
            private readonly BotBrain bot;
            public readonly List<(BallState ball, ReceptionPlan plan, AiShot shot)> Calls =
                new List<(BallState, ReceptionPlan, AiShot)>();
            public Observer(RallyContext context, int seed) { bot = new BotBrain(context, 90, seed); }
            public int PerceptionSteps => bot.PerceptionSteps;
            public Vector2 StanceNoise() => bot.StanceNoise();
            public AiShot Decide(in AiObservation observation, in ReceptionPlan own)
            {
                var shot = bot.Decide(observation, own);
                Calls.Add((observation.Ball, own, shot));
                return shot;
            }
        }

        [Test, Explicit, Category("Experiments"), Timeout(3600000)]
        public void Measure()
        {
            string dir = Environment.GetEnvironmentVariable("SC_STROKE_OUT");
            Assert.That(Directory.Exists(dir), Is.True);
            var defaults = PresetCodec.LoadDefault(Resources.Load<TextAsset>("DefaultPreset").text);
            var ctx = new RallyContext(EffectiveConfig.From(defaults), new RallyParams(),
                new AnalyticBallSimulationFactory(Physics.bounceThreshold));
            Assert.That(defaults.Hash, Is.EqualTo("207da8f2c636"));
            Assert.That(ctx.Params.Hash, Is.EqualTo("188e3c238238"));
            MeasureInput(ctx, dir);
            using var output = Create(dir, "receptions.tsv");
            output.WriteLine("seed\tstyle\tpoint\tindex\tphase\tbox\tplan\tside\tresult\treason\tdx_m\tdelta_ms\tpre_ms\tpost_ms\tat_star\tmirror_side\tmirror_result");
            for (int m = 0; m < 24; m++)
            {
                int seed = 20261219 + 2 * m;
                var style = (RivalStyleId)(m % 3);
                var human = new Observer(ctx, seed);
                using var sim = new RallySim(ctx, human, RivalAi.For(ctx, AiLevel.Medium, style, seed + 1));
                var match = sim.PlayMatch(m % 2 == 0 ? PlayerId.Human : PlayerId.Rival);
                Assert.That(match.Aborted, Is.False);
                int call = 0, point = 0;
                foreach (var p in match.Points)
                {
                    point++;
                    int i = 0;
                    foreach (var log in p.Receptions.Where(r => r.Who == PlayerId.Human))
                    {
                        var (ball, plan, shot) = human.Calls[call++];
                        bool serve = ++i == 1 && p.Server == PlayerId.Rival;
                        var phase = serve ? p.ServeType.ToString() : "Rally";
                        string result = log.Result == ReceptionResult.Contact
                            ? (log.Perfect ? "Perfect" : "Valid") : log.Result.ToString();
                        var c = plan.Contact;
                        string side = shot.Swing && c.Exists && c.TStarStep >= 0 ? c.Side.ToString() : "-";
                        output.Write(string.Join("\t", seed, style, point, i, phase, p.Box, plan.Reason, side, result, log.Reason ?? "-"));
                        if (side == "-")
                        {
                            output.WriteLine("\t-\t-\t-\t-\t-\t-\t-");
                            continue;
                        }

                        double hz = ctx.StepHz * ctx.Tempo, now = ball.Step / hz;
                        var clock = new ClockMap();
                        clock.Begin(call, now, ball.Step, ctx.Tempo, 1, ctx.StepHz);
                        double margin = serve ? ctx.HumanServeEarlyMs : 0;
                        var path = ctx.Predict(ball);
                        var zero = RallyContact.Resolve(ctx, clock, path, c, now, 0, margin);
                        var reflected = Mirror(path, ctx.Court);
                        var body = c.Body.PositionXZ;
                        body.x = ctx.Court.Width - body.x;
                        var opposite = ContactPlanner.Plan(reflected, ctx.FrameAt(body), ctx.Court, c.Legal, c.Version);
                        var paired = RallyContact.Resolve(ctx, clock, reflected, opposite, now, shot.DeltaMs, margin);
                        string mirrorSide = opposite.Exists && opposite.TStarStep >= 0 ? opposite.Side.ToString() : "-";
                        string mirrorResult = paired.Result == ShotResult.Failed ? paired.Fail.ToString() : paired.Result.ToString();
                        output.WriteLine("\t" + string.Join("\t", F(c.PStar.x - c.Body.PositionXZ.x), F(shot.DeltaMs),
                            F((c.TStarStep - c.KIn.Steps) * 1000 / hz + margin), F((c.KOut.Steps - c.TStarStep) * 1000 / hz),
                            zero.Result, mirrorSide, mirrorResult));
                    }
                    output.Flush();
                    Assert.That(p.End, Is.EqualTo(RallyEnd.Point));
                    Assert.That(p.SystemFaults, Is.Zero);
                }
                Assert.That(call, Is.EqualTo(human.Calls.Count).And.Positive);
            }
        }

        private static string F(double x) => x.ToString("R", CultureInfo.InvariantCulture);
        private static StreamWriter Create(string dir, string name) =>
            new StreamWriter(new FileStream(Path.Combine(dir, name), FileMode.CreateNew, FileAccess.Write));

        // Reflect the original samples and events, including side-wall normals, without a second physical solve.
        private static Trajectory Mirror(Trajectory path, CourtDimensions court)
        {
            Vector3 Point(Vector3 v) => new Vector3(court.Width - v.x, v.y, v.z);
            Vector3 Direction(Vector3 v) => new Vector3(-v.x, v.y, v.z);
            var mirror = new Trajectory { Exit = path.Exit };
            foreach (var s in path.States)
                mirror.States.Add(new BallState { Step = s.Step, Position = Point(s.Position), Velocity = Direction(s.Velocity) });
            foreach (var e in path.Contacts)
            {
                var wall = e.Surface == SurfaceId.LeftWall ? SurfaceId.RightWall :
                    e.Surface == SurfaceId.RightWall ? SurfaceId.LeftWall : e.Surface;
                var p = Point(e.Point);
                mirror.Contacts.Add(new ContactEvent(wall, p, court.ToSurfaceUV(wall, p), Direction(e.Normal),
                    e.Step, e.TimeInStep, e.Timing, Direction(e.ApproachVelocity), e.Persistent));
            }
            return mirror;
        }

        // Orthographic fixture from M24ModelTests. Screen half is not a stroke label.
        private static void MeasureInput(RallyContext ctx, string dir)
        {
            using var output = Create(dir, "input.tsv");
            output.WriteLine("x_px\ty_px\tpull_mm\tresult\tpower\trelease_s");
            var rect = new Rect(0, 0, 640, 600);
            var view = new FrontisProjection(Matrix4x4.TRS(new Vector3(3.2f, 3, 10), Quaternion.identity, Vector3.one),
                Matrix4x4.Ortho(-3.2f, 3.2f, -3, 3, .1f, 100), rect, rect, ctx.Court, .025, 3);
            foreach (int left in new[] { 20, 100, 200, 300 })
            foreach (int y in new[] { 48, 80, 220, 420, 457 })
            foreach (int pull in new[] { 0, 2, 3, 15, 35 })
            foreach (int x in new[] { left, 640 - left })
            {
                var model = new M24Model(SlingSettings.From(ctx.Config.Source), view, 1);
                model.Push(new TouchSample(1, TouchPhaseKind.Began, new Vector2(x, y), 1, 0));
                model.Push(new TouchSample(1, TouchPhaseKind.Ended, new Vector2(x, y - pull), 1.2, 1));
                output.WriteLine(string.Join("\t", x, y, pull, model.Outcome, F(model.P), F(model.ReleaseAt)));
            }
        }
    }
}

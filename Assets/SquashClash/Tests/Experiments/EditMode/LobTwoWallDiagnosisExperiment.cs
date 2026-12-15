using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using SquashClash.Core.Config;
using SquashClash.Core.Court;
using SquashClash.Core.Players;
using SquashClash.Core.Rally;
using SquashClash.Core.Shot;
using SquashClash.Core.Simulation;
using UnityEngine;

namespace SquashClash.Experiments.EditMode
{
    // Encargo X (14 dic), phase 1: diagnosis only of the human lob and the human two-wall shot. Explicit, outside regression and AutoQA.
    // It reads production code only (ShotPace, CausalQuality, ShotIntentSolver, FrontDeepDrive, BoastSolver, BoastPreview, ServePlanner,
    // RallySim) and changes nothing. The human front-wall path is the one ShotController.Solve runs for a contact with no timing, stretch or
    // jam error: CausalQuality.Solve (pace curve, causal vectors with the player's arm, legal-front bound, intention) and then the human-only
    // FrontDeepDrive guard. Evidence under Logs/experiments/lob-two-wall/<SC_LT_RUN>, never overwritten.
    public sealed class LobTwoWallDiagnosisExperiment
    {
        private static readonly CultureInfo C = CultureInfo.InvariantCulture;
        private static readonly UTF8Encoding Utf8 = new UTF8Encoding(false);
        private static string F(double v) => double.IsNaN(v) ? "NaN" : v.ToString("0.####", C);
        private const float Footprint = ShotIntentSolver.DefaultFootprintRadius;

        private static RallyContext Context(RallyParams parameters = null)
        {
            var preset = PresetCodec.LoadDefault(File.ReadAllText(Path.Combine(Application.dataPath, "SquashClash/Runtime/Resources/DefaultPreset.json")));
            Assert.That(preset.Hash, Is.EqualTo("207da8f2c636")); Assert.That(preset.Ordered.Count, Is.EqualTo(132));
            return new RallyContext(EffectiveConfig.From(preset), parameters ?? new RallyParams(), new AnalyticBallSimulationFactory(UnityEngine.Physics.bounceThreshold));
        }
        private static PlayerCatalog Catalog() => PlayerCatalog.Parse(File.ReadAllText(Path.Combine(Application.dataPath, "SquashClash/Editor/PlayerSelection/Players.v1.json")));
        private static string Dir(string name)
        {
            string root = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string dir = Path.Combine(root, "Logs/experiments/lob-two-wall/" + (Environment.GetEnvironmentVariable("SC_LT_RUN") ?? "run01"), name);
            Assert.That(Directory.Exists(dir), Is.False, "Never overwrite evidence: " + dir);
            Directory.CreateDirectory(dir); return dir;
        }

        // ---------- shared stroke paths (copies of the production order, no new logic) ----------

        private static CausalVector[] Vectors(in FatigueArm arm, float height = 0, float speed = 0)
            => CausalQuality.ApplyFatigue(new[] { new CausalVector(height, speed, "timing") }, arm);

        // CausalQuality.Solve (CausalQuality.cs:95-104) with given vectors, then ShotController's FrontDeepDrive guard (ShotController.cs:353-356).
        private static ShotSolution HumanFront(RallyContext ctx, Vector3 contact, Vector2 aim, float p, CausalVector[] vectors, out string stage)
        {
            var src = ctx.Config.Source; var settings = CausalSettings.From(src);
            var pace = ShotPace.Requested(p, contact, aim, ctx.Physics.BallRadius, src);
            var input = CausalQuality.BoundToLegalFront(CausalQuality.Apply(aim, pace.Speed, vectors, settings), aim, ctx.Court, ctx.Physics.BallRadius);
            var s = ShotIntentSolver.Solve(new ShotRequest(contact, input.Aim, p), aim, input.Speed, (float)src.Get("shot.vCap"), ShotPaceSettings.From(src),
                ctx.Court, ctx.Factory, ctx.Physics, Footprint, out _);
            stage = s.Reason;
            if (FrontDeepDrive.Active(p, contact, aim, ctx.Court))
            {
                s = FrontDeepDrive.Apply(contact, aim, p, s, ctx.Court, ctx.Factory, ctx.Physics, Footprint, out var deep);
                stage += "|" + deep.Reason;
            }
            return s;
        }
        // CausalQuality.SolveBoast (CausalQuality.cs:110-123) and, for its front-wall fallback, the same front path and guard.
        private static ShotSolution HumanBoast(RallyContext ctx, Vector3 contact, SideAim side, float p, CausalVector[] vectors, out BoastInfo info, out bool fellBack)
        {
            var src = ctx.Config.Source; var settings = CausalSettings.From(src); var pace = ShotPaceSettings.From(src);
            var bp = ShotPace.Boast(p, contact, side, ctx.Court, ctx.Physics.BallRadius, pace);
            var input = CausalQuality.Apply(side.UV, bp.Speed, vectors, settings);
            var s = BoastSolver.Solve(contact, side.With(side.Z, input.Aim.y), input.Speed, pace.VMin, (float)src.Get("shot.vCap"), ctx.Court, ctx.Factory, ctx.Physics, Footprint, out info);
            fellBack = !s.Solved;
            if (s.Solved) return s;
            return HumanFront(ctx, contact, BoastFallback.Aim(contact, side.Wall, ctx.Court), p, vectors, out _);
        }

        // ---------- flight classification (shared P2 and PointRules, observation only) ----------

        private sealed class Flight
        {
            public PointEndCause Cause; public SurfaceId End; public bool BackBefore, SideBefore, BackAfter;
            public float FrontX = float.NaN, FrontY = float.NaN, Apex, BackY = float.NaN, BackAfterY = float.NaN;
            public Vector3 B1 = new Vector3(float.NaN, float.NaN, float.NaN), B2 = new Vector3(float.NaN, float.NaN, float.NaN);
            public double T1 = double.NaN, T2 = double.NaN;
            public string Category;
        }
        public const float DeepZ = 7f;
        private static Flight Fly(RallyContext ctx, Vector3 from, Vector3 velocity)
        {
            var court = ctx.Court; var rules = new PointRules(court, Footprint); rules.Begin(PlayerId.Human, PlayerId.Rival);
            var f = new Flight { Apex = from.y }; bool front = false; int floors = 0; int step = 0;
            using (var sim = ctx.Factory.Create(ctx.Physics, court))
            {
                sim.Reset(new BallState { Position = from, Velocity = velocity }); var ev = new List<ContactEvent>(4);
                for (step = 1; step <= ctx.StepHz * 10 && !rules.Closed; step++)
                {
                    ev.Clear(); sim.Step(ev);
                    foreach (var e in ev)
                    {
                        if (rules.Closed) break;
                        if (!e.Persistent)
                        {
                            if (e.Surface == SurfaceId.FrontWall && !front) { front = true; f.FrontX = e.Point.x; f.FrontY = e.Point.y; }
                            else if (front && floors == 0 && e.Surface == SurfaceId.BackWall) { f.BackBefore = true; f.BackY = e.Point.y; }
                            else if (front && floors == 0 && (e.Surface == SurfaceId.LeftWall || e.Surface == SurfaceId.RightWall)) f.SideBefore = true;
                            else if (floors == 1 && e.Surface == SurfaceId.BackWall && !f.BackAfter) { f.BackAfter = true; f.BackAfterY = e.Point.y; }
                            if (e.Surface == SurfaceId.Floor && ++floors == 1) { f.B1 = e.Point; f.T1 = step / (double)ctx.StepHz; }
                        }
                        rules.OnBallContact(e);
                    }
                    if (!rules.Closed) { f.Apex = Math.Max(f.Apex, sim.State.Position.y); if (sim.State.Position.y > court.WallHeight) rules.OnOverTop(); }
                }
            }
            f.Cause = rules.Cause; f.End = rules.TerminalSurface;
            if (rules.Cause == PointEndCause.DoubleBounce) { f.B2 = rules.TerminalPoint; f.T2 = step / (double)ctx.StepHz; }
            switch (f.Cause)
            {
                case PointEndCause.Out:
                    f.Category = f.End == SurfaceId.BackWall ? "out-back" : f.End == SurfaceId.LeftWall || f.End == SurfaceId.RightWall ? "out-side" : f.End == SurfaceId.FrontWall ? "out-front" : "out-top"; break;
                case PointEndCause.Tin: f.Category = "tin"; break;
                case PointEndCause.NotUp: f.Category = "notup"; break;
                case PointEndCause.DoubleBounce:
                    float shortLine = court.Length - court.ShortLineNearBackEdgeFromBack;
                    f.Category = f.BackBefore ? "long-backwall" : f.B1.z >= DeepZ ? "deep" : f.B1.z >= shortLine ? "mid" : "short"; break;
                default: f.Category = "other-" + f.Cause; break;
            }
            return f;
        }

        private static IEnumerable<(string id, FatigueArm arm, float pp)> Arms()
        {
            var catalog = Catalog();
            foreach (var id in new[] { PlayerCatalog.ReferenceId, PlayerCatalog.FinisherId, PlayerCatalog.RetrieverId })
            {
                var traits = PlayerTraits.For(catalog.Resolve(id));
                yield return (id, FatigueArm.None.WithPlayer(traits), traits.PowerFraction);
            }
        }

        // ---------- A. Lob grid ----------
        // Contacts x {1.0, 3.2, 5.4} m, z {3.0, 4.5, 6.0, 7.5, 8.7} m, height {0.4, 1.0} m; aims on the front wall at the straight and the cross
        // line of the rival's options (mirrored back corners, inset 0.6 m) and the middle, heights 2.5..4.5 m every 0.125 m; P 0.1..1.0; players
        // Completo (reference), Definidor (Power 80) and Fondista (Power 30). Perfect timing, no stretch or jam.
        [Test, Explicit, Category("Experiments"), Timeout(14400000)]
        public void LobGrid()
        {
            var ctx = Context(); var court = ctx.Court; string dir = Dir("lob"); var watch = Stopwatch.StartNew(); int n = 0;
            var arms = Arms().ToList();
            using (var w = new StreamWriter(Path.Combine(dir, "grid.tsv"), false, Utf8))
            {
                w.WriteLine("player\tpp\tcx\tcy\tcz\tline\taimX\taimY\tP\tsolved\tstage\tlowered\tspeed\ttargetX\ttargetY\tcategory\tcause\tend\tfrontY\tapex\tbackBefore\tbackY\tsideBefore\tb1x\tb1z\tt1\tbackAfter\tbackAfterY\tb2x\tb2z\tt2");
                foreach (float cx in new[] { 1.0f, 3.2f, 5.4f })
                    foreach (float cz in new[] { 3.0f, 4.5f, 6.0f, 7.5f, 8.7f })
                        foreach (float cy in new[] { .4f, 1.0f })
                        {
                            var from = new Vector3(cx, cy, cz);
                            float Through(float corner) => cx + (corner - cx) * cz / (cz + court.Length);
                            bool nearRight = cx < court.Width * .5f;
                            var lines = new (string id, float x)[] { ("straight", Through(nearRight ? .6f : court.Width - .6f)), ("cross", Through(nearRight ? court.Width - .6f : .6f)), ("middle", court.Width * .5f) };
                            foreach (var line in lines)
                                for (int iy = 0; iy <= 16; iy++)
                                {
                                    float ay = 2.5f + .125f * iy; var aim = new Vector2(line.x, ay);
                                    for (int ip = 1; ip <= 10; ip++)
                                    {
                                        float p = ip / 10f;
                                        foreach (var a in arms)
                                        {
                                            var s = HumanFront(ctx, from, aim, p, Vectors(a.arm), out string stage); n++;
                                            var fl = s.Solved ? Fly(ctx, from, s.Velocity) : new Flight { Category = "unsolved" };
                                            w.WriteLine(string.Join("\t", a.id, F(a.pp), F(cx), F(cy), F(cz), line.id, F(aim.x), F(ay), F(p), s.Solved, stage, s.TargetLowered, F(s.Speed), F(s.TargetUsed.x), F(s.TargetUsed.y),
                                                fl.Category, fl.Cause, fl.End, F(fl.FrontY), F(fl.Apex), fl.BackBefore, F(fl.BackY), fl.SideBefore, F(fl.B1.x), F(fl.B1.z), F(fl.T1), fl.BackAfter, F(fl.BackAfterY), F(fl.B2.x), F(fl.B2.z), F(fl.T2)));
                                        }
                                    }
                                }
                        }
            }
            File.WriteAllText(Path.Combine(dir, "run.tsv"), "rows\tseconds\tunity\n" + n + "\t" + F(watch.Elapsed.TotalSeconds) + "\t" + Application.unityVersion + "\n", Utf8);
        }

        // ---------- A2. Lob candidates (measured here only; production is untouched) ----------
        // Applied to a front-wall aim at or above RallyParams.ServeKindLobMinAimY (3 m, the height that already means "lob" for the serve).
        // cap-V: the lob's requested speed is vMin + P (V - vMin) instead of vMin + P (vMax - vMin), V in {14, 16, 18, 20} m/s, before the causal
        // vectors and the player's arm. guard: after the whole human path, a lob that would go out or hit the back wall before its first bounce
        // keeps its front-wall target and drops to the fastest speed (bisection, 14 steps, ShotSolver at a frozen target) that bounces in court
        // with no back wall first; unchanged if none.
        private static ShotSolution LobGuard(RallyContext ctx, Vector3 from, float p, ShotSolution s, out int evaluations)
        {
            evaluations = 0;
            if (!s.Solved) return s;
            string cat = Fly(ctx, from, s.Velocity).Category; evaluations++;
            if (!(cat.StartsWith("out") || cat == "long-backwall")) return s;
            float low = ctx.VMin, high = s.Speed; ShotSolution best = default; bool found = false;
            for (int i = 0; i < 14; i++)
            {
                float mid = (low + high) * .5f;
                var c = ShotSolver.Solve(new ShotRequest(from, s.TargetUsed, p), mid, mid, mid, ctx.Physics.Gravity, ctx.Physics.BallRadius, ctx.Court, ctx.Factory, ctx.Physics);
                evaluations++;
                string k = c.Solved && !c.TargetLowered ? Fly(ctx, from, c.Velocity).Category : "unsolved";
                if (k == "deep" || k == "mid" || k == "short") { low = mid; best = c; found = true; } else high = mid;
            }
            return found ? best : s;
        }
        private static ShotSolution HumanFrontCapped(RallyContext ctx, Vector3 contact, Vector2 aim, float p, CausalVector[] vectors, float lobMax)
        {
            var src = ctx.Config.Source; var settings = CausalSettings.From(src); var paceSettings = ShotPaceSettings.From(src);
            var pace = ShotPace.Requested(p, contact, aim, ctx.Physics.BallRadius, src);
            float speed = Math.Min(pace.Speed, paceSettings.VMin + p * (lobMax - paceSettings.VMin));
            var input = CausalQuality.BoundToLegalFront(CausalQuality.Apply(aim, speed, vectors, settings), aim, ctx.Court, ctx.Physics.BallRadius);
            var s = ShotIntentSolver.Solve(new ShotRequest(contact, input.Aim, p), aim, input.Speed, (float)src.Get("shot.vCap"), paceSettings,
                ctx.Court, ctx.Factory, ctx.Physics, Footprint, out _);
            if (FrontDeepDrive.Active(p, contact, aim, ctx.Court)) s = FrontDeepDrive.Apply(contact, aim, p, s, ctx.Court, ctx.Factory, ctx.Physics, Footprint, out _);
            return s;
        }
        [Test, Explicit, Category("Experiments"), Timeout(14400000)]
        public void LobCandidates()
        {
            var ctx = Context(); var court = ctx.Court; string dir = Dir("lob-candidates");
            float lobMin = (float)ctx.Params.ServeKindLobMinAimY;
            var arms = Arms().Where(a => a.id != PlayerCatalog.RetrieverId).ToList();
            using (var w = new StreamWriter(Path.Combine(dir, "candidates.tsv"), false, Utf8))
            {
                w.WriteLine("player\tcx\tcy\tcz\tline\taimY\tP\tvariant\tsolved\tspeed\ttargetY\tcategory\tb1z\tapex\tevaluations");
                foreach (float cx in new[] { 1.0f, 3.2f, 5.4f })
                    foreach (float cz in new[] { 3.0f, 4.5f, 6.0f, 7.5f, 8.7f })
                        foreach (float cy in new[] { .4f, 1.0f })
                        {
                            var from = new Vector3(cx, cy, cz);
                            float Through(float corner) => cx + (corner - cx) * cz / (cz + court.Length);
                            bool nearRight = cx < court.Width * .5f;
                            var lines = new (string id, float x)[] { ("straight", Through(nearRight ? .6f : court.Width - .6f)), ("cross", Through(nearRight ? court.Width - .6f : .6f)), ("middle", court.Width * .5f) };
                            foreach (var line in lines)
                                for (float ay = lobMin; ay <= 4.5f + 1e-4f; ay += .25f)
                                    for (int ip = 1; ip <= 10; ip++)
                                    {
                                        float p = ip / 10f; var aim = new Vector2(line.x, ay);
                                        foreach (var a in arms)
                                        {
                                            var v = Vectors(a.arm);
                                            void Row(string variant, ShotSolution s, int ev)
                                            {
                                                var fl = s.Solved ? Fly(ctx, from, s.Velocity) : new Flight { Category = "unsolved" };
                                                w.WriteLine(string.Join("\t", a.id, F(cx), F(cy), F(cz), line.id, F(ay), F(p), variant, s.Solved, F(s.Speed), F(s.TargetUsed.y), fl.Category, F(fl.B1.z), F(fl.Apex), ev));
                                            }
                                            var baseline = HumanFront(ctx, from, aim, p, v, out _);
                                            Row("baseline", baseline, 0);
                                            var guarded = LobGuard(ctx, from, p, baseline, out int evals); Row("guard", guarded, evals);
                                            foreach (float vmax in new[] { 14f, 16f, 18f, 20f }) Row("cap-" + vmax.ToString(C), HumanFrontCapped(ctx, from, aim, p, v, vmax), 0);
                                        }
                                    }
                        }
            }
        }

        // ---------- B. Serve lob (fixed RallyParams ServeKindLob*, the human's aim only picks the kind) ----------
        [Test, Explicit, Category("Experiments"), Timeout(600000)]
        public void ServeLob()
        {
            var ctx = Context(); string dir = Dir("serve");
            using (var w = new StreamWriter(Path.Combine(dir, "serve.tsv"), false, Utf8))
            {
                w.WriteLine("box\ttype\tserverX\tserverZ\tspeed\tvalid\tfirstBounceX\tfirstBounceZ\tcategory\tfrontY\tapex\tbackBefore\tbackY\tbackAfter\tbackAfterY\tb2z\tt1\tt2");
                foreach (var box in new[] { ServiceBox.Right, ServiceBox.Left })
                    foreach (var type in new[] { ServeType.Lob, ServeType.Drive })
                    {
                        var at = ServePlanner.BoxPosition(ctx, box); var serve = ServePlanner.Typed(ctx, box, type);
                        bool valid = ServePlanner.Forecast(ctx, serve, box, out var bounce);
                        var fl = Fly(ctx, serve.Position, serve.Velocity);
                        w.WriteLine(string.Join("\t", box, type, F(at.x), F(at.y), F(serve.Velocity.magnitude), valid, F(bounce.x), F(bounce.z), fl.Category, F(fl.FrontY), F(fl.Apex), fl.BackBefore, F(fl.BackY), fl.BackAfter, F(fl.BackAfterY), F(fl.B2.z), F(fl.T1), F(fl.T2)));
                    }
            }
        }

        // ---------- C. Two-wall grid ----------
        // Contacts near the left wall (x = Width - {0.5, 1.0, 1.6} m), z {4.0, 5.5, 7.0, 8.0, 9.0} m, height {0.4, 0.9} m; side points on the left wall at
        // z {0.3, 0.8, 1.5, 2.5, 4.0} m (front of the wall, where the PO touches) and z_c - {2.0, 1.5, 1.0, 0.6} m (near the contact, the rival's
        // own boast is z_c - 1), heights {0.6, 0.9, 1.2, 1.5, 2.0, 2.5} m; P {0.2, 0.4, 0.6, 0.8, 1.0}; Completo and Definidor. Perfect timing.
        // Preview columns: BoastPreview.Estimate at the same contact (it carries no player arm and no causal vectors).
        [Test, Explicit, Category("Experiments"), Timeout(14400000)]
        public void BoastGrid()
        {
            var ctx = Context(); var court = ctx.Court; string dir = Dir("boast"); var watch = Stopwatch.StartNew(); int n = 0;
            var arms = Arms().Where(a => a.id != PlayerCatalog.RetrieverId).ToList();
            using (var w = new StreamWriter(Path.Combine(dir, "grid.tsv"), false, Utf8))
            {
                w.WriteLine("player\tpp\tcx\tcy\tcz\tsideRef\tsideZ\tsideY\tP\tsolved\treason\tfellBack\tusedZ\tusedY\tspeed\tfrontX\tfrontY\tcrosses\tcategory\tcause\tend\tb1x\tb1z\tt1\tb2x\tb2z\tt2\tpreviewSolved\tpreviewReason\tpreviewFrontX\tpreviewFrontY");
                foreach (float off in new[] { .5f, 1.0f, 1.6f })
                    foreach (float cz in new[] { 4.0f, 5.5f, 7.0f, 8.0f, 9.0f })
                        foreach (float cy in new[] { .4f, .9f })
                        {
                            var from = new Vector3(court.Width - off, cy, cz);
                            var depths = new List<(string id, float z)> { ("z0.3", .3f), ("z0.8", .8f), ("z1.5", 1.5f), ("z2.5", 2.5f), ("z4.0", 4f),
                                ("zc-2.0", cz - 2f), ("zc-1.5", cz - 1.5f), ("zc-1.0", cz - 1f), ("zc-0.6", cz - .6f) };
                            foreach (var d in depths)
                            {
                                if (!(d.z > .1f && d.z < cz - .1f)) continue;
                                foreach (float sy in new[] { .6f, .9f, 1.2f, 1.5f, 2.0f, 2.5f })
                                {
                                    if (sy >= SideAim.OutEdge(court, d.z)) continue;
                                    var side = new SideAim(SurfaceId.LeftWall, d.z, sy);
                                    foreach (float p in new[] { .2f, .4f, .6f, .8f, 1.0f })
                                    {
                                        var preview = BoastPreview.Estimate(from, side, p, ctx.Config, ctx.Factory, Footprint, out var pinfo);
                                        foreach (var a in arms)
                                        {
                                            var s = HumanBoast(ctx, from, side, p, Vectors(a.arm), out var info, out bool fb); n++;
                                            var fl = s.Solved ? Fly(ctx, from, s.Velocity) : new Flight { Category = "unsolved" };
                                            bool crosses = !float.IsNaN(fl.FrontX) && (fl.FrontX - court.Width * .5f) * (from.x - court.Width * .5f) < 0;
                                            w.WriteLine(string.Join("\t", a.id, F(a.pp), F(from.x), F(cy), F(cz), d.id, F(d.z), F(sy), F(p), s.Solved, info.Reason, fb, F(info.Used.Z), F(info.Used.Y), F(s.Speed),
                                                F(fl.FrontX), F(fl.FrontY), crosses, fl.Category, fl.Cause, fl.End, F(fl.B1.x), F(fl.B1.z), F(fl.T1), F(fl.B2.x), F(fl.B2.z), F(fl.T2),
                                                preview.Solved, pinfo.Reason, F(pinfo.Front.x), F(pinfo.Front.y)));
                                        }
                                    }
                                }
                            }
                        }
            }
            File.WriteAllText(Path.Combine(dir, "run.tsv"), "rows\tseconds\n" + n + "\t" + F(watch.Elapsed.TotalSeconds) + "\n", Utf8);
        }

        // ---------- D. Preview drift: the boast preview against the stroke with the PO's measured causal vectors ----------
        // Timing vectors at the p50, p70 and p90 of the PO's 457 applied strokes (height +0.07/+0.19/+0.39 m, speed -3.5/-8/-18 %), Completo.
        [Test, Explicit, Category("Experiments"), Timeout(3600000)]
        public void BoastPreviewDrift()
        {
            var ctx = Context(); var court = ctx.Court; string dir = Dir("preview");
            var reference = Arms().First(); var cases = new (string id, float h, float s)[] { ("p50", .07f, -.035f), ("p70", .19f, -.08f), ("p90", .39f, -.18f) };
            using (var w = new StreamWriter(Path.Combine(dir, "drift.tsv"), false, Utf8))
            {
                w.WriteLine("case\tcx\tcy\tcz\tsideZ\tsideY\tP\tpreviewSolved\tpreviewFrontX\tpreviewFrontY\tsolved\tfellBack\tfrontX\tfrontY\tcategoryPreview\tcategory\tb1zPreview\tb1z");
                foreach (float off in new[] { .5f, 1.0f })
                    foreach (float cz in new[] { 4.0f, 5.5f, 7.0f, 8.5f })
                        foreach (float cy in new[] { .4f, .9f })
                        {
                            var from = new Vector3(court.Width - off, cy, cz);
                            foreach (float sz in new[] { .8f, 1.5f, cz - 1.5f, cz - 1f })
                                foreach (float sy in new[] { .9f, 1.2f, 1.5f })
                                    foreach (float p in new[] { .5f, 1f })
                                    {
                                        if (!(sz > .1f && sz < cz - .1f)) continue;
                                        var side = new SideAim(SurfaceId.LeftWall, sz, sy);
                                        var pv = BoastPreview.Estimate(from, side, p, ctx.Config, ctx.Factory, Footprint, out var pinfo);
                                        var pfl = pv.Solved ? Fly(ctx, from, pv.Velocity) : new Flight { Category = "unsolved" };
                                        foreach (var c in cases)
                                        {
                                            var s = HumanBoast(ctx, from, side, p, Vectors(reference.arm, c.h, c.s), out var info, out bool fb);
                                            var fl = s.Solved ? Fly(ctx, from, s.Velocity) : new Flight { Category = "unsolved" };
                                            w.WriteLine(string.Join("\t", c.id, F(from.x), F(cy), F(cz), F(sz), F(sy), F(p), pv.Solved, F(pinfo.Front.x), F(pinfo.Front.y), s.Solved, fb, F(fl.FrontX), F(fl.FrontY),
                                                pfl.Category, fl.Category, F(pfl.B1.z), F(fl.B1.z)));
                                        }
                                    }
                        }
            }
        }

        // ---------- E. Two-wall duel: does the rival return it? ----------
        // The human brain is the newcomer bot (sigma 40 ms here) except in an eligible reception (contact near a side wall, within 2 m, in the zone
        // asked), where it plays a forced two-wall shot by a fixed side-point policy and power. "control" keeps the newcomer's own stroke there.
        // Rival: Completo, Medium and Hard. Counted per applied human stroke in the zone: the rival's next reception (contact or not) and the point.
        private sealed class ForcedBoast : IRallyBrain
        {
            private readonly IRallyBrain inner; private readonly RallyContext ctx; private readonly string policy; private readonly float p; private readonly RallyRng rng; private readonly bool back;
            public int Eligible;
            public ForcedBoast(IRallyBrain inner, RallyContext ctx, string policy, float p, bool back, long seed) { this.inner = inner; this.ctx = ctx; this.policy = policy; this.p = p; this.back = back; rng = new RallyRng(seed); }
            public int PerceptionSteps => 0;
            public Vector2 StanceNoise() => Vector2.zero;
            public static bool InZone(RallyContext ctx, Vector3 at, bool back)
            {
                var court = ctx.Court; float fromWall = Math.Min(at.x, court.Width - at.x);
                float backZ = (float)(ctx.Params.BoastBackFraction * court.Length);
                return fromWall <= 2f && (back ? at.z >= backZ : at.z >= 4f && at.z < backZ);
            }
            public AiShot Decide(in AiObservation o, in ReceptionPlan own)
            {
                if (!own.Reachable || !own.Contact.Exists || own.Contact.TStarStep < 0) return inner.Decide(o, own);
                var at = own.Contact.PStar;
                if (!InZone(ctx, at, back)) return inner.Decide(o, own);
                Eligible++;
                if (policy == "control") return inner.Decide(o, own);
                var wall = SideAim.NearWall(at.x, ctx.Court);
                SideAim side;
                switch (policy)
                {
                    case "front-corner": side = new SideAim(wall, 1.2f, 1.2f); break;
                    case "ahead1-low": side = new SideAim(wall, at.z - 1f, .9f); break;
                    case "ahead2-mid": side = new SideAim(wall, at.z - 2f, 1.2f); break;
                    default: throw new ArgumentException(policy);
                }
                side = ShotOptions.ClampSide(ctx, side);
                var option = new ShotOption(ShotHeight.Low, ShotPower.Strong, side, p, Vector2.zero);
                return new AiShot(true, option, side.UV, p, rng.NextGaussian(40), false, false, side);
            }
        }
        [Test, Explicit, Category("Experiments"), Timeout(21600000)]
        public void BoastDuel()
        {
            var ctx = Context(); string dir = Dir("duel");
            int matches = int.Parse(Environment.GetEnvironmentVariable("SC_LT_MATCHES") ?? "12", C);
            using (var w = new StreamWriter(Path.Combine(dir, "duel.tsv"), false, Utf8))
            {
                w.WriteLine("level\tzone\tpolicy\tP\tmatches\teligibleDecisions\tstrokes\tboasts\tfellBack\treturned\tnotReturned\thumanFault\tpointsWithStrokeWon\tpointsWithStrokeLost\tseconds");
                foreach (var level in new[] { AiLevel.Medium, AiLevel.Hard })
                    foreach (bool back in new[] { true, false })
                        foreach (var policy in new[] { "control", "front-corner", "ahead1-low", "ahead2-mid" })
                            foreach (float p in policy == "control" ? new[] { 0f } : new[] { .6f, 1f })
                            {
                                var watch = Stopwatch.StartNew();
                                int eligible = 0, strokes = 0, boasts = 0, fell = 0, returned = 0, notReturned = 0, fault = 0, won = 0, lost = 0;
                                for (int i = 0; i < matches; i++)
                                {
                                    long seed = 20261214 + 2 * i;
                                    var human = new ForcedBoast(new RivalStylesBaselineExperiment.NewcomerBot(ctx, 40, seed), ctx, policy, p, back, seed + 7);
                                    using (var sim = new RallySim(ctx, human, RivalAi.For(ctx, level, RivalStyleId.Completo, seed + 1)))
                                    {
                                        var score = new MatchScore(7, 2, i % 2 == 0 ? PlayerId.Human : PlayerId.Rival); int replays = 0;
                                        while (!score.Finished)
                                        {
                                            var o = sim.PlayPoint(score.Server, score.Box); bool counted = false;
                                            for (int k = 0; k < o.Receptions.Count; k++)
                                            {
                                                var r = o.Receptions[k];
                                                if (r.Who != PlayerId.Human || r.Result != ReceptionResult.Contact || r.ContactPoint == default) continue;
                                                bool forced = r.Line == ShotLine.Boast;
                                                if (policy == "control" ? !ForcedBoast.InZone(ctx, r.ContactPoint, back) : !forced) continue;
                                                strokes++; if (forced && !r.BoastFellBack) boasts++; if (r.BoastFellBack) fell++;
                                                if (k + 1 < o.Receptions.Count) { if (o.Receptions[k + 1].Result == ReceptionResult.Contact) returned++; else notReturned++; }
                                                else if (o.Winner == PlayerId.Rival) fault++;
                                                if (!counted) { counted = true; if (o.Winner == PlayerId.Human) won++; else if (o.Winner == PlayerId.Rival) lost++; }
                                            }
                                            if (o.Winner.HasValue) score.PointWon(o.Winner.Value); else if (++replays > 50) break;
                                        }
                                    }
                                    eligible += human.Eligible;
                                }
                                w.WriteLine(string.Join("\t", level, back ? "back" : "mid", policy, F(p), matches, eligible, strokes, boasts, fell, returned, notReturned, fault, won, lost, F(watch.Elapsed.TotalSeconds)));
                                w.Flush();
                            }
            }
        }

        // ---------- F. Replay of the PO's own strokes (read-only input outside the repository) ----------
        // SC_LT_STROKES: a sanitized TSV of the PO's applied human strokes (no identifiers). Each recorded velocity is flown again with P2 and
        // classified; the production path is rebuilt from the recorded contact, aim, power and summed causal vectors, and compared with the record.
        [Test, Explicit, Category("Experiments"), Timeout(3600000)]
        public void ReplayPoStrokes()
        {
            string input = Environment.GetEnvironmentVariable("SC_LT_STROKES");
            if (string.IsNullOrEmpty(input) || !File.Exists(input)) Assert.Ignore("SC_LT_STROKES not set.");
            var ctx = Context(); string dir = Dir("replay");
            var lines = File.ReadAllLines(input); var head = lines[0].Split('\t'); int Col(string name) => Array.IndexOf(head, name);
            using (var w = new StreamWriter(Path.Combine(dir, "replay.tsv"), false, Utf8))
            {
                w.WriteLine("row\tbuild\tkind\tP\taimY\tcz\tpp\tcategory\tcause\tend\tfrontY\tapex\tbackBefore\tbackY\tb1z\tbackAfter\tbackAfterY\trebuiltSolved\trebuiltMatch\trebuiltDv");
                for (int i = 1; i < lines.Length; i++)
                {
                    var c = lines[i].Split('\t'); float G(string name) => float.Parse(c[Col(name)], C);
                    var from = new Vector3(G("cx"), G("cy"), G("cz")); var v = new Vector3(G("vx"), G("vy"), G("vz"));
                    var fl = Fly(ctx, from, v);
                    var vectors = new[] { new CausalVector(G("sumH"), G("sumS"), "recorded") };
                    ShotSolution s; float p = G("P");
                    if (c[Col("kind")] == "boast")
                        s = HumanBoast(ctx, from, new SideAim(c[Col("wall")] == "LeftWall" ? SurfaceId.LeftWall : SurfaceId.RightWall, G("sideZ"), G("sideY")), p, vectors, out _, out _);
                    else s = HumanFront(ctx, from, new Vector2(G("aimX"), G("aimY")), p, vectors, out _);
                    float dv = s.Solved ? (s.Velocity - v).magnitude : float.NaN;
                    w.WriteLine(string.Join("\t", i, c[Col("build")], c[Col("kind")], F(p), F(G("aimY")), F(from.z), F(G("pp")), fl.Category, fl.Cause, fl.End, F(fl.FrontY), F(fl.Apex), fl.BackBefore, F(fl.BackY), F(fl.B1.z),
                        fl.BackAfter, F(fl.BackAfterY), s.Solved, s.Solved && dv < 1e-3f, F(dv)));
                }
            }
        }
    }
}

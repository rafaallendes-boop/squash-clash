using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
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
    // Encargo X3 (14 dic): effect of the production LobGuard on the grid of LobTwoWallDiagnosisExperiment.LobCandidates (contacts in the
    // middle and back of the court, aims of 3 m or more, P 0.1..1, Completo and Definidor, perfect timing). Counts how many lobs end
    // long or out (out, or the back wall before the first bounce) before and after. Explicit, outside regression and AutoQA.
    public sealed class LobGuardEffectExperiment
    {
        private static readonly CultureInfo C = CultureInfo.InvariantCulture;

        private static bool Long(RallyContext ctx, Vector3 from, Vector3 velocity, out bool deep)
        {
            var rules = new PointRules(ctx.Court, ShotIntentSolver.DefaultFootprintRadius); rules.Begin(PlayerId.Human, PlayerId.Rival);
            bool front = false, back = false; int floors = 0; float z1 = float.NaN;
            using (var sim = ctx.Factory.Create(ctx.Physics, ctx.Court))
            {
                sim.Reset(new BallState { Position = from, Velocity = velocity }); var ev = new List<ContactEvent>(4);
                for (int step = 1; step <= ctx.StepHz * 10 && !rules.Closed; step++)
                {
                    ev.Clear(); sim.Step(ev);
                    foreach (var e in ev)
                    {
                        if (rules.Closed) break;
                        if (!e.Persistent && e.Surface == SurfaceId.FrontWall) front = true;
                        if (!e.Persistent && front && floors == 0 && e.Surface == SurfaceId.BackWall) back = true;
                        if (!e.Persistent && e.Surface == SurfaceId.Floor && ++floors == 1) z1 = e.Point.z;
                        rules.OnBallContact(e);
                    }
                    if (!rules.Closed && sim.State.Position.y > ctx.Court.WallHeight) rules.OnOverTop();
                }
            }
            deep = rules.Cause == PointEndCause.DoubleBounce && !back && z1 >= 7f;
            return rules.Cause == PointEndCause.Out || back;
        }

        [Test, Explicit, Category("Experiments"), Timeout(3600000)]
        public void GuardEffect()
        {
            var preset = PresetCodec.LoadDefault(File.ReadAllText(Path.Combine(Application.dataPath, "SquashClash/Runtime/Resources/DefaultPreset.json")));
            Assert.That(preset.Hash, Is.EqualTo("207da8f2c636")); Assert.That(preset.Ordered.Count, Is.EqualTo(132));
            var ctx = new RallyContext(EffectiveConfig.From(preset), new RallyParams(), new AnalyticBallSimulationFactory(UnityEngine.Physics.bounceThreshold));
            var catalog = PlayerCatalog.Parse(File.ReadAllText(Path.Combine(Application.dataPath, "SquashClash/Editor/PlayerSelection/Players.v1.json")));
            var src = ctx.Config.Source; var settings = CausalSettings.From(src); var court = ctx.Court;
            var arms = new List<(string id, FatigueArm arm)> { ("Completo", FatigueArm.None), ("Definidor", FatigueArm.None.WithPlayer(PlayerTraits.For(catalog.Resolve(PlayerCatalog.FinisherId)))) };
            var sb = new StringBuilder("player\tP\tn\tlongBefore\tlongAfter\tdeepBefore\tdeepAfter\tacted\tmaxEvaluations\n");
            int totN = 0, totLongB = 0, totLongA = 0, totDeepB = 0, totDeepA = 0, totActed = 0, maxEv = 0;
            foreach (var a in arms)
                for (int ip = 1; ip <= 10; ip++)
                {
                    float p = ip / 10f; int n = 0, lb = 0, la = 0, db = 0, da = 0, acted = 0, mev = 0;
                    foreach (float cx in new[] { 1.0f, 3.2f, 5.4f })
                        foreach (float cz in new[] { 3.0f, 4.5f, 6.0f, 7.5f, 8.7f })
                            foreach (float cy in new[] { .4f, 1.0f })
                            {
                                var from = new Vector3(cx, cy, cz);
                                float Through(float corner) => cx + (corner - cx) * cz / (cz + court.Length);
                                bool nearRight = cx < court.Width * .5f;
                                foreach (float lx in new[] { Through(nearRight ? .6f : court.Width - .6f), Through(nearRight ? court.Width - .6f : .6f), court.Width * .5f })
                                    for (float ay = 3f; ay <= 4.5f + 1e-4f; ay += .25f)
                                    {
                                        var aim = new Vector2(lx, ay);
                                        var vectors = CausalQuality.ApplyFatigue(new[] { new CausalVector(0, 0, "timing") }, a.arm);
                                        var pace = ShotPace.Requested(p, from, aim, ctx.Physics.BallRadius, src);
                                        var input = CausalQuality.BoundToLegalFront(CausalQuality.Apply(aim, pace.Speed, vectors, settings), aim, court, ctx.Physics.BallRadius);
                                        var s = ShotIntentSolver.Solve(new ShotRequest(from, input.Aim, p), aim, input.Speed, (float)src.Get("shot.vCap"), ShotPaceSettings.From(src), court, ctx.Factory, ctx.Physics, ShotIntentSolver.DefaultFootprintRadius, out _);
                                        if (FrontDeepDrive.Active(p, from, aim, court)) s = FrontDeepDrive.Apply(from, aim, p, s, court, ctx.Factory, ctx.Physics, ShotIntentSolver.DefaultFootprintRadius, out _);
                                        if (!s.Solved) continue;
                                        n++; bool longB = Long(ctx, from, s.Velocity, out bool deepB); if (longB) lb++; if (deepB) db++;
                                        var g = LobGuard.Apply(from, aim, p, s, court, ctx.Factory, ctx.Physics, ShotIntentSolver.DefaultFootprintRadius, ctx.VMin, out var info);
                                        if (info.Acted) acted++; mev = Math.Max(mev, info.Evaluations);
                                        bool longA = Long(ctx, from, g.Velocity, out bool deepA); if (longA) la++; if (deepA) da++;
                                    }
                            }
                    sb.AppendLine(string.Join("\t", a.id, p.ToString(C), n, lb, la, db, da, acted, mev));
                    totN += n; totLongB += lb; totLongA += la; totDeepB += db; totDeepA += da; totActed += acted; maxEv = Math.Max(maxEv, mev);
                }
            sb.AppendLine(string.Join("\t", "ALL", "-", totN, totLongB, totLongA, totDeepB, totDeepA, totActed, maxEv));
            string dir = Path.Combine(Path.GetFullPath(Path.Combine(Application.dataPath, "..")), "Logs/experiments/lob-two-wall/" + (Environment.GetEnvironmentVariable("SC_LT_RUN") ?? "x3"));
            Assert.That(Directory.Exists(dir), Is.False, "Never overwrite evidence: " + dir); Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "guard-effect.tsv"), sb.ToString(), new UTF8Encoding(false));
            Assert.That(maxEv, Is.LessThanOrEqualTo(LobGuard.MaxEvaluations));
        }
    }
}

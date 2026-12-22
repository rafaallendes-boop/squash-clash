using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using SquashClash.Core.Config;
using SquashClash.Core.Rally;
using SquashClash.Core.Shot;
using SquashClash.Core.Simulation;
using UnityEngine;
namespace SquashClash.Experiments.EditMode
{
    // Rival personalities (spec docs/superpowers/specs/2026-12-22-rivales-con-personalidad.md, §5, criteria 12 and 13). Not a regression test.
    // For each boss and mini-boss (spec 2026-12-22-jefes-personalidad, §4.4), at its stage's level and boss noise (CareerStage.Difficulty), the human's point share with and without the persona,
    // for three references, all at sigma 90 ms: the newcomer (RivalStylesBaselineExperiment.NewcomerBot), a bot that follows the stage's advice
    // and one that ignores it. Band fixed BEFORE measuring (DELEGADA a Claude, 22 dic): the persona moves the newcomer's share by at most 8 pp.
    // Criterion 13 is reported, not gated: following the advice instead of ignoring it should pay more against the persona than against the plain
    // boss. Never overwrites evidence; never asserts the band. Review of 22 Dec: the deep shot is High and STRONG (the first version used
    // Medium, which lands short and lost against every boss), and each stage compares following with ignoring, not with the newcomer.
    public sealed class RivalPersonaExperiment
    {
        private static readonly CultureInfo C = CultureInfo.InvariantCulture;
        private static readonly UTF8Encoding Utf8 = new UTF8Encoding(false);
        private static string F(double v) => v.ToString("0.0000", C);
        private const double Band = .08;

        // The rival rebuilt every point with the persona's style for that point; its read of the opponent carries, as in RallyDirector.
        private sealed class PersonaRival : IRallyBrain, IRallyPositioning, IRallyServer
        {
            public RivalAi Inner;
            public int PerceptionSteps => Inner.PerceptionSteps;
            public Vector2 StanceNoise() => Inner.StanceNoise();
            public AiShot Decide(in AiObservation observation, in ReceptionPlan own) => Inner.Decide(observation, own);
            public Vector2 Wait => Inner.Wait;
            public Vector2 Recovery(in AiObservation afterOwnStroke) => Inner.Recovery(afterOwnStroke);
            public ServeType ChooseServe(ServiceBox box) => Inner.ChooseServe(box);
        }

        private enum Plan { Deep, Vary, AlwaysMid, Short }
        // Deep: high and strong, straight or cross (what Santi, Cote and Lucho leave open). Vary: a mix of low, mid, high and drop (Nate's advice).
        // AlwaysMid: strong, long and predictable (what Nate reads). Short: a drop from up the court (contact no more than 1 m behind the T),
        // deep otherwise (Pancho's and Leo's advice, «play short»); dropping from the back half the time lost even against the plain boss.
        // Mini-bosses: Pancho short, Tomi deep, Marcus high and deep, Leo a drop. Ignoring «short» is the same bot never dropping (Deep).
        private static Plan Follow(CareerStage stage)
        {
            switch (RivalPersona.For(stage).Id)
            {
                case RivalPersonaId.Reader: return Plan.Vary;
                case RivalPersonaId.Mover: case RivalPersonaId.Marathoner: return Plan.Short;
                default: return Plan.Deep;
            }
        }
        private static Plan Ignore(CareerStage stage) => Follow(stage) == Plan.Short ? Plan.Deep : Plan.AlwaysMid;
        private static bool IgnoreIsNewcomer(CareerStage stage) => Follow(stage) == Plan.Deep;
        private sealed class PlanBot : IRallyBrain
        {
            private readonly RallyContext context; private readonly RallyRng random; private readonly double sigma; private readonly Plan plan;
            public PlanBot(RallyContext context, double sigma, long seed, Plan plan) { this.context = context; this.sigma = sigma; random = new RallyRng(seed); this.plan = plan; }
            public int PerceptionSteps => 0;
            public Vector2 StanceNoise() => Vector2.zero;
            public AiShot Decide(in AiObservation observation, in ReceptionPlan own)
            {
                if (!own.Reachable || !own.Contact.Exists || own.Contact.TStarStep < 0) return default;
                double delta = random.NextGaussian(sigma);
                var line = random.NextDouble() < .5 ? ShotLine.Straight : ShotLine.Cross; int pick = (int)(random.NextBits() % 7);
                bool shortShot = plan == Plan.Short && own.Contact.PStar.z <= context.T.y + 1;
                var height = plan == Plan.Deep || plan == Plan.Short ? ShotHeight.High : plan == Plan.AlwaysMid ? ShotHeight.Mid : (ShotHeight)(pick % 3);
                bool drop = shortShot || plan == Plan.Vary && pick == 6;
                var options = ShotOptions.Build(context, own.Contact.PStar);
                int Distance(ShotOption o) => drop ? (o.Line == ShotLine.Drop ? 0 : 8) + Math.Abs((int)o.Height - (int)ShotHeight.Mid) + (o.Power == ShotPower.Medium ? 0 : 1)
                    : (o.Line == line ? 0 : o.Line == ShotLine.Drop ? 8 : 1) + 2 * Math.Abs((int)o.Height - (int)height) + (o.Power == ShotPower.Strong ? 0 : 4);
                var order = options.OrderBy(Distance).ToList();
                foreach (var option in order)
                    if (RallyContact.Forecast(context, own.Contact.PStar, option.Aim, option.P).Good) return new AiShot(true, option, option.Aim, option.P, delta, false);
                return new AiShot(true, order[0], order[0].Aim, order[0].P, delta, false);
            }
        }

        private sealed class Cell
        {
            public int Matches, Won, Points, Human, RivalContacts, RivalVolleys, RivalAttack, RivalBoasts, Faults;
            public readonly Dictionary<RivalPersonaMode, int> Modes = new Dictionary<RivalPersonaMode, int>();
            public double Share => Points == 0 ? 0 : Human / (double)Points;
            public const string Header = "matches\thumanMatches\tpoints\thumanPoints\tshare\trivalContacts\trivalVolleys\trivalAttack\trivalBoasts\tsystemFaults\tmodes";
            public string Row => string.Join("\t", new[] { Matches, Won, Points, Human }.Select(x => x.ToString(C))) + "\t" + F(Share) + "\t" +
                string.Join("\t", new[] { RivalContacts, RivalVolleys, RivalAttack, RivalBoasts, Faults }.Select(x => x.ToString(C))) + "\t" +
                string.Join(",", Modes.OrderBy(m => m.Key).Select(m => m.Key + "=" + m.Value.ToString(C)));
        }

        private static Cell Play(RallyContext ctx, CareerStage stage, bool withPersona, string reference, int matches, long seeds)
        {
            var cell = new Cell(); var persona = withPersona ? RivalPersona.For(stage) : null;
            var difficulty = stage.Difficulty(ctx.Params); var baseStyle = RivalStyle.For(ctx.Params, stage.Style);
            for (int i = 0; i < matches; i++)
            {
                IRallyBrain human = reference == "follow" ? new PlanBot(ctx, 90, seeds + 2 * i, Follow(stage))
                    : reference == "ignore" ? new PlanBot(ctx, 90, seeds + 2 * i, Ignore(stage))
                    : (IRallyBrain)new RivalStylesBaselineExperiment.NewcomerBot(ctx, 90, seeds + 2 * i);
                var rival = new PersonaRival(); var runs = new PersonaRuns();
                var score = stage.BestOfThree ? MatchScore.ForFormat(MatchFormat.BestOfThree, i % 2 == 0 ? PlayerId.Human : PlayerId.Rival) : new MatchScore(7, 2, i % 2 == 0 ? PlayerId.Human : PlayerId.Rival);
                double? read = null; int replays = 0, point = 0;
                RivalAi Build()
                {
                    long seed = seeds + 1 + 2 * i + 7919L * point;
                    RivalAi ai;
                    if (persona == null) ai = new RivalAi(ctx, difficulty, stage.Style, seed, stage.Level);
                    else
                    {
                        var s = runs.Situation(score, read ?? ctx.Params.RivalFollowPrior); var mode = persona.Mode(s);
                        cell.Modes[mode] = cell.Modes.TryGetValue(mode, out var n) ? n + 1 : 1;
                        ai = new RivalAi(ctx, difficulty, persona.Apply(baseStyle, s), seed, stage.Level);
                    }
                    if (read.HasValue) ai.OpponentRead = read.Value;
                    return ai;
                }
                // A placeholder until the first point builds the real one (RallySim may read the wait at construction).
                rival.Inner = new RivalAi(ctx, difficulty, stage.Style, seeds, stage.Level);
                using (var sim = new RallySim(ctx, human, rival))
                {
                    while (!score.Finished)
                    {
                        score.BeginNextGame();
                        rival.Inner = Build();
                        var o = sim.PlayPoint(score.Server, score.Box); cell.Faults += o.SystemFaults;
                        foreach (var r in o.Receptions)
                        {
                            if (r.Who != PlayerId.Rival || r.Result != ReceptionResult.Contact) continue;
                            cell.RivalContacts++; if (r.Volley) cell.RivalVolleys++; if (r.Line == ShotLine.Boast) cell.RivalBoasts++;
                            if (r.Line == ShotLine.Drop || r.Line == ShotLine.Boast || r.Height == ShotHeight.Low) cell.RivalAttack++;
                        }
                        read = rival.Inner.OpponentRead; point++;
                        if (o.Winner.HasValue) { score.PointWon(o.Winner.Value); runs.OnPoint(o.Winner); cell.Points++; if (o.Winner == PlayerId.Human) cell.Human++; }
                        else if (++replays > 50) break;
                    }
                }
                cell.Matches++; if (score.Winner == PlayerId.Human) cell.Won++;
            }
            return cell;
        }

        // Ignoring «play deep» is the newcomer's own mix; ignoring «vary» is playing long every time; ignoring «play short» is never dropping.
        private static string[] References(CareerStage stage) => IgnoreIsNewcomer(stage) ? new[] { "newcomer", "follow" } : new[] { "newcomer", "follow", "ignore" };

        [Test, Explicit, Category("Experiments"), Timeout(14400000)]
        public void Measure()
        {
            string root = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            var preset = PresetCodec.LoadDefault(File.ReadAllText(Path.Combine(Application.dataPath, "SquashClash/Runtime/Resources/DefaultPreset.json")));
            Assert.That(preset.Hash, Is.EqualTo("207da8f2c636")); Assert.That(preset.Ordered.Count, Is.EqualTo(132));
            var p = new RallyParams(); Assert.That(p.Hash, Is.EqualTo("188e3c238238"));
            // Pure Core: each cell owns its context, so the cells run side by side and hold the Unity lock for less time. The threshold is read here,
            // on the main thread.
            float bounce = UnityEngine.Physics.bounceThreshold;
            string dir = Path.Combine(root, "Logs/experiments/rival-personas/" + (Environment.GetEnvironmentVariable("SC_RP_RUN") ?? "i3"));
            Assert.That(Directory.Exists(dir), Is.False, "Never overwrite evidence."); Directory.CreateDirectory(dir);
            int matches = int.TryParse(Environment.GetEnvironmentVariable("SC_RP_MATCHES"), out var m) ? m : 200;
            const long seeds = 20261222;
            File.WriteAllText(Path.Combine(dir, "source.tsv"), "defaults\trallyParams\tunity\tmatches\tseeds\n" + preset.Hash + "\t" + p.Hash + "\t" + Application.unityVersion + "\t" + matches + "\t" + seeds + "\n", Utf8);
            using (var cells = new StreamWriter(Path.Combine(dir, "cells.tsv"), false, Utf8))
            using (var verdict = new StreamWriter(Path.Combine(dir, "verdict.tsv"), false, Utf8))
            {
                cells.WriteLine("stage\trival\tpersona\treference\t" + Cell.Header + "\tseconds");
                verdict.WriteLine("stage\trival\tnewcomerOff\tnewcomerOn\tdeltaNewcomer\tband\tfollowOff\tfollowOn\tignoreOff\tignoreOn\tadviceEdgeOff\tadviceEdgeOn\tweakness");
                var stages = CareerLadder.Stages.Where(s => RivalPersona.For(s) != null).ToList();
                var jobs = (from stage in stages from reference in References(stage) from with in new[] { false, true } select (stage, reference, with)).ToArray();
                var done = new Cell[jobs.Length]; var seconds = new double[jobs.Length];
                System.Threading.Tasks.Parallel.For(0, jobs.Length, new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = 4 }, n =>
                {
                    var watch = Stopwatch.StartNew(); var (stage, reference, on) = jobs[n];
                    var ctx = new RallyContext(EffectiveConfig.From(preset), p.Clone(), new AnalyticBallSimulationFactory(bounce));
                    done[n] = Play(ctx, stage, on, reference, matches, seeds); seconds[n] = watch.Elapsed.TotalSeconds;
                });
                double Share(CareerStage stage, string reference, bool on)
                    => done[Array.FindIndex(jobs, x => x.stage == stage && x.with == on && x.reference == (reference == "ignore" && IgnoreIsNewcomer(stage) ? "newcomer" : reference))].Share;
                for (int n = 0; n < jobs.Length; n++)
                    cells.WriteLine(jobs[n].stage.Number + "\t" + jobs[n].stage.Rival + "\t" + (jobs[n].with ? RivalPersona.For(jobs[n].stage).Id.ToString() : "off") + "\t" + jobs[n].reference + "\t" + done[n].Row + "\t" + F(seconds[n]));
                foreach (var stage in stages)
                {
                    double nOff = Share(stage, "newcomer", false), nOn = Share(stage, "newcomer", true);
                    double fOff = Share(stage, "follow", false), fOn = Share(stage, "follow", true), iOff = Share(stage, "ignore", false), iOn = Share(stage, "ignore", true);
                    // Weakness (criterion 13): following the advice instead of ignoring it pays more against the persona than against the plain boss.
                    double adviceEdgeOff = fOff - iOff, adviceEdgeOn = fOn - iOn;
                    verdict.WriteLine(string.Join("\t", stage.Number.ToString(C), stage.Rival, F(nOff), F(nOn), F(nOn - nOff), Math.Abs(nOn - nOff) <= Band ? "inside" : "OUTSIDE",
                        F(fOff), F(fOn), F(iOff), F(iOn), F(adviceEdgeOff), F(adviceEdgeOn), adviceEdgeOn > adviceEdgeOff ? "pays" : "does-not-pay"));
                }
            }
            TestContext.WriteLine("RIVAL_PERSONA_EVIDENCE=" + dir);
        }

        // The Camino curve (spec 2026-12-22-jefes-personalidad, increment 3): the newcomer's share in all sixteen stages, with and without the
        // persona. Report only, the 8 pp band stays; an ordinary stage has no persona, so its two columns are one measurement.
        [Test, Explicit, Category("Experiments"), Timeout(14400000)]
        public void MeasureCurve()
        {
            string root = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            var preset = PresetCodec.LoadDefault(File.ReadAllText(Path.Combine(Application.dataPath, "SquashClash/Runtime/Resources/DefaultPreset.json")));
            Assert.That(preset.Hash, Is.EqualTo("207da8f2c636"));
            var p = new RallyParams(); Assert.That(p.Hash, Is.EqualTo("188e3c238238"));
            float bounce = UnityEngine.Physics.bounceThreshold;
            string dir = Path.Combine(root, "Logs/experiments/rival-personas/" + (Environment.GetEnvironmentVariable("SC_RP_RUN") ?? "i3") + "-curve");
            Assert.That(Directory.Exists(dir), Is.False, "Never overwrite evidence."); Directory.CreateDirectory(dir);
            int matches = int.TryParse(Environment.GetEnvironmentVariable("SC_RP_MATCHES"), out var m) ? m : 400;
            const long seeds = 20261222;
            var jobs = (from stage in CareerLadder.Stages from with in new[] { false, true } where !with || RivalPersona.For(stage) != null select (stage, with)).ToArray();
            var done = new Cell[jobs.Length];
            System.Threading.Tasks.Parallel.For(0, jobs.Length, new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = 4 }, n =>
            {
                var ctx = new RallyContext(EffectiveConfig.From(preset), p.Clone(), new AnalyticBallSimulationFactory(bounce));
                done[n] = Play(ctx, jobs[n].stage, jobs[n].with, "newcomer", matches, seeds);
            });
            using (var curve = new StreamWriter(Path.Combine(dir, "curve.tsv"), false, Utf8))
            {
                curve.WriteLine("stage\trival\tpersona\tmatches\tnewcomerOff\tnewcomerOn\tdelta");
                foreach (var stage in CareerLadder.Stages)
                {
                    var persona = RivalPersona.For(stage);
                    double off = done[Array.FindIndex(jobs, x => x.stage == stage && !x.with)].Share;
                    double on = persona == null ? off : done[Array.FindIndex(jobs, x => x.stage == stage && x.with)].Share;
                    curve.WriteLine(string.Join("\t", stage.Number.ToString(C), stage.Rival, persona == null ? "-" : persona.Id.ToString(), matches.ToString(C), F(off), F(on), F(on - off)));
                }
            }
            TestContext.WriteLine("RIVAL_PERSONA_CURVE=" + dir);
        }
    }
}

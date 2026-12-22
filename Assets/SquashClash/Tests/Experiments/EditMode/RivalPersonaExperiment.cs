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
    // For each chapter boss, at its stage's level and boss noise (CareerStage.Difficulty), the human's point share with and without the persona,
    // for two references: the newcomer (RivalStylesBaselineExperiment.NewcomerBot, sigma 90 ms) and a bot that follows the stage's advice.
    // Band fixed BEFORE measuring (DELEGADA a Claude, 22 dic): the persona moves the newcomer's share by at most 8 pp. Criterion 13 is reported,
    // not gated: the advice bot should gain more against the persona than the newcomer does. Never overwrites evidence; never asserts the band.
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

        // Follows the stage's advice. Deep: high and long, straight or cross (Santi, Cote, Lucho). Vary: any of the 18 front-wall options (Nate).
        private sealed class AdviceBot : IRallyBrain
        {
            private readonly RallyContext context; private readonly RallyRng random; private readonly double sigma; private readonly bool vary;
            public AdviceBot(RallyContext context, double sigma, long seed, bool vary) { this.context = context; this.sigma = sigma; random = new RallyRng(seed); this.vary = vary; }
            public int PerceptionSteps => 0;
            public Vector2 StanceNoise() => Vector2.zero;
            public AiShot Decide(in AiObservation observation, in ReceptionPlan own)
            {
                if (!own.Reachable || !own.Contact.Exists || own.Contact.TStarStep < 0) return default;
                double delta = random.NextGaussian(sigma);
                var options = ShotOptions.Build(context, own.Contact.PStar);
                var order = new List<ShotOption>();
                if (vary) { var pick = (int)(random.NextBits() % (ulong)options.Count); order.Add(options[pick]); }
                else
                {
                    var line = random.NextDouble() < .5 ? ShotLine.Straight : ShotLine.Cross;
                    order.AddRange(options.Where(o => o.Line == line && o.Height == ShotHeight.High && o.Power == ShotPower.Medium));
                }
                order.AddRange(options.Where(o => !order.Contains(o)));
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
            bool vary = RivalPersona.For(stage)?.Id == RivalPersonaId.Reader;
            for (int i = 0; i < matches; i++)
            {
                IRallyBrain human = reference == "advice" ? (IRallyBrain)new AdviceBot(ctx, 90, seeds + 2 * i, vary) : new RivalStylesBaselineExperiment.NewcomerBot(ctx, 90, seeds + 2 * i);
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

        [Test, Explicit, Category("Experiments"), Timeout(14400000)]
        public void Measure()
        {
            string root = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            var preset = PresetCodec.LoadDefault(File.ReadAllText(Path.Combine(Application.dataPath, "SquashClash/Runtime/Resources/DefaultPreset.json")));
            Assert.That(preset.Hash, Is.EqualTo("207da8f2c636")); Assert.That(preset.Ordered.Count, Is.EqualTo(132));
            var p = new RallyParams(); Assert.That(p.Hash, Is.EqualTo("188e3c238238"));
            var ctx = new RallyContext(EffectiveConfig.From(preset), p, new AnalyticBallSimulationFactory(UnityEngine.Physics.bounceThreshold));
            string dir = Path.Combine(root, "Logs/experiments/rival-personas/" + (Environment.GetEnvironmentVariable("SC_RP_RUN") ?? "i1"));
            Assert.That(Directory.Exists(dir), Is.False, "Never overwrite evidence."); Directory.CreateDirectory(dir);
            int matches = int.TryParse(Environment.GetEnvironmentVariable("SC_RP_MATCHES"), out var m) ? m : 200;
            const long seeds = 20261222;
            File.WriteAllText(Path.Combine(dir, "source.tsv"), "defaults\trallyParams\tunity\tmatches\tseeds\n" + preset.Hash + "\t" + p.Hash + "\t" + Application.unityVersion + "\t" + matches + "\t" + seeds + "\n", Utf8);
            using (var cells = new StreamWriter(Path.Combine(dir, "cells.tsv"), false, Utf8))
            using (var verdict = new StreamWriter(Path.Combine(dir, "verdict.tsv"), false, Utf8))
            {
                cells.WriteLine("stage\trival\tpersona\treference\t" + Cell.Header + "\tseconds");
                verdict.WriteLine("stage\trival\tnewcomerOff\tnewcomerOn\tdeltaNewcomer\tband\tadviceOff\tadviceOn\tadviceGain\tnewcomerGain\tweakness");
                foreach (var stage in CareerLadder.Stages.Where(s => RivalPersona.For(s) != null))
                {
                    var result = new Dictionary<string, Cell>();
                    foreach (var reference in new[] { "newcomer", "advice" })
                        foreach (var on in new[] { false, true })
                        {
                            var watch = Stopwatch.StartNew(); var cell = Play(ctx, stage, on, reference, matches, seeds); result[reference + "/" + on] = cell;
                            cells.WriteLine(stage.Number + "\t" + stage.Rival + "\t" + (on ? RivalPersona.For(stage).Id.ToString() : "off") + "\t" + reference + "\t" + cell.Row + "\t" + F(watch.Elapsed.TotalSeconds)); cells.Flush();
                        }
                    double nOff = result["newcomer/False"].Share, nOn = result["newcomer/True"].Share, aOff = result["advice/False"].Share, aOn = result["advice/True"].Share;
                    // Weakness (criterion 13): following the advice pays more against the persona than against the plain boss.
                    double adviceGain = aOn - nOn, newcomerGain = aOff - nOff;
                    verdict.WriteLine(string.Join("\t", stage.Number.ToString(C), stage.Rival, F(nOff), F(nOn), F(nOn - nOff), Math.Abs(nOn - nOff) <= Band ? "inside" : "OUTSIDE",
                        F(aOff), F(aOn), F(adviceGain), F(newcomerGain), adviceGain > newcomerGain ? "pays" : "does-not-pay")); verdict.Flush();
                }
            }
            TestContext.WriteLine("RIVAL_PERSONA_EVIDENCE=" + dir);
        }
    }
}

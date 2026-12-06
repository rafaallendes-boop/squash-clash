using System;
using System.Globalization;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Config;
using SquashClash.Core.Players;
using SquashClash.Core.Rally;
using SquashClash.Core.Simulation;
using UnityEngine;

namespace SquashClash.Experiments.EditMode
{
    public sealed class DevMobilityExperiment
    {
        private static readonly string[] Conditions = { "current", "all-round", "retriever", "finisher" };
        private PlayerCatalog catalog;
        private ParamSet defaults;

        [Test]
        public void MeasurePairedReceptionsAndMatches()
        {
            catalog = PlayerCatalog.Parse(File.ReadAllText(Path.Combine(Application.dataPath,
                "SquashClash/Editor/PlayerSelection/Players.v1.json")));
            defaults = PresetCodec.LoadDefault(Resources.Load<TextAsset>("DefaultPreset").text);
            string dir = Environment.GetEnvironmentVariable("SC_MOBILITY_DIR") ??
                Path.Combine(Application.dataPath, "..", "Logs", "mobility", DateTime.UtcNow.ToString("yyyyMMddTHHmmssfffffffZ"));
            Directory.CreateDirectory(dir);
            using var receptions = NewTable(dir, "receptions.tsv",
                "profile\trequested_m\tstart_x\tstart_z\tcommon_m\tstance_x\tstance_z\tfree_m\tcommon_steps\tarrival_step\tideal_step\tslack_s\treachable\treason");
            using var matches = NewTable(dir, "matches.tsv",
                "profile\tfatigue\tseed\tfirst_server\thuman_score\trival_score\tpoints\thuman_receptions\treachable\tcontacts\tmean_slack_s\tmean_end_energy\tsteps\tfaults\taborted\ttrace_sha256");

            var ctx = Context(false, new AnalyticBallSimulationFactory(Physics.bounceThreshold));
            MeasureReceptions(ctx, receptions);
            int exact = 0;
            int incomplete = 0;
            foreach (bool fatigue in new[] { false, true })
            foreach (int seed in new[] { 20261202, 20261204 })
            {
                string reference = null;
                foreach (string id in Conditions)
                {
                    using var trace = new MobilityTrace();
                    var matchContext = Context(fatigue, trace);
                    using var sim = Create(matchContext, id, seed);
                    trace.Match = sim;
                    var server = seed == 20261202 ? PlayerId.Human : PlayerId.Rival;
                    var match = sim.PlayMatch(server);
                    var points = match.Points;
                    var human = points.SelectMany(p => p.Receptions).Where(r => r.Who == PlayerId.Human).ToArray();
                    string digest = trace.Finish(match);
                    long steps = points.Sum(p => p.Steps);
                    int faults = points.Sum(p => p.SystemFaults);
                    if (match.Aborted || faults != 0 || trace.Samples != steps || steps == 0 || !match.Winner.HasValue) incomplete++;
                    if (id == "current") reference = digest;
                    if (id == "all-round" && reference == digest) exact++;
                    Row(matches, id, fatigue, seed, server, match.Human, match.Rival, points.Count, human.Length,
                        human.Count(r => r.Reachable), human.Count(r => r.Result == ReceptionResult.Contact),
                        human.Length == 0 ? double.NaN : human.Average(r => r.SlackS),
                        points.Average(p => p.HumanFatigue.End), steps, faults, match.Aborted, digest);
                }
            }
            Assert.That(incomplete, Is.Zero, "Incomplete match, system fault, or missing authoritative steps.");
            Assert.That(exact, Is.EqualTo(4), "All paired reference traces must be bit-identical.");
        }

        private RallyContext Context(bool fatigue, IBallSimulationFactory factory) =>
            new RallyContext(EffectiveConfig.From(defaults.With("fatigue.enabled", fatigue ? 1 : 0)), new RallyParams(), factory);

        private RallySim Create(RallyContext ctx, string id, int seed)
        {
            var human = new BotBrain(ctx, 30, seed);
            var rival = new FondoAi(ctx, AiDifficulty.For(ctx.Params, AiLevel.Medium), seed + 1);
            return id == "current" ? new RallySim(ctx, human, rival) :
                RallySim.ForMobilityTrial(ctx, human, rival, catalog.Resolve(id));
        }

        private void MeasureReceptions(RallyContext ctx, StreamWriter table)
        {
            var trajectory = ctx.Predict(ctx.NeutralLaunch(PlayerId.Human));
            var rules = ctx.NewRules();
            rules.Begin(null, PlayerId.Human);
            int delay = ctx.Steps(ctx.Params.ReactionS);
            using var control = Create(ctx, "current", 20261202);
            var anchor = ReceptionPlanner.Plan(ctx, trajectory, rules, control.Human, delay, 1);
            Assert.That(anchor.Reachable && anchor.Contact.Exists, Is.True, "No reference stance.");
            float direction = anchor.Stance.y < ctx.Court.Length / 2 ? 1 : -1;
            foreach (int meters in new[] { 1, 6 })
            {
                var start = ctx.ClampBody(anchor.Stance + Vector2.up * (direction * meters));
                foreach (string id in Conditions)
                {
                    using var sim = Create(ctx, id, 20261202);
                    sim.Human.Teleport(start);
                    int common = sim.Human.StepsToReach(anchor.Stance, delay, out _);
                    var plan = ReceptionPlanner.Plan(ctx, trajectory, rules, sim.Human, delay, 1);
                    Row(table, id, meters, start.x, start.y, Vector2.Distance(start, anchor.Stance),
                        plan.Stance.x, plan.Stance.y, Vector2.Distance(start, plan.Stance), common,
                        plan.ArrivalStep, plan.Contact.TStarStep, plan.SlackS, plan.Reachable, plan.Reason);
                }
            }
        }

        private static StreamWriter NewTable(string dir, string filename, string header)
        {
            var table = new StreamWriter(new FileStream(Path.Combine(dir, filename), FileMode.CreateNew, FileAccess.Write));
            table.WriteLine(header);
            return table;
        }

        private static void Row(StreamWriter table, params object[] fields) =>
            table.WriteLine(string.Join("\t", fields.Select(v => Convert.ToString(v, CultureInfo.InvariantCulture))));
    }
}

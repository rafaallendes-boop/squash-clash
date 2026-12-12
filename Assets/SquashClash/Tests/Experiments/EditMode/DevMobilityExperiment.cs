using System;
using System.Globalization;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Config;
using SquashClash.Core.Court;
using SquashClash.Core.Players;
using SquashClash.Core.Rally;
using SquashClash.Core.Simulation;
using UnityEngine;

namespace SquashClash.Experiments.EditMode
{
    public sealed class DevMobilityExperiment
    {
        private const string Off = "off";
        private const int SeedCount = 8;
        private static readonly AiLevel[] Levels = { AiLevel.Easy, AiLevel.Medium, AiLevel.Hard };
        private static readonly string[] Conditions = {
            Off, PlayerCatalog.ReferenceId, PlayerCatalog.RetrieverId, PlayerCatalog.FinisherId, PlayerCatalog.TacticianId
        };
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
                "profile\tfatigue\tlevel\tseed\tball\tside\tenergy\tstart_x\tstart_z\tcommon_m\tstance_x\tstance_z\tfree_m\tcommon_steps\tarrival_step\tideal_step\tslack_s\treachable\treason");
            using var matches = NewTable(dir, "matches.tsv",
                "profile\tfatigue\tlevel\tseed\tfirst_server\thuman_intention\thuman_score\trival_score\tpoints\thuman_receptions\treachable\tcontacts\tmean_slack_s\tmean_end_energy\tsteps\tfaults\taborted\ttrace_sha256");

            int exact = 0;
            int incomplete = 0;
            foreach (bool fatigue in new[] { false, true })
            foreach (var level in Levels)
            for (int sample = 0; sample < SeedCount; sample++)
            {
                int seed = 20261212 + sample;
                string reference = null;
                var firstServer = sample % 2 == 0 ? PlayerId.Human : PlayerId.Rival;
                var line = (sample / 2) % 2 == 0 ? ShotLine.Drop : ShotLine.Straight;
                var receptionContext = Context(fatigue, new AnalyticBallSimulationFactory(Physics.bounceThreshold));
                MeasureReceptions(receptionContext, receptions, level, seed, sample);
                foreach (string id in Conditions)
                {
                    using var trace = new MobilityTrace();
                    var matchContext = Context(fatigue, trace);
                    using var sim = Create(matchContext, id, level, seed, line);
                    trace.Match = sim;
                    var match = sim.PlayMatch(firstServer);
                    var points = match.Points;
                    var human = points.SelectMany(p => p.Receptions).Where(r => r.Who == PlayerId.Human).ToArray();
                    string digest = trace.Finish(match);
                    long steps = points.Sum(p => p.Steps);
                    int faults = points.Sum(p => p.SystemFaults);
                    if (match.Aborted || faults != 0 || trace.Samples != steps || steps == 0 || !match.Winner.HasValue) incomplete++;
                    if (id == Off) reference = digest;
                    if (id == PlayerCatalog.ReferenceId && reference == digest) exact++;
                    Row(matches, id, fatigue, level, seed, firstServer, line, match.Human, match.Rival, points.Count, human.Length,
                        human.Count(r => r.Reachable), human.Count(r => r.Result == ReceptionResult.Contact),
                        human.Length == 0 ? double.NaN : human.Average(r => r.SlackS),
                        points.Average(p => p.HumanFatigue.End), steps, faults, match.Aborted, digest);
                }
            }
            Assert.That(incomplete, Is.Zero, "Incomplete match, system fault, or missing authoritative steps.");
            Assert.That(exact, Is.EqualTo(2 * Levels.Length * SeedCount), "All paired reference traces must be bit-identical.");
        }

        private RallyContext Context(bool fatigue, IBallSimulationFactory factory) =>
            new RallyContext(EffectiveConfig.From(defaults.With("fatigue.enabled", fatigue ? 1 : 0)), new RallyParams(), factory);

        private RallySim Create(RallyContext ctx, string id, AiLevel level, int seed, ShotLine line = ShotLine.Straight)
        {
            var human = new BotBrain(ctx, 30, seed, line);
            var rival = new FondoAi(ctx, AiDifficulty.For(ctx.Params, level), seed + 1);
            return id == Off ? new RallySim(ctx, human, rival) :
                RallySim.ForMobilityTrial(ctx, human, rival, catalog.Resolve(id));
        }

        private void MeasureReceptions(RallyContext ctx, StreamWriter table, AiLevel level, int seed, int sample)
        {
            var rules = ctx.NewRules();
            rules.Begin(null, PlayerId.Human);
            double energy = ctx.Fatigue.Enabled ? 40 : 100;
            var fatigue = FatigueEffects.For(ctx.Fatigue.Factor(energy), ctx.Fatigue);
            int delay = ctx.Steps(ctx.Params.ReactionS) + fatigue.ExtraSteps;
            using var control = Create(ctx, Off, level, seed);
            control.Human.MovementFactor = fatigue.MovementFactor;
            for (int trial = 0; trial < 2; trial++)
            {
                bool shortBall = (sample + trial) % 2 == 0;
                bool mirror = (sample / 2 + trial) % 2 != 0;
                var ball = shortBall ? ShortBall(ctx) : ctx.NeutralLaunch(PlayerId.Human);
                var near = shortBall ? new Vector2(1.8f, 2.4f) : ctx.WaitPosition(PlayerId.Human);
                if (mirror)
                {
                    ball.Position.x = ctx.Court.Width - ball.Position.x;
                    ball.Velocity.x = -ball.Velocity.x;
                    near.x = ctx.Court.Width - near.x;
                }

                var trajectory = ctx.Predict(ball);
                control.Human.Teleport(near);
                var anchor = ReceptionPlanner.Plan(ctx, trajectory, rules, control.Human, delay, 1);
                Assert.That(anchor.Contact.Exists, Is.True, "No reference stance.");
                float distance = shortBall ? 1 : 6;
                var direction = anchor.Stance.y < ctx.Court.Length * .5f ? Vector2.up : Vector2.down;
                var start = ctx.ClampBody(anchor.Stance + direction * distance);
                foreach (string id in Conditions)
                {
                    using var sim = Create(ctx, id, level, seed);
                    sim.Human.Teleport(start);
                    sim.Human.MovementFactor = fatigue.MovementFactor;
                    int common = sim.Human.StepsToReach(anchor.Stance, delay, out _);
                    var plan = ReceptionPlanner.Plan(ctx, trajectory, rules, sim.Human, delay, 1);
                    Row(table, id, ctx.Fatigue.Enabled, level, seed, shortBall ? "short" : "long", mirror ? "left" : "right",
                        energy, start.x, start.y, Vector2.Distance(start, anchor.Stance), plan.Stance.x, plan.Stance.y,
                        Vector2.Distance(start, plan.Stance), common, plan.ArrivalStep, plan.Contact.TStarStep, plan.SlackS,
                        plan.Reachable, plan.Reason);
                }
            }
        }

        private static BallState ShortBall(RallyContext ctx)
        {
            var from = new Vector3(1.2f, .6f, 2.2f);
            var aim = new Vector3(.8f, .75f, 0);
            var center = Ballistics.CenterForContact(SurfaceId.FrontWall, aim, ctx.Physics.BallRadius);
            return new BallState { Position = from, Velocity = Ballistics.SolveCenterTo(from, center, 5, ctx.Physics.Gravity) };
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

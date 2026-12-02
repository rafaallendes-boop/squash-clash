using System;
using System.Collections.Generic;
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
    public sealed class MobilityIdeaExperiment
    {
        private const string Reference = "current";
        private const string Complete = "all-round";
        private static readonly string[] Profiles = { Reference, Complete, "retriever", "finisher" };
        private static readonly RivalStyleId[] Styles = { RivalStyleId.Fondista, RivalStyleId.Definidor, RivalStyleId.Completo };
        private static readonly int[] Seeds = { 20261206, 20261208, 20261210, 20261212, 20261214, 20261216, 20261218, 20261220 };
        private const string CaptureName = "reference-flights.jsonl";

        [Serializable]
        private sealed class Capture
        {
            public int Seed, Point;
            public bool Fatigue;
            public string Style, PresetHash, RallyHash;
            public MobilityReception Flight;
        }

        [Test, Explicit("Runs the predeclared 192-match DEV matrix.")]
        public void MeasureMatrix()
        {
            var (defaults, catalog) = LoadInputs();
            string dir = OutputDirectory();
            using var matches = NewFile(dir, "matches.tsv",
                "profile\tstyle\tseed\trival_seed\tfatigue\tfirst_server\tpreset_hash\trally_hash\thuman_score\trival_score\tpoints\tsteps\tfaults\taborted\tincomplete_points\tend_energy\ttrace_sha256");
            using var receptions = NewFile(dir, "receptions.tsv",
                "profile\tstyle\tseed\tfatigue\tpoint\tflight\treceiver\tstart_step\tx\tz\tvx\tvz\tenergy\tplan\tarrival_step\tideal_step\tslack_s\treachable\thas_release\trelease_event_s\tdecision\treason\tcontact_step\tcontact_x\tcontact_y\tcontact_z\tpoint_end");
            using var reference = NewFile(dir, CaptureName);
            int completed = 0;

            foreach (var style in Styles)
            foreach (bool fatigue in new[] { false, true })
            for (int i = 0; i < Seeds.Length; i++)
            {
                int seed = Seeds[i];
                var first = i % 2 == 0 ? PlayerId.Human : PlayerId.Rival;
                string referenceSignature = null;
                foreach (string profile in Profiles)
                {
                    using var trace = new MobilityTrace();
                    var context = Context(defaults, fatigue, trace);
                    var rival = RivalAi.For(context, AiLevel.Medium, style, seed + 1);
                    using var sim = CreateMatch(context, catalog, profile, seed, rival);
                    trace.Match = sim;
                    var observed = Observe(sim);
                    var match = sim.PlayMatch(first);
                    string signature = trace.Finish(match);
                    int faults = match.Points.Sum(p => p.SystemFaults);
                    long steps = match.Points.Sum(p => p.Steps);
                    int incomplete = match.Points.Count(p => !p.Winner.HasValue);
                    Write(matches, profile, style, seed, seed + 1, fatigue, first, context.Config.Hash,
                        context.Params.Hash, match.Human, match.Rival, match.Points.Count, steps, faults, match.Aborted,
                        incomplete, match.Points.Select(p => p.HumanFatigue.End).DefaultIfEmpty(double.NaN).Average(), signature);

                    for (int point = 0; point < match.Points.Count; point++)
                    {
                        var result = match.Points[point];
                        if (!observed.TryGetValue(result, out var flights)) continue;
                        foreach (var entry in flights)
                        {
                            bool applied = entry.AppliedStep >= 0;
                            Write(receptions, profile, style, seed, fatigue, point + 1, entry.Flight, PlayerId.Human, entry.StartStep,
                                entry.Body.Position.x, entry.Body.Position.y, entry.Body.Velocity.x, entry.Body.Velocity.y,
                                entry.Energy, entry.PlanReason, entry.ArrivalStep, entry.IdealStep, entry.SlackS, entry.Reachable,
                                entry.HasRelease, entry.HasRelease ? (double?)entry.ReleaseEventAtReal : null,
                                entry.HasRelease ? entry.Decision.ToString() : "NoSwing", entry.DecisionReason,
                                applied ? (long?)entry.AppliedStep : null, applied ? (float?)entry.AppliedPoint.x : null,
                                applied ? (float?)entry.AppliedPoint.y : null, applied ? (float?)entry.AppliedPoint.z : null, result.End);
                            if (profile == Reference)
                                reference.WriteLine(JsonUtility.ToJson(new Capture
                                {
                                    Seed = seed, Point = point + 1, Fatigue = fatigue, Style = style.ToString(),
                                    PresetHash = context.Config.Hash, RallyHash = context.Params.Hash, Flight = entry
                                }));
                        }
                    }

                    matches.Flush();
                    receptions.Flush();
                    reference.Flush();
                    string key = $"{profile}/{style}/{seed}/{fatigue}";
                    Assert.That(!match.Aborted && match.Winner.HasValue && steps > 0 && trace.Samples == steps && faults == 0,
                        Is.True, $"Incomplete match, system fault or missing steps in {key}");
                    int observedContacts = observed.Values.Sum(entries => entries.Count(r => r.AppliedStep >= 0));
                    Assert.That(observedContacts, Is.EqualTo(match.Points.Sum(p => p.Receptions.Count(r =>
                        r.Who == PlayerId.Human && r.Result == ReceptionResult.Contact))), $"Contact ledger mismatch in {key}");
                    if (profile == Reference) referenceSignature = signature;
                    if (profile == Complete) Assert.That(signature, Is.EqualTo(referenceSignature), $"Reference diverged in {key}");
                    completed++;
                }
            }
            Assert.That(completed, Is.EqualTo(192));
        }

        [Test, Explicit("Selects and replays the deep-reception cohorts separately from the match matrix.")]
        public void ReplayDeepReceptions()
        {
            var (defaults, catalog) = LoadInputs();
            string input = Environment.GetEnvironmentVariable("SC_MOBILITY_REFERENCE");
            Assert.That(input, Is.Not.Null.And.Not.Empty, $"Path to the matrix's {CaptureName}.");
            var rows = File.ReadLines(input).Select(line => JsonUtility.FromJson<Capture>(line)).ToLookup(
                row => (row.Style, row.Fatigue, row.Seed));
            string dir = OutputDirectory();
            using var manifest = NewFile(dir, "cases.tsv",
                "cohort\tstyle\tfatigue\tseed\thalf\tpoint\tflight\tfirst_bounce_x\tfirst_bounce_z\tstatus");
            using var frozen = NewFile(dir, "frozen-flights.jsonl");
            using var replay = NewFile(dir, "replays.tsv",
                "cohort\tstyle\tfatigue\tseed\thalf\tprofile\tgesture\tplan\tplaced\tarrival_step\tideal_step\tslack_s\tgesture_source\trelease_step\trelease_fraction\tcontact_step\treturn_cause\tstatus");
            var cases = new List<(string Cohort, string Style, bool Fatigue, int Seed, string Slot, MobilityReception Entry)>();

            void Freeze(string cohort, string style, bool fatigue, int seed, IEnumerable<Capture> entries, RallyContext context)
            {
                var selected = new (Capture Row, Vector3 Bounce)[2];
                foreach (var row in entries.OrderBy(r => r.Point).ThenBy(r => r.Flight.Flight))
                {
                    Assert.That(row.PresetHash, Is.EqualTo(context.Config.Hash));
                    Assert.That(row.RallyHash, Is.EqualTo(context.Params.Hash));
                    int? half = MobilityStudy.ReconstructedDeepHalf(context, row.Flight, out var bounce);
                    if (half.HasValue && selected[half.Value].Row == null) selected[half.Value] = (row, bounce.Value);
                    if (selected[0].Row != null && selected[1].Row != null) break;
                }
                for (int i = 0; i < selected.Length; i++)
                {
                    string side = i == 0 ? "right" : "left";
                    var (row, bounce) = selected[i];
                    Write(manifest, cohort, style, fatigue, seed, side, row?.Point, row?.Flight.Flight,
                        row == null ? (float?)null : bounce.x, row == null ? (float?)null : bounce.z,
                        row == null ? "missing" : "reconstructed");
                    if (row == null) continue;
                    frozen.WriteLine(JsonUtility.ToJson(row));
                    cases.Add((cohort, style, fatigue, seed, side, row.Flight));
                }
            }

            var legacyContext = Context(defaults, false, new AnalyticBallSimulationFactory(Physics.bounceThreshold));
            foreach (int seed in new[] { 20261202, 20261204 })
            {
                var rival = new FondoAi(legacyContext, AiDifficulty.For(legacyContext.Params, AiLevel.Medium), seed + 1);
                using var sim = CreateMatch(legacyContext, catalog, Reference, seed, rival);
                var observed = Observe(sim);
                var match = sim.PlayMatch(seed == 20261202 ? PlayerId.Human : PlayerId.Rival);
                Assert.That(!match.Aborted && match.Winner.HasValue && match.Points.All(p => p.SystemFaults == 0), Is.True);
                var captures = match.Points.SelectMany((point, index) =>
                    observed.TryGetValue(point, out var flights) ? flights.Select(flight => new Capture
                    {
                        Seed = seed, Point = index + 1, Style = "FondoAi",
                        PresetHash = legacyContext.Config.Hash, RallyHash = legacyContext.Params.Hash, Flight = flight
                    }) : Enumerable.Empty<Capture>());
                Freeze("known", "FondoAi", false, seed, captures, legacyContext);
            }

            var neutral = legacyContext.NeutralLaunch(PlayerId.Human);
            var neutralTrajectory = legacyContext.Predict(neutral);
            var neutralRules = legacyContext.NewRules();
            neutralRules.Begin(null, PlayerId.Human);
            var neutralBody = new PlayerBody(PlayerId.Human, legacyContext.WaitPosition(PlayerId.Human), legacyContext.Move);
            int delay = legacyContext.Steps(legacyContext.Params.ReactionS);
            var anchor = ReceptionPlanner.Plan(legacyContext, neutralTrajectory, neutralRules, neutralBody, delay, 1);
            Assert.That(MobilityStudy.Placed(anchor), Is.True);
            float direction = anchor.Stance.y < legacyContext.Court.Length / 2 ? 1 : -1;
            foreach (int distance in new[] { 1, 6 })
            {
                var start = legacyContext.ClampBody(anchor.Stance + Vector2.up * (direction * distance));
                neutralBody.Teleport(start);
                var plan = ReceptionPlanner.Plan(legacyContext, neutralTrajectory, neutralRules, neutralBody, delay, 1);
                var entry = new MobilityReception
                {
                    StartStep = neutral.Step, Position = neutral.Position, Velocity = neutral.Velocity,
                    Body = neutralBody.CaptureMobilityState(), Energy = 100,
                    IdealStep = plan.Contact.Exists ? plan.Contact.TStarStep : -1, IdealPoint = plan.Contact.PStar
                };
                string label = $"neutral-{distance}m";
                Write(manifest, "control", "neutral", false, 0, label, null, null, null, null, "synthetic");
                frozen.WriteLine(JsonUtility.ToJson(new Capture
                {
                    Style = label, PresetHash = legacyContext.Config.Hash, RallyHash = legacyContext.Params.Hash, Flight = entry
                }));
                cases.Add(("control", "neutral", false, 0, label, entry));
            }

            foreach (var style in Styles)
            foreach (bool fatigue in new[] { false, true })
            foreach (int seed in Seeds)
            {
                var context = Context(defaults, fatigue, new AnalyticBallSimulationFactory(Physics.bounceThreshold));
                Freeze("new", style.ToString(), fatigue, seed, rows[(style.ToString(), fatigue, seed)], context);
            }
            manifest.Flush();
            frozen.Flush();

            foreach (var item in cases)
            {
                var context = Context(defaults, item.Fatigue, new AnalyticBallSimulationFactory(Physics.bounceThreshold));
                foreach (var gesture in new[] { MobilityGesture.Common, MobilityGesture.OwnIdeal })
                {
                    MobilityReplayResult control = default;
                    foreach (string profile in Profiles)
                    {
                        var movement = profile == Reference ? context.Move : PlayerTrials.MovementFor(catalog.Resolve(profile), context.Move);
                        var result = MobilityStudy.Replay(context, item.Entry, movement, gesture);
                        var plan = result.Plan;
                        Write(replay, item.Cohort, item.Style, item.Fatigue, item.Seed, item.Slot, profile, gesture, plan.Reason,
                            MobilityStudy.Placed(plan), plan.ArrivalStep, plan.Contact.Exists ? plan.Contact.TStarStep : -1, plan.SlackS,
                            result.GestureSource, result.ReleaseStep, result.ReleaseFraction, result.ContactStep, result.ReturnCause, result.Status);
                        replay.Flush();
                        Assert.That(result.Status, Is.Not.EqualTo("system-fault"), $"Replay failed in {item}");
                        if (profile == Reference)
                        {
                            control = result;
                            if (gesture == MobilityGesture.Common && item.Entry.HasRelease)
                                Assert.That(result.ContactStep ?? -1, Is.EqualTo(item.Entry.AppliedStep), $"Source contact diverged in {item}");
                        }
                        if (profile == Complete)
                        {
                            Assert.That((plan.Reason, plan.ArrivalStep, plan.Contact.TStarStep, plan.SlackS, result.ContactStep, result.ReturnCause, result.Status),
                                Is.EqualTo((control.Plan.Reason, control.Plan.ArrivalStep, control.Plan.Contact.TStarStep,
                                    control.Plan.SlackS, control.ContactStep, control.ReturnCause, control.Status)), $"Reference diverged in {item}");
                        }
                    }
                }
            }
        }

        private static Dictionary<RallyOutcome, List<MobilityReception>> Observe(RallySim sim)
        {
            var observed = new Dictionary<RallyOutcome, List<MobilityReception>>();
            sim.MobilityObserver = (point, flight) =>
            {
                if (!observed.TryGetValue(point, out var flights))
                {
                    flights = new List<MobilityReception>();
                    observed.Add(point, flights);
                }
                flights.Add(flight);
            };
            return observed;
        }

        private static RallySim CreateMatch(RallyContext context, PlayerCatalog catalog, string profile, int seed, IRallyBrain rival)
        {
            var human = new BotBrain(context, 30, seed);
            return profile == Reference ? new RallySim(context, human, rival) :
                RallySim.ForMobilityTrial(context, human, rival, catalog.Resolve(profile));
        }

        private static RallyContext Context(ParamSet defaults, bool fatigue, IBallSimulationFactory factory) =>
            new RallyContext(EffectiveConfig.From(defaults.With("fatigue.enabled", fatigue ? 1 : 0)), new RallyParams(), factory);

        private static (ParamSet Defaults, PlayerCatalog Catalog) LoadInputs() => (
            PresetCodec.LoadDefault(Resources.Load<TextAsset>("DefaultPreset").text),
            PlayerCatalog.Parse(File.ReadAllText(Path.Combine(Application.dataPath, "SquashClash/Editor/PlayerSelection/Players.v1.json"))));

        private static string OutputDirectory()
        {
            string dir = Environment.GetEnvironmentVariable("SC_MOBILITY_IDEA_DIR") ??
                Path.Combine(Application.dataPath, "..", "Logs", "experiments", "mobility-idea-1",
                    DateTime.UtcNow.ToString("yyyyMMddTHHmmssfffffffZ"));
            Directory.CreateDirectory(dir);
            return dir;
        }

        private static StreamWriter NewFile(string dir, string name, string header = null)
        {
            var output = new StreamWriter(new FileStream(Path.Combine(dir, name), FileMode.CreateNew, FileAccess.Write));
            if (header != null) output.WriteLine(header);
            return output;
        }

        private static void Write(StreamWriter output, params object[] fields) =>
            output.WriteLine(string.Join("\t", fields.Select(value => Convert.ToString(value, CultureInfo.InvariantCulture))));
    }
}

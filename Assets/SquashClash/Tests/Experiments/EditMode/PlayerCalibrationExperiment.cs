using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using SquashClash.Core.Config;
using SquashClash.Core.Players;
using SquashClash.Core.Rally;
using SquashClash.Core.Simulation;
using UnityEngine;

namespace SquashClash.Experiments.EditMode
{
    // Player types calibration, phase A (brief 2026-12-14-v). Measurement only: it never touches production code or the catalog.
    // Explicit and outside the regression suites (assembly SquashClash.EditMode.Experiments). Variants come from a JSON file
    // named by SC_V_SPEC; results go to SC_V_OUT (default Logs/experiments/v-calibration/<timestamp>).
    // What it can vary without production changes: the six ratings (through a catalog built in memory), the endurance cost
    // coefficient (FatigueState.CostFactor is public) and extra recovery between points / while quiet, applied after each point
    // through RallySim.SetEnergy. Anything else (effect strength of the fatigue on legs / arm / reaction) is computed, not played.
    public sealed class PlayerCalibrationExperiment
    {
        private static readonly CultureInfo C = CultureInfo.InvariantCulture;
        // Order of the six visible ratings in the spec arrays: Speed, Endurance, Power, Control, Volley, Positioning.
        private static readonly int[] CatalogIndex = { 0, 3, 6, 5, 10, 15 };

        [Serializable] public sealed class ProfileSpec { public string id; public int[] r; }
        [Serializable] public sealed class Variant
        {
            public string name;
            public float endCoef = .6f;      // CostFactor = 1 - endCoef * o  (production .60)
            public bool production;          // true: use the traits the game ships (no overrides); only the experiment load applies
            public float endExp;             // >0: CostFactor = exp(-endExp * o) instead of the linear form
            public float restCoef;           // between-point recovery x (1 + restCoef * o)
            public float load = 1f;          // experiment-only multiplier on every human energy cost, to match the real iPhone telemetry
            public float quietCoef;          // quiet recovery x (1 + quietCoef * o), applied after the point
            public ProfileSpec[] profiles;   // missing ids keep the production ratings
        }
        [Serializable] public sealed class Spec
        {
            public int matches = 60;
            public int fixedPoints;          // >0: play exactly this many points (a new game starts when one ends; energy carries over)
            public string[] brains = { "mix" };
            public string[] ids = { "all-round", "retriever", "finisher", "tactician" };
            public Variant[] variants;
        }

        private sealed class Mixer : IRallyBrain
        {
            private readonly IRallyBrain[] inner; private readonly double[] cumulative; private readonly RallyRng rng;
            private readonly double miss;
            public Mixer(IRallyBrain[] inner, double[] weights, long seed, double miss = 0)
            {
                this.inner = inner; this.miss = miss; rng = new RallyRng(seed); cumulative = new double[weights.Length]; double s = 0;
                for (int i = 0; i < weights.Length; i++) cumulative[i] = s += weights[i];
                for (int i = 0; i < weights.Length; i++) cumulative[i] /= s;
            }
            public int PerceptionSteps => 0;
            public Vector2 StanceNoise() => Vector2.zero;
            public AiShot Decide(in AiObservation o, in ReceptionPlan own)
            {
                if (miss > 0 && (rng.NextBits() >> 11) * (1.0 / (1UL << 53)) < miss) return default; // a casual player lets some balls go
                double u = (rng.NextBits() >> 11) * (1.0 / (1UL << 53)); int k = 0;
                while (k < cumulative.Length - 1 && u > cumulative[k]) k++;
                return inner[k].Decide(o, own);
            }
        }

        private sealed class Acc
        {
            public int Matches, MatchWins, Points, PointWins, Shots, PointsEndAmber, PointsEndRed, PointsMinAmber, PointsMinRed;
            public double EndSum, MinSum, GlobalMin = 100, MinOfMatchSum, MetersSum, MoveCost, StrongCost, VolleyCost;
            public int HumanRecv, RecvAmber, RecvRed, Contacts, ContactSpeedN, VolleyContacts, VolleyOffers, Failed, ErrLost, LostPoints;
            public double FrSum, FsSum, SpeedSum, StrongShare;
            public int StrongContacts, SpeedContactsStrong;
            public readonly List<double> EndByIndex = new List<double>(); public readonly List<int> EndByIndexN = new List<int>();
            public readonly List<double> AllEnds = new List<double>();
            public double SecondsSum;
        }

        [Test, Explicit, Category("Experiments"), Timeout(7200000)]
        public void MeasureProfiles()
        {
            string specPath = Environment.GetEnvironmentVariable("SC_V_SPEC");
            Assert.That(specPath, Is.Not.Null.And.Not.Empty, "SC_V_SPEC");
            var spec = JsonUtility.FromJson<Spec>(File.ReadAllText(specPath));
            string root = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string outDir = Environment.GetEnvironmentVariable("SC_V_OUT") ?? Path.Combine(root, "Logs/experiments/v-calibration", DateTime.UtcNow.ToString("yyyyMMddTHHmmssZ"));
            Directory.CreateDirectory(outDir);
            string productionJson = File.ReadAllText(Path.Combine(Application.dataPath, "SquashClash/Editor/PlayerSelection/Players.v1.json"));
            var defaults = PresetCodec.LoadDefault(Resources.Load<TextAsset>("DefaultPreset").text);
            var ctx = new RallyContext(EffectiveConfig.From(defaults), new RallyParams(), new AnalyticBallSimulationFactory(Physics.bounceThreshold));
            Assert.That(defaults.Hash, Is.EqualTo("207da8f2c636"), "defaults hash");
            File.WriteAllText(Path.Combine(outDir, "spec.json"), File.ReadAllText(specPath));
            var fs = ctx.Fatigue;
            using var summary = new StreamWriter(Path.Combine(outDir, "summary.tsv"));
            using var curve = new StreamWriter(Path.Combine(outDir, "curve.tsv"));
            summary.WriteLine(string.Join("\t", "variant", "brain", "profile", "matches", "matchWin%", "pointWin%", "pts/match", "shots/pt",
                "minEnergyGlobal", "meanMinPerMatch", "meanEndEnergy", "ptsEnd<70%", "ptsEnd<25%", "ptsMin<70%", "ptsMin<25%",
                "recvAmber%", "recvRed%", "meanFr", "meanFs", "legsSlow%", "reactMs", "armLoss%", "metersPt", "moveCost", "strongCost", "volleyCost",
                "volleyContacts/match", "volleyOffers/match", "contactSpeed", "strongShare%", "humanErrLost%", "failedRecv%", "end@5", "end@10", "end@15"));
            curve.WriteLine("variant\tbrain\tprofile\tpointIndex\tmeanEnd\tn");

            foreach (var variant in spec.variants)
            {
                var catalog = PlayerCatalog.Parse(BuildJson(productionJson, variant));
                foreach (string brainName in spec.brains)
                foreach (string id in spec.ids)
                {
                    var profile = catalog.Resolve(id); var traits = PlayerTraits.For(profile);
                    double o(PlayerAttribute a) => (profile.Rating(a) - 50) / 50.0;
                    var acc = new Acc();
                    for (int m = 0; m < spec.matches; m++)
                    {
                        int seed = 20261214 + 2 * m;
                        var human = MakeBrain(ctx, brainName, seed);
                        var style = (RivalStyleId)(m % 3);
                        var rival = RivalAi.For(ctx, AiLevel.Medium, style, seed + 1);
                        using var sim = RallySim.ForPlayer(ctx, human, rival, profile);
                        double cf() => variant.load * (traits.IsNeutral ? 1 : variant.production ? traits.EnduranceCostFactor : variant.endExp > 0 ? Math.Exp(-variant.endExp * o(PlayerAttribute.Endurance)) : 1 - variant.endCoef * o(PlayerAttribute.Endurance));
                        if (traits.IsNeutral ? variant.load != 1 : true) sim.HumanEnergy.CostFactor = cf();
                        var score = new MatchScore((int)ctx.Params.MatchTarget, (int)ctx.Params.MatchMargin, m % 2 == 0 ? PlayerId.Human : PlayerId.Rival);
                        int index = 0, replays = 0; double minMatch = 100;
                        while (spec.fixedPoints > 0 ? index < spec.fixedPoints : !score.Finished)
                        {
                            if (score.Finished) score = new MatchScore((int)ctx.Params.MatchTarget, (int)ctx.Params.MatchMargin, score.Server);
                            var p = sim.PlayPoint(score.Server, score.Box);
                            Record(acc, p, fs, index, ref minMatch);
                            if (p.Winner.HasValue) { score.PointWon(p.Winner.Value); }
                            else if (++replays > 50) break;
                            // Trait-driven extra recovery, applied after the point (the point's own recovery already ran in ClosePoint).
                            if (!traits.IsNeutral && (variant.restCoef != 0 || variant.quietCoef != 0))
                            {
                                double extra = variant.restCoef * o(PlayerAttribute.Endurance) * fs.RecoverBetween * (100 - p.HumanFatigue.End)
                                             + variant.quietCoef * o(PlayerAttribute.Endurance) * p.HumanFatigue.QuietRecovered;
                                double e = Math.Max(0, Math.Min(100, sim.HumanEnergy.Energy + extra));
                                sim.SetEnergy(e, sim.RivalEnergy.Energy);
                                sim.HumanEnergy.CostFactor = cf();
                            }
                            index++;
                        }
                        acc.Matches++; if (score.Winner == PlayerId.Human) acc.MatchWins++; acc.MinOfMatchSum += minMatch;
                    }
                    WriteSummary(summary, curve, variant.name, brainName, id, acc, fs);
                    summary.Flush(); curve.Flush();
                    TestContext.WriteLine("V " + variant.name + " " + brainName + " " + id + " done");
                }
            }
        }

        internal static IRallyBrain MakeBrain(RallyContext ctx, string name, long seed)
        {
            if (name == "med") return new BotBrain(ctx, 30, seed);
            if (name.StartsWith("hum", StringComparison.Ordinal))
            {
                // "hum<sigmaMs>": a casual human. Same intention mix as "mix", but a wide release (sigma) so it mistimes, like the
                // real iPhone data (about 4 shots per point, about 40 % of the points won against Medium).
                var parts = name.Substring(3).Split('q'); double sigma = double.Parse(parts[0], C);
                double miss = parts.Length > 1 ? double.Parse(parts[1], C) : 0;
                var casual = new IRallyBrain[]
                {
                    new BotBrain(ctx, sigma, seed + 11, ShotLine.Straight, ShotHeight.Mid, ShotPower.Medium, true),
                    new BotBrain(ctx, sigma, seed + 12, ShotLine.Straight, ShotHeight.Mid, ShotPower.Strong, true),
                    new BotBrain(ctx, sigma, seed + 13, ShotLine.Cross, ShotHeight.Mid, ShotPower.Medium, false),
                    new BotBrain(ctx, sigma, seed + 14, ShotLine.Drop, ShotHeight.Low, ShotPower.Medium, false),
                    new BotBrain(ctx, sigma, seed + 15, ShotLine.Straight, ShotHeight.High, ShotPower.Medium, false),
                    new BotBrain(ctx, sigma, seed + 16, ShotLine.Cross, ShotHeight.Low, ShotPower.Strong, false),
                };
                return new Mixer(casual, new[] { .25, .25, .15, .10, .10, .15 }, seed + 99, miss);
            }
            // "mix": a varied human that sometimes hits hard, drops, lobs, crosses and takes volleys (see the report for representativeness).
            var bots = new IRallyBrain[]
            {
                new BotBrain(ctx, 30, seed + 11, ShotLine.Straight, ShotHeight.Mid, ShotPower.Medium, false),
                new BotBrain(ctx, 30, seed + 12, ShotLine.Straight, ShotHeight.Mid, ShotPower.Strong, true),
                new BotBrain(ctx, 30, seed + 13, ShotLine.Cross, ShotHeight.Mid, ShotPower.Medium, true),
                new BotBrain(ctx, 30, seed + 14, ShotLine.Drop, ShotHeight.Low, ShotPower.Medium, false),
                new BotBrain(ctx, 30, seed + 15, ShotLine.Straight, ShotHeight.High, ShotPower.Medium, false),
                new BotBrain(ctx, 30, seed + 16, ShotLine.Cross, ShotHeight.Low, ShotPower.Strong, false),
            };
            return new Mixer(bots, new[] { .25, .20, .15, .10, .15, .15 }, seed + 99);
        }

        private static string BuildJson(string production, Variant v)
        {
            if (v.profiles == null || v.profiles.Length == 0) return production;
            var data = JsonUtility.FromJson<Catalog>(production);
            foreach (var p in v.profiles)
            {
                var entry = data.players.First(e => e.id == p.id);
                for (int i = 0; i < 6; i++) entry.ratings[CatalogIndex[i]] = p.r[i];
            }
            return JsonUtility.ToJson(data);
        }
        [Serializable] private sealed class CatalogEntry { public string id, name, identity, strength, weakness; public int[] ratings; }
        [Serializable] private sealed class Catalog { public int version; public string[] axes; public CatalogEntry[] players; }

        private static void Record(Acc a, RallyOutcome p, FatigueSettings fs, int index, ref double minMatch)
        {
            var f = p.HumanFatigue; a.Points++; a.Shots += p.Shots;
            if (p.Winner == PlayerId.Human) a.PointWins++; else if (p.Winner == PlayerId.Rival) { a.LostPoints++; if (p.Striker == PlayerId.Human) a.ErrLost++; }
            a.EndSum += f.End; a.MinSum += f.Minimum; a.GlobalMin = Math.Min(a.GlobalMin, f.Minimum); minMatch = Math.Min(minMatch, f.Minimum);
            if (f.End < fs.Onset) a.PointsEndAmber++; if (f.End < FatigueSettings.RedBelow) a.PointsEndRed++;
            if (f.Minimum < fs.Onset) a.PointsMinAmber++; if (f.Minimum < FatigueSettings.RedBelow) a.PointsMinRed++;
            a.MetersSum += f.Meters; a.MoveCost += f.MovementCost; a.StrongCost += f.StrongCost; a.VolleyCost += f.VolleyCost;
            while (a.EndByIndex.Count <= index) { a.EndByIndex.Add(0); a.EndByIndexN.Add(0); }
            a.EndByIndex[index] += f.End; a.EndByIndexN[index]++; a.AllEnds.Add(f.End);
            foreach (var r in p.Receptions)
            {
                if (r.Who != PlayerId.Human) continue;
                a.HumanRecv++; a.FrSum += r.FatigueReception; a.FsSum += r.FatigueStriker;
                if (r.FatigueReception > 0) a.RecvAmber++;
                if (fs.Onset * (1 - r.FatigueReception) < FatigueSettings.RedBelow) a.RecvRed++;
                if (r.VolleyOffered) a.VolleyOffers++;
                if (r.Result == ReceptionResult.Contact)
                {
                    a.Contacts++; a.SpeedSum += r.Input.Speed; if (r.Volley) a.VolleyContacts++;
                    if (r.Power == ShotPower.Strong) a.StrongContacts++;
                }
                else a.Failed++;
            }
        }

        private static void WriteSummary(StreamWriter w, StreamWriter curve, string variant, string brain, string id, Acc a, FatigueSettings fs)
        {
            double pc(double n, double d) => d == 0 ? 0 : 100.0 * n / d;
            double div(double n, double d) => d == 0 ? 0 : n / d;
            double at(int i) => i < a.EndByIndex.Count && a.EndByIndexN[i] > 0 ? a.EndByIndex[i] / a.EndByIndexN[i] : double.NaN;
            double meanFr = div(a.FrSum, a.HumanRecv);
            string F(double v) => v.ToString("0.##", C);
            w.WriteLine(string.Join("\t", variant, brain, id, a.Matches, F(pc(a.MatchWins, a.Matches)), F(pc(a.PointWins, a.Points)), F(div(a.Points, a.Matches)), F(div(a.Shots, a.Points)),
                F(a.GlobalMin), F(div(a.MinOfMatchSum, a.Matches)), F(div(a.EndSum, a.Points)), F(pc(a.PointsEndAmber, a.Points)), F(pc(a.PointsEndRed, a.Points)),
                F(pc(a.PointsMinAmber, a.Points)), F(pc(a.PointsMinRed, a.Points)), F(pc(a.RecvAmber, a.HumanRecv)), F(pc(a.RecvRed, a.HumanRecv)), F(meanFr), F(div(a.FsSum, a.HumanRecv)),
                F(100 * fs.LegsMax * meanFr), F(fs.ReactionMaxMs * meanFr), F(100 * fs.ArmSpeedMax * div(a.FsSum, a.HumanRecv)),
                F(div(a.MetersSum, a.Points)), F(div(a.MoveCost, a.Points)), F(div(a.StrongCost, a.Points)), F(div(a.VolleyCost, a.Points)),
                F(div(a.VolleyContacts, a.Matches)), F(div(a.VolleyOffers, a.Matches)), F(div(a.SpeedSum, a.Contacts)), F(pc(a.StrongContacts, a.Contacts)),
                F(pc(a.ErrLost, a.LostPoints)), F(pc(a.Failed, a.HumanRecv)), F(at(4)), F(at(9)), F(at(14))));
            for (int i = 0; i < a.EndByIndex.Count; i++) curve.WriteLine(string.Join("\t", variant, brain, id, i, F(at(i)), a.EndByIndexN[i]));
        }
    }
}

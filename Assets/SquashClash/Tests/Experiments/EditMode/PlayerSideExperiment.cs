using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Config;
using SquashClash.Core.Players;
using SquashClash.Core.Rally;
using SquashClash.Core.Shot;
using SquashClash.Core.Simulation;
using UnityEngine;

namespace SquashClash.Experiments.EditMode
{
    // Player types 2 (brief 2026-12-14-y3), phase 1. Measurement only: no production code or catalog changes.
    // Question 1: how often does the human strike on each side (drive / backhand as BodyFrame.SideFor classifies it) and how large
    //   are the stretch / jam errors on each side? Production gives the same effect to both sides, so this is the baseline a side effect
    //   would act on.
    // Question 2: what would a side effect change? The prototype is applied post hoc to the logged causal vectors of every human
    //   contact: stretch and jam scale by (CF - sideControl * o) / CF (CF = the profile's production control factor) and the speed
    //   fraction gains sidePower * o, where o = (rating of that side - 50) / 50. Nothing is replayed: the prototype does not change the
    //   rally, it prices the effect on the same strokes.
    // Question 3: balance of the ratings (Fondista / Estratega): the rally itself is played with the shipped traits.
    // Explicit and outside the regression suites. Variants come from a JSON file named by SC_Y_SPEC; results go to SC_Y_OUT.
    public sealed class PlayerSideExperiment
    {
        private static readonly CultureInfo C = CultureInfo.InvariantCulture;
        // Spec order of the six visible ratings: Speed, Endurance, Power, Control, Volley, Positioning.
        private static readonly int[] CatalogIndex = { 0, 3, 6, 5, 10, 15 };
        private const int ForehandIndex = 7, BackhandIndex = 8;

        [Serializable] public sealed class ProfileSpec { public string id; public int[] r; public int f = -1, b = -1; }
        [Serializable] public sealed class SideSet { public string name; public float power, control, wDrive = 1f, wBack = 1f; }
        [Serializable] public sealed class Variant { public string name; public ProfileSpec[] profiles; }
        [Serializable] public sealed class Spec
        {
            public int matches = 60;
            public int fixedPoints;
            public float load = 1f;
            public string[] brains = { "hum30q0.2" };
            public string[] ids = { "all-round", "retriever", "finisher", "tactician" };
            public SideSet[] sides;
            public Variant[] variants;
        }

        // Records the side of the planned contact at every decision of the wrapped brain, in order.
        private sealed class Recorder : IRallyBrain
        {
            private readonly IRallyBrain inner;
            public readonly List<(bool exists, StrokeSide side)> Calls = new List<(bool, StrokeSide)>();
            public Recorder(IRallyBrain inner) { this.inner = inner; }
            public int PerceptionSteps => inner.PerceptionSteps;
            public Vector2 StanceNoise() => inner.StanceNoise();
            public AiShot Decide(in AiObservation o, in ReceptionPlan own)
            {
                Calls.Add((own.Contact.Exists, own.Contact.Side));
                return inner.Decide(o, own);
            }
        }

        private sealed class SideAcc
        {
            public int N, WithError;
            public double ErrSum, SpeedSum, ProtoErrSum, ProtoSpeedSum, TimingErrSum, TimingSpeedSum, AllErrSum, AllErrBSum;
        }
        private sealed class Acc
        {
            public int Matches, MatchWins, Points, PointWins, Shots, Mismatch, Reception, Skipped;
            public double EndSum, MinOfMatchSum;
            public int PointsEndUnder70;
            public readonly SideAcc[] Base = { new SideAcc(), new SideAcc() };             // 0 drive, 1 backhand; production only
            public SideAcc[][] Proto;                                                       // [setIndex][side]
        }

        [Test, Explicit, Category("Experiments"), Timeout(7200000)]
        public void MeasureSides()
        {
            string specPath = Environment.GetEnvironmentVariable("SC_Y_SPEC");
            Assert.That(specPath, Is.Not.Null.And.Not.Empty, "SC_Y_SPEC");
            var spec = JsonUtility.FromJson<Spec>(File.ReadAllText(specPath));
            string root = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string outDir = Environment.GetEnvironmentVariable("SC_Y_OUT") ?? Path.Combine(root, "Logs/experiments/y3-sides", DateTime.UtcNow.ToString("yyyyMMddTHHmmssZ"));
            Directory.CreateDirectory(outDir);
            File.WriteAllText(Path.Combine(outDir, "spec.json"), File.ReadAllText(specPath));
            string productionJson = File.ReadAllText(Path.Combine(Application.dataPath, "SquashClash/Editor/PlayerSelection/Players.v1.json"));
            var defaults = PresetCodec.LoadDefault(Resources.Load<TextAsset>("DefaultPreset").text);
            Assert.That(defaults.Hash, Is.EqualTo("207da8f2c636"), "defaults hash");
            var ctx = new RallyContext(EffectiveConfig.From(defaults), new RallyParams(), new AnalyticBallSimulationFactory(Physics.bounceThreshold));
            var fs = ctx.Fatigue;
            var sets = spec.sides ?? new SideSet[0];
            using var sideOut = new StreamWriter(Path.Combine(outDir, "sides.tsv"));
            using var rallyOut = new StreamWriter(Path.Combine(outDir, "rally.tsv"));
            sideOut.WriteLine(string.Join("\t", "variant", "brain", "profile", "F", "B", "model", "side", "strokes", "share%", "withStretchJam%",
                "posErrCm(prod)", "speed%(prod)", "posErrCm(proto)", "speed%(proto)", "timingErrCm(prod)", "timingSpeed%(prod)", "allErrCm(prod)", "allErrCm(optB)"));
            rallyOut.WriteLine(string.Join("\t", "variant", "brain", "profile", "matches", "matchWin%", "pointWin%", "pts/match", "shots/pt", "meanEnd", "ptsEnd<70%", "meanMinPerMatch", "recvCount", "mismatchPts"));

            foreach (var variant in spec.variants)
            {
                var catalog = PlayerCatalog.Parse(BuildJson(productionJson, variant));
                foreach (string brainName in spec.brains)
                foreach (string id in spec.ids)
                {
                    var profile = catalog.Resolve(id); var traits = PlayerTraits.For(profile);
                    var acc = new Acc { Proto = sets.Select(_ => new[] { new SideAcc(), new SideAcc() }).ToArray() };
                    double oC = (profile.Rating(PlayerAttribute.Control) - 50) / 50.0;
                    double cf = 1 - PlayerTraits.ControlCoefficient * oC;       // production control factor (the traits struct hides it only when neutral)
                    double oF = (profile.Rating(PlayerAttribute.Forehand) - 50) / 50.0, oB = (profile.Rating(PlayerAttribute.Backhand) - 50) / 50.0;
                    for (int m = 0; m < spec.matches; m++)
                    {
                        int seed = 20261214 + 2 * m;
                        var recorder = new Recorder(PlayerCalibrationExperiment.MakeBrain(ctx, brainName, seed));
                        var style = (RivalStyleId)(m % 3);
                        var rival = RivalAi.For(ctx, AiLevel.Medium, style, seed + 1);
                        using var sim = RallySim.ForPlayer(ctx, recorder, rival, profile);
                        if (traits.IsNeutral ? spec.load != 1 : true) sim.HumanEnergy.CostFactor = spec.load * (traits.IsNeutral ? 1 : traits.EnduranceCostFactor);
                        var score = new MatchScore((int)ctx.Params.MatchTarget, (int)ctx.Params.MatchMargin, m % 2 == 0 ? PlayerId.Human : PlayerId.Rival);
                        int index = 0, replays = 0; double minMatch = 100;
                        while (spec.fixedPoints > 0 ? index < spec.fixedPoints : !score.Finished)
                        {
                            if (score.Finished) score = new MatchScore((int)ctx.Params.MatchTarget, (int)ctx.Params.MatchMargin, score.Server);
                            recorder.Calls.Clear();
                            var p = sim.PlayPoint(score.Server, score.Box);
                            acc.Points++; acc.Shots += p.Shots;
                            if (p.Winner == PlayerId.Human) acc.PointWins++;
                            acc.EndSum += p.HumanFatigue.End; minMatch = Math.Min(minMatch, p.HumanFatigue.Minimum);
                            if (p.HumanFatigue.End < 70) acc.PointsEndUnder70++;
                            var humanLogs = p.Receptions.Where(r => r.Who == PlayerId.Human).ToList();
                            if (humanLogs.Count != recorder.Calls.Count) acc.Mismatch++;
                            else
                            {
                                acc.Reception += humanLogs.Count;
                                for (int k = 0; k < humanLogs.Count; k++) Account(acc, humanLogs[k], recorder.Calls[k], sets, cf, oF, oB);
                            }
                            if (p.Winner.HasValue) score.PointWon(p.Winner.Value);
                            else if (++replays > 50) break;
                            index++;
                        }
                        acc.Matches++; if (score.Winner == PlayerId.Human) acc.MatchWins++; acc.MinOfMatchSum += minMatch;
                    }
                    Write(sideOut, rallyOut, variant.name, brainName, id, profile, acc, sets);
                    sideOut.Flush(); rallyOut.Flush();
                    TestContext.WriteLine("Y " + variant.name + " " + brainName + " " + id + " done");
                }
            }
        }

        private static void Account(Acc acc, ReceptionLog log, (bool exists, StrokeSide side) call, SideSet[] sets, double cf, double oF, double oB)
        {
            if (log.Result != ReceptionResult.Contact || !call.exists || log.Vectors == null) return;
            int s = call.side == StrokeSide.Drive ? 0 : 1;
            double oSide = s == 0 ? oF : oB;
            double posErr = 0, speed = 0, posSpeed = 0, timErr = 0, timSpeed = 0;
            foreach (var v in log.Vectors)
            {
                speed += v.DeltaSpeedFraction;
                if (v.Cause == "timing") { timErr += v.DeltaHeight; timSpeed += v.DeltaSpeedFraction; }
                if (v.Cause == "stretch" || v.Cause == "jam") { posErr += v.DeltaHeight; posSpeed += v.DeltaSpeedFraction; }
            }
            Add(acc.Base[s], posErr, speed, posErr, speed);
            acc.Base[s].TimingErrSum += timErr; acc.Base[s].TimingSpeedSum += timSpeed;
            // Option B: the control factor also scales the timing vector (production scales only stretch and jam).
            acc.Base[s].AllErrSum += timErr + posErr; acc.Base[s].AllErrBSum += timErr * cf + posErr;
            for (int i = 0; i < sets.Length; i++)
            {
                // Position vectors scale by (CF - c * o) / CF; the added power fraction is a plain extra vector.
                double w = s == 0 ? sets[i].wDrive : sets[i].wBack;
                double r = (cf - sets[i].control * w * oSide) / cf;
                r = Math.Max(0.2 / cf, r);          // floor: the control factor never drops below 0.2
                double protoErr = posErr * r, protoSpeed = speed + posSpeed * (r - 1) + sets[i].power * w * oSide;
                Add(acc.Proto[i][s], posErr, speed, protoErr, protoSpeed);
                double cfTotal = Math.Max(0.2, cf - sets[i].control * w * oSide);
                acc.Proto[i][s].AllErrSum += timErr + posErr; acc.Proto[i][s].AllErrBSum += timErr * cfTotal + posErr * cfTotal / cf;
            }
        }

        private static void Add(SideAcc a, double baseErr, double baseSpeed, double protoErr, double protoSpeed)
        {
            a.N++; if (baseErr > 0) a.WithError++;
            a.ErrSum += baseErr; a.SpeedSum += baseSpeed; a.ProtoErrSum += protoErr; a.ProtoSpeedSum += protoSpeed;
        }

        private static void Write(StreamWriter sides, StreamWriter rally, string variant, string brain, string id, PlayerProfile profile, Acc a, SideSet[] sets)
        {
            string F(double v) => v.ToString("0.##", C);
            double div(double n, double d) => d == 0 ? 0 : n / d;
            int total = a.Base[0].N + a.Base[1].N;
            string f = profile.Rating(PlayerAttribute.Forehand).ToString(C), b = profile.Rating(PlayerAttribute.Backhand).ToString(C);
            string[] names = { "drive", "backhand" };
            for (int s = 0; s < 2; s++)
            {
                var x = a.Base[s];
                sides.WriteLine(string.Join("\t", variant, brain, id, f, b, "production", names[s], x.N, F(100 * div(x.N, total)), F(100 * div(x.WithError, x.N)),
                    F(100 * div(x.ErrSum, x.N)), F(100 * div(x.SpeedSum, x.N)), F(100 * div(x.ErrSum, x.N)), F(100 * div(x.SpeedSum, x.N)), F(100 * div(x.TimingErrSum, x.N)), F(100 * div(x.TimingSpeedSum, x.N)), F(100 * div(x.AllErrSum, x.N)), F(100 * div(x.AllErrBSum, x.N))));
            }
            for (int i = 0; i < sets.Length; i++)
                for (int s = 0; s < 2; s++)
                {
                    var x = a.Proto[i][s];
                    sides.WriteLine(string.Join("\t", variant, brain, id, f, b, sets[i].name, names[s], x.N, F(100 * div(x.N, total)), F(100 * div(x.WithError, x.N)),
                        F(100 * div(x.ErrSum, x.N)), F(100 * div(x.SpeedSum, x.N)), F(100 * div(x.ProtoErrSum, x.N)), F(100 * div(x.ProtoSpeedSum, x.N)), "", "", F(100 * div(x.AllErrSum, x.N)), F(100 * div(x.AllErrBSum, x.N))));
                }
            rally.WriteLine(string.Join("\t", variant, brain, id, a.Matches, F(100 * div(a.MatchWins, a.Matches)), F(100 * div(a.PointWins, a.Points)),
                F(div(a.Points, a.Matches)), F(div(a.Shots, a.Points)), F(div(a.EndSum, a.Points)), F(100 * div(a.PointsEndUnder70, a.Points)),
                F(div(a.MinOfMatchSum, a.Matches)), a.Reception, a.Mismatch));
        }

        private static string BuildJson(string production, Variant v)
        {
            if (v.profiles == null || v.profiles.Length == 0) return production;
            var data = JsonUtility.FromJson<Catalog>(production);
            foreach (var p in v.profiles)
            {
                var entry = data.players.First(e => e.id == p.id);
                if (p.r != null && p.r.Length == 6) for (int i = 0; i < 6; i++) entry.ratings[CatalogIndex[i]] = p.r[i];
                if (p.f >= 0) entry.ratings[ForehandIndex] = p.f;
                if (p.b >= 0) entry.ratings[BackhandIndex] = p.b;
            }
            return JsonUtility.ToJson(data);
        }
        [Serializable] private sealed class CatalogEntry { public string id, name, identity, strength, weakness; public int[] ratings; }
        [Serializable] private sealed class Catalog { public int version; public string[] axes; public CatalogEntry[] players; }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using SquashClash.Core.Rally;
using SquashClash.Core.Shot;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Rally;
using SquashClash.Runtime.Shot;
using SquashClash.Runtime.Visual;
using UnityEngine;

namespace SquashClash.Runtime.Tests
{
    // «Puntos por lado», CA-7: what the candidates of one finished point beyond the accepted ones are.
    // n: distinct launches with an Applied record; k: accepted human contacts; cut: no winner at the stroke limit; deltaFaults: SystemFaults gained in the point.
    public static class SidePointClassifier
    {
        public static string Classify(int n, int k, bool cut, int deltaFaults)
        {
            if (n == k) return "none";
            if (n == k + 1 && !cut && deltaFaults >= 1) return "rejection";
            if (n == k + 1 && cut && deltaFaults == 0) return "unevaluated";
            return "fail";
        }
    }

    internal sealed class SideCandidate
    {
        public long LaunchId, ContactStep;
        public string AttemptId, PlanSide;
        public Vector3 Contact;
        public CausalReference Reference;
        public bool Left, Boast, VolleyReference;
        public Opportunity Opportunity;
        public StrokeSide Geometric, Drawn;
        public override string ToString() => "launch " + LaunchId + " attempt " + AttemptId + " step " + ContactStep;
    }

    // Independent recount of the points won per side. It reads events and public state that exist in the base commit and uses nothing of the
    // feature under test (it also compiles on 59301ae7, where the CA-11 reference is recorded). Nothing is read from Rules after a Tick.
    internal sealed class SideOracle : IDisposable
    {
        private readonly AppBootstrap app;
        private readonly RallyDirector rally;
        private readonly ShotController controller;
        private readonly List<SideCandidate> point = new List<SideCandidate>();
        private MatchScore match;
        private PlayerId server;
        private int faultsAtStart;
        private bool inTick;
        private RallyPhase phaseAtTickStart;
        private long launchAtTickStart;

        // Current match.
        public int Forehand, Backhand, NoSide, SumK, Rejections, Unevaluated, Points;
        public int Winners, Unreachables, RivalErrors;
        public readonly List<SideCandidate> Accepted = new List<SideCandidate>();
        public readonly List<SideCandidate> Rejected = new List<SideCandidate>();
        // Whole test, across matches.
        public int TotalPoints, TotalSameTick, TotalRivalErrors, TotalNoSide, TotalRejections, TotalUnevaluated, TotalAccepted, Crossings, Matches;
        public readonly Dictionary<string, int> SameTickByOrigin = new Dictionary<string, int>();
        public readonly List<string> SameTickDetails = new List<string>();
        public readonly List<string> Failures = new List<string>();
        // Set by the loop that drives the test: who produced the current frames, and how many host steps the next Tick was held for.
        public string Origin = "drive";
        public int HeldSteps, Advances;
        public int LastDeltaFaults;
        public PointResult? LastResult;
        public string LastClass;
        // True from an Applied record of the current reception until the next Tick.
        public bool AppliedSinceTick;

        public SideOracle(AppBootstrap app)
        {
            this.app = app;
            rally = app.Rally;
            controller = app.GetComponent<ShotController>();
            rally.RallyStarted += OnRallyStarted;
            rally.PointEnded += OnPointEnded;
            controller.ShotResolved += OnResolved;
        }

        public void Dispose()
        {
            if (rally != null) { rally.RallyStarted -= OnRallyStarted; rally.PointEnded -= OnPointEnded; }
            if (controller != null) controller.ShotResolved -= OnResolved;
        }

        public int Sided => Forehand + Backhand;

        public void Tick()
        {
            inTick = true;
            phaseAtTickStart = rally.Phase;
            launchAtTickStart = app.Host.LaunchId;
            AppliedSinceTick = false;
            try { rally.Tick(); }
            finally { inTick = false; HeldSteps = 0; Advances = 0; }
        }

        private void OnRallyStarted()
        {
            if (!ReferenceEquals(match, rally.Match))
            {
                match = rally.Match;
                Forehand = Backhand = NoSide = SumK = Rejections = Unevaluated = Points = 0;
                Winners = Unreachables = RivalErrors = 0;
                Accepted.Clear();
                Rejected.Clear();
                if (match != null) Matches++;
            }
            point.Clear();
            faultsAtStart = rally.SystemFaults;
            if (rally.Match != null) server = rally.Match.Server;
        }

        private void OnResolved(ShotRecord record)
        {
            if (!record.Applied || !(rally.Active && rally.Match != null && rally.Phase == RallyPhase.HumanReception && record.LaunchId == app.Host.LaunchId)) return;
            AppliedSinceTick = true;
            var same = point.Where(c => c.LaunchId == record.LaunchId).ToList();
            if (same.Count > 0)
            {
                Failures.Add("more than one Applied record for launch " + record.LaunchId + ": attempts " + string.Join(", ", same.Select(c => c.AttemptId)) + ", " + record.AttemptId);
                return;
            }
            var reference = controller.UsedCausalReference ?? controller.CausalReference;
            if (reference == null) { Failures.Add("no causal reference for launch " + record.LaunchId + " attempt " + record.AttemptId); return; }
            var contact = new Vector3(record.ContactX, record.ContactY, record.ContactZ);
            var geometric = reference.BodyAt(record.ContactStep).SideFor(contact);
            bool left = Handedness.Left;
            point.Add(new SideCandidate
            {
                LaunchId = record.LaunchId, ContactStep = record.ContactStep, AttemptId = record.AttemptId, PlanSide = record.Side, Contact = contact,
                Reference = reference, Left = left, Boast = controller.LastStrokeBoast, Opportunity = controller.LastOpportunity,
                VolleyReference = controller.VolleyCausalReference != null && ReferenceEquals(reference, controller.VolleyCausalReference),
                Geometric = geometric,
                Drawn = left ? (geometric == StrokeSide.Drive ? StrokeSide.Backhand : StrokeSide.Drive) : geometric
            });
        }

        private void OnPointEnded(PointResult result)
        {
            if (rally.Match == null) return;
            Points++;
            TotalPoints++;
            LastResult = result;
            int shots = result.Shots;
            int k = server == PlayerId.Rival ? (shots + 1) / 2 : shots / 2;
            int n = point.Select(c => c.LaunchId).Distinct().Count();
            bool cut = !result.Winner.HasValue && shots >= rally.Params.MaxShots;
            int delta = rally.SystemFaults - faultsAtStart;
            LastDeltaFaults = delta;
            string kind = SidePointClassifier.Classify(n, k, cut, delta);
            LastClass = kind;
            if (kind == "fail")
            {
                Failures.Add("point " + TotalPoints + ": n=" + n + " k=" + k + " cut=" + cut + " deltaFaults=" + delta + " shots=" + shots + " server=" + server + " [" + string.Join("; ", point) + "]");
                return;
            }
            if (kind == "rejection") { Rejections++; TotalRejections++; Rejected.Add(point[k]); }
            if (kind == "unevaluated") { Unevaluated++; TotalUnevaluated++; }
            SumK += k;
            TotalAccepted += k;
            for (int i = 0; i < k; i++)
            {
                Accepted.Add(point[i]);
                if (point[i].PlanSide != point[i].Geometric.ToString()) Crossings++;
            }
            bool lastIsHuman = shots > 0 && (server == PlayerId.Rival) == (shots % 2 == 1);
            if (k > 0 && lastIsHuman && rally.Rules.Striker != PlayerId.Human)
                Failures.Add("point " + TotalPoints + ": the last contact is the human's by parity, but the closing rules say " + rally.Rules.Striker);
            if (result.Winner == PlayerId.Human)
            {
                if (k == 0) { NoSide++; TotalNoSide++; }
                else if (point[k - 1].Drawn == StrokeSide.Drive) Forehand++;
                else Backhand++;
                if (k > 0)
                {
                    if (!lastIsHuman) { RivalErrors++; TotalRivalErrors++; }
                    else if (result.Reception == ReceptionResult.Unreachable) Unreachables++;
                    else Winners++;
                }
            }
            if (inTick && phaseAtTickStart == RallyPhase.HumanReception && k >= 1 && point[k - 1].LaunchId == launchAtTickStart && lastIsHuman)
            {
                TotalSameTick++;
                SameTickByOrigin.TryGetValue(Origin, out int count);
                SameTickByOrigin[Origin] = count + 1;
                SameTickDetails.Add(Origin + ": point " + TotalPoints + ", advances " + Advances + ", held steps " + HeldSteps);
            }
        }

        public string Report()
            => "matches " + Matches + "; points " + TotalPoints + "; accepted " + TotalAccepted + "; this match: forehand " + Forehand + ", backhand " + Backhand + ", without side " + NoSide
            + ", winners " + Winners + ", unreachable " + Unreachables + ", rival errors after a human stroke " + RivalErrors
            + "; all matches: rival errors after a human stroke " + TotalRivalErrors + ", without side " + TotalNoSide + ", rejected extra " + TotalRejections
            + ", unevaluated extra " + TotalUnevaluated + ", plan/contact crossings " + Crossings + ", same-Tick closures " + TotalSameTick
            + " {" + string.Join(", ", SameTickByOrigin.Select(p => p.Key + ": " + p.Value)) + "}"
            + (SameTickDetails.Count > 0 ? " [" + string.Join(" | ", SameTickDetails.Take(12)) + "]" : "");
    }
}

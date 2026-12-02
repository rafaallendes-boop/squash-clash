#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using SquashClash.Core.Court;
using SquashClash.Core.Shot;
using SquashClash.Core.Simulation;
using UnityEngine;

namespace SquashClash.Core.Rally
{
    [Serializable]
    public struct MobilityBodyState
    {
        public Vector2 Position, Velocity, Target, PendingTarget;
        public BodyPhase Phase, ArrivedPhase, PendingMoving, PendingArrived;
        public int PendingDelay;
        public float MovementFactor, Sprint;
    }

    [Serializable]
    public sealed class MobilityReception
    {
        public int Flight;
        public long StartStep, ArrivalStep, IdealStep = -1, AppliedStep = -1;
        public Vector3 Position, Velocity, IdealPoint, AppliedPoint;
        public MobilityBodyState Body;
        public double Energy, SlackS;
        public string PlanReason, DecisionReason;
        public bool Reachable, Serving, RivalReturn, Fallback, HasRelease;
        public ShotLine IncomingLine;
        public double ReleaseEventAtReal;
        public Vector2 Aim;
        public float Power;
        public ShotResult Decision;
        public BallState Launch => new BallState { Position = Position, Velocity = Velocity, Step = StartStep };
    }

    public enum MobilityGesture { Common, OwnIdeal }

    public readonly struct MobilityReplayResult
    {
        public readonly ReceptionPlan Plan;
        public readonly string GestureSource, Status;
        public readonly long? ReleaseStep, ContactStep;
        public readonly double? ReleaseFraction;
        public readonly PointEndCause? ReturnCause;
        public bool LegalReturn => ReturnCause == PointEndCause.DoubleBounce;

        public MobilityReplayResult(ReceptionPlan plan, string gestureSource, string status,
            long? releaseStep = null, double? releaseFraction = null, long? contactStep = null, PointEndCause? returnCause = null)
        {
            Plan = plan; GestureSource = gestureSource; Status = status; ReleaseStep = releaseStep;
            ReleaseFraction = releaseFraction; ContactStep = contactStep; ReturnCause = returnCause;
        }
    }

    public static class MobilityStudy
    {
        public static int? DeepHalf(CourtDimensions court, MobilityReception reception, PointEndCause cause, Vector3 bounce)
        {
            if (!reception.RivalReturn || reception.Serving || reception.Fallback || cause != PointEndCause.DoubleBounce)
                return null;
            if (reception.IncomingLine != ShotLine.Straight && reception.IncomingLine != ShotLine.Cross) return null;
            if (bounce.z < court.Length * 2f / 3f || bounce.z > court.Length || bounce.x < 0 || bounce.x > court.Width)
                return null;
            return bounce.x < court.Width * .5f ? 0 : 1;
        }

        public static bool Placed(in ReceptionPlan plan) =>
            plan.Reason == "planned" && plan.Contact.Exists && plan.Contact.TStarStep >= 0 &&
            plan.ArrivalStep <= plan.Contact.TStarStep;

        public static int? ReconstructedDeepHalf(RallyContext context, MobilityReception entry, out Vector3? firstBounce)
        {
            firstBounce = null;
            if (!entry.RivalReturn || entry.Serving || entry.Fallback ||
                (entry.IncomingLine != ShotLine.Straight && entry.IncomingLine != ShotLine.Cross))
                return null;
            var rules = IncomingRules(context, entry);
            using var ball = context.Factory.Create(context.Physics, context.Court);
            ball.Reset(entry.Launch);
            CloseFlight(context, rules, ball, new List<ContactEvent>());
            firstBounce = rules.ShotBounce;
            return firstBounce.HasValue ? DeepHalf(context.Court, entry, rules.Cause, firstBounce.Value) : null;
        }

        public static MobilityReplayResult Replay(RallyContext context, MobilityReception entry, MoveSettings movement,
            MobilityGesture gesture)
        {
            var rules = IncomingRules(context, entry);
            var body = PlayerBody.RestoreMobilityState(entry.Body, movement);
            var energy = new FatigueState(context.Fatigue, entry.Energy);
            energy.BeginPoint();
            var effects = FatigueEffects.For(context.Fatigue.Factor(energy.Energy), context.Fatigue);
            body.MovementFactor = effects.MovementFactor;
            int delay = context.Steps(context.Params.ReactionS) + effects.ExtraSteps;
            var trajectory = context.Predict(entry.Launch);
            var plan = ReceptionPlanner.Plan(context, trajectory, rules, body, delay, 1);
            if (!plan.Contact.Exists || plan.Contact.TStarStep < 0)
                return new MobilityReplayResult(plan, null, "no-ideal");

            double now = entry.StartStep / (context.Tempo * context.StepHz);
            var clock = new ClockMap();
            clock.Begin(1, now, entry.StartStep, context.Tempo, 1, context.StepHz);
            if (!clock.TrySimToReal(plan.Contact.TStarStep, 0, out double timeAtIdeal))
                return new MobilityReplayResult(plan, null, "ideal-unmapped");

            double latency = context.Timing.LatencyCompMs / 1000;
            double release;
            string source;
            if (gesture == MobilityGesture.OwnIdeal)
            {
                release = timeAtIdeal + latency;
                source = "own-ideal";
            }
            else if (entry.HasRelease)
            {
                release = entry.ReleaseEventAtReal;
                source = "recorded";
            }
            else if (clock.TrySimToReal(entry.IdealStep, 0, out double timeAtReference))
            {
                release = timeAtReference + latency;
                source = "reference-ideal";
            }
            else return new MobilityReplayResult(plan, null, "missing-reference-gesture");

            var aim = entry.Aim;
            float power = entry.Power;
            if (!entry.HasRelease)
            {
                if (entry.IdealStep < 0) return new MobilityReplayResult(plan, source, "missing-reference-aim");
                foreach (var option in ShotOptions.Build(context, entry.IdealPoint))
                    if (option.Line == ShotLine.Straight && option.Height == ShotHeight.Mid && option.Power == ShotPower.Medium)
                    {
                        aim = option.Aim;
                        power = option.P;
                        break;
                    }
            }

            var plans = new PresentedPlans();
            plans.Present(now, plan.Contact, timeAtIdeal);
            var decision = ContactContract.Decide(release, plans, clock, trajectory, context.Timing, false);
            bool mapped = clock.TryRealToSim(release - latency, out long step, out double fraction);
            MobilityReplayResult Result(string status, long? contact = null, PointEndCause? cause = null) =>
                new MobilityReplayResult(plan, source, status, mapped ? step : (long?)null,
                    mapped ? fraction : (double?)null, contact, cause);

            if (decision.Result == ShotResult.SystemFault) return Result("system-fault");
            if (decision.Result == ShotResult.NotEvaluable) return Result("not-evaluable");
            if (decision.Result != ShotResult.Valid && decision.Result != ShotResult.Perfect) return Result("no-contact");

            body.MoveTo(plan.Stance, delay, BodyPhase.Approaching, BodyPhase.Set);
            var path = body.PositionsAfter(trajectory.States.Count);
            var causal = CausalQuality.Prepare(trajectory, plan.Contact, clock, context.Timing, now,
                context.Tempo, j => context.FrameAt(path[(int)(j - entry.StartStep)]));
            using var ball = context.Factory.Create(context.Physics, context.Court);
            ball.Reset(entry.Launch);
            var events = new List<ContactEvent>();
            while (ball.State.Step < decision.ContactStep && !rules.Closed)
            {
                Advance(context, rules, ball, events);
                var before = body.Position;
                body.Step();
                energy.Step(Vector2.Distance(before, body.Position), body.Phase, body.Speed, body.Reacting);
            }
            if (rules.Closed) return Result("no-contact");
            if (!rules.CanHit(PlayerId.Human)) return Result("system-fault");
            var state = ball.State;
            var solution = RallyContact.Solve(context, causal, context.FrameAt(body.Position),
                state.Position, aim, power, context.Fatigue.Arm(energy.Energy)).Solution;
            if (!solution.Solved) return Result("system-fault");
            state.Velocity = solution.Velocity;
            ball.Reset(state);
            rules.RacketContact(PlayerId.Human);
            CloseFlight(context, rules, ball, events);
            if (!rules.Closed) return Result("return-incomplete", state.Step);
            return Result(rules.Cause == PointEndCause.DoubleBounce ? "contact-legal" : "contact-fault", state.Step, rules.Cause);
        }

        private static PointRules IncomingRules(RallyContext context, MobilityReception entry)
        {
            // A captured return starts immediately after the rival's racket. The neutral controls have no striker.
            if (entry.Serving) throw new ArgumentException("A serve is outside this replay.", nameof(entry));
            var rules = context.NewRules();
            rules.Begin(entry.RivalReturn ? PlayerId.Rival : (PlayerId?)null, PlayerId.Human);
            return rules;
        }

        private static void CloseFlight(RallyContext context, PointRules rules, IBallSimulation ball, List<ContactEvent> events)
        {
            int limit = context.Steps(context.Params.StallSeconds);
            for (int i = 0; i < limit && !rules.Closed; i++) Advance(context, rules, ball, events);
        }

        private static void Advance(RallyContext context, PointRules rules, IBallSimulation ball, List<ContactEvent> events)
        {
            events.Clear();
            ball.Step(events);
            foreach (var e in events) rules.OnBallContact(e);
            if (ball.State.Position.y > context.Court.WallHeight) rules.OnOverTop();
        }
    }
}
#endif

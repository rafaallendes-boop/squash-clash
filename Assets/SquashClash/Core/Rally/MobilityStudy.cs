#if UNITY_EDITOR
using System;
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
        public static int? DeepHalf(CourtDimensions court, MobilityReception reception, PointEndCause cause, Vector3 bounce) => null;
        public static bool Placed(in ReceptionPlan plan) => false;
        public static MobilityReplayResult Replay(RallyContext context, MobilityReception entry, MoveSettings movement,
            MobilityGesture gesture) => default;
    }
}
#endif

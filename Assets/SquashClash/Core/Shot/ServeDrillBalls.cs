using System;
using SquashClash.Core.Rally;
using SquashClash.Core.Simulation;
using UnityEngine;

namespace SquashClash.Core.Shot
{
    // What the director arms for one serve of the rival (RallyDirector.BeginPoint / LaunchToHuman), as a pure value.
    public readonly struct ServeDrillBall
    {
        public readonly ServiceBox Box;
        public readonly ServeType Type;
        public readonly BallState Ball;
        public readonly PointRules Rules;
        public readonly ReceptionPlan Plan;
        public readonly Vector2 BodyAtContact;
        // The human's body path from the ball's first step, one position per step of the predicted trajectory.
        public readonly Vector2[] BodyPath;
        public readonly double EarlyMs;
        public readonly Vector2 RivalPosition;

        public ServeDrillBall(ServiceBox box, ServeType type, BallState ball, PointRules rules, ReceptionPlan plan,
            Vector2 bodyAtContact, Vector2[] bodyPath, double earlyMs, Vector2 rivalPosition)
        {
            Box = box;
            Type = type;
            Ball = ball;
            Rules = rules;
            Plan = plan;
            BodyAtContact = bodyAtContact;
            BodyPath = bodyPath;
            EarlyMs = earlyMs;
            RivalPosition = rivalPosition;
        }
    }

    public static class ServeDrillBalls
    {
        public const int Count = 4;

        // RED-1 skeleton: no table and no build yet.
        public static ServiceBox BoxOf(int index) => default;

        public static ServeType TypeOf(int index) => default;

        public static ServeDrillBall Build(RallyContext context, int index) => default;
    }
}

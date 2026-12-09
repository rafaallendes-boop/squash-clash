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

        // 0 right lob, 1 left lob, 2 right drive, 3 left drive.
        public static ServiceBox BoxOf(int index)
        {
            Check(index);
            return index % 2 == 0 ? ServiceBox.Right : ServiceBox.Left;
        }

        public static ServeType TypeOf(int index)
        {
            Check(index);
            return index < 2 ? ServeType.Lob : ServeType.Drive;
        }

        private static void Check(int index)
        {
            if (index < 0 || index >= Count)
                throw new ArgumentOutOfRangeException(nameof(index), index, "Unknown serve of the drill.");
        }

        // The same calls the director makes for a serve of the rival (RallyDirector.BeginPoint and LaunchToHuman), with full energy.
        public static ServeDrillBall Build(RallyContext context, int index)
        {
            if (context == null)
                throw new ArgumentNullException(nameof(context));
            var box = BoxOf(index);
            var type = TypeOf(index);
            var ball = context.Serve(box, type);
            var rules = context.NewRules();
            rules.BeginServe(PlayerId.Rival, box);
            var body = new PlayerBody(PlayerId.Human, ServePlanner.ReceiverPosition(context, box), context.Move);
            int delay = context.Steps(context.Params.ReactionS);
            var trajectory = context.Predict(ball);
            var plan = ReceptionPlanner.Plan(context, trajectory, rules, body, delay, 1);
            body.MoveTo(plan.Stance, delay, BodyPhase.Approaching, BodyPhase.Set);
            var path = body.PositionsAfter(trajectory.States.Count);
            return new ServeDrillBall(box, type, ball, rules, plan, plan.BodyAtContact, path,
                context.ServeReceptionEarlyMs(PlayerId.Human, rules), ServePlanner.BoxPosition(context, box));
        }
    }
}

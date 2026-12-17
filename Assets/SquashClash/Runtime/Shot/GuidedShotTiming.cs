using System;
using SquashClash.Core.Shot;
using SquashClash.Core.Simulation;

namespace SquashClash.Runtime.Shot
{
    public static class GuidedShotTiming
    {
        public static bool ShouldHold(int reception, double release, double target, TimingSettings timing)
        {
            double corrected = release - timing.LatencyCompMs / 1000d;
            return reception == 2 && corrected >= target - .120d && corrected < target - timing.AssistMs / 1000d;
        }

        public static bool TrySchedule(ClosedGesture touch, bool held, ContactPlan plan, double target,
            PresentedPlans presented, ClockMap map, Trajectory trajectory, TimingSettings timing,
            out ClosedGesture scheduled)
        {
            scheduled = default;
            if (!touch.HasRelease || touch.Outcome != GestureOutcome.Swing || !plan.Exists ||
                map == null || map.LaunchId != touch.LaunchId || trajectory == null ||
                double.IsNaN(target) || double.IsInfinity(target)) return false;

            double latency = timing.LatencyCompMs / 1000d;
            double release = target + latency;
            // Absolute times are nonnegative. Step down by one representable time only when subtraction rounds late.
            while (release - latency > target && release > 0)
                release = BitConverter.Int64BitsToDouble(BitConverter.DoubleToInt64Bits(release) - 1);

            if (!(release >= touch.BeganAt) || (held && !(touch.ReleaseAt >= touch.BeganAt && touch.ReleaseAt < release)) ||
                !Matches(presented, release, plan, target, out double publishedAt) ||
                map.InvalidSince(Math.Max(touch.BeganAt, publishedAt))) return false;
            var decision = ContactContract.Decide(release, presented, map, trajectory, timing, false);
            if (decision.Result != ShotResult.Perfect || !decision.Scheduled || decision.ContactStep != plan.TStarStep)
                return false;

            scheduled = new ClosedGesture(touch.LaunchId, touch.AttemptId, touch.FingerId, touch.BeganAt, release,
                touch.HasRelease, touch.Outcome, touch.Aim, touch.P, touch.Source, touch.Reason, touch.ReceivedAt,
                touch.ProjectionObservedAt, touch.LockObservedAt, touch.O2Count, touch.PredecessorId, touch.PresetName,
                touch.FileHash, touch.BuildLabel, touch.LaunchHash, touch.Pending, touch.Seed, touch.Side);
            return true;
        }

        internal static bool Matches(PresentedPlans presented, double release, ContactPlan plan, double target,
            out double publishedAt)
        {
            publishedAt = 0;
            return presented != null && presented.TryVisibleAt(release, out var visible, out double visibleTarget, out publishedAt) &&
                visible.Exists && visible.Version == plan.Version && visible.TStarStep == plan.TStarStep && visibleTarget == target;
        }
    }

    public sealed class GuidedShotDelivery
    {
        private readonly ClosedGesture scheduled;
        private readonly object token;
        private readonly int planVersion;
        private readonly double contextAt;
        private bool taken;

        public GuidedShotDelivery(ClosedGesture scheduled, object token, int planVersion)
            : this(scheduled, token, planVersion, scheduled.BeganAt) { }

        internal GuidedShotDelivery(ClosedGesture scheduled, object token, int planVersion, double contextAt)
        {
            this.contextAt = contextAt;
            this.scheduled = scheduled;
            this.token = token;
            this.planVersion = planVersion;
        }

        internal bool InvalidClock(ClockMap map) => map == null || map.LaunchId != scheduled.LaunchId || map.InvalidSince(contextAt);

        public bool TryTake(object token, long launchId, int planVersion, ClockMap map, double observedAt,
            out ClosedGesture order)
        {
            order = default;
            if (taken || token == null || !ReferenceEquals(this.token, token) || launchId != scheduled.LaunchId ||
                planVersion != this.planVersion || !(observedAt >= scheduled.ReleaseAt) || InvalidClock(map))
                return false;
            taken = true;
            order = scheduled;
            return true;
        }
    }
}

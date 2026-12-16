using System;
using SquashClash.Core.Shot;
using SquashClash.Core.Simulation;
using UnityEngine;

namespace SquashClash.Runtime.Shot
{
    public enum GuidedStep { Aim, Pull, Approach, Release, Watch, Live, Summary }

    public sealed class GuidedTutorial : MonoBehaviour
    {
        public static Func<double> Now { get; set; }
        public GuidedStep Step => default;
        public int Reception => 0;
        public double PresentationSeconds => 0;
        public Vector3 PresentedBall => default;
        public Vector2 AimTargetPx => default;
        public TimingRingView PresentationRing => null;
        public void Tick() { }
    }

    public sealed class GuidedReceptionSequence
    {
        public GuidedStep Step => default;
        public int Reception => 0;
        public int NormalPerfects => 0;
        public ClosedGesture? ConfirmedGesture => null;

        public void Push(TouchSample sample, FrontisProjection projection, SlingSettings settings, float mmPerPx) { }
        public void ObserveRing(bool fits) { }
        public void ObserveShot(ShotResult result, bool applied) { }
    }

    public static class GuidedShotTiming
    {
        public static bool ShouldHold(int reception, double release, double target, TimingSettings timing) => false;

        public static bool TrySchedule(ClosedGesture touch, bool held, ContactPlan plan, double target,
            PresentedPlans presented, ClockMap map, Trajectory trajectory, TimingSettings timing,
            out ClosedGesture scheduled)
        {
            scheduled = default;
            return false;
        }
    }

    public sealed class GuidedShotDelivery
    {
        public GuidedShotDelivery(ClosedGesture scheduled, object token, int planVersion) { }

        public bool TryTake(object token, long launchId, int planVersion, ClockMap map, double observedAt,
            out ClosedGesture order)
        {
            order = default;
            return false;
        }
    }
}

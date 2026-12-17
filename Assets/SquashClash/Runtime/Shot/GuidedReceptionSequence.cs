using SquashClash.Core.Shot;

namespace SquashClash.Runtime.Shot
{
    public enum GuidedStep { Aim, Pull, Approach, Release, Watch, Live, Summary, Flight }

    public sealed class GuidedReceptionSequence
    {
        public const int NormalAttempts = 4;
        private int finger;
        internal M24Model Gesture { get; private set; }
        internal bool NeedsRetry { get; private set; }
        public GuidedStep Step { get; private set; } = GuidedStep.Aim;
        public int Reception { get; private set; } = 1;
        public int NormalPerfects { get; private set; }
        public ClosedGesture? ConfirmedGesture { get; private set; }

        public void Push(TouchSample sample, FrontisProjection projection, SlingSettings settings, float mmPerPx)
        {
            if (Reception != 1 || Step == GuidedStep.Watch) return;
            if (sample.Phase == TouchPhaseKind.Began)
            {
                if (Gesture != null || Step != GuidedStep.Aim || projection == null) return;
                var candidate = new M24Model(settings, projection, mmPerPx);
                candidate.Push(sample);
                if (!candidate.HasAim || candidate.Invalid || !candidate.Active) return;
                Gesture = candidate;
                finger = sample.FingerId;
                NeedsRetry = false;
                Step = GuidedStep.Pull;
                return;
            }
            if (Gesture == null || sample.FingerId != finger) return;

            Gesture.Push(sample);
            if (!Gesture.Active)
            {
                if (Step == GuidedStep.Release && Gesture.Outcome == GestureOutcome.Swing)
                {
                    ConfirmedGesture = new ClosedGesture(0, null, finger, Gesture.BeganAt, Gesture.ReleaseAt, true,
                        GestureOutcome.Swing, Gesture.Aim, Gesture.P, null, Gesture.Reason);
                    Gesture = null;
                    Step = GuidedStep.Watch;
                }
                else RestartFirst(true);
            }
            else if (Step == GuidedStep.Pull && Gesture.EverOutsideDeadZone) Step = GuidedStep.Approach;
        }

        public void ObserveRing(bool fits)
        {
            if (fits && Step == GuidedStep.Approach) Step = GuidedStep.Release;
        }

        internal void RestartFirst(bool retry)
        {
            Gesture = null;
            ConfirmedGesture = null;
            NeedsRetry = retry;
            if (Reception == 1) Step = GuidedStep.Aim;
        }

        public void ObserveShot(ShotResult result, bool applied)
        {
            if (Step == GuidedStep.Summary) return;
            if (Reception == 1 && (Step != GuidedStep.Watch || result != ShotResult.Perfect || !applied)) return;
            if (result != ShotResult.Perfect && result != ShotResult.Valid && result != ShotResult.Failed) return;

            if (Reception >= 3 && result == ShotResult.Perfect) NormalPerfects++;
            Step = ++Reception > NormalAttempts + 2 ? GuidedStep.Summary : GuidedStep.Live;
        }
    }
}

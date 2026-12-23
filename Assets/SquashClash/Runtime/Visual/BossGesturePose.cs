using SquashClash.Core.Rally;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Rally;
using UnityEngine;

namespace SquashClash.Runtime.Visual
{
    // The boss's waiting gesture (spec 2026-12-22-jefes-personalidad, §3): VIEW ONLY and mute. While the human picks the serve, Santi points
    // his racket at the floor he stands on, the T, and taps toward it twice. It runs after CharacterView (0) and the point's reaction (50)
    // and moves only the racket arm and the head over the pose they drew: feet, legs and trunk stay. It lives outside the figure, because the
    // replay clones the figure and takes no new components there; it starts after the replay's recording of the point has ended.
    [DefaultExecutionOrder(55)]
    public sealed class BossGesturePose : MonoBehaviour
    {
        public float Weight => gesture.Weight;
        private readonly BossWaitGesture gesture = new BossWaitGesture();
        private AppBootstrap app;
        private RallyDirector rally;
        private CharacterView figure;
        private Transform head;
        private FigureArms arms;
        private int lastFrame = -1;

        public void Initialize(AppBootstrap owner, RallyDirector director) { app = owner; rally = director; }

        private void LateUpdate()
        {
            // At most one application per frame, and only over a pose CharacterView drew in this frame.
            if (lastFrame == Time.frameCount || !Resolve() || !figure.isActiveAndEnabled) return;
            lastFrame = Time.frameCount;
            Apply();
        }

        // Called after CharacterView drew this frame's pose.
        public void Apply()
        {
            if (!Resolve()) return;
            bool pause = rally.HumanServePause;
            int game = 0;
            if (pause) rally.TryNextPersona(out _, out game);
            var frame = new BossWaitFrame
            {
                Persona = rally.PersonaId, Match = rally.Match, Point = rally.PointsPlayed, Game = game, HumanServePause = pause,
                Still = pause && rally.Rival != null && rally.Rival.Phase == BodyPhase.Waiting && !figure.Swinging,
                ClockRunning = app.Clock == null || !app.Clock.Paused, Elapsed = rally.HumanServePauseElapsed
            };
            gesture.Update(in frame);
            if (gesture.Weight > 0) PointAtTheT(gesture.Weight, gesture.Tap);
        }

        private bool Resolve()
        {
            if (figure != null) return true;
            if (app == null || rally == null || app.Players == null || app.Players.Rival == null) return false;
            figure = app.Players.Rival.GetComponentInChildren<CharacterView>(true);
            if (figure == null) return false;
            head = figure.transform.Find("Head");
            arms = new FigureArms(figure.transform);
            return true;
        }

        // The arm goes down and a little out, so that from behind, where the camera is, the racket shows beside the leg.
        private void PointAtTheT(float weight, float tap)
        {
            int arm = figure.RacketHand < 0 ? 1 : 0;
            var outward = new Vector3(AthletePoser.Sign(arm), 0, 0);
            var wrist = arms.Shoulder(arm) + outward * .24f + Vector3.down * (.36f + .08f * tap) + Vector3.back * .08f;
            arms.Reach(arm, wrist, outward, weight);
            arms.Hold(arm, (outward * .55f + Vector3.down + Vector3.back * .08f).normalized, Vector3.forward, weight);
            // He looks where he points, and back at the front wall as the arm leaves.
            head.localRotation = Quaternion.Slerp(head.localRotation, Quaternion.Euler(-20, 0, 0), weight);
        }

        // Santi's point (§3): the racket upright over his shoulder, with no fist. Called by the reaction once the trunk has opened.
        internal static void RaiseUpright(FigureArms arms, int arm, float weight, float size)
        {
            var outward = new Vector3(AthletePoser.Sign(arm), 0, 0);
            arms.Reach(arm, arms.Shoulder(arm) + outward * .14f + Vector3.up * (.22f * size) + Vector3.back * .26f, outward, weight);
            arms.Hold(arm, Vector3.up, Vector3.forward, weight);
        }
    }
}

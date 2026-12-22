using SquashClash.Core.Rally;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Rally;
using UnityEngine;

namespace SquashClash.Runtime.Visual
{
    // Match celebration (spec 2026-12-21-match-intro-vs-psa, §9): VIEW ONLY and mute. After the racket greeting the winner turns to the
    // gallery, behind the camera, and raises the racket and the free fist, while the loser pats the strings and lowers the racket. It runs
    // after CharacterView (0) and RacketGreetingPose (60) and turns the pose they just drew, writing only pieces that already exist: nothing
    // is added to a figure and its transform is never touched. MatchCelebration (Core) decides when it starts, holds and cuts.
    [DefaultExecutionOrder(70)]
    public sealed class MatchCelebrationPose : MonoBehaviour
    {
        public static bool On { get; set; } = true;
        // P3, delegated to SC-Lead: whoever wins celebrates.
        private const MatchCelebrationAudience Audience = MatchCelebrationAudience.AnyWinner;
        private const float UpperArm = .27f, Forearm = .26f, GripBack = .32f;
        // Loser's timeline: the pats end here and the racket goes down until here.
        private const double PatsEnd = .60, LowerEnd = 1.60;
        // Toward the back glass, where the camera is: the figures' front is -z, the front wall.
        private static readonly Vector3 Gallery = Vector3.forward;
        private static readonly Quaternion HeadAhead = Quaternion.Euler(-4, 0, 0);
        private static readonly string[] Parts =
            { "Torso", "Head", "ThighL", "ThighR", "ShinL", "ShinR", "UpperArmL", "UpperArmR", "ForearmL", "ForearmR", "Racket" };

        private sealed class Figure
        {
            public CharacterView View;
            public RacketGreetingPose Greeting;
            public Transform Body, Head, Racket, Shadow;
            public Transform[] Turned;
            public readonly Transform[] Shoe = new Transform[2], Upper = new Transform[2], Lower = new Transform[2];
        }

        private readonly MatchCelebration celebration = new MatchCelebration();
        private readonly Figure[] figures = new Figure[2];
        private AppBootstrap app;
        private RallyDirector rally;
        private FirstRunFlow flow;
        private RallyHud hud;
        private int lastFrame = -1;

        public bool Active => celebration.Active;
        public double Elapsed => celebration.Elapsed;
        public PlayerId? Winner => celebration.Winner;

        public void Initialize(AppBootstrap owner, RallyDirector director, FirstRunFlow screens, RallyHud rallyHud)
        {
            app = owner; rally = director; flow = screens; hud = rallyHud;
            rally.RallyStarted += Rest;
        }

        private void OnDestroy() { if (rally != null) rally.RallyStarted -= Rest; }

        // Revancha (criterion 18): nothing redraws the shoes and the contact shadow, so they go to rest as the next match starts and not
        // at the greeting's next frame. The greeting owns what rest is: with the match no longer over, it only puts those pieces back.
        private void Rest()
        {
            if (!On || !Resolve()) return;
            foreach (var figure in figures) figure.Greeting.Apply(0);
        }

        private void LateUpdate()
        {
            // At most one application per frame, and only on a pose the greeting turned in this frame.
            if (lastFrame == Time.frameCount || !Resolve() || !figures[0].View.isActiveAndEnabled || !figures[1].View.isActiveAndEnabled) return;
            lastFrame = Time.frameCount;
            Apply(Time.unscaledDeltaTime);
        }

        // Called after RacketGreetingPose turned this frame's pose.
        public void Apply(float dt)
        {
            // Point-end freeze: the figures hold what they drew, so there is nothing new to pose.
            if (!On || PointEndFreeze.Active || !Resolve()) return;
            var match = rally.Active ? rally.Match : null;
            var frame = new MatchCelebrationFrame
            {
                Match = match,
                MatchOver = match != null && rally.Phase == RallyPhase.MatchOver,
                GreetingsFinished = figures[0].Greeting.Finished && figures[1].Greeting.Finished,
                ScreenClear = flow.Screen == FirstRunScreen.None,
                ClockRunning = app.Clock == null || !app.Clock.Paused,
                Focused = app.DevHasInputFocus,
                ReplayActive = hud != null && hud.ReplayOpen
            };
            celebration.Update(in frame, dt);
            // Under a screen (the cup, the menu) the figures are left as the greeting has them.
            if (!celebration.Active || !frame.ScreenClear) return;
            for (int i = 0; i < 2; i++)
            {
                // The greeting turned this figure in this frame: without it the pose underneath is not the one this turns.
                if (!figures[i].Greeting.Greeting) return;
            }
            for (int i = 0; i < 2; i++)
            {
                var role = MatchCelebration.RoleFor(celebration.Winner, i == 0, Audience);
                if (role == MatchCelebrationRole.Winner) Win(figures[i], figures[1 - i], celebration.Elapsed);
                else if (role == MatchCelebrationRole.Loser) Lose(figures[i], figures[1 - i], celebration.Elapsed);
            }
        }

        private bool Resolve()
        {
            if (figures[0] != null && figures[0].View != null && figures[1].View != null) return true;
            if (app == null || rally == null || app.Players == null) return false;
            var human = Read(app.Players.Human);
            var rival = Read(app.Players.Rival);
            if (human == null || rival == null) return false;
            figures[0] = human; figures[1] = rival;
            return true;
        }

        private static Figure Read(Transform body)
        {
            if (body == null) return null;
            var view = body.GetComponentInChildren<CharacterView>(true);
            var greeting = body.GetComponentInChildren<RacketGreetingPose>(true);
            if (view == null || greeting == null) return null;
            var root = view.transform;
            var figure = new Figure
            {
                View = view, Greeting = greeting, Body = body, Head = root.Find("Head"), Racket = root.Find("Racket"),
                Shadow = root.Find("Contact shadow"), Turned = new Transform[Parts.Length]
            };
            for (int i = 0; i < Parts.Length; i++) figure.Turned[i] = root.Find(Parts[i]);
            for (int i = 0; i < 2; i++)
            {
                string side = i == 0 ? "L" : "R";
                figure.Shoe[i] = root.Find("Shoe" + side);
                figure.Upper[i] = root.Find("UpperArm" + side);
                figure.Lower[i] = root.Find("Forearm" + side);
            }
            return figure;
        }

        // Where the greeting left the figure looking: at the other player.
        private static float Heading(Figure figure, Figure other)
        {
            var to = other.Body.position - figure.Body.position;
            return Mathf.Atan2(-to.x, -to.z) * Mathf.Rad2Deg;
        }

        // ---- the winner: turns to the gallery, raises the racket and the free fist, holds, lowers ----
        private static void Win(Figure figure, Figure other, double t)
        {
            float heading = Heading(figure, other);
            var turn = Quaternion.Euler(0, heading, 0);
            Vector3 front = turn * Vector3.back, up = Vector3.up;
            int racketArm = figure.View.RacketHand < 0 ? 1 : 0, free = 1 - racketArm;
            // Coming down, the arms rest low by their own pose: CharacterView may still be drawing the racket high from the last stroke.
            float raise = MatchCelebration.Raise(t), lowered = t <= PatsEnd ? 0 : 1 - raise;
            float weight = t <= LowerEnd ? raise : 1;
            if (weight > 0)
            {
                var outward = turn * new Vector3(AthletePoser.Sign(racketArm), 0, 0);
                var side = turn * new Vector3(AthletePoser.Sign(free), 0, 0);
                float down = t <= LowerEnd ? 0 : lowered;
                var shoulder = figure.Upper[racketArm].localPosition;
                var wrist = Vector3.Lerp(shoulder + outward * .10f + up * .50f + front * .08f, shoulder + outward * .08f - up * .36f + front * .26f, down);
                Reach(figure, racketArm, wrist, outward, weight);
                Hold(figure, racketArm, Vector3.Slerp((up + outward * .2f).normalized, (front - outward * .35f - up * .1f).normalized, down), Vector3.Slerp(front, up, down), weight);
                var freeShoulder = figure.Upper[free].localPosition;
                var fist = Vector3.Lerp(freeShoulder + side * .20f + up * .30f + front * .12f, freeShoulder + side * .10f - up * .48f + front * .06f, down);
                Reach(figure, free, fist, side - up * .5f, weight);
            }
            float gallery = MatchCelebration.GalleryTurn(t);
            figure.Head.localRotation = Quaternion.Slerp(figure.Head.localRotation, turn * HeadAhead, gallery);
            float toGallery = Mathf.Atan2(-Gallery.x, -Gallery.z) * Mathf.Rad2Deg;
            Turn(figure, Quaternion.Euler(0, Mathf.DeltaAngle(heading, toGallery) * gallery, 0));
        }

        // ---- the loser: holds the racket out, pats its strings three times, lets it hang and stays ----
        private static void Lose(Figure figure, Figure other, double t)
        {
            var turn = Quaternion.Euler(0, Heading(figure, other), 0);
            Vector3 front = turn * Vector3.back, up = Vector3.up;
            int racketArm = figure.View.RacketHand < 0 ? 1 : 0, free = 1 - racketArm;
            var outward = turn * new Vector3(AthletePoser.Sign(racketArm), 0, 0);
            var side = turn * new Vector3(AthletePoser.Sign(free), 0, 0);
            var shoulder = figure.Upper[racketArm].localPosition;

            // Held out across the body at the waist, strings to the front.
            var presented = shoulder - outward * .02f - up * .28f + front * .28f;
            var across = (-outward * .8f + up * .5f + front * .1f).normalized;
            float lowered = t < PatsEnd ? 0 : Ease(t, PatsEnd, LowerEnd);
            var wrist = Vector3.Lerp(presented, shoulder + outward * .08f - up * .49f + front * .08f, lowered);
            var aim = Vector3.Slerp(across, (-up + front * .35f).normalized, lowered);
            float weight = t < PatsEnd ? MatchCelebration.RacketPresent(t) : 1;
            if (weight <= 0) return;

            var freeRest = Wrist(figure, free);
            Reach(figure, racketArm, wrist, outward, weight);
            Hold(figure, racketArm, aim, front, weight);

            // The free hand hovers in front of the strings and touches them on each clap; then it goes back to where it was.
            var strings = figure.Racket.localPosition;
            var hand = Vector3.Lerp(strings + front * .16f, strings + front * .04f, MatchCelebration.Clap(t));
            float back = t < PatsEnd ? 0 : Ease(t, PatsEnd, 1.0);
            Reach(figure, free, Vector3.Lerp(hand, freeRest, back), side - up * .5f, weight);
            figure.Head.localRotation = Quaternion.Slerp(figure.Head.localRotation, turn * HeadAhead, weight);
        }

        private static float Ease(double t, double from, double to) => Mathf.SmoothStep(0, 1, (float)((t - from) / (to - from)));

        private static Vector3 Wrist(Figure figure, int arm)
        {
            var lower = figure.Lower[arm];
            return lower.localPosition + lower.localRotation * Vector3.up * lower.localScale.y;
        }

        // Moves an arm from where it was drawn toward a wrist target, from the shoulder it already has.
        private static void Reach(Figure figure, int arm, Vector3 target, Vector3 elbowHint, float weight)
        {
            var shoulder = figure.Upper[arm].localPosition;
            var hint = Vector3.Slerp((figure.Lower[arm].localPosition - shoulder).normalized, elbowHint.normalized, weight);
            var elbow = VisualKit.Joint(shoulder, Vector3.Lerp(Wrist(figure, arm), target, weight), UpperArm, Forearm, hint, out var wrist);
            VisualKit.Bone(figure.Upper[arm], shoulder, elbow);
            VisualKit.Bone(figure.Lower[arm], elbow, wrist);
        }

        // The racket hangs from the wrist along its handle, so the grip never slips.
        private static void Hold(Figure figure, int arm, Vector3 aim, Vector3 face, float weight)
        {
            var flat = face - aim * Vector3.Dot(face, aim);
            var target = Quaternion.LookRotation(aim, flat.sqrMagnitude > 1e-4f ? flat : Vector3.up);
            var turn = Quaternion.Slerp(figure.Racket.localRotation, target, weight);
            figure.Racket.SetLocalPositionAndRotation(Wrist(figure, arm) + turn * Vector3.forward * GripBack, turn);
        }

        // Turns the whole drawing about the figure's vertical axis, as the greeting does. CharacterView and the greeting write every one of
        // these again in the next frame, so nothing piles up and nothing has to be put back.
        private static void Turn(Figure figure, Quaternion turn)
        {
            foreach (var part in figure.Turned) part.SetLocalPositionAndRotation(turn * part.localPosition, turn * part.localRotation);
            foreach (var shoe in figure.Shoe) shoe.SetLocalPositionAndRotation(turn * shoe.localPosition, turn * shoe.localRotation);
            figure.Shadow.SetLocalPositionAndRotation(turn * figure.Shadow.localPosition, turn * figure.Shadow.localRotation);
        }
    }
}

using SquashClash.Core.Rally;
using UnityEngine;

namespace SquashClash.Runtime.Visual
{
    // The intro poses (spec 2026-12-21-match-intro-vs-psa, §7, and Santi's of 2026-12-22-jefes-personalidad): sporting stances, no dancing. A pose is a function of the intro's
    // time only, so it holds in the background and captures repeat. It runs after CharacterView in the same frame and writes every piece
    // of the figure; the meshes and the material stay CharacterView's. Figure space: front -z, the player's right hand on -x.
    [DefaultExecutionOrder(40)]
    public sealed class MatchIntroPose : MonoBehaviour
    {
        public const float HopSeconds = .40f, HopHeight = .045f;
        // The racket turns twice between these two moments and brakes into the last.
        private const float SpinFrom = .40f, SpinSeconds = 1.00f, SpinDegrees = 720;
        private const float TapFrom = .55f;
        // Share of each hop spent off the floor.
        private const float AirShare = .65f;
        private static readonly Vector3 Lens = new Vector3(0, 0, -1);

        // The presentation time the next frame shows.
        public float Time { get; set; }
        public MatchIntroStance Stance { get; private set; }
        public bool LeftHanded { get; private set; }
        private AthletePoser poser;

        public void Initialize(CharacterView figure, MatchIntroStance stance, bool leftHanded)
        {
            poser = new AthletePoser(figure.transform);
            Stance = stance; LeftHanded = leftHanded;
            figure.HoldWith(leftHanded ? 1 : 0);
            float start = Time; Apply(0);
            if (stance == MatchIntroStance.RacketSpin) figure.LetTheRacketTurn();
            Apply(start);
        }

        private void LateUpdate() => Apply(Time);

        public void Apply(float time)
        {
            Time = time;
            if (poser == null) return;
            int racketArm = LeftHanded ? 1 : 0, freeArm = 1 - racketArm;
            // x of the racket hand's own side; every pose is written for it and mirrors for a left-hander.
            float s = AthletePoser.Sign(racketArm);
            float breath = Mathf.Sin(time * 2.4f);
            bool hops = Stance == MatchIntroStance.WarmUpHops;
            float phase = Mathf.Repeat(time, HopSeconds) / HopSeconds;
            float hop = hops && phase < AirShare ? HopHeight * Mathf.Sin(Mathf.PI * phase / AirShare) : 0;

            var hip = new Vector3(0, hops ? .76f + hop : .80f + .006f * breath, 0);
            var spine = Quaternion.Euler(hops ? -5 : -2 - .6f * breath, 0, 0);
            var head = Quaternion.Euler(-3 + .8f * (hops ? 0 : breath), 0, Stance == MatchIntroStance.RacketSpin ? -s * 4 : 0);
            poser.Body(hip, spine, head);
            for (int i = 0; i < 2; i++)
            {
                float side = AthletePoser.Sign(i);
                // The racket-side foot stands a little back.
                var foot = new Vector3(side * .18f, .08f + hop, i == racketArm ? .07f : -.03f);
                poser.Leg(i, foot, new Vector3(side * .3f, 0, -1));
            }

            switch (Stance)
            {
                case MatchIntroStance.CrossedArms:
                {
                    // Forearms across the chest, the free one on top; the racket head shows beside the far shoulder.
                    var wrist = poser.Arm(racketArm, poser.Trunk(new Vector3(-s * .11f, .29f, -.21f)), new Vector3(s, -.7f, -.1f));
                    poser.Arm(freeArm, poser.Trunk(new Vector3(s * .09f, .37f, -.235f)), new Vector3(-s, -.7f, -.1f));
                    poser.Racket(wrist, new Vector3(-s * .60f, .80f, .02f), Lens);
                    break;
                }
                case MatchIntroStance.RacketSpin:
                {
                    var wrist = poser.Arm(racketArm, poser.Trunk(new Vector3(s * .15f, .14f, -.24f)), new Vector3(s, -.4f, .5f));
                    poser.Arm(freeArm, poser.Trunk(new Vector3(-s * .24f, .08f, -.10f)), new Vector3(-s, -.4f, .6f));
                    float u = Mathf.Clamp01((time - SpinFrom) / SpinSeconds);
                    float spun = SpinDegrees * (1 - (1 - u) * (1 - u) * (1 - u));
                    poser.Racket(wrist, new Vector3(-s * .72f, .56f, -.40f), Lens, spun);
                    break;
                }
                case MatchIntroStance.OwnsTheT:
                {
                    // Santi: the racket points at the floor in front of him and taps toward it twice, the other hand on the hip.
                    float tap = BossGestures.Taps(time - TapFrom);
                    var wrist = poser.Arm(racketArm, poser.Trunk(new Vector3(s * .20f, .04f - .07f * tap, -.17f)), new Vector3(s, -.3f, .4f));
                    poser.Arm(freeArm, poser.Trunk(new Vector3(-s * .19f, .10f, -.06f)), new Vector3(-s, 0, .35f));
                    poser.Racket(wrist, new Vector3(-s * .12f, -1, -.20f), Lens);
                    break;
                }
                default:
                {
                    // On guard: racket up in front, the free hand by its throat.
                    var wrist = poser.Arm(racketArm, poser.Trunk(new Vector3(s * .13f, .24f, -.22f)), new Vector3(s, -.8f, .3f));
                    poser.Arm(freeArm, poser.Trunk(new Vector3(-s * .07f, .26f, -.27f)), new Vector3(-s, -.8f, .3f));
                    poser.Racket(wrist, new Vector3(-s * .36f, .86f, -.36f), Lens);
                    break;
                }
            }
        }
    }
}

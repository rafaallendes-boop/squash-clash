using UnityEngine;

namespace SquashClash.Runtime.Visual
{
    // The arms and the racket of a figure that is already drawn, for the poses that move them afterwards in the same frame: the match
    // celebration and the boss gestures. Figure space; arm 0 is the one on -x («L»). The body is CharacterView's: same bones, same grip.
    internal sealed class FigureArms
    {
        private const float UpperArm = .27f, Forearm = .26f, GripBack = .32f;
        public readonly Transform Racket;
        private readonly Transform[] upper = new Transform[2], lower = new Transform[2];

        public FigureArms(Transform figure)
        {
            Racket = figure.Find("Racket");
            for (int i = 0; i < 2; i++)
            {
                string side = i == 0 ? "L" : "R";
                upper[i] = figure.Find("UpperArm" + side);
                lower[i] = figure.Find("Forearm" + side);
            }
        }

        public Vector3 Shoulder(int arm) => upper[arm].localPosition;

        public Vector3 Wrist(int arm) => lower[arm].localPosition + lower[arm].localRotation * Vector3.up * lower[arm].localScale.y;

        // Moves an arm from where it was drawn toward a wrist target, from the shoulder it already has.
        public void Reach(int arm, Vector3 target, Vector3 elbowHint, float weight)
        {
            var shoulder = Shoulder(arm);
            var hint = Vector3.Slerp((lower[arm].localPosition - shoulder).normalized, elbowHint.normalized, weight);
            var elbow = VisualKit.Joint(shoulder, Vector3.Lerp(Wrist(arm), target, weight), UpperArm, Forearm, hint, out var wrist);
            VisualKit.Bone(upper[arm], shoulder, elbow);
            VisualKit.Bone(lower[arm], elbow, wrist, VisualKit.InsideOfElbow(shoulder, elbow));
        }

        // The racket hangs from the wrist along its handle, so the grip never slips.
        public void Hold(int arm, Vector3 aim, Vector3 face, float weight)
        {
            var flat = face - aim * Vector3.Dot(face, aim);
            var target = Quaternion.LookRotation(aim, flat.sqrMagnitude > 1e-4f ? flat : Vector3.up);
            var turn = Quaternion.Slerp(Racket.localRotation, target, weight);
            Racket.SetLocalPositionAndRotation(Wrist(arm) + turn * Vector3.forward * GripBack, turn);
        }
    }
}

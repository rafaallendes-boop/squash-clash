using UnityEngine;

namespace SquashClash.Runtime.Visual
{
    // Places the pieces of a figure from its hip, trunk, hands, racket and feet (spec 2026-12-21-match-intro-vs-psa, §4.2): shared by the
    // intro's poses and the match celebration. Figure space, as CharacterView draws it: the floor at y 0 and the front toward -z, so the
    // arm on -x (index 0, the parts named «L») is the player's right arm. The body is CharacterView's: the same bones and joints.
    // A piece it does not find is left alone.
    internal sealed class AthletePoser
    {
        private const float Thigh = .40f, Shin = .40f, UpperArm = .27f, Forearm = .26f, GripBack = .32f;
        private const float HipJoint = .095f, ShoulderSide = .205f, ShoulderHeight = .50f, HeadHeight = .745f;

        private readonly Transform torso, head, racket;
        private readonly Transform[] thigh = new Transform[2], shin = new Transform[2], shoe = new Transform[2],
            upper = new Transform[2], lower = new Transform[2];
        private Vector3 hip;
        private Quaternion spine = Quaternion.identity;

        public AthletePoser(Transform figure)
        {
            torso = figure.Find("Torso"); head = figure.Find("Head"); racket = figure.Find("Racket");
            for (int i = 0; i < 2; i++)
            {
                string side = i == 0 ? "L" : "R";
                thigh[i] = figure.Find("Thigh" + side); shin[i] = figure.Find("Shin" + side); shoe[i] = figure.Find("Shoe" + side);
                upper[i] = figure.Find("UpperArm" + side); lower[i] = figure.Find("Forearm" + side);
            }
        }

        public static float Sign(int side) => side == 0 ? -1 : 1;
        public Vector3 Shoulder(int side) => hip + spine * new Vector3(Sign(side) * ShoulderSide, ShoulderHeight, 0);
        // A point of the trunk, from the hip.
        public Vector3 Trunk(Vector3 local) => hip + spine * local;

        // The trunk goes first: the shoulders and the hip joints hang from it.
        public void Body(Vector3 hipAt, Quaternion spineTurn, Quaternion headTurn)
        {
            hip = hipAt; spine = spineTurn;
            if (torso != null) torso.SetLocalPositionAndRotation(hip, spine);
            if (head != null) head.SetLocalPositionAndRotation(hip + spine * new Vector3(0, HeadHeight, 0), headTurn);
        }

        public void Leg(int side, Vector3 foot, Vector3 kneeHint)
        {
            if (thigh[side] == null || shin[side] == null) return;
            var joint = hip + new Vector3(Sign(side) * HipJoint, 0, 0);
            var knee = VisualKit.Joint(joint, foot, Thigh, Shin, kneeHint, out var ankle);
            VisualKit.Bone(thigh[side], joint, knee); VisualKit.Bone(shin[side], knee, ankle);
            if (shoe[side] != null) shoe[side].SetLocalPositionAndRotation(ankle + new Vector3(0, -.03f, -.05f), Quaternion.identity);
        }

        // Returns where the wrist ends up: the target, or as close as the arm reaches.
        public Vector3 Arm(int side, Vector3 hand, Vector3 elbowHint)
        {
            var shoulder = Shoulder(side);
            var elbow = VisualKit.Joint(shoulder, hand, UpperArm, Forearm, elbowHint, out var wrist);
            if (upper[side] != null) VisualKit.Bone(upper[side], shoulder, elbow);
            if (lower[side] != null) VisualKit.Bone(lower[side], elbow, wrist, VisualKit.InsideOfElbow(shoulder, elbow));
            return wrist;
        }

        // The racket hangs from the wrist along `aim`, so the grip never slips. Its strings face `face`, then roll about the handle.
        public void Racket(Vector3 wrist, Vector3 aim, Vector3 face, float rollDegrees = 0)
        {
            if (racket == null) return;
            aim = aim.normalized;
            var flat = face - aim * Vector3.Dot(face, aim);
            var turn = Quaternion.LookRotation(aim, flat.sqrMagnitude > 1e-4f ? flat : Vector3.up);
            racket.SetLocalPositionAndRotation(wrist + aim * GripBack, Quaternion.AngleAxis(rollDegrees, aim) * turn);
        }
    }
}

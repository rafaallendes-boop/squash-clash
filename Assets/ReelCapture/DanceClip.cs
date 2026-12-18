using System.Collections;
using System.IO;
using NUnit.Framework;
using SquashClash.Runtime.Visual;
using UnityEngine;
using UnityEngine.TestTools;

namespace SquashClash.ReelCapture
{
    // The rival of the nick clip celebrates it on the empty court. Every part of the figure is posed here
    // (two-bone IK as the game does), facing the camera. Figure space: y from the floor, -z is the face.
    public sealed class DanceClip
    {
        private const float Seconds = 7.2f, Beat = .46f;
        private const float Thigh = .40f, Shin = .40f, UpperArm = .27f, Forearm = .26f, Grip = .32f;

        internal struct Pose
        {
            public Vector3 Hip, Spine, Head, FootL, FootR, HandR, HandF, Racket, KneeL, KneeR, ElbowR, ElbowF;
            public float Yaw;
            public static Pose Mix(Pose a, Pose b, float k) => new Pose
            {
                Hip = Vector3.Lerp(a.Hip, b.Hip, k), Spine = Vector3.Lerp(a.Spine, b.Spine, k), Head = Vector3.Lerp(a.Head, b.Head, k),
                FootL = Vector3.Lerp(a.FootL, b.FootL, k), FootR = Vector3.Lerp(a.FootR, b.FootR, k),
                HandR = Vector3.Lerp(a.HandR, b.HandR, k), HandF = Vector3.Lerp(a.HandF, b.HandF, k),
                Racket = Vector3.Slerp(a.Racket.normalized, b.Racket.normalized, k),
                KneeL = Vector3.Lerp(a.KneeL, b.KneeL, k), KneeR = Vector3.Lerp(a.KneeR, b.KneeR, k),
                ElbowR = Vector3.Lerp(a.ElbowR, b.ElbowR, k), ElbowF = Vector3.Lerp(a.ElbowF, b.ElbowF, k),
                Yaw = Mathf.Lerp(a.Yaw, b.Yaw, k)
            };
        }

        // The racket hand is on -x ("R" fields); the free hand on +x ("F").
        internal static Pose Stand() => new Pose
        {
            Hip = new Vector3(0, .78f, 0), FootL = new Vector3(-.24f, .06f, 0), FootR = new Vector3(.24f, .06f, 0),
            HandR = new Vector3(-.42f, .85f, -.12f), HandF = new Vector3(.42f, .85f, -.08f), Racket = new Vector3(-.3f, -.5f, -.8f),
            KneeL = new Vector3(-.2f, 0, -1), KneeR = new Vector3(.2f, 0, -1),
            ElbowR = new Vector3(-1, -.3f, .4f), ElbowF = new Vector3(1, -.3f, .4f)
        };

        // 1. "Look at that nick!": two hops pointing the racket at the ball, fist pumping.
        private static Pose Point(float t)
        {
            var p = Stand();
            float hop = Mathf.Abs(Mathf.Sin(Mathf.PI * t / Beat)), pump = Mathf.Abs(Mathf.Sin(Mathf.PI * t * 2 / Beat));
            p.Hip = new Vector3(-.04f, .70f + .20f * hop, 0);
            p.FootL = new Vector3(-.30f, .06f + .16f * hop, -.05f); p.FootR = new Vector3(.26f, .06f + .16f * hop, .08f);
            p.Spine = new Vector3(-12, 0, 16); p.Head = new Vector3(-8, -34, 6);
            p.HandR = new Vector3(-.56f, 1.02f + .1f * hop, -.20f); p.Racket = new Vector3(-.45f, -.8f, -.3f);
            p.HandF = new Vector3(.34f, 1.15f + .32f * pump, -.38f); p.ElbowF = new Vector3(1, -1, 0);
            return p;
        }

        // 2. The chicken: deep squat, flapping elbows, hips side to side.
        private static Pose Chicken(float t)
        {
            var p = Stand();
            float side = Mathf.Sin(Mathf.PI * t / Beat), flap = Mathf.Abs(Mathf.Sin(Mathf.PI * t * 2 / Beat)), dip = Mathf.Abs(Mathf.Cos(Mathf.PI * t / Beat));
            p.Hip = new Vector3(.17f * side, .52f + .10f * dip, 0);
            p.FootL = new Vector3(-.40f, .06f, 0); p.FootR = new Vector3(.40f, .06f, 0);
            p.KneeL = new Vector3(-1, 0, -.6f); p.KneeR = new Vector3(1, 0, -.6f);
            p.Spine = new Vector3(-10, 14 * side, -14 * side); p.Head = new Vector3(18 * flap - 8, 0, 20 * side);
            float shoulder = p.Hip.y + .46f;
            p.HandR = new Vector3(-.24f + .17f * side, shoulder - .12f + .10f * flap, -.16f);
            p.HandF = new Vector3(.24f + .17f * side, shoulder - .12f + .10f * flap, -.16f);
            p.ElbowR = new Vector3(-1, -1 + 1.9f * flap, .1f); p.ElbowF = new Vector3(1, -1 + 1.9f * flap, .1f);
            p.Racket = new Vector3(-.7f, .2f + .5f * flap, -.3f);
            return p;
        }

        // 3. Air guitar with the racket: leaning back, one leg kicking, head banging.
        private static Pose Guitar(float t)
        {
            var p = Stand();
            float strum = Mathf.Sin(Mathf.PI * t * 4 / Beat), bang = Mathf.Abs(Mathf.Sin(Mathf.PI * t / Beat)), kick = Mathf.Max(0, Mathf.Sin(Mathf.PI * t / (Beat * 2)));
            p.Hip = new Vector3(0, .66f + .07f * bang, .04f);
            p.FootL = new Vector3(-.34f, .06f, .10f);
            p.FootR = new Vector3(.30f + .22f * kick, .06f + .42f * kick, -.10f - .34f * kick);
            p.KneeL = new Vector3(-1, 0, -1); p.KneeR = new Vector3(.6f, .4f, -1);
            p.Spine = new Vector3(20, -18, 8); p.Head = new Vector3(-20 + 34 * bang, 10, -8);
            p.HandR = new Vector3(-.14f, p.Hip.y + .12f, -.36f);
            p.Racket = new Vector3(-.85f, .50f, -.1f); p.ElbowR = new Vector3(-1, -.2f, .2f);
            p.HandF = new Vector3(.16f, p.Hip.y + .20f + .13f * strum, -.40f); p.ElbowF = new Vector3(1, -.2f, .1f);
            return p;
        }

        // 4. Jumping spin, both arms up.
        private static Pose Spin(float t, float length)
        {
            var p = Stand();
            float k = Mathf.Clamp01(t / length), jump = Mathf.Sin(Mathf.PI * k);
            p.Yaw = 360 * Mathf.SmoothStep(0, 1, k);
            p.Hip = new Vector3(0, .72f + .42f * jump, 0);
            p.FootL = new Vector3(-.22f, .06f + .55f * jump, .12f * jump); p.FootR = new Vector3(.22f, .06f + .28f * jump, -.10f * jump);
            p.KneeL = new Vector3(-.5f, 0, -1); p.KneeR = new Vector3(.5f, 0, -1);
            p.HandR = new Vector3(-.38f, p.Hip.y + .98f, -.05f); p.HandF = new Vector3(.38f, p.Hip.y + .98f, -.05f);
            p.Racket = new Vector3(-.35f, 1, -.1f); p.Head = new Vector3(14, 0, 0);
            return p;
        }

        // 5. Down on one knee, racket to the sky, pointing at the camera.
        private static Pose Finale(float t)
        {
            var p = Stand();
            float pulse = Mathf.Sin(Mathf.PI * t / Beat);
            p.Hip = new Vector3(.02f, .47f + .012f * pulse, .02f);
            p.FootL = new Vector3(-.36f, .06f, -.34f); p.FootR = new Vector3(.24f, .09f, .50f);
            p.KneeL = new Vector3(-.3f, .6f, -1); p.KneeR = new Vector3(.1f, -1, -.5f);
            p.Spine = new Vector3(8, -10, 7); p.Head = new Vector3(8 + 3 * pulse, 8, -10);
            p.HandR = new Vector3(-.52f, 1.45f, -.05f); p.Racket = new Vector3(-.3f, 1, -.05f);
            p.HandF = new Vector3(.20f, .98f, -.58f - .03f * pulse); p.ElbowF = new Vector3(1, -.6f, 0);
            return p;
        }

        private static Pose At(float t)
        {
            float[] start = { 0f, 1.40f, 3.10f, 4.60f, 5.55f };
            Pose Section(int i) => i == 0 ? Point(t) : i == 1 ? Chicken(t - start[1]) : i == 2 ? Guitar(t - start[2])
                : i == 3 ? Spin(t - start[3], start[4] - start[3]) : Finale(t - start[4]);
            int n = 0;
            while (n < start.Length - 1 && t >= start[n + 1]) n++;
            var pose = Section(n);
            if (n == 0) return pose;
            float blend = Mathf.SmoothStep(0, 1, (t - start[n]) / .20f);
            if (blend >= 1) return pose;
            var previous = Section(n - 1);
            if (n == 4) previous.Yaw = 0; // the spin ends a whole turn later: same facing
            return Pose.Mix(previous, pose, blend);
        }

        internal static void Apply(Transform figure, Pose p)
        {
            Transform Part(string name) => figure.Find(name);
            figure.localRotation = Quaternion.Euler(0, 180 + p.Yaw, 0); // face the camera
            var spine = Quaternion.Euler(p.Spine);
            Part("Torso").SetLocalPositionAndRotation(p.Hip, spine);
            var headAt = p.Hip + spine * new Vector3(0, .745f, 0);
            Part("Head").SetLocalPositionAndRotation(headAt, spine * Quaternion.Euler(p.Head));
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? -1 : 1;
                string side = i == 0 ? "L" : "R";
                var joint = p.Hip + new Vector3(s * .095f, 0, 0);
                var knee = VisualKit.Joint(joint, i == 0 ? p.FootL : p.FootR, Thigh, Shin, i == 0 ? p.KneeL : p.KneeR, out var ankle);
                VisualKit.Bone(Part("Thigh" + side), joint, knee);
                VisualKit.Bone(Part("Shin" + side), knee, ankle);
                Part("Shoe" + side).localPosition = ankle + new Vector3(0, -.03f, -.05f);
                var shoulder = p.Hip + spine * new Vector3(s * .205f, .50f, 0);
                var elbow = VisualKit.Joint(shoulder, i == 0 ? p.HandR : p.HandF, UpperArm, Forearm, i == 0 ? p.ElbowR : p.ElbowF, out var wrist);
                VisualKit.Bone(Part("UpperArm" + side), shoulder, elbow);
                VisualKit.Bone(Part("Forearm" + side), elbow, wrist);
                if (i != 0) continue;
                var aim = p.Racket.normalized;
                var face = Vector3.back - aim * Vector3.Dot(Vector3.back, aim);
                Part("Racket").SetLocalPositionAndRotation(wrist + aim * Grip,
                    Quaternion.LookRotation(aim, face.sqrMagnitude > .02f ? face : Vector3.up));
            }
        }

        [UnityTest] public IEnumerator Record()
        {
            var stage = new ReelStage();
            yield return stage.Boot(Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Logs", "reel", "baile"));
            var dancer = stage.Athlete("Dancer", false);
            var floor = new Vector3(1.55f, 0, 4.3f);
            dancer.transform.parent.position = floor + Vector3.up * .9f;
            // The ball of the nick, resting on the floor beside the dancer.
            var rest = new Vector3(.82f, .045f, 4.75f);
            stage.Ball.position = rest;
            stage.Ball.localScale = Vector3.one * .09f;

            var ringObject = new GameObject("Ball ring");
            ringObject.transform.SetParent(stage.Root, false);
            var ring = ringObject.AddComponent<LineRenderer>();
            ring.sharedMaterial = VisualKit.NewFx("Reel ring", Color.white, true, Texture2D.whiteTexture);
            ring.positionCount = 36; ring.loop = true;

            Color[] colours = { new Color(1f, .9f, .25f), new Color(.95f, .34f, .27f), new Color(.2f, .85f, .75f), new Color(.6f, .4f, .9f), Color.white };
            var materials = new Material[colours.Length];
            for (int i = 0; i < colours.Length; i++) materials[i] = VisualKit.NewFx("Confetti", colours[i], false, Texture2D.whiteTexture);
            var mesh = VisualKit.FloorQuad("Confetti");
            var confetti = new Transform[150];
            var seeds = new Vector4[confetti.Length];
            for (int i = 0; i < confetti.Length; i++)
            {
                confetti[i] = VisualKit.Part("Confetti", stage.Root, mesh, materials[i % materials.Length]).transform;
                seeds[i] = new Vector4(Random.Range(-1.7f, 1.7f), Random.Range(3.0f, 6.2f), Random.Range(-1.6f, .6f), Random.value);
            }

            for (int frame = 0; frame < Mathf.RoundToInt(Seconds * ReelStage.Fps); frame++)
            {
                float t = frame / (float)ReelStage.Fps;
                Apply(dancer.transform, At(t));
                float pulse = Mathf.Repeat(t / .92f, 1);
                for (int i = 0; i < ring.positionCount; i++)
                {
                    float a = Mathf.PI * 2 * i / ring.positionCount;
                    ring.SetPosition(i, rest + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (.08f + .22f * pulse) + Vector3.down * .03f);
                }
                ring.widthMultiplier = .03f;
                ring.startColor = ring.endColor = new Color(.95f, 1f, .3f, 1 - pulse);
                for (int i = 0; i < confetti.Length; i++)
                {
                    var seed = seeds[i];
                    float age = t - 1.2f - seed.w * 1.6f;
                    confetti[i].gameObject.SetActive(age >= 0);
                    if (age < 0) continue;
                    float height = Mathf.Repeat(seed.y - age * (.75f + seed.w * .5f), 3.6f);
                    confetti[i].position = floor + new Vector3(seed.x + .12f * Mathf.Sin(age * 3 + i), height, seed.z);
                    confetti[i].rotation = Quaternion.Euler(70 + 60 * Mathf.Sin(age * 5 + i), i * 37 + age * 140, age * 90);
                    confetti[i].localScale = new Vector3(.035f, 1, .06f);
                }
                // Wide enough for the whole body, racket and jumps; a slow push in.
                float push = Mathf.SmoothStep(0, 1, t / Seconds);
                stage.Look(new Vector3(1.55f, 1.55f, Mathf.Lerp(10.7f, 10.1f, push)), new Vector3(1.55f, 1.2f, floor.z), 35);
                stage.Crowd(t, .8f, Mathf.Repeat(t, 2.4f));
                yield return stage.Shoot();
            }
            yield return stage.Shutdown();
        }
    }
}

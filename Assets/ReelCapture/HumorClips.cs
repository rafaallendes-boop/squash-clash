using System.Collections;
using System.IO;
using NUnit.Framework;
using SquashClash.Core.Shot;
using SquashClash.Runtime.Visual;
using UnityEngine;
using UnityEngine.TestTools;
using Pose = SquashClash.ReelCapture.DanceClip.Pose;

namespace SquashClash.ReelCapture
{
    // Two staged jokes: "tin on match ball" and "the accidental boast". Same stage and poses as the dance.
    public sealed class HumorClips
    {
        private static readonly Vector3 Spot = new Vector3(3.2f, 0, 4.3f);
        private static float S(float a, float b, float t) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, t));
        private static string Out(string name) => Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Logs", "reel", name);

        private static Vector3 Path3(float t, float[] times, Vector3[] points, float arc)
        {
            int i = 0;
            while (i < times.Length - 2 && t >= times[i + 1]) i++;
            float k = Mathf.InverseLerp(times[i], times[i + 1], t);
            return Vector3.Lerp(points[i], points[i + 1], k) + Vector3.up * (arc * Mathf.Sin(Mathf.PI * k));
        }

        private static Pose Kneel(float y)
        {
            var p = DanceClip.Stand();
            p.Hip = new Vector3(0, y, 0);
            p.FootL = new Vector3(-.24f, .09f, .46f); p.FootR = new Vector3(.24f, .09f, .46f);
            p.KneeL = new Vector3(-.15f, -1, -.7f); p.KneeR = new Vector3(.15f, -1, -.7f);
            return p;
        }

        private static Pose Tin(float t)
        {
            var shock = DanceClip.Stand();
            shock.Head = new Vector3(-6, 0, 0);
            var down = Kneel(.44f);
            down.Spine = new Vector3(-10, 0, 0); down.Head = new Vector3(-22, 0, 0);
            var head = Kneel(.44f);
            float shake = Mathf.Sin(t * 14);
            head.HandR = new Vector3(-.19f, 1.22f, -.10f); head.HandF = new Vector3(.19f, 1.22f, -.10f);
            head.ElbowR = new Vector3(-1, 0, -.3f); head.ElbowF = new Vector3(1, 0, -.3f);
            head.Racket = new Vector3(-.7f, .5f, .5f); head.Spine = new Vector3(-14, 8 * shake, 0); head.Head = new Vector3(-20, 22 * shake, 0);
            var sky = Kneel(.46f);
            sky.Spine = new Vector3(22, 0, 0); sky.Head = new Vector3(36, 0, 3 * shake);
            sky.HandR = new Vector3(-.66f, 1.18f, -.10f); sky.HandF = new Vector3(.66f, 1.18f, -.10f);
            sky.ElbowR = new Vector3(-.3f, -1, .2f); sky.ElbowF = new Vector3(.3f, -1, .2f); sky.Racket = new Vector3(-1, .1f, 0);
            var p = Pose.Mix(shock, down, S(4.4f, 5.3f, t));
            p = Pose.Mix(p, head, S(5.7f, 6.1f, t));
            return Pose.Mix(p, sky, S(7.3f, 7.9f, t));
        }

        private static Pose Boast(float t)
        {
            var frozen = DanceClip.Stand();
            frozen.Head = new Vector3(0, 0, 12); frozen.HandR = new Vector3(-.52f, .98f, -.2f); frozen.HandF = new Vector3(.52f, .98f, -.2f);
            var shirt = DanceClip.Stand();
            float tug = Mathf.Abs(Mathf.Sin(t * 7));
            shirt.Spine = new Vector3(7, 0, 0); shirt.Head = new Vector3(14, -14, 0);
            shirt.HandR = new Vector3(-.11f, 1.20f - .08f * tug, -.27f); shirt.HandF = new Vector3(.11f, 1.20f - .08f * tug, -.27f);
            shirt.ElbowR = new Vector3(-1, -.6f, 0); shirt.ElbowF = new Vector3(1, -.6f, 0); shirt.Racket = new Vector3(-1, -.15f, .2f);
            var wave = DanceClip.Stand();
            float swing = Mathf.Sin(t * 8), turn = Mathf.Sin(t * 2.4f);
            wave.Hip = new Vector3(0, .80f, 0); wave.Spine = new Vector3(8, 18 * turn, 0); wave.Head = new Vector3(10, 24 * turn, -6);
            wave.HandF = new Vector3(.52f + .14f * swing, 1.72f, -.12f); wave.ElbowF = new Vector3(1, -.6f, 0);
            wave.HandR = new Vector3(-.30f, 1.12f, -.20f); wave.Racket = new Vector3(-.2f, .9f, .5f);
            var p = Pose.Mix(frozen, shirt, S(4.5f, 4.9f, t));
            return Pose.Mix(p, wave, S(6.4f, 6.8f, t));
        }

        private static IEnumerator Run(string folder, bool boast)
        {
            var stage = new ReelStage();
            yield return stage.Boot(Out(folder));
            var titan = stage.Athlete("Titan", false);
            var other = stage.Athlete("Other", true);
            var ringObject = new GameObject("Ring");
            ringObject.transform.SetParent(stage.Root, false);
            var ring = ringObject.AddComponent<LineRenderer>();
            ring.sharedMaterial = VisualKit.NewFx("Reel ring", Color.white, true, Texture2D.whiteTexture);
            ring.positionCount = 36; ring.loop = true; ring.enabled = false;

            float hit = .7f, cut = boast ? 3.6f : 3.6f;
            var from = boast ? new Vector3(1.7f, .85f, 5.6f) : new Vector3(3.5f, .8f, 5.0f);
            var times = boast ? new[] { 0f, .7f, 1.2f, 2.0f, 2.5f, 2.9f, 3.6f } : new[] { 0f, .7f, 1.35f, 2.3f, 3.6f };
            var points = boast
                ? new[] { new Vector3(3, 1.6f, .3f), from, new Vector3(.05f, 1.5f, 3.6f), new Vector3(4.7f, .75f, .05f),
                    new Vector3(5.6f, .04f, 1.1f), new Vector3(6.0f, .12f, 1.5f), new Vector3(6.3f, .04f, 2.1f) }
                : new[] { new Vector3(3, 1.6f, .3f), from, new Vector3(3.15f, .30f, .04f), new Vector3(3.05f, .04f, .8f), new Vector3(3.0f, .04f, 1.2f) };
            bool struck = false; float previous = 0;
            for (int frame = 0; frame < 9 * ReelStage.Fps; frame++)
            {
                float t = frame / (float)ReelStage.Fps;
                // The tin goes into slow motion around the impact.
                float s = boast ? t : t < 1.0f ? t : t < 2.6f ? Mathf.Lerp(1.0f, 1.55f, (t - 1.0f) / 1.6f) : 1.55f + (t - 2.6f);
                bool front = t >= cut;
                titan.gameObject.SetActive(true);
                other.gameObject.SetActive(!front);
                if (!front)
                {
                    titan.transform.parent.position = new Vector3(from.x + .7f, .9f, from.z + .35f);
                    // The other player leans the wrong way on the boast.
                    other.transform.parent.position = Vector3.Lerp(new Vector3(4.6f, .9f, 6.2f),
                        boast ? new Vector3(1.6f, .9f, 4.6f) : new Vector3(4.6f, .9f, 5.6f), S(1.0f, 2.1f, s));
                    if (!struck && s >= hit) { struck = true; titan.ShowRivalSwing(StrokeSide.Drive, true, false, 0); }
                    float dt = Mathf.Max(s - previous, 1f / 240);
                    titan.Animate(dt); other.Animate(dt);
                    stage.Ball.position = Path3(s, times, points, .18f);
                    stage.Ball.localScale = Vector3.one * .09f;
                    if (boast) stage.LookAsGame(.66f, 4.5f);
                    else if (t < 1.0f) stage.LookAsGame(.66f, 4.5f);
                    else
                    {
                        float push = S(1.0f, 2.8f, t);
                        stage.Look(Vector3.Lerp(new Vector3(4.6f, 1.2f, 3.6f), new Vector3(3.9f, .7f, 2.1f), push), new Vector3(3.1f, .35f, .1f), 46);
                        titan.gameObject.SetActive(false); other.gameObject.SetActive(false);
                    }
                }
                else
                {
                    foreach (var line in titan.GetComponentsInChildren<LineRenderer>()) line.enabled = false;
                    titan.transform.parent.position = Spot + Vector3.up * .9f;
                    DanceClip.Apply(titan.transform, boast ? Boast(t) : Tin(t));
                    stage.Ball.position = boast ? new Vector3(2.35f, .045f, 4.9f) : new Vector3(3.9f, .045f, 4.7f);
                    float push = S(cut, 9, t);
                    stage.Look(new Vector3(3.2f, 1.6f, Mathf.Lerp(10.4f, 9.4f, push)), new Vector3(3.2f, 1.1f, Spot.z), 35);
                }
                previous = s;
                // Red flash on the tin.
                float age = t - 2.25f;
                ring.enabled = !boast && !front && age >= 0 && age < .9f;
                if (ring.enabled)
                {
                    float radius = .08f + .7f * Mathf.Sqrt(age / .9f);
                    for (int i = 0; i < ring.positionCount; i++)
                    {
                        float a = Mathf.PI * 2 * i / ring.positionCount;
                        ring.SetPosition(i, new Vector3(3.15f + Mathf.Cos(a) * radius, Mathf.Max(.01f, .30f + Mathf.Sin(a) * radius), .03f));
                    }
                    ring.widthMultiplier = .07f * (1 - age / .9f);
                    ring.startColor = ring.endColor = new Color(1f, .25f, .2f, 1 - age / .9f);
                }
                stage.Crowd(t, boast && t > 6.4f ? .8f : 0, Mathf.Repeat(t, 2.4f));
                yield return stage.Shoot();
            }
            yield return stage.Shutdown();
        }

        [UnityTest] public IEnumerator RecordTin() => Run("tin", false);
        [UnityTest] public IEnumerator RecordBoast() => Run("boast", true);
    }
}

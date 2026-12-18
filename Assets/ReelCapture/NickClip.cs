using System.Collections;
using System.IO;
using NUnit.Framework;
using SquashClash.Core.Shot;
using SquashClash.Runtime.Visual;
using UnityEngine;
using UnityEngine.TestTools;

namespace SquashClash.ReelCapture
{
    // Staged rally: the rival drives into the front corner and the ball dies in the nick of the x=0 side wall.
    // "s" is the time of the play; the output clock maps onto it with a slow motion around the nick.
    public sealed class NickClip
    {
        private const float Hit = .60f, Front = 1.05f, Nick = 1.60f, Seconds = 4.9f;
        private static readonly Vector3 Contact = new Vector3(1.55f, .80f, 5.55f), Wall = new Vector3(.52f, .92f, .03f),
            Corner = new Vector3(.035f, .035f, 2.35f), Rest = new Vector3(2.75f, .03f, 3.55f);

        private static float Play(float t)
        {
            if (t < 1.20f) return t;                                               // real time: hit and front wall
            if (t < 2.70f) return Mathf.Lerp(1.20f, Nick, (t - 1.20f) / 1.50f);    // slow motion into the nick
            if (t < 3.60f) return Mathf.Lerp(Nick, 1.95f, (t - 2.70f) / .90f);     // the ball comes out flat
            return 1.95f + (t - 3.60f);
        }

        private static Vector3 BallAt(float s)
        {
            if (s < Hit) // the previous ball arriving to the rival
                return Vector3.Lerp(new Vector3(3.1f, 1.7f, .4f), Contact, s / Hit) + Vector3.up * (.35f * Mathf.Sin(Mathf.PI * s / Hit));
            if (s < Front)
            {
                float k = (s - Hit) / (Front - Hit);
                return Vector3.Lerp(Contact, Wall, k) + Vector3.up * (.22f * Mathf.Sin(Mathf.PI * k));
            }
            if (s < Nick)
            {
                float k = (s - Front) / (Nick - Front);
                var p = Vector3.Lerp(Wall, Corner, k);
                p.y = Mathf.Lerp(Wall.y, Corner.y, k * k) + .12f * Mathf.Sin(Mathf.PI * k);
                return p;
            }
            // Out of the nick: no bounce, it rolls along the floor and slows down.
            float roll = 1 - Mathf.Pow(1 - Mathf.Clamp01((s - Nick) / 1.9f), 2.2f);
            return Vector3.Lerp(Corner, Rest, roll);
        }

        private static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * (3 - 2 * t); }

        [UnityTest] public IEnumerator Record()
        {
            var stage = new ReelStage();
            yield return stage.Boot(Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Logs", "reel", "nick"));
            var rival = stage.Athlete("Rival", false);
            var defender = stage.Athlete("Defender", true);

            var trailObject = new GameObject("Ball trail");
            trailObject.transform.SetParent(stage.Root, false);
            var trail = trailObject.AddComponent<LineRenderer>();
            trail.sharedMaterial = VisualKit.NewFx("Reel trail", Color.white, true, Texture2D.whiteTexture);
            trail.positionCount = 14; trail.numCapVertices = 4;
            trail.widthCurve = AnimationCurve.Linear(0, 0, 1, .075f);

            var ringObject = new GameObject("Nick ring");
            ringObject.transform.SetParent(stage.Root, false);
            var ring = ringObject.AddComponent<LineRenderer>();
            ring.sharedMaterial = trail.sharedMaterial;
            ring.positionCount = 40; ring.loop = true; ring.enabled = false;

            var sparks = new Transform[18];
            var sparkMesh = VisualKit.FloorQuad("Reel spark");
            var sparkMaterial = VisualKit.NewFx("Reel spark", new Color(1f, .92f, .45f, 1f), true);
            var directions = new Vector3[sparks.Length];
            for (int i = 0; i < sparks.Length; i++)
            {
                sparks[i] = VisualKit.Part("Spark", stage.Root, sparkMesh, sparkMaterial).transform;
                sparks[i].gameObject.SetActive(false);
                directions[i] = new Vector3(Random.Range(.15f, 1f), Random.Range(.1f, .9f), Random.Range(-1f, 1f)).normalized * Random.Range(.5f, 1.5f);
            }

            float previous = 0; bool struck = false;
            for (int frame = 0; frame < Mathf.RoundToInt(Seconds * ReelStage.Fps); frame++)
            {
                float t = frame / (float)ReelStage.Fps, s = Play(t), dt = frame == 0 ? 1f / ReelStage.Fps : s - previous;
                previous = s;

                // Rival: steps into the ball, strikes and returns toward the T.
                var at = Vector3.Lerp(new Vector3(2.35f, .9f, 6.05f), new Vector3(1.95f, .9f, 5.75f), Smooth(s / Hit));
                at = Vector3.Lerp(at, new Vector3(4.9f, .9f, 6.4f), Smooth((s - 1.0f) / .8f));
                rival.transform.parent.position = at;
                // Defender: waits behind, then chases the corner and arrives late.
                defender.transform.parent.position = Vector3.Lerp(new Vector3(3.9f, .9f, 6.0f), new Vector3(1.45f, .9f, 3.15f), Smooth((s - .95f) / 1.0f));
                // Late lunge toward the nick: the whole figure tips over its feet.
                float lunge = Smooth((s - 1.55f) / .45f);
                defender.transform.localRotation = Quaternion.Euler(-24 * lunge, 0, -14 * lunge);

                var ball = BallAt(s);
                stage.Ball.position = ball;
                stage.Ball.localScale = Vector3.one * .066f;
                if (!struck && s >= Hit) { struck = true; rival.ShowRivalSwing(StrokeSide.Drive, true, false, 0); }
                rival.Animate(dt);
                rival.gameObject.SetActive(t < 1.20f); // out of the corner camera's way after the cut
                defender.Animate(dt);

                for (int i = 0; i < trail.positionCount; i++)
                    trail.SetPosition(i, BallAt(Mathf.Max(0, s - (trail.positionCount - 1 - i) * .011f)));
                trail.startColor = new Color(.9f, 1f, .2f, 0);
                trail.endColor = new Color(.9f, 1f, .2f, s > Hit ? .7f : .25f);

                float age = t - 2.70f; // the nick on the output clock
                ring.enabled = age >= 0 && age < .8f;
                if (ring.enabled)
                {
                    float radius = .06f + .85f * Mathf.Sqrt(age / .8f);
                    for (int i = 0; i < ring.positionCount; i++)
                    {
                        float a = Mathf.PI * 2 * i / ring.positionCount;
                        ring.SetPosition(i, new Vector3(Mathf.Max(.01f, Corner.x + Mathf.Cos(a) * radius), .012f, Corner.z + Mathf.Sin(a) * radius));
                    }
                    ring.widthMultiplier = .06f * (1 - age / .8f);
                    ring.startColor = ring.endColor = new Color(1f, .9f, .35f, 1 - age / .8f);
                }
                for (int i = 0; i < sparks.Length; i++)
                {
                    bool alive = age >= 0 && age < .6f;
                    sparks[i].gameObject.SetActive(alive);
                    if (!alive) continue;
                    var p = Corner + directions[i] * (age * 1.1f) + Vector3.down * (1.6f * age * age);
                    p.y = Mathf.Max(.02f, p.y);
                    sparks[i].position = p;
                    sparks[i].rotation = stage.Camera.transform.rotation * Quaternion.Euler(-90, 0, 0);
                    sparks[i].localScale = Vector3.one * (.11f * (1 - age / .6f));
                }

                if (t < 1.20f) // behind the court, like the game
                    stage.LookAsGame(Mathf.Lerp(.72f, .62f, Smooth(t / 1.2f)), 4.5f);
                else
                {
                    // Low camera next to the corner; it pushes in, then pulls back to follow the roll.
                    float push = Smooth((t - 1.2f) / 1.5f), follow = Smooth((t - 2.95f) / 1.3f);
                    var from = Vector3.Lerp(new Vector3(3.3f, 2.0f, 6.6f), new Vector3(2.45f, 1.15f, 5.1f), push);
                    var look = Vector3.Lerp(new Vector3(.55f, .55f, 1.5f), new Vector3(.45f, .3f, 2.2f), push);
                    from = Vector3.Lerp(from, new Vector3(2.9f, 1.9f, 8.3f), follow);
                    look = Vector3.Lerp(look, new Vector3(1.6f, .45f, 2.9f), follow);
                    if (age >= 0 && age < .25f) from += new Vector3(Mathf.Sin(age * 90), Mathf.Cos(age * 70), 0) * (.035f * (1 - age / .25f));
                    stage.Look(from, look, 44);
                }
                stage.Crowd(t, age >= 0 ? .7f : 0, Mathf.Max(0, age));
                yield return stage.Shoot();
            }
            yield return stage.Shutdown();
        }
    }
}

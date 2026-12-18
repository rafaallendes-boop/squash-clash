using System.Collections;
using System.IO;
using NUnit.Framework;
using SquashClash.Runtime.Visual;
using UnityEngine;
using UnityEngine.TestTools;
using Pose = SquashClash.ReelCapture.DanceClip.Pose;

namespace SquashClash.ReelCapture
{
    // "The warm up" and "the trip". Both figures are posed by hand. Yaw 180 faces the front wall, 0 faces the camera.
    public sealed class GagClips
    {
        private static float S(float a, float b, float t) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, t));
        private static string Out(string name) => Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Logs", "reel", name);
        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        private static Pose Facing(float yaw) { var p = DanceClip.Stand(); p.Yaw = yaw; return p; }

        // Drives down the wall, one swing per period.
        private static Pose Driver(float phase)
        {
            var back = Facing(180);
            back.Hip = V(-.05f, .70f, 0); back.FootL = V(-.34f, .06f, -.15f); back.FootR = V(.30f, .06f, .12f);
            back.Spine = V(-14, -35, 0); back.HandR = V(-.52f, 1.25f, .30f); back.Racket = V(-.5f, .6f, .7f); back.HandF = V(.30f, 1.0f, -.35f);
            var through = back;
            through.Spine = V(-20, 25, 0); through.HandR = V(-.20f, 1.05f, -.50f); through.Racket = V(.2f, .5f, -.9f); through.HandF = V(.45f, .95f, .15f);
            // contact at phase 0: follow through, recover, take back.
            return phase < .45f ? Pose.Mix(back, through, S(0, .16f, phase)) : Pose.Mix(through, back, S(.45f, .8f, phase));
        }

        private static Pose Ready(float t, float k)
        {
            var p = Facing(180);
            float bounce = Mathf.Abs(Mathf.Sin(t * 9)), depth = .10f * k;
            p.Hip = V(.05f * Mathf.Sin(t * 4.5f) * k, .66f - depth + .05f * bounce, 0);
            p.FootL = V(-.30f - .07f * k, .06f, 0); p.FootR = V(.30f + .07f * k, .06f, 0);
            p.KneeL = V(-.5f, 0, -1); p.KneeR = V(.5f, 0, -1);
            p.Spine = V(-18 - 8 * k, 0, 0); p.Head = V(12, 14, 0);
            float h = p.Hip.y;
            p.HandR = V(-.20f, h + .38f, -.46f); p.HandF = V(.16f, h + .32f, -.44f); p.Racket = V(.15f, .8f, -.55f);
            return p;
        }

        private static Pose Angry(float t, float k)
        {
            var p = Facing(0);
            float stomp = Mathf.Max(0, Mathf.Sin(t * (7 + 2 * k)));
            p.Hip = V(0, .76f + (k > 2 ? .22f * Mathf.Abs(Mathf.Sin(t * 8)) : 0), 0);
            p.FootL = V(-.28f, .06f + .20f * k * stomp, -.08f * stomp); p.FootR = V(.28f, .06f, 0);
            p.Spine = V(4 + 5 * k, 0, 4 * Mathf.Sin(t * 8) * k); p.Head = V(6 * k - 4, 10 * Mathf.Sin(t * 11) * (k - .8f), 0);
            float up = .14f * k * Mathf.Abs(Mathf.Sin(t * 9));
            p.HandR = V(-.66f, .92f + .18f * k + up, -.14f); p.HandF = V(.66f, .92f + .18f * k + up, -.14f);
            p.ElbowR = V(-.3f, -1, .2f); p.ElbowF = V(.3f, -1, .2f); p.Racket = V(-.6f, .1f + .35f * k, -.2f);
            return p;
        }

        private static Pose Calm(float k, float u)
        {
            var p = Facing(0);
            float breath = Mathf.Sin(Mathf.PI * u);
            p.Spine = V(10 * breath, 0, 0); p.Head = V(24 * breath, 0, 0);
            p.HandR = V(-.34f - .1f * breath, .85f + .35f * breath, -.2f); p.HandF = V(.34f + .1f * breath, .85f + .35f * breath, -.2f);
            return p;
        }

        private static Pose Waiter(float t)
        {
            float[] edges = { 0, 4.4f, 9.0f, 14f };
            int i = t < edges[1] ? 0 : t < edges[2] ? 1 : 2;
            float k = i == 0 ? 1 : i == 1 ? 1.7f : 2.6f, start = edges[i], length = edges[i + 1] - start, u = (t - start) / length;
            var p = Ready(t, k);
            p = Pose.Mix(p, Angry(t, k), S(.38f, .45f, u));
            p = Pose.Mix(p, Calm(k, Mathf.InverseLerp(.72f, .90f, u)), S(.70f, .76f, u));
            return Pose.Mix(p, Ready(t, i == 2 ? k : k + .7f), S(.88f, .97f, u));
        }

        private static Pose Watch(float t)
        {
            var p = Ready(t, .5f);
            p.Head = V(8, 0, 0);
            return p;
        }

        private static Pose Run(float t)
        {
            var p = Facing(-22);
            float s = Mathf.Sin(t * 15), c = Mathf.Cos(t * 15);
            p.Hip = V(0, .74f + .07f * Mathf.Abs(c), 0); p.Spine = V(-24, 0, 0); p.Head = V(18, 0, 0);
            p.FootL = V(-.13f, .06f + .26f * Mathf.Max(0, c), -.42f * s); p.FootR = V(.13f, .06f + .26f * Mathf.Max(0, -c), .42f * s);
            p.HandR = V(-.36f, 1.0f, -.25f + .2f * s); p.HandF = V(.34f, 1.0f, -.20f - .3f * s); p.Racket = V(-.4f, .3f, -.8f);
            return p;
        }

        private static Pose Runner(float t)
        {
            var flail = Facing(-22);
            float a = Mathf.Sin(t * 26);
            flail.Hip = V(0, .78f, 0); flail.Spine = V(-62, 0, 14 * a); flail.Head = V(48, 0, 0);
            flail.FootL = V(-.30f, .62f + .2f * a, .66f); flail.FootR = V(.26f, .32f - .2f * a, .58f);
            flail.HandR = V(-.70f, 1.05f + .3f * a, -.45f); flail.HandF = V(.70f, 1.05f - .3f * a, -.45f); flail.Racket = V(-.8f, .5f * a, -.4f);
            var flat = Facing(-22);
            flat.Hip = V(0, .20f, 0); flat.Spine = V(-86, 0, 0); flat.Head = V(34, 0, 14);
            flat.FootL = V(-.34f, .09f, .72f); flat.FootR = V(.30f, .30f, .62f); flat.KneeL = V(0, -1, 0); flat.KneeR = V(0, -1, .2f);
            flat.HandR = V(-.48f, .09f, -.80f); flat.HandF = V(.48f, .09f, -.80f); flat.ElbowR = V(-1, 0, 0); flat.ElbowF = V(1, 0, 0);
            flat.Racket = V(-.5f, 0, -1);
            var glare = flat;
            glare.Spine = V(-68, 14, 0); glare.Head = V(52, 62, 0); glare.HandF = V(.30f, .08f, -.55f);

            var stumble = Run(t * 1.9f);
            float w = Mathf.Sin(t * 30);
            stumble.Spine = V(-48, 0, 18 * w); stumble.Head = V(34, 20 * w, 0);
            stumble.HandR = V(-.62f, 1.15f + .45f * w, -.35f); stumble.HandF = V(.62f, 1.15f - .45f * w, -.35f); stumble.Racket = V(-.6f, w, -.4f);
            var bounce = flat;
            float kick = Mathf.Sin(Mathf.PI * Mathf.InverseLerp(3.75f, 4.6f, t));
            bounce.FootL = V(-.34f, .09f + .75f * kick, .72f - .2f * kick); bounce.FootR = V(.30f, .30f + .55f * kick, .62f - .1f * kick);

            var p = Pose.Mix(Watch(t), Run(t), S(1.55f, 1.8f, t));
            p = Pose.Mix(p, stumble, S(2.25f, 2.4f, t));
            p = Pose.Mix(p, flail, S(2.95f, 3.15f, t));
            p = Pose.Mix(p, bounce, S(3.6f, 3.75f, t));
            return Pose.Mix(p, glare, S(6.6f, 7.2f, t));
        }

        private static Pose Tripper(float t)
        {
            var foot = Facing(180);
            foot.Hip = V(.10f, .76f, 0); foot.FootL = V(-.82f, .14f, .30f); foot.KneeL = V(-.3f, 0, -1);
            foot.FootR = V(.26f, .06f, 0); foot.Spine = V(4, 0, -12); foot.Head = V(14, -40, 0);
            var whistle = Facing(0);
            float sway = Mathf.Sin(t * 3.2f), tap = Mathf.Max(0, Mathf.Sin(t * 9));
            whistle.Hip = V(.04f * sway, .80f, 0); whistle.Spine = V(8, 10 * sway, 4 * sway); whistle.Head = V(24, -34 + 8 * sway, 12 * sway);
            whistle.HandR = V(-.10f, .86f, .24f); whistle.HandF = V(.10f, .86f, .24f); whistle.Racket = V(-.6f, -.7f, .4f);
            whistle.FootR = V(.22f, .06f + .09f * tap, -.12f);
            var peek = whistle; peek.Head = V(-6, 26, 0); // a quick look at the victim
            var innocent = Facing(0);
            float no = Mathf.Sin(t * 11);
            innocent.Hip = V(0, .80f, 0); innocent.Spine = V(8, 0, 0); innocent.Head = V(4, 22 * no, 8);
            innocent.HandR = V(-.52f, 1.40f, -.28f); innocent.HandF = V(.52f, 1.40f, -.28f);
            innocent.ElbowR = V(-.6f, -1, 0); innocent.ElbowF = V(.6f, -1, 0); innocent.Racket = V(-.35f, .9f, -.2f);

            var p = Pose.Mix(Watch(t + .4f), foot, S(1.7f, 2.1f, t));
            p = Pose.Mix(p, innocent, S(3.6f, 4.0f, t));
            p = Pose.Mix(p, whistle, S(5.3f, 5.7f, t));
            p = Pose.Mix(p, peek, S(6.9f, 7.2f, t));
            p = Pose.Mix(p, innocent, S(7.7f, 8.0f, t));
            return Pose.Mix(p, whistle, S(8.9f, 9.2f, t));
        }

        private static LineRenderer Line(ReelStage stage, Material material, float width)
        {
            var go = new GameObject("Note"); go.transform.SetParent(stage.Root, false);
            var line = go.AddComponent<LineRenderer>();
            line.sharedMaterial = material; line.widthMultiplier = width; line.numCapVertices = 8; line.enabled = false;
            return line;
        }

        [UnityTest] public IEnumerator RecordWarmup()
        {
            var stage = new ReelStage();
            yield return stage.Boot(Out("warmup"));
            var driver = stage.Athlete("Driver", false);
            var waiter = stage.Athlete("Waiter", true);
            driver.transform.parent.position = V(1.35f, .9f, 5.1f);
            waiter.transform.parent.position = V(3.45f, .9f, 5.4f);
            Vector3 contact = V(.62f, .95f, 4.75f), wall = V(.45f, 1.75f, .04f);
            for (int frame = 0; frame < 14 * ReelStage.Fps; frame++)
            {
                float t = frame / (float)ReelStage.Fps, phase = Mathf.Repeat(t / 1.1f, 1);
                DanceClip.Apply(driver.transform, Driver(phase));
                DanceClip.Apply(waiter.transform, Waiter(t));
                stage.Ball.position = phase < .45f
                    ? Vector3.Lerp(contact, wall, phase / .45f) + Vector3.up * (.25f * Mathf.Sin(Mathf.PI * phase / .45f))
                    : Vector3.Lerp(wall, contact, (phase - .45f) / .55f) + Vector3.up * (.45f * Mathf.Sin(Mathf.PI * (phase - .45f) / .55f));
                stage.Ball.localScale = Vector3.one * .09f;
                stage.Look(V(2.45f, 2.45f, 11.2f), V(2.3f, .95f, 4.2f), 50);
                stage.Crowd(t, 0, 0);
                yield return stage.Shoot();
            }
            yield return stage.Shutdown();
        }

        [UnityTest] public IEnumerator RecordTrip()
        {
            var stage = new ReelStage();
            yield return stage.Boot(Out("trip"));
            var runner = stage.Athlete("Runner", true);
            var tripper = stage.Athlete("Tripper", false);
            var white = VisualKit.NewFx("Note", Color.white, false, Texture2D.whiteTexture);
            var heads = new LineRenderer[3]; var stems = new LineRenderer[3];
            for (int i = 0; i < 3; i++) { heads[i] = Line(stage, white, .11f); stems[i] = Line(stage, white, .025f); }
            Vector3 start = V(2.55f, .9f, 5.1f), stumble = V(2.25f, .9f, 5.85f), land = V(2.15f, .9f, 7.05f), other = V(3.45f, .9f, 5.15f);
            var puff = VisualKit.NewFx("Dust", new Color(.95f, .9f, .8f, .7f), false);
            var quad = VisualKit.FloorQuad("Dust");
            var dust = new Transform[12];
            for (int i = 0; i < dust.Length; i++) { dust[i] = VisualKit.Part("Dust", stage.Root, quad, puff).transform; dust[i].gameObject.SetActive(false); }
            for (int frame = 0; frame < 10 * ReelStage.Fps; frame++)
            {
                float t = frame / (float)ReelStage.Fps;
                var at = Vector3.Lerp(start, stumble, Mathf.InverseLerp(1.6f, 3.0f, t));
                at = Vector3.Lerp(at, land, 1 - Mathf.Pow(1 - Mathf.InverseLerp(3.0f, 4.3f, t), 2));
                at.y += .14f * Mathf.Abs(Mathf.Sin(Mathf.PI * 3 * Mathf.InverseLerp(2.3f, 3.0f, t))); // three frantic hops
                at.y += .95f * Mathf.Sin(Mathf.PI * Mathf.InverseLerp(3.0f, 3.7f, t));
                at.y += .22f * Mathf.Sin(Mathf.PI * Mathf.InverseLerp(3.75f, 4.15f, t));
                runner.transform.parent.position = at;
                tripper.transform.parent.position = other;
                DanceClip.Apply(runner.transform, Runner(t));
                DanceClip.Apply(tripper.transform, Tripper(t));
                // The racket flies out of the hand and clatters down ahead.
                if (t >= 3.1f)
                {
                    float k = Mathf.InverseLerp(3.1f, 4.5f, t);
                    var racket = runner.transform.Find("Racket");
                    var away = Vector3.Lerp(V(2.1f, 1.5f, 6.5f), V(3.35f, .05f, 7.6f), k);
                    away.y += .9f * Mathf.Sin(Mathf.PI * k);
                    racket.position = away;
                    racket.rotation = k < 1 ? Quaternion.Euler(k * 900, k * 500, 0) : Quaternion.Euler(0, 40, 90);
                }
                for (int i = 0; i < dust.Length; i++)
                {
                    float age = t - 3.7f;
                    dust[i].gameObject.SetActive(age >= 0 && age < .7f);
                    if (age < 0 || age >= .7f) continue;
                    float a = Mathf.PI * 2 * i / dust.Length;
                    dust[i].position = V(2.1f, .06f + age * .35f, 6.6f) + V(Mathf.Cos(a), 0, Mathf.Sin(a)) * (.25f + .9f * Mathf.Sqrt(age / .7f));
                    dust[i].rotation = stage.Camera.transform.rotation * Quaternion.Euler(-90, 0, 0);
                    dust[i].localScale = Vector3.one * (.34f * (1 - age / .7f));
                }
                // The ball goes to the back corner and dies there, unreached.
                var ball = t < 1.3f ? Vector3.Lerp(V(3.6f, 1.0f, 5.6f), V(2.4f, 1.9f, .04f), t / 1.3f)
                    : Vector3.Lerp(V(2.4f, 1.9f, .04f), V(.7f, .05f, 8.3f), Mathf.InverseLerp(1.3f, 3.4f, t));
                ball.y += Mathf.Abs(Mathf.Sin(Mathf.PI * 2 * Mathf.InverseLerp(1.3f, 4.2f, t))) * .7f * (1 - Mathf.InverseLerp(1.3f, 4.2f, t));
                stage.Ball.position = ball;
                stage.Ball.localScale = Vector3.one * .09f;
                for (int i = 0; i < 3; i++)
                {
                    float age = t < 5.7f ? -1 : Mathf.Repeat(t - 5.7f - i * .55f, 1.65f);
                    bool on = age >= 0 && t > 5.7f + i * .55f && !(t > 6.9f && t < 9.2f);
                    heads[i].enabled = stems[i].enabled = on;
                    if (!on) continue;
                    var p = other + V(-.30f - .25f * age + .08f * Mathf.Sin(age * 7), .85f + .50f * age, .15f);
                    heads[i].SetPosition(0, p); heads[i].SetPosition(1, p + V(.02f, .004f, 0));
                    stems[i].SetPosition(0, p + V(-.03f, 0, 0)); stems[i].SetPosition(1, p + V(-.03f, .22f, 0));
                }
                var eye = V(2.7f, 2.7f, 12.4f);
                float hitAge = t - 3.7f; // camera shake on the slam
                if (hitAge >= 0 && hitAge < .3f) eye += V(Mathf.Sin(hitAge * 90), Mathf.Cos(hitAge * 70), 0) * (.09f * (1 - hitAge / .3f));
                stage.Look(eye, V(2.6f, .7f, 5.9f), 45);
                stage.Crowd(t, t > 3.7f && t < 6 ? .6f : 0, Mathf.Max(0, t - 3.7f));
                yield return stage.Shoot();
            }
            yield return stage.Shutdown();
        }
    }
}

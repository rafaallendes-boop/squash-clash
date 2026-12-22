using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Players;
using SquashClash.Core.Rally;
using SquashClash.Runtime.Visual;
using UnityEngine;
using UnityEngine.TestTools;

namespace SquashClash.Runtime.Tests
{
    // Match intro poses (spec 2026-12-21-match-intro-vs-psa, §7 and criterion 13): the measurable limits, read in the figure's own space
    // and sampled at 60 frames a second, for every profile and both hands. View only; no scene is booted. Named Z… to run late.
    public sealed class ZMatchIntroPoseTests
    {
        private const float Frame = 1f / 60f, GripBackLocal = -.32f / .30f, Seconds = 2.4f;
        private static readonly string[] Ids = { PlayerCatalog.ReferenceId, PlayerCatalog.RetrieverId, PlayerCatalog.FinisherId, PlayerCatalog.TacticianId };
        private static readonly MatchIntroStance[] Stances = { MatchIntroStance.CrossedArms, MatchIntroStance.RacketSpin, MatchIntroStance.WarmUpHops };
        private readonly List<GameObject> spawned = new List<GameObject>();

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            foreach (var go in spawned) Object.Destroy(go);
            spawned.Clear();
            yield return null;
        }

        private (CharacterView figure, MatchIntroPose pose) Figure(string id, MatchIntroStance stance, bool left)
        {
            var figure = new GameObject("Intro pose test").AddComponent<CharacterView>();
            spawned.Add(figure.gameObject);
            figure.InitializePortrait(id);
            var pose = figure.gameObject.AddComponent<MatchIntroPose>();
            pose.Initialize(figure, stance, left);
            return (figure, pose);
        }

        private IEnumerable<(string label, CharacterView figure, MatchIntroPose pose, bool left)> Every(params MatchIntroStance[] stances)
        {
            foreach (var id in Ids)
                foreach (var stance in stances.Length == 0 ? Stances : stances)
                    foreach (bool left in new[] { false, true })
                    {
                        var (figure, pose) = Figure(id, stance, left);
                        yield return (id + " " + stance + (left ? " left" : " right"), figure, pose, left);
                    }
        }

        private static IEnumerable<float> Frames()
        {
            for (int i = 0; i <= Mathf.RoundToInt(Seconds / Frame); i++) yield return i * Frame;
        }

        private static Transform Part(CharacterView figure, string name) => figure.transform.Find(name);
        // Index 0 is the arm on -x, the player's right hand; 1 the arm on +x, the left (AX-1).
        private static string Side(int index) => index == 0 ? "L" : "R";
        private static Vector3 InFigure(CharacterView figure, Transform part, Vector3 local) =>
            figure.transform.InverseTransformPoint(part.TransformPoint(local));
        private static Vector3 Wrist(CharacterView figure, int arm) => InFigure(figure, Part(figure, "Forearm" + Side(arm)), Vector3.up);
        private static IEnumerable<Vector3> Vertices(CharacterView figure, Transform part) =>
            part.GetComponent<MeshFilter>().sharedMesh.vertices.Select(v => InFigure(figure, part, v));

        [UnityTest]
        public IEnumerator TheHandStaysOnTheGrip_AndItIsTheChosenHand()
        {
            yield return null;
            foreach (var (label, figure, pose, left) in Every())
            {
                int arm = left ? 1 : 0;
                float worst = 0;
                foreach (float t in Frames())
                {
                    pose.Apply(t);
                    var grip = InFigure(figure, Part(figure, "Racket"), new Vector3(0, 0, GripBackLocal));
                    worst = Mathf.Max(worst, Vector3.Distance(grip, Wrist(figure, arm)));
                }
                Assert.That(worst, Is.LessThanOrEqualTo(.02f), label + ": wrist to grip");
            }
        }

        [UnityTest]
        public IEnumerator NothingGoesUnderTheFloor()
        {
            yield return null;
            foreach (var (label, figure, pose, _) in Every())
                for (float t = 0; t <= Seconds; t += .05f)
                {
                    pose.Apply(t);
                    foreach (var filter in figure.GetComponentsInChildren<MeshFilter>())
                    {
                        float floor = filter.name.StartsWith("Shoe") ? -.05f : -.001f;
                        float low = Vertices(figure, filter.transform).Min(v => v.y);
                        Assert.That(low, Is.GreaterThanOrEqualTo(floor), label + " " + filter.name + " at " + t);
                    }
                }
        }

        [UnityTest]
        public IEnumerator TheHipStaysInPlaceAndTheTrunkStaysUpright()
        {
            yield return null;
            foreach (var (label, figure, pose, _) in Every())
                foreach (float t in Frames())
                {
                    pose.Apply(t);
                    var torso = Part(figure, "Torso");
                    Assert.That(Mathf.Abs(torso.localPosition.x), Is.LessThanOrEqualTo(.04f), label + ": hip sideways at " + t);
                    Assert.That(Quaternion.Angle(Quaternion.identity, torso.localRotation), Is.LessThanOrEqualTo(6f), label + ": trunk turn at " + t);
                }
        }

        [UnityTest]
        public IEnumerator CrossedArms_EachWristCrossesTheMidline_AndTheRacketKeepsClearOfTheHead()
        {
            yield return null;
            foreach (var (label, figure, pose, left) in Every(MatchIntroStance.CrossedArms))
                foreach (float t in Frames())
                {
                    pose.Apply(t);
                    var torso = Part(figure, "Torso");
                    float Across(int arm) => torso.InverseTransformPoint(figure.transform.TransformPoint(Wrist(figure, arm))).x;
                    Assert.That(Across(0), Is.GreaterThan(.02f), label + ": the right wrist is on the left side at " + t);
                    Assert.That(Across(1), Is.LessThan(-.02f), label + ": the left wrist is on the right side at " + t);
                    var head = Part(figure, "Head");
                    var centre = InFigure(figure, head, head.GetComponent<MeshFilter>().sharedMesh.bounds.center);
                    var racket = Vertices(figure, Part(figure, "Racket")).ToArray();
                    Assert.That(racket.Min(v => Vector3.Distance(v, centre)), Is.GreaterThanOrEqualTo(.20f), label + ": racket from the head at " + t);
                    // The racket head shows beside the shoulder, above the hand that holds it.
                    Assert.That(Part(figure, "Racket").localPosition.y, Is.GreaterThan(Wrist(figure, left ? 1 : 0).y + .2f), label);
                }
        }

        // §7: short hops on the toes, one every 0.40 s; the hip rises 0.03 to 0.06 m and both feet leave the floor together.
        [UnityTest]
        public IEnumerator WarmUpHops_RiseTogetherOnceEveryFourTenths()
        {
            yield return null;
            foreach (var (label, figure, pose, _) in Every(MatchIntroStance.WarmUpHops))
            {
                var hip = new List<float>(); var feet = new List<(float a, float b)>();
                foreach (float t in Frames())
                {
                    pose.Apply(t);
                    hip.Add(Part(figure, "Torso").localPosition.y);
                    feet.Add((Part(figure, "ShoeL").localPosition.y, Part(figure, "ShoeR").localPosition.y));
                }
                float low = hip.Min(), ground = feet.Min(f => f.a);
                Assert.That(hip.Max() - low, Is.InRange(.03f, .06f), label + ": hop height");
                int takeOffs = 0; bool air = false;
                for (int i = 0; i < feet.Count; i++)
                {
                    Assert.That(feet[i].b, Is.EqualTo(feet[i].a).Within(.002f), label + ": both feet together");
                    bool up = feet[i].a > ground + .01f;
                    if (up && !air) takeOffs++;
                    air = up;
                }
                Assert.That(takeOffs, Is.EqualTo(6), label + ": hops in " + Seconds + " s");
            }
        }

        [UnityTest]
        public IEnumerator TheOtherPoses_KeepTheFeetPlanted()
        {
            yield return null;
            foreach (var (label, figure, pose, _) in Every(MatchIntroStance.CrossedArms, MatchIntroStance.RacketSpin))
            {
                pose.Apply(0);
                Vector3 a = Part(figure, "ShoeL").localPosition, b = Part(figure, "ShoeR").localPosition;
                Assert.That(b.x - a.x, Is.GreaterThan(.25f), label + ": a standing stance");
                Assert.That(a.y, Is.LessThan(.08f), label + ": on the floor");
                foreach (float t in Frames())
                {
                    pose.Apply(t);
                    Assert.That(Vector3.Distance(Part(figure, "ShoeL").localPosition, a), Is.LessThan(.001f), label);
                    Assert.That(Vector3.Distance(Part(figure, "ShoeR").localPosition, b), Is.LessThan(.001f), label);
                }
            }
        }

        // §7: the racket turns twice on its handle and stops, in front of the waist.
        [UnityTest]
        public IEnumerator RacketSpin_TurnsTwiceOnItsHandleAndStops()
        {
            yield return null;
            foreach (var (label, figure, pose, _) in Every(MatchIntroStance.RacketSpin))
            {
                var racket = Part(figure, "Racket");
                pose.Apply(0);
                Vector3 axis = racket.localRotation * Vector3.forward, last = racket.localRotation * Vector3.up, at = racket.localPosition;
                float turned = 0, stoppedAt = 0;
                foreach (float t in Frames())
                {
                    pose.Apply(t);
                    Assert.That(Vector3.Angle(axis, racket.localRotation * Vector3.forward), Is.LessThan(1f), label + ": the handle holds still at " + t);
                    Assert.That(Vector3.Distance(at, racket.localPosition), Is.LessThan(.02f), label);
                    Assert.That(racket.localPosition.y, Is.InRange(.9f, 1.3f), label + ": in front of the waist");
                    var up = racket.localRotation * Vector3.up;
                    float step = Vector3.SignedAngle(last, up, axis);
                    turned += step; last = up;
                    if (Mathf.Abs(step) > .5f) stoppedAt = t;
                }
                Assert.That(Mathf.Abs(turned), Is.EqualTo(720f).Within(2f), label + ": two turns");
                Assert.That(stoppedAt, Is.InRange(.9f, 1.8f), label + ": it brakes before the launch");
            }
        }

        // The pose is a function of the intro's time only, and it is written after CharacterView's own portrait pose.
        [UnityTest]
        public IEnumerator ThePoseDependsOnlyOnItsTime_AndOverridesThePortrait()
        {
            yield return null;
            foreach (var stance in Stances)
            {
                var (figure, pose) = Figure(PlayerCatalog.ReferenceId, stance, false);
                Vector3[] Snapshot() => figure.transform.Cast<Transform>().Where(p => p.GetComponent<MeshFilter>() != null)
                    .SelectMany(p => new[] { p.localPosition, p.localRotation * Vector3.up, p.localRotation * Vector3.forward, p.localScale }).ToArray();
                pose.Apply(.7f);
                var first = Snapshot();
                pose.Apply(1.9f); pose.Apply(.1f); pose.Apply(.7f);
                Assert.That(Snapshot(), Is.EqualTo(first), stance + ": same time, same pose");
                pose.Time = 1.3f;
                yield return null; yield return null;
                var drawn = Snapshot();
                pose.Apply(1.3f);
                var expected = Snapshot();
                for (int i = 0; i < drawn.Length; i++)
                    Assert.That(Vector3.Distance(drawn[i], expected[i]), Is.LessThan(1e-4f), stance + ": the frame shows this pose, part value " + i);
                pose.Apply(1.3f + .2f);
                Assert.That(Snapshot(), Is.Not.EqualTo(expected), stance + ": it lives");
                Assert.That(figure.transform.childCount, Is.EqualTo(ReplayBuffer.Parts), "no new pieces on the figure");
            }
        }
    }
}

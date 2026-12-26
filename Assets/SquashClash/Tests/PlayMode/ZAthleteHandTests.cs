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
    // The hands of the drawn players (spec 2026-12-25-titan-motion): one closed round the handle, the other one open. Named Z… to run late.
    public sealed class ZAthleteHandTests
    {
        private static readonly string[] Profiles =
        {
            PlayerCatalog.ReferenceId, PlayerCatalog.RetrieverId, PlayerCatalog.FinisherId, PlayerCatalog.TacticianId
        };
        // The length of the forearm and the hand's place on the handle, in metres (CharacterView).
        private const float Forearm = .26f, Grip = -.32f;
        private GameObject root;

        [SetUp] public void Setup() => root = new GameObject("Hands");
        [UnityTearDown] public IEnumerator Cleanup() { Object.Destroy(root); yield return null; }

        private CharacterView Portrait(string id)
        {
            var figure = new GameObject(id).AddComponent<CharacterView>();
            figure.transform.SetParent(root.transform, false);
            figure.InitializePortrait(id);
            return figure;
        }

        private static Mesh MeshOf(Component figure, string part) => figure.transform.Find(part).GetComponent<MeshFilter>().sharedMesh;

        // The strips along z where the plane at `height` metres cuts the mesh: one for each finger it goes through.
        private static List<Vector2> Cut(Mesh mesh, float height)
        {
            var v = mesh.vertices; var t = mesh.triangles; var strips = new List<Vector2>();
            for (int i = 0; i < t.Length; i += 3)
            {
                float low = float.MaxValue, high = float.MinValue;
                for (int e = 0; e < 3; e++)
                {
                    Vector3 a = v[t[i + e]], b = v[t[i + (e + 1) % 3]];
                    float ya = a.y * Forearm - height, yb = b.y * Forearm - height;
                    if (ya * yb > 0 || Mathf.Approximately(ya, yb)) continue;
                    float z = Mathf.Lerp(a.z, b.z, ya / (ya - yb));
                    low = Mathf.Min(low, z); high = Mathf.Max(high, z);
                }
                if (high >= low) strips.Add(new Vector2(low, high));
            }
            var merged = new List<Vector2>();
            foreach (var strip in strips.OrderBy(s => s.x))
                if (merged.Count > 0 && strip.x <= merged[merged.Count - 1].y + .0005f)
                    merged[merged.Count - 1] = new Vector2(merged[merged.Count - 1].x, Mathf.Max(merged[merged.Count - 1].y, strip.y));
                else merged.Add(strip);
            return merged;
        }

        [Test]
        public void TheRacketHand_ClosesFourFingersRoundTheHandle()
        {
            foreach (string id in Profiles)
            {
                var figure = Portrait(id);
                var racket = figure.transform.Find("Racket");
                var mesh = MeshOf(figure, "Racket");
                Color32 skin = AthleteModel.Kit(id).Skin;
                var points = mesh.vertices; var colours = mesh.colors32;
                var hand = Enumerable.Range(0, points.Length).Where(i => colours[i].Equals(skin)).Select(i => Vector3.Scale(points[i], racket.localScale)).ToArray();
                Assert.That(hand.Length, Is.GreaterThan(0), id + ": there is a hand on the handle");
                Assert.That(hand.Min(p => p.z), Is.GreaterThan(Grip - .05f), id);
                Assert.That(hand.Max(p => p.z), Is.LessThan(Grip + .07f), id);
                Assert.That(hand.Max(p => new Vector2(p.x, p.y).magnitude), Is.LessThan(.06f), id + ": no bigger than a hand");
                var knuckles = hand.Where(p => new Vector2(p.x, p.y).magnitude > .03f).GroupBy(p => Mathf.RoundToInt(p.z * 1e3f)).ToArray();
                Assert.That(knuckles.Count(ring => ring.Count() >= 6), Is.GreaterThanOrEqualTo(4), id + ": four fingers");
                for (int side = 0; side < 8; side++)
                {
                    var toward = new Vector2(Mathf.Cos(side * Mathf.PI / 4), Mathf.Sin(side * Mathf.PI / 4));
                    Assert.That(hand.Any(p => Vector2.Dot(new Vector2(p.x, p.y), toward) > .03f), Is.True, id + ": closed all the way round (" + side + ")");
                }
            }
        }

        [Test]
        public void TheOtherHand_IsOpen_WithFourFingersAndAThumb()
        {
            foreach (string id in Profiles)
            {
                var mesh = MeshOf(Portrait(id), "ForearmR");
                Assert.That(Cut(mesh, .35f).Count, Is.EqualTo(4), id + ": four fingers");
                var palm = Cut(mesh, .305f);
                Assert.That(palm.Count, Is.EqualTo(2), id + ": the thumb stands apart from the palm");
                Assert.That(palm[0].y - palm[0].x, Is.LessThan(.03f), id + ": and it is on the front (-Z) of the forearm");
                Assert.That(mesh.bounds.max.y * Forearm, Is.InRange(.36f, .40f), id + ": as long as a hand");
            }
        }

        // The budget of a player in the professional 3D pass (spec 2026-12-21, 4.3).
        [Test]
        public void APlayerWithHands_KeepsTheTriangleBudget()
        {
            foreach (string id in Profiles)
                Assert.That(Portrait(id).GetComponentsInChildren<MeshFilter>(true).Sum(f => (int)f.sharedMesh.GetIndexCount(0) / 3), Is.LessThanOrEqualTo(5450), id);
        }

        [Test]
        public void ALeftHander_PlaysWithTheOtherHand()
        {
            float Curl(Mesh mesh) => mesh.vertices.Where(p => p.y * Forearm > .36f).Average(p => p.x);
            var right = Portrait(PlayerCatalog.ReferenceId);
            var grip = MeshOf(right, "ForearmL"); var open = MeshOf(right, "ForearmR");
            Assert.That(grip.bounds.max.y * Forearm, Is.LessThan(.29f), "the arm that plays ends inside the hand on the handle");
            Assert.That(Curl(open), Is.GreaterThan(.015f), "the fingers of the left hand close toward the body");
            right.HoldWith(1);
            Assert.That(MeshOf(right, "ForearmR"), Is.SameAs(grip));
            Assert.That(Curl(MeshOf(right, "ForearmL")), Is.LessThan(-.015f), "and so do the ones of the right hand");
            right.HoldWith(0);
            Assert.That(MeshOf(right, "ForearmL"), Is.SameAs(grip));
            Assert.That(MeshOf(right, "ForearmR"), Is.SameAs(open));
        }

        // The intro of the players who spin the racket: it turns twice in the hand, and the hand stays where it is.
        [Test]
        public void ASpinningRacket_TurnsInsideTheHand([Values(false, true)] bool left)
        {
            foreach (string id in Profiles)
            {
                var figure = Portrait(id); var pose = figure.gameObject.AddComponent<MatchIntroPose>(); pose.Initialize(figure, MatchIntroStance.RacketSpin, left);
                Color32 skin = AthleteModel.Kit(id).Skin; var racket = figure.transform.Find("Racket"); float turned = 0;
                pose.Apply(.35f); var was = racket.localRotation; var grip = racket.position + racket.forward * Grip;
                // Every point of skin round the handle, whatever piece it belongs to.
                var hand = new List<(Transform part, Vector3 at)>();
                foreach (var part in figure.GetComponentsInChildren<MeshFilter>())
                {
                    var v = part.sharedMesh.vertices; var c = part.sharedMesh.colors32; if (c.Length != v.Length) continue;
                    for (int i = 0; i < v.Length; i++) if (c[i].Equals(skin) && (part.transform.TransformPoint(v[i]) - grip).magnitude < .07f) hand.Add((part.transform, v[i]));
                }
                Vector3[] Hand() => hand.Select(point => point.part.TransformPoint(point.at)).ToArray();
                var before = Hand(); Assert.That(before.Length, Is.GreaterThan(60), id + ": there is a hand");
                for (float t = .36f; t < 1.5f; t += .01f)
                {
                    pose.Apply(t); var now = Hand(); turned += Quaternion.Angle(was, racket.localRotation); was = racket.localRotation;
                    for (int i = 0; i < now.Length; i++) Assert.That((now[i] - before[i]).magnitude, Is.LessThan(.01f), $"{id} at {t:F2} s: the hand turns with the racket");
                }
                Assert.That(turned, Is.GreaterThan(600), id + ": the racket does turn");
            }
        }
    }
}

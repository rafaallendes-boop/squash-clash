using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Court;
using SquashClash.Core.Players;
using SquashClash.Core.Rally;
using SquashClash.Runtime.Players;
using SquashClash.Runtime.Visual;
using UnityEngine;
using UnityEngine.TestTools;

namespace SquashClash.Runtime.Tests
{
    // Match intro studio (spec 2026-12-21-match-intro-vs-psa, §4.4 and criteria 11 and 14). The scene sizes are §3.3's, in device pixels.
    // View only; no scene is booted. Named Z… to run late.
    public sealed class ZMatchIntroStudioTests
    {
        private static readonly string[] Ids = { PlayerCatalog.ReferenceId, PlayerCatalog.RetrieverId, PlayerCatalog.FinisherId, PlayerCatalog.TacticianId };
        private static readonly RivalStyleId[] Styles = { RivalStyleId.Fondista, RivalStyleId.Definidor, RivalStyleId.Completo };
        private static readonly PlayerAttribute[] Bars = { PlayerAttribute.Endurance, PlayerAttribute.Power, PlayerAttribute.Control };
        // Scene area in pixels: classic on the SE and the 16 Pro, and a sub-boss with the line on both (the shortest scene).
        private static readonly (string name, int width, int height)[] Scenes =
        { ("SE classic", 750, 830), ("16 Pro classic", 1206, 1438), ("SE sub-boss", 750, 708), ("16 Pro sub-boss", 1206, 1222) };
        private GameObject root;
        private readonly List<MatchIntroStudio> open = new List<MatchIntroStudio>();

        [SetUp] public void SetUp() => root = new GameObject("Intro studio test");

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            foreach (var studio in open) studio?.Dispose();
            open.Clear();
            Object.Destroy(root);
            yield return null;
        }

        private MatchIntroStudio Open(string id = PlayerCatalog.ReferenceId, RivalStyleId style = RivalStyleId.Definidor,
            bool left = false, int width = 750, int height = 830)
        {
            var catalog = MatchPlayerMobility.Catalog;
            var card = MatchIntroCard.Classic(catalog, catalog.Resolve(id), style, AiLevel.Medium, MatchFormat.Seven, CourtThemeId.Cobre, Bars);
            var studio = MatchIntroStudio.Open(root.transform, card.Player, card.Rival, left, width, height);
            open.Add(studio);
            Assert.That(studio.Camera, Is.Not.Null, "a studio camera");
            Assert.That(studio.Player, Is.Not.Null, "the player's figure");
            Assert.That(studio.Rival, Is.Not.Null, "the rival's figure");
            return studio;
        }

        // The figure's drawn box in viewport units. The contact shadow is the floor's, not the figure's.
        private static Rect Box(UnityEngine.Camera camera, CharacterView figure)
        {
            float xMin = 9, yMin = 9, xMax = -9, yMax = -9;
            foreach (var filter in figure.GetComponentsInChildren<MeshFilter>())
            {
                if (filter.name == "Contact shadow") continue;
                foreach (var vertex in filter.sharedMesh.vertices)
                {
                    var at = camera.WorldToViewportPoint(filter.transform.TransformPoint(vertex));
                    Assert.That(at.z, Is.GreaterThan(0), "in front of the lens");
                    xMin = Mathf.Min(xMin, at.x); xMax = Mathf.Max(xMax, at.x); yMin = Mathf.Min(yMin, at.y); yMax = Mathf.Max(yMax, at.y);
                }
            }
            return Rect.MinMaxRect(xMin, yMin, xMax, yMax);
        }

        // Criterion 11: with the four profiles and the three rival styles, both figures whole with a 3 % margin and their boxes apart,
        // through the presentation from 0.36 s.
        [UnityTest]
        public IEnumerator BothFiguresStayWholeAndApart_ForTwelvePairings()
        {
            yield return null;
            var timeline = new MatchIntroTimeline();
            var failures = new List<string>();
            foreach (var (name, width, height) in Scenes)
                foreach (var id in Ids)
                    foreach (var style in Styles)
                        foreach (bool left in new[] { false, true })
                        {
                            var studio = Open(id, style, left, width, height);
                            string label = name + " " + id + " vs " + style + (left ? " left" : "");
                            timeline.Cancel(); timeline.Show(() => { });
                            float t = 0;
                            while (timeline.State == MatchIntroState.Presenting)
                            {
                                timeline.Advance(1f / 30f, true); t += 1f / 30f;
                                if (t < .36f) continue;
                                studio.Show((float)timeline.Elapsed, timeline.PlayerEntry, timeline.CameraPush);
                                Rect mine = Box(studio.Camera, studio.Player), theirs = Box(studio.Camera, studio.Rival);
                                foreach (var (who, box) in new[] { ("player", mine), ("rival", theirs) })
                                    if (box.xMin < .03f || box.xMax > .97f || box.yMin < .03f || box.yMax > .97f)
                                    { failures.Add(label + " at " + t.ToString("0.00") + " " + who + " " + box); t = 99; }
                                if (mine.xMax >= theirs.xMin) { failures.Add(label + " at " + t.ToString("0.00") + " boxes cross " + mine.xMax + " " + theirs.xMin); t = 99; }
                                if (t >= 99) break;
                            }
                            studio.Dispose();
                            yield return null;
                        }
            Assert.That(failures, Is.Empty, string.Join("\n", failures.Take(12)) + " (" + failures.Count + " in all)");
        }

        [UnityTest]
        public IEnumerator TheFiguresFaceEachOtherAndTheLens()
        {
            yield return null;
            var studio = Open();
            studio.Show(1, 1, 0);
            var camera = studio.Camera.transform;
            Vector3 Front(CharacterView figure) => figure.transform.TransformDirection(Vector3.back);
            foreach (var (figure, towardRival) in new[] { (studio.Player, camera.right), (studio.Rival, -camera.right) })
            {
                Assert.That(Vector3.Dot(Front(figure), -camera.forward), Is.GreaterThan(.4f), "it shows its face");
                Assert.That(Vector3.Dot(Front(figure), towardRival), Is.GreaterThan(.4f), "it looks at the other one");
            }
            var mine = studio.Camera.WorldToViewportPoint(studio.Player.transform.position);
            var theirs = studio.Camera.WorldToViewportPoint(studio.Rival.transform.position);
            Assert.That(mine.x, Is.LessThan(.5f), "the player on the left");
            Assert.That(theirs.x, Is.GreaterThan(.5f), "the rival on the right");
        }

        // §3.5: the players come in from the sides between 0.06 and 0.36 s.
        [UnityTest]
        public IEnumerator TheFiguresEnterFromTheSides()
        {
            yield return null;
            var studio = Open();
            studio.Show(0, 0, 0);
            float mineOut = studio.Camera.WorldToViewportPoint(studio.Player.transform.position).x;
            float theirsOut = studio.Camera.WorldToViewportPoint(studio.Rival.transform.position).x;
            studio.Show(.36f, 1, 0);
            float mine = studio.Camera.WorldToViewportPoint(studio.Player.transform.position).x;
            float theirs = studio.Camera.WorldToViewportPoint(studio.Rival.transform.position).x;
            Assert.That(mineOut, Is.LessThan(mine - .2f));
            Assert.That(theirsOut, Is.GreaterThan(theirs + .2f));
        }

        // §4.4: an isolated studio, a narrow perspective lens at 5.2 m framing 2.3 m, and a texture of the scene's shape.
        [UnityTest]
        public IEnumerator TheStudioIsIsolatedAndItsLensFramesTheScene()
        {
            yield return null;
            var studio = Open(width: 1206, height: 1438);
            studio.Show(1, 1, 0);
            var camera = studio.Camera;
            var feet = studio.Player.transform.position;
            Assert.That(feet.y, Is.EqualTo(190f).Within(.01f), "far from the court and the selector");
            Assert.That(camera.CompareTag("MainCamera"), Is.False);
            Assert.That(camera.orthographic, Is.False);
            Assert.That(camera.farClipPlane, Is.LessThan(30f));
            Assert.That(camera.clearFlags, Is.EqualTo(CameraClearFlags.SolidColor));
            Assert.That(camera.backgroundColor.a, Is.Zero, "the halves of the screen show behind");
            Assert.That(camera.allowHDR, Is.False);
            Assert.That(camera.allowMSAA, Is.False);
            var floor = new Vector3(0, 190, 0);
            Assert.That(camera.transform.position.z - floor.z, Is.EqualTo(-5.2f).Within(.001f));
            Assert.That(camera.transform.position.y - floor.y, Is.InRange(.8f, 1.7f), "about chest height");
            float eye = camera.transform.position.y;
            Assert.That(camera.WorldToViewportPoint(new Vector3(-1.15f, eye, 0)).x, Is.EqualTo(0).Within(.005f), "2.3 m wide");
            Assert.That(camera.WorldToViewportPoint(new Vector3(1.15f, eye, 0)).x, Is.EqualTo(1).Within(.005f));
            studio.Show(2, 1, .06f);
            Assert.That(camera.transform.position.z, Is.EqualTo(-5.14f).Within(.001f), "the lens comes 6 cm closer");

            var texture = studio.Texture;
            Assert.That(camera.targetTexture, Is.SameAs(texture));
            Assert.That(texture.width, Is.EqualTo(1206));
            Assert.That(texture.height, Is.EqualTo(1438));
            // Authorised by the PO (22 Dec 2026, docs/reviews/2026-11-18-po-approvals.md): 24 bits or more. This Mac reports 32 for 24.
            Assert.That(texture.depth, Is.GreaterThanOrEqualTo(24));
            Assert.That(texture.antiAliasing, Is.EqualTo(1));
            Assert.That(texture.format, Is.EqualTo(RenderTextureFormat.ARGB32));

            var tall = Open(width: 1000, height: 2000);
            Assert.That(tall.Texture.height, Is.EqualTo(1440), "capped");
            Assert.That(tall.Texture.width, Is.EqualTo(720), "keeping the shape");

            studio.StopRendering();
            Assert.That(camera.enabled, Is.False, "one scene at a time after the launch");
            Assert.That(studio.Texture, Is.Not.Null, "the last picture stays");
        }

        [UnityTest]
        public IEnumerator TheRivalWearsAwayKitAndTheHandsAreTheirs()
        {
            yield return null;
            var studio = Open(PlayerCatalog.RetrieverId, RivalStyleId.Definidor, left: true);
            studio.Show(1, 1, 0);
            Assert.That(studio.Player.ProfileId, Is.EqualTo(PlayerCatalog.RetrieverId));
            Assert.That(studio.Rival.ProfileId, Is.EqualTo(PlayerCatalog.FinisherId));
            // The colour that covers the most jersey above the waist: the one the eye reads.
            Color32 Shirt(CharacterView figure)
            {
                var mesh = figure.transform.Find("Torso").GetComponent<MeshFilter>().sharedMesh;
                var v = mesh.vertices; var c = mesh.colors32; var t = mesh.triangles; var area = new Dictionary<Color32, float>();
                for (int i = 0; i < t.Length; i += 3)
                {
                    Vector3 a = v[t[i]], b = v[t[i + 1]], d = v[t[i + 2]];
                    float y = (a.y + b.y + d.y) / 3;
                    if (y < .2f || y > .5f) continue;
                    area.TryGetValue(c[t[i]], out float sum); area[c[t[i]]] = sum + Vector3.Cross(b - a, d - a).magnitude / 2;
                }
                return area.OrderByDescending(e => e.Value).First().Key;
            }
            // Authorised by the PO (22 Dec 2026, docs/reviews/2026-11-18-po-approvals.md): the kit colour is present, not the one that
            // covers the most, which the flanks tint. Looked for under the sash: an away kit also wears the home colour, as its accent.
            bool Wears(CharacterView figure, Color32 colour)
            {
                var mesh = figure.transform.Find("Torso").GetComponent<MeshFilter>().sharedMesh;
                var v = mesh.vertices; var c = mesh.colors32;
                return Enumerable.Range(0, v.Length).Any(i => v[i].y > .2f && v[i].y < .3f && c[i].Equals(colour));
            }
            Assert.That(Wears(studio.Player, (Color32)AthleteModel.Kit(PlayerCatalog.RetrieverId).Shirt), Is.True, "home shirt");
            Assert.That(Shirt(studio.Rival), Is.EqualTo((Color32)AthleteModel.Kit(PlayerCatalog.FinisherId, away: true).Shirt), "away shirt");
            // Left-handed player: the racket is held by the arm on +x. The rival is right-handed whatever the setting.
            float Hand(CharacterView figure, string side)
            {
                var grip = figure.transform.Find("Racket").TransformPoint(new Vector3(0, 0, -.32f / .30f));
                return Vector3.Distance(grip, figure.transform.Find("Forearm" + side).TransformPoint(Vector3.up));
            }
            Assert.That(Hand(studio.Player, "R"), Is.LessThan(.02f));
            Assert.That(Hand(studio.Rival, "L"), Is.LessThan(.02f));
        }

        // Criterion 14: nothing of the studio is left, and twenty intros do not grow the object count.
        [UnityTest]
        public IEnumerator TwentyIntrosLeaveNothingBehind()
        {
            yield return null;
            IEnumerator Once()
            {
                var studio = Open(PlayerCatalog.TacticianId, RivalStyleId.Fondista);
                studio.Show(1, 1, 0);
                yield return null;
                studio.Dispose();
                yield return null;
            }
            yield return Once();
            int[] Count() => new[]
            {
                Resources.FindObjectsOfTypeAll<GameObject>().Length, Resources.FindObjectsOfTypeAll<Mesh>().Length,
                Resources.FindObjectsOfTypeAll<Material>().Length, Resources.FindObjectsOfTypeAll<RenderTexture>().Length,
                Resources.FindObjectsOfTypeAll<UnityEngine.Camera>().Length
            };
            var before = Count();
            for (int i = 0; i < 20; i++) yield return Once();
            var after = Count();
            var names = new[] { "game objects", "meshes", "materials", "render textures", "cameras" };
            for (int i = 0; i < names.Length; i++) Assert.That(after[i], Is.LessThanOrEqualTo(before[i]), names[i]);
            Assert.That(root.transform.childCount, Is.Zero);
            Assert.That(Object.FindObjectsByType<CharacterView>(FindObjectsInactive.Include, FindObjectsSortMode.None), Is.Empty);
        }

        [UnityTest]
        public IEnumerator DisposeIsSafeTwice()
        {
            yield return null;
            var studio = Open();
            var texture = studio.Texture;
            studio.Dispose();
            studio.Dispose();
            yield return null;
            Assert.That(texture == null, Is.True, "the texture is destroyed");
            Assert.That(root.transform.childCount, Is.Zero);
        }
    }
}

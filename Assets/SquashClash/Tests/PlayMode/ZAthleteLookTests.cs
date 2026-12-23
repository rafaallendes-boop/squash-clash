using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using NUnit.Framework;
using System.Linq;
using SquashClash.Core.Players;
using SquashClash.Core.Titan;
using SquashClash.Runtime.Visual;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace SquashClash.Runtime.Tests
{
    // My Titan (spec 2026-12-22-my-titan): the look is split from the profile. View only. Named Z… to run late.
    public sealed class ZAthleteLookTests
    {
        private static readonly string[] Profiles =
        {
            PlayerCatalog.ReferenceId, PlayerCatalog.RetrieverId, PlayerCatalog.FinisherId, PlayerCatalog.TacticianId
        };
        // One part per generated mesh; left and right share theirs.
        private static readonly string[] Parts = { "Head", "Torso", "ThighL", "ShinL", "ShoeL", "UpperArmL", "ForearmL" };

        // SHA-256 of the meshes drawn by ff14d82a, before the split. They are the net of that refactor and never change.
        private static readonly Dictionary<string, string> Golden = new Dictionary<string, string>
        {
            { "all-round/home/Head", "48303558fa5a2869b509493a089221906ac1be8753911a4708ab07b1f1c297f0" },
            { "all-round/home/Torso", "8d147e1fe5483f5b3100381259bbdb0047113f364dd178c1e4e0a4abeabec8a9" },
            { "all-round/home/ThighL", "ac3caad80a1374baebd5144227acfb36d474d9d77841d9356b6fc40b9968bc7b" },
            { "all-round/home/ShinL", "3531ebc2247617273b5d68abc04f0f3e65e4ebad73be7b417ff6692c6b1b1331" },
            { "all-round/home/ShoeL", "87de185aff59afb5acd03b74418f642e51cf3f02c1e323a55df7a60046e4ca27" },
            { "all-round/home/UpperArmL", "3e8c779a0a56e2af1fab9650da267b2dd78db1acc2fda88dbc7c3d74fd86e448" },
            { "all-round/home/ForearmL", "14764570a3f92f1c681b025bccbff4e322dc4c4cdc7dd184a3f7c9b117b67b03" },
            { "all-round/away/Head", "aa3bd7567d638ac18eaabc068568907551979bf386656e4155dbc6ed539174ce" },
            { "all-round/away/Torso", "579a81d9766cb3f970460a87a01631c7b439a021c6328e4a82da7e087e4437d9" },
            { "all-round/away/ThighL", "f0436271ac912bf7ec17ed3207b81225d2bf5df56beeb465a0c5ff21647bc385" },
            { "all-round/away/ShinL", "53e6aa9964de123585e958099ac5a9e89afd9531bfcd92d879e3867c1cd025f1" },
            { "all-round/away/ShoeL", "82bf7cfdb33f3872035a54573affb88d2d4c5449d0e63c1aeec1b1ea8446ffe5" },
            { "all-round/away/UpperArmL", "304ef933af441c85606ac3065208dc80803abbbf695bff15cb1d6c9cb5b22a15" },
            { "all-round/away/ForearmL", "616438dec71bdac28d8d2c2c34433c1f9a1e30bec69890d16a7f4aa6867b2cde" },
            { "retriever/home/Head", "22516dce9431e4aa2f519c98af8a84c915015f0f573fc074ffd47301e614b6cc" },
            { "retriever/home/Torso", "544b57931c70fdc1a9355a0904973536ec7562bc493c0a02dbb7c964e1271eca" },
            { "retriever/home/ThighL", "64e78e5c9c5610e0f5ea29468e8b72a5929dc61ec8cc9675f2b3c45adaaac3c8" },
            { "retriever/home/ShinL", "f6fd81f0e7872712860f89fe70b729edf50f3ea9118de41a47543d8505f30534" },
            { "retriever/home/ShoeL", "d28152437a4ebb5148e93330270824ac1c2150722286b9012bcecc0cd70a8b86" },
            { "retriever/home/UpperArmL", "41792dd1dac8063c4af8597a47156510b5656755e5d3f7d1bf00d2eb1275724b" },
            { "retriever/home/ForearmL", "3d28198930411057bbeb2bf99b84531656ff6972b51aace8c597cdfb58b64cf6" },
            { "retriever/away/Head", "89518d9da26b10664eab197f1124b36c85e8fab52079cb3c567b78315f4b2cb2" },
            { "retriever/away/Torso", "4011906c8cfc38550111341dc53cb2f0dcc8a405495c528ff2d738a1a42c3a96" },
            { "retriever/away/ThighL", "1f4f2830b5be45ddb86c84f32eed2eb1044bcde00fce49a0000ccf183a8b9f19" },
            { "retriever/away/ShinL", "ec05ab021b2ad229854e9b3442d6020476d430f93252f41b71e2431f5a8e8ca5" },
            { "retriever/away/ShoeL", "4d457efae6c67eab00a77ebd7a211099786a1809e8ec111827a6ae747ed852e5" },
            { "retriever/away/UpperArmL", "41792dd1dac8063c4af8597a47156510b5656755e5d3f7d1bf00d2eb1275724b" },
            { "retriever/away/ForearmL", "427d7cb97d9f067b441a7a3f6a2a8615ba4d983aa5767fc16c558feb56fe2494" },
            { "finisher/home/Head", "1dd5d8251ce6efd055ffe3ce629084f9fbb35bb231013f88d019164ec0bf0175" },
            { "finisher/home/Torso", "4e5973170ea48558a83e1a397280ab35142eda671618d3937652e545e7916054" },
            { "finisher/home/ThighL", "7ee1111bc445fad5246c49a7ce4d8fcb4a7624c563ed6fbed143f6ccd278d47c" },
            { "finisher/home/ShinL", "61fc6c844f932b5ec79653e3061c645aee93a3b6f27dff0d1a584133337c8534" },
            { "finisher/home/ShoeL", "3bc5f4517b6af6d515f5368382779b6f2581cdbd7be9fcd38f0ad2a804311ee5" },
            { "finisher/home/UpperArmL", "f402dc994fa1580661c5cde7aed22bf81bff6b60746aedb2e121c16af11fd41d" },
            { "finisher/home/ForearmL", "19fa7d1e3483d3a742aa5871da65f5aa576291a72237042e2462e02e31ac37bb" },
            { "finisher/away/Head", "1dd5d8251ce6efd055ffe3ce629084f9fbb35bb231013f88d019164ec0bf0175" },
            { "finisher/away/Torso", "0626acf730835eba69d505ac106e0ca7f3b52e6870f60ba9e571ac8e3cd9101d" },
            { "finisher/away/ThighL", "8ece9bbb27ad7e641177e7d597331339eca64a480972709977d76e20fda56c95" },
            { "finisher/away/ShinL", "da6dad0a0c884e065c4ea391362ec38975f4a41dd4e251d2ae66a4e75372cd5b" },
            { "finisher/away/ShoeL", "6b8054738c3eecdbfb10717f77292bda25faf63630f00ce7995827723369b650" },
            { "finisher/away/UpperArmL", "f402dc994fa1580661c5cde7aed22bf81bff6b60746aedb2e121c16af11fd41d" },
            { "finisher/away/ForearmL", "cd77c58f99a8a28cfa5d5ba84bd5e6ec42b09094375489c9443101645c990411" },
            { "tactician/home/Head", "6914c757ff1ba77db940b63a561930d56625771da538a49ae135bd856e65bb18" },
            { "tactician/home/Torso", "e6e6d88b1289399a20b77a4fb0f99ae05fd37e0283498327c64e2c4ffff63abf" },
            { "tactician/home/ThighL", "e2ec6f0e390bb8fb72f1932de4f4233d6037261047eef70cf70865205ba827bf" },
            { "tactician/home/ShinL", "60d699b41d223b33545513be10a180b7bca01fe9a96ec460edf006a1bc9781fd" },
            { "tactician/home/ShoeL", "d11556f5d8b273ffd4fe1b956986cda6a600c12ee6917320163817defabe984c" },
            { "tactician/home/UpperArmL", "f19c8b0421e7495c369b86e1c9a7a47d07864559ad85302d6af78fd8159fe81e" },
            { "tactician/home/ForearmL", "30e28a3403ac210a056173bc269fc968ed3784b60197b09ac7d5904e6252049f" },
            { "tactician/away/Head", "852235711f513888701ed4190a070790c0395721f6e9b3d97b58f1f72c9a9357" },
            { "tactician/away/Torso", "0645c00f0273509d7094781fd786f3d821495fd39d7140fae0410ce83943cf16" },
            { "tactician/away/ThighL", "bcd8c4a65971a578ea0fa5dd3bb7a762e2bd9d720ecc24cd1440f571d3fd13d3" },
            { "tactician/away/ShinL", "aeccce9e61fac363d51f09dff159d3969a3a9eeaffe7a5d8c1cd69d44658ebee" },
            { "tactician/away/ShoeL", "9178821938970a8588f3b09ae7dfcb0abd61589be0dcbcac0f36ba13e2942e50" },
            { "tactician/away/UpperArmL", "1b3a71c6b88529d09959f4ef6f3d2710f29e02c319234993876e48dd80980d5e" },
            { "tactician/away/ForearmL", "a6c546985989020b576148abee065050ecfa7a3f709a9fbee68ba5cccc8681c6" },
        };

        private GameObject root;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Object.Destroy(root);
            yield return null;
        }

        private static Mesh MeshOf(Component figure, string part) => figure.transform.Find(part).GetComponent<MeshFilter>().sharedMesh;

        private static string Hash(Mesh mesh)
        {
            using (var stream = new MemoryStream())
            using (var writer = new BinaryWriter(stream))
            using (var sha = SHA256.Create())
            {
                void Points(Vector3[] points)
                {
                    writer.Write(points.Length);
                    foreach (var p in points) { writer.Write(p.x); writer.Write(p.y); writer.Write(p.z); }
                }
                Points(mesh.vertices);
                Points(mesh.normals);
                var colours = mesh.colors32;
                writer.Write(colours.Length);
                foreach (var c in colours) { writer.Write(c.r); writer.Write(c.g); writer.Write(c.b); writer.Write(c.a); }
                var triangles = mesh.triangles;
                writer.Write(triangles.Length);
                foreach (int t in triangles) writer.Write(t);
                writer.Flush();
                return BitConverter.ToString(sha.ComputeHash(stream.ToArray())).Replace("-", "").ToLowerInvariant();
            }
        }

        [Test]
        public void TheFourPlayers_KeepTheirMeshes()
        {
            root = new GameObject("Golden meshes");
            var drawn = new Dictionary<string, string>();
            foreach (string id in Profiles)
                foreach (bool away in new[] { false, true })
                {
                    var figure = new GameObject(id).AddComponent<CharacterView>();
                    figure.transform.SetParent(root.transform, false);
                    figure.InitializePortrait(id, away);
                    foreach (string part in Parts)
                        drawn[id + (away ? "/away/" : "/home/") + part] = Hash(MeshOf(figure, part));
                }
            foreach (var entry in drawn) TestContext.WriteLine("{ \"" + entry.Key + "\", \"" + entry.Value + "\" },");

            Assert.That(drawn, Is.EquivalentTo(Golden));
        }

        // Increment 2 (the wardrobe): the racket of the player and of the rival, and a Titan with only starter pieces, as drawn by 09002751,
        // before any of it. They never change.
        private static readonly Dictionary<string, string> GoldenWardrobe = new Dictionary<string, string>
        {
            { "player/Racket", "eff6d9d73a7f73aa20537b2c8ed5c9a8809cdaca40befea8b3f6506fdf3aff50" },
            { "rival/Racket", "ba1aedc33467dd852a506c0e78c927fefbb90611a031b2f1091533c92cc45ce8" },
            { "titan/Head", "48303558fa5a2869b509493a089221906ac1be8753911a4708ab07b1f1c297f0" },
            { "titan/Torso", "8d147e1fe5483f5b3100381259bbdb0047113f364dd178c1e4e0a4abeabec8a9" },
            { "titan/ThighL", "ac3caad80a1374baebd5144227acfb36d474d9d77841d9356b6fc40b9968bc7b" },
            { "titan/ShinL", "3531ebc2247617273b5d68abc04f0f3e65e4ebad73be7b417ff6692c6b1b1331" },
            { "titan/ShoeL", "87de185aff59afb5acd03b74418f642e51cf3f02c1e323a55df7a60046e4ca27" },
            { "titan/UpperArmL", "3e8c779a0a56e2af1fab9650da267b2dd78db1acc2fda88dbc7c3d74fd86e448" },
            { "titan/ForearmL", "14764570a3f92f1c681b025bccbff4e322dc4c4cdc7dd184a3f7c9b117b67b03" },
            { "titan/Racket", "eff6d9d73a7f73aa20537b2c8ed5c9a8809cdaca40befea8b3f6506fdf3aff50" },
        };

        [Test]
        public void TheRacketsAndTheStarterTitan_KeepTheirMeshes()
        {
            root = new GameObject("Golden wardrobe");
            CharacterView Live(bool human)
            {
                var figure = new GameObject(human ? "Player" : "Rival").AddComponent<CharacterView>();
                figure.transform.SetParent(root.transform, false);
                figure.Initialize(human, human ? CharacterView.HumanPalette : CharacterView.RivalPalette);
                return figure;
            }
            var player = Live(true);
            var drawn = new Dictionary<string, string>
            {
                { "player/Racket", Hash(MeshOf(player, "Racket")) }, { "rival/Racket", Hash(MeshOf(Live(false), "Racket")) }
            };
            player.SetTitan(TitanLook.Default);
            foreach (string part in Parts.Append("Racket")) drawn["titan/" + part] = Hash(MeshOf(player, part));
            foreach (var entry in drawn) TestContext.WriteLine("{ \"" + entry.Key + "\", \"" + entry.Value + "\" },");

            Assert.That(drawn, Is.EquivalentTo(GoldenWardrobe));
        }

        private CharacterView Portrait(string id)
        {
            var figure = new GameObject(id).AddComponent<CharacterView>();
            figure.transform.SetParent(root.transform, false);
            figure.InitializePortrait(id);
            return figure;
        }

        private static string[] Meshes(CharacterView figure) => Parts.Select(part => Hash(MeshOf(figure, part))).ToArray();

        private static IReadOnlyList<string> Options(TitanSlot slot) => TitanLookCatalog.Options(slot);

        // Every piece different from the default one.
        private static TitanLook Dressed() => TitanLook.Default
            .With(TitanSlot.Skin, "deep").With(TitanSlot.Build, "strong").With(TitanSlot.Hair, "curls")
            .With(TitanSlot.HairColor, "blond").With(TitanSlot.Beard, "yes").With(TitanSlot.Cut, "runner")
            .With(TitanSlot.Shirt, "pink").With(TitanSlot.Shorts, "plum");

        [Test]
        public void ATitan_ChangesTheFigureNotThePose()
        {
            root = new GameObject("Titan figure");
            var figure = Portrait(PlayerCatalog.FinisherId);
            var pose = figure.RacketLocalPosition;
            var head = MeshOf(figure, "Head");
            string before = Hash(head);
            int version = figure.LookVersion;

            figure.SetTitan(Dressed());

            Assert.That(Hash(MeshOf(figure, "Head")), Is.Not.EqualTo(before));
            Assert.That(figure.ProfileId, Is.EqualTo(PlayerCatalog.FinisherId));
            Assert.That(figure.RacketLocalPosition, Is.EqualTo(pose));
            Assert.That(MeshOf(figure, "Head"), Is.SameAs(head), "refilled in place for the replay copies");
            Assert.That(figure.LookVersion, Is.GreaterThan(version), "the floor reflection reads this");

            var fresh = new GameObject("Portrait of a Titan").AddComponent<CharacterView>();
            fresh.transform.SetParent(root.transform, false);
            fresh.InitializePortrait(PlayerCatalog.FinisherId, Dressed());
            Assert.That(Meshes(fresh), Is.EqualTo(Meshes(figure)));
            Assert.That(fresh.RacketLocalPosition, Is.EqualTo(pose));
        }

        // WCAG contrast between two opaque colours.
        private static float Contrast(Color a, Color b)
        {
            float Linear(float c) => c <= .04045f ? c / 12.92f : Mathf.Pow((c + .055f) / 1.055f, 2.4f);
            float Luminance(Color c) => .2126f * Linear(c.r) + .7152f * Linear(c.g) + .0722f * Linear(c.b);
            float la = Luminance(a), lb = Luminance(b);
            return (Mathf.Max(la, lb) + .05f) / (Mathf.Min(la, lb) + .05f);
        }

        private static Color32 Hex(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);

        [Test]
        public void TitanShirts_AreFarFromTheRivalCream()
        {
            var expected = new[] { 0x009885, 0xf59f25, 0xfb462d, 0x8b54d9, 0x2f6fdb, 0xd93a7c, 0x3f9b3a, 0x35488a };
            var ids = Options(TitanSlot.Shirt);
            Assert.That(ids.Count, Is.EqualTo(expected.Length));
            for (int i = 0; i < ids.Count; i++)
            {
                Color32 shirt = AthleteLook.Of(TitanLook.Default.With(TitanSlot.Shirt, ids[i])).Kit.Shirt;
                Assert.That(shirt, Is.EqualTo(Hex(expected[i])), ids[i]);
                Assert.That(Contrast(shirt, Hex(0xfff3d8)), Is.GreaterThanOrEqualTo(1.7f), ids[i]);
            }
        }

        [Test]
        public void EveryOption_ChangesAMesh()
        {
            root = new GameObject("Titan options");
            var figure = Portrait(PlayerCatalog.ReferenceId);
            foreach (TitanSlot slot in Enum.GetValues(typeof(TitanSlot)))
            {
                var seen = new Dictionary<string, string>();
                foreach (string id in Options(slot))
                {
                    figure.SetTitan(TitanLook.Default.With(slot, id));
                    string drawn = string.Join("|", Meshes(figure));
                    Assert.That(seen.ContainsKey(drawn), Is.False,
                        slot + " " + id + " draws the same as " + (seen.TryGetValue(drawn, out var other) ? other : ""));
                    seen[drawn] = id;
                }
            }
        }

        [Test]
        public void AnyTitan_StaysUnderTheTriangleBudget()
        {
            root = new GameObject("Titan budget");
            var figure = Portrait(PlayerCatalog.ReferenceId);
            int most = 0;
            foreach (string hair in Options(TitanSlot.Hair))
                foreach (string beard in Options(TitanSlot.Beard))
                    foreach (string cut in Options(TitanSlot.Cut))
                        foreach (string build in Options(TitanSlot.Build))
                        {
                            figure.SetTitan(TitanLook.Default.With(TitanSlot.Hair, hair).With(TitanSlot.Beard, beard)
                                .With(TitanSlot.Cut, cut).With(TitanSlot.Build, build));
                            string label = hair + " " + beard + " " + cut + " " + build;
                            var look = figure.Look;
                            Assert.That(new[] { look.Hair.ToString(), look.Cut.ToString(), look.Build.ToString() },
                                Is.EqualTo(new[] { hair, cut, build }).IgnoreCase, label);
                            Assert.That(look.Beard, Is.EqualTo(beard == "yes"), label);
                            int triangles = figure.GetComponentsInChildren<MeshFilter>().Sum(f => f.sharedMesh.triangles.Length / 3);
                            Assert.That(triangles, Is.LessThan(5500), label);
                            most = Math.Max(most, triangles);
                        }
            TestContext.WriteLine("largest Titan: " + most + " triangles");
        }

        [Test]
        public void SetTitanNull_RestoresTheProfile()
        {
            root = new GameObject("Titan off");
            var live = new GameObject("Live").AddComponent<CharacterView>();
            live.transform.SetParent(root.transform, false);
            live.Initialize(true, CharacterView.HumanPalette);
            var profile = Meshes(live);

            live.SetTitan(Dressed());
            var titan = Meshes(live);
            Assert.That(titan, Is.Not.EqualTo(profile));
            live.SetTitan(null);
            Assert.That(Meshes(live), Is.EqualTo(profile));

            // A change of style underneath moves the pose, not the Titan; taking it off shows the new profile.
            live.SetTitan(Dressed());
            live.SetProfile(PlayerCatalog.TacticianId);
            Assert.That(live.ProfileId, Is.EqualTo(PlayerCatalog.TacticianId));
            Assert.That(Meshes(live), Is.EqualTo(titan));
            live.SetTitan(null);
            var tactician = new GameObject("Tactician").AddComponent<CharacterView>();
            tactician.transform.SetParent(root.transform, false);
            tactician.InitializePortrait(PlayerCatalog.TacticianId);
            Assert.That(Meshes(live), Is.EqualTo(Meshes(tactician)));
        }
    }
}

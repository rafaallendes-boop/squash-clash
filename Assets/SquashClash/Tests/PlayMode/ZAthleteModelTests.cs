using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Players;
using SquashClash.Core.Rally;
using SquashClash.Core.Shot;
using SquashClash.Runtime.Shot;
using SquashClash.Runtime.Visual;
using UnityEngine;
using UnityEngine.TestTools;

namespace SquashClash.Runtime.Tests
{
    public sealed class ZAthleteModelTests
    {
        private readonly string[] ids =
        {
            PlayerCatalog.ReferenceId, PlayerCatalog.RetrieverId, PlayerCatalog.FinisherId, PlayerCatalog.TacticianId
        };

        private GameObject root;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Object.Destroy(root);
            yield return null;
        }

        [Test]
        public void FourPortraitsHaveDistinctHairKitsAndPosesWithoutReplacingTheReplayMeshes()
        {
            root = new GameObject("Portrait test");
            var actor = root.AddComponent<CharacterView>();
            actor.InitializePortrait(ids[0]);
            var head = root.transform.Find("Head").GetComponent<MeshFilter>();
            var jersey = root.transform.Find("Torso").GetComponent<MeshFilter>();
            var mesh = head.sharedMesh;
            var silhouettes = new HashSet<Vector3>();
            var shirts = new HashSet<Color32>();
            var poses = new HashSet<Vector3>();
            foreach (string id in ids)
            {
                actor.SetProfile(id);
                Assert.That(actor.ProfileId, Is.EqualTo(id));
                Assert.That(root.transform.childCount, Is.EqualTo(ReplayBuffer.Parts));
                Assert.That(head.sharedMesh, Is.SameAs(mesh));
                Assert.That(silhouettes.Add(mesh.bounds.size), Is.True, "new head silhouette for " + id);
                Assert.That(poses.Add(actor.RacketLocalPosition), Is.True, "new pose for " + id);
                Assert.That(shirts.Add(jersey.sharedMesh.colors32.GroupBy(c => c).OrderByDescending(g => g.Count()).First().Key),
                    Is.True, "new primary jersey colour for " + id);
                var triangles = root.GetComponentsInChildren<MeshFilter>().Sum(p => p.sharedMesh.triangles.Length / 3);
                Assert.That(triangles, Is.LessThan(5500), "per-athlete geometry budget including the racket");
                TestContext.WriteLine($"{id} {triangles} triangles");
            }
            actor.SetProfile("retired-id");
            Assert.That(actor.ProfileId, Is.EqualTo(PlayerCatalog.ReferenceId));
            Assert.That(root.GetComponentsInChildren<Collider>(), Is.Empty);
        }

        [Test]
        public void PreviewBreathesOnItsOwnClockAndChangingCostumeDoesNotMoveTheLiveBody()
        {
            root = new GameObject("Live and portrait test");
            var portrait = new GameObject("Studio").AddComponent<CharacterView>();
            portrait.transform.SetParent(root.transform, false);
            portrait.InitializePortrait(PlayerCatalog.ReferenceId);
            var live = new GameObject("Live").AddComponent<CharacterView>();
            live.transform.SetParent(root.transform, false);
            live.Initialize(true, CharacterView.HumanPalette);
            var p = live.transform.localPosition;
            var q = live.transform.localRotation;
            var head = live.RacketLocalPosition;
            foreach (string id in ids)
            {
                live.SetProfile(id);
                portrait.SetProfile(id);
                var start = portrait.RacketLocalPosition;
                portrait.Animate(0);
                Assert.That(portrait.RacketLocalPosition, Is.EqualTo(start));
                portrait.Animate(.1f);
                Assert.That(portrait.RacketLocalPosition, Is.Not.EqualTo(start));
                Assert.That(live.transform.localPosition, Is.EqualTo(p));
                Assert.That(live.transform.localRotation, Is.EqualTo(q));
                Assert.That(live.RacketLocalPosition, Is.EqualTo(head));
            }
        }
    }

    public sealed class ZAthleteStrokeTests : ZFirstRunFixture
    {
        [UnitySetUp] public IEnumerator Setup() => Boot(false);
        [UnityTearDown] public IEnumerator Cleanup() => Shutdown();

        [Test]
        public void TheSolvedShotDrivesTheFinishButTheRacketStillMeetsSwingView()
        {
            app.Clock.Paused = false;
            var actor = app.Players.Human.Find("Figure").GetComponent<CharacterView>();
            var swing = app.GetComponent<SwingView>();
            var fx = app.GetComponent<StrokeFx>();

            float Strike(float height, float power, CharacterView.StrokeShape expected)
            {
                app.LaunchCurrent();
                Assert.That(controller.Plan.Exists, Is.True);
                Assert.That(app.Host.ClockMap.TrySimToReal(controller.Plan.TStarStep, 0, out double release), Is.True);
                for (int i = 0; i < 1500 && app.Host.ObservedRealTime + StepReal < release; i++) app.Host.Advance(StepReal);
                double rest = release - app.Host.ObservedRealTime;
                if (rest > 0) app.Host.Advance(rest);
                controller.Enqueue(new ClosedGesture(app.Host.LaunchId, "athlete-" + app.Host.LaunchId, 1,
                    app.Host.LaunchRealTime + .01, release, true, GestureOutcome.Swing, new Vector2(3.2f, height),
                    power, app.Host.ActiveConfig.Source, "athlete fixture", release));
                controller.ProcessPending();
                Assert.That(controller.LastRecord.Applied, Is.True, controller.LastRecord.Reason);
                Assert.That(actor.Shape, Is.EqualTo(expected));
                actor.Animate(0);
                float finish = 0;
                for (int i = 1; i <= 65; i++)
                {
                    swing.Tick(.01);
                    fx.Tick(.01f);
                    actor.Animate(.01f);
                    if (i <= 12)
                        Assert.That(Vector3.Distance(actor.transform.Find("Racket").position, swing.Rig.Find("Racket").position),
                            Is.LessThanOrEqualTo(.005f), expected + " at " + i * 10 + " ms");
                    if (i == 34) finish = actor.RacketLocalPosition.y;
                }
                Assert.That(actor.Swinging, Is.False);
                return finish;
            }

            float drop = Strike(.85f, .2f, CharacterView.StrokeShape.Drop);
            float drive = Strike(1.7f, .65f, CharacterView.StrokeShape.Drive);
            float lob = Strike(3.65f, .65f, CharacterView.StrokeShape.Lob);
            Assert.That(drive, Is.GreaterThan(drop + .1f));
            Assert.That(lob, Is.GreaterThan(drive + .04f));
        }
    }
}

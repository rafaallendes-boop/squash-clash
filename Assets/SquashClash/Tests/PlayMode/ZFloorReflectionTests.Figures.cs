using System.Collections;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Court;
using SquashClash.Core.Rally;
using SquashClash.Runtime.Court;
using SquashClash.Runtime.Visual;
using UnityEngine;
using UnityEngine.TestTools;

namespace SquashClash.Runtime.Tests
{
    // The players on the varnish, on the real shader (criterion 12).
    public sealed partial class ZFloorReflectionTests
    {
        [Test]
        public void TheShader_StainsTheFloorUnderAPlayer_AsTheArithmeticSays()
        {
            var figure = new FloorFigure { Feet = new Vector3(1.6f, 0, 3.4f), Shirt = new Color(.98f, .27f, .18f), Shorts = new Color(.5f, .45f, .6f), Strength = 1 };
            int stained = 0;
            foreach (var eye in new[] { Match, Low })
            {
                var run = eye - figure.Feet; run.y = 0; run.Normalize();
                foreach (float along in new[] { .04f, .15f, .3f, .6f, -.5f })
                    foreach (float side in new[] { 0f, .15f, .6f })
                    {
                        var at = figure.Feet + run * along + Vector3.Cross(run, Vector3.up) * side;
                        Build(CourtThemeId.Show, true, true); Color alone = Look(eye, at);
                        var floor = Build(CourtThemeId.Show, true, true);
                        floor.SetVector("_FloorFigure0", new Vector4(figure.Feet.x, figure.Feet.z, 1, 0));
                        floor.SetVector("_FloorShirt0", figure.Shirt); floor.SetVector("_FloorShorts0", figure.Shorts);
                        Color seen = Look(eye, at);
                        float share = FloorReflection.Stain(at, eye, figure, out _);
                        if (share < .01f) Assert.That(Worst(seen, alone), Is.LessThanOrEqualTo(2f / 255), $"nothing at {at} from {eye}");
                        else if (share > .4f) { Assert.That(Worst(seen, alone), Is.GreaterThan(2f / 255), $"a stain at {at} from {eye}, share {share}"); stained++; }
                    }
            }
            Assert.That(stained, Is.GreaterThan(3));
        }
    }

    // Which players the floor is told about, in the app: the live ones, the replay's while it plays, and nobody who is hidden (criteria 12, 13 and 15).
    public sealed class ZFloorFigureTests : ZFirstRunFixture
    {
        private CourtView court;

        [UnitySetUp]
        public IEnumerator Setup()
        {
            FloorReflection.Enabled = true;
            yield return Boot(false);
            app.Clock.Paused = false;
            app.SetCourtTheme(CourtThemeId.Show);
            court = Object.FindFirstObjectByType<CourtView>();
            yield return null; yield return null;
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            var player = app != null ? app.GetComponent<ReplayPlayer>() : null;
            if (player != null) player.Cut();
            if (app != null) app.SetCourtTheme(CourtThemeId.Cobre);
            yield return Shutdown();
        }

        private Material Floor => court.GetComponentsInChildren<MeshRenderer>().Select(r => r.sharedMaterial).First(m => m != null && m.HasProperty("_ArenaCue"));
        private Vector4 Figure(int i) => Floor.GetVector("_FloorFigure" + i);

        private void AssertUnder(int i, Vector3 at, string why)
        {
            var figure = Figure(i);
            Assert.That(figure.z, Is.GreaterThan(.5f), why + ": figure " + i + " is on the floor");
            Assert.That(new Vector2(figure.x - at.x, figure.y - at.z).magnitude, Is.LessThan(.05f), why + ": figure " + i + " at its feet");
        }

        [UnityTest]
        public IEnumerator TheLivePlayers_AreFollowed_InTheirOwnColours()
        {
            foreach (var place in new[] { new Vector2(1.4f, 6.2f), new Vector2(4.8f, 3.1f) })
            {
                app.Players.Place(place, new Vector2(6.4f - place.x, 7.5f));
                yield return null; yield return null;
                AssertUnder(0, app.Players.Human.position, "live"); AssertUnder(1, app.Players.Rival.position, "live");
            }
            for (int i = 0; i < 2; i++)
            {
                var view = (i == 0 ? app.Players.Human : app.Players.Rival).GetComponentInChildren<CharacterView>(true);
                var kit = AthleteModel.Kit(view.ProfileId, away: i == 1);
                Assert.That(Vector4.Distance(Floor.GetVector("_FloorShirt" + i), (Vector4)kit.Shirt), Is.LessThan(.01f), "shirt " + i);
                Assert.That(Vector4.Distance(Floor.GetVector("_FloorShorts" + i), (Vector4)kit.Shorts), Is.LessThan(.01f), "shorts " + i);
            }
        }

        [UnityTest]
        public IEnumerator HiddenPlayers_LeaveTheFloor()
        {
            yield return null;
            AssertUnder(0, app.Players.Human.position, "before");
            app.Players.SetHidden(true);
            yield return null; yield return null;
            Assert.That(Figure(0).z, Is.Zero); Assert.That(Figure(1).z, Is.Zero);
            app.Players.SetHidden(false);
            yield return null; yield return null;
            AssertUnder(0, app.Players.Human.position, "back"); AssertUnder(1, app.Players.Rival.position, "back");
        }

        [UnityTest]
        public IEnumerator InAReplay_TheStainsFollowTheReplaysFigures()
        {
            var clip = new ReplayBuffer(64, 40f, 8);
            for (int k = 0; k < 60; k++)
            {
                clip.Append(1f / 60, new Vector3(3, 1, 4), false);
                for (int f = 0; f < ReplayBuffer.Figures; f++)
                {
                    clip.SetRoot(f, new Vector3(1.2f + 3.6f * f + k * .01f, 0, 2.2f + k * .02f), Quaternion.identity);
                    for (int p = 0; p < ReplayBuffer.Parts; p++) clip.SetPart(f, p, Vector3.zero, Quaternion.identity, Vector3.one);
                }
            }
            var player = app.GetComponent<ReplayPlayer>();
            player.enabled = false;
            Assert.That(player.Play(clip), Is.True);
            foreach (float step in new[] { .2f, .3f })
            {
                player.Tick(step);
                yield return null; yield return null;
                for (int f = 0; f < 2; f++) AssertUnder(f, player.Stage.Figure(f).position, "replay");
            }
            player.Cut();
            yield return null; yield return null;
            AssertUnder(0, app.Players.Human.position, "after the replay"); AssertUnder(1, app.Players.Rival.position, "after the replay");
        }

        [UnityTest]
        public IEnumerator TellingTheFloor_AllocatesNothing()
        {
            yield return null; yield return null;
            AssertUnder(0, app.Players.Human.position, "live");
            long before = System.GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 200; i++) court.TrackFigures();
            Assert.That(System.GC.GetAllocatedBytesForCurrentThread() - before, Is.Zero);
        }
    }
}

using System;
using System.Collections;
using NUnit.Framework;
using SquashClash.Core.Rally;
using SquashClash.Runtime.Court;
using SquashClash.Runtime.Rally;
using SquashClash.Runtime.Visual;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace SquashClash.Runtime.Tests
{
    public sealed class ZLiveCrowdTests : ZFirstRunFixture
    {
        private static readonly int Motion = Shader.PropertyToID("_CrowdMotion");

        [UnitySetUp] public IEnumerator Setup() => Boot(true);
        [UnityTearDown] public IEnumerator Cleanup() => Shutdown();

        [UnityTest]
        public IEnumerator CobreCrowdReactsToThePointAndResult_FreezesOnPauseAndReplay()
        {
            var club = GameObject.Find("Cobre club");
            Assert.That(club, Is.Not.Null);
            var material = club.GetComponent<MeshRenderer>().sharedMaterial;
            Assert.That(material.HasProperty(Motion), Is.True, "the existing court draw carries the crowd motion");
            var mesh = club.GetComponent<MeshFilter>().sharedMesh;
            Assert.That(mesh.HasVertexAttribute(VertexAttribute.TexCoord1), Is.True, "the geometry carries each spectator's weights");

            PlayerPrefs.SetInt("sc.firstRun.tutorialSeen", 1);
            rally.Autopilot = true;
            rally.AutopilotTimingSigmaMs = 30;
            rally.Seed = 9;
            Click("menu-play");
            Refresh();
            yield return null;
            yield return null;
            Vector4 live = material.GetVector(Motion);
            Assert.That(live.x, Is.GreaterThan(0), "the audience breathes while the ball is live");
            Assert.That(live.y, Is.Zero, "no celebration in play");
            yield return null;
            Assert.That(material.GetVector(Motion).x, Is.GreaterThan(live.x));

            Assert.That(Drive(() => rally.Phase == RallyPhase.PointOver && rally.LastPoint.GetValueOrDefault().Winner.HasValue, 300), Is.True);
            yield return null;
            yield return null;
            int shots = rally.LastPoint.Value.Shots;
            Vector4 closed = material.GetVector(Motion);
            Assert.That(closed.y, Is.EqualTo(shots <= 3 ? .27f : shots < 12 ? .43f : .63f));
            Assert.That(closed.z, Is.GreaterThan(0));
            app.Clock.Paused = true;
            yield return null;
            yield return null;
            Assert.That(material.GetVector(Motion), Is.EqualTo(closed), "the gesture freezes on pause");
            app.Clock.Paused = false;
            rally.SkipWait();
            rally.Tick();
            Refresh();
            yield return null;
            yield return null;
            Assert.That(material.GetVector(Motion).y, Is.Zero, "an early serve seats the audience");

            Assert.That(Drive(() => rally.Phase == RallyPhase.MatchOver, 1500), Is.True, "the Demo match must finish");
            yield return null;
            yield return null;
            Assert.That(material.GetVector(Motion).y, Is.EqualTo(.9f), "most spectators stand for the result");
            var court = club.GetComponentInParent<CourtView>();
            var step = typeof(CourtView).GetMethod("TickCrowd");
            Assert.That(step, Is.Not.Null);
            var tick = (Action<float>)Delegate.CreateDelegate(typeof(Action<float>), court, step);
            for (int i = 0; i < 20; i++) tick(.016f);
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 2000; i++) tick(.016f);
            long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.That(allocated, Is.Zero, "updating the existing court material allocates nothing");

            var replay = app.GetComponent<ReplayPlayer>();
            replay.enabled = false;
            var buffer = new ReplayBuffer(2, 2, 1);
            for (int frame = 0; frame < 2; frame++)
            {
                buffer.Append(1, new Vector3(3, 1, 5), false);
                for (int figure = 0; figure < ReplayBuffer.Figures; figure++)
                {
                    buffer.SetRoot(figure, new Vector3(2 + figure, 0, 6), Quaternion.identity);
                    for (int part = 0; part < ReplayBuffer.Parts; part++)
                        buffer.SetPart(figure, part, Vector3.zero, Quaternion.identity, Vector3.one);
                }
            }
            Assert.That(replay.Play(buffer), Is.True);
            yield return null;
            yield return null;
            Assert.That(material.GetVector(Motion), Is.EqualTo(Vector4.zero), "the audience is static during the replay");
            replay.Cut();
            yield return null;
            yield return null;
            Assert.That(material.GetVector(Motion).y, Is.EqualTo(.9f), "the result pose returns");
        }
    }
}

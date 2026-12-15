using System.Collections;
using NUnit.Framework;
using SquashClash.Core.Rally;
using SquashClash.Runtime.Visual;
using UnityEngine;
using UnityEngine.TestTools;
using Lens = UnityEngine.Camera;

namespace SquashClash.Runtime.Tests
{
    public sealed class ZReplayLensTests : ZDeviceFixture
    {
        [UnityTearDown] public IEnumerator CleanUp() => Shutdown();

        [UnityTest]
        public IEnumerator ReplayFitsContactsAndRestoresTheOnlyGameView(
            [Values(0, 2)] int device, [Values(true, false)] bool backCorners)
        {
            yield return Boot(Phones[device], false);
            var player = app.GetComponent<ReplayPlayer>();
            var input = Lens.main;
            var projection = input.projectionMatrix;
            var world = input.worldToCameraMatrix;
            int mask = input.cullingMask;
            var clip = new ReplayBuffer(3, 5, 2);
            var court = app.Config.Court;
            var path = backCorners
                ? new[]{new Vector3(0, .06f, court.Length), new Vector3(court.Width, .06f, court.Length)}
                : new[]{new Vector3(.6f, 1, 8.6f), new Vector3(.02f, 1, 8.6f), new Vector3(.6f, 1, 8.6f)};
            foreach (var point in path)
            {
                clip.Append(.05f, point, false);
                for (int f=0; f<ReplayBuffer.Figures; f++)
                {
                    clip.SetRoot(f, new Vector3(2.2f + f * 2, 0, 5), Quaternion.identity);
                    for (int i=0; i<ReplayBuffer.Parts; i++)
                        clip.SetPart(f, i, Vector3.zero, Quaternion.identity, Vector3.one);
                }
            }
            Assert.That(player.Play(clip), Is.True);
            var view = GameObject.Find("Replay camera").GetComponent<Lens>();
            Assert.That(view.targetTexture, Is.SameAs(input.targetTexture));
            Assert.That(view.transform.position.y, Is.LessThan(input.transform.position.y));
            Assert.That(view.cullingMask, Is.EqualTo(mask));
            Assert.That(input.cullingMask, Is.Zero);
            foreach (var point in path)
            {
                var panel = view.WorldToViewportPoint(point);
                Assert.That(panel.x, Is.InRange(0f,1f));
                Assert.That(panel.y, Is.InRange(0f,1f));
            }
            Assert.That(Lens.main, Is.SameAs(input));
            Assert.That(input.projectionMatrix, Is.EqualTo(projection));
            Assert.That(input.worldToCameraMatrix, Is.EqualTo(world));
            player.Cut();
            Assert.That(input.cullingMask, Is.EqualTo(mask));
            Assert.That(input.projectionMatrix, Is.EqualTo(projection));
            Assert.That(input.worldToCameraMatrix, Is.EqualTo(world));
            yield return null;
            Assert.That(view == null, Is.True);
        }
    }
}

using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using SquashClash.Core.Config;
using SquashClash.Core.Rally;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Ball;
using SquashClash.Runtime.Visual;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SquashClash.Runtime.Tests
{
    // RAL-212 (spec 2026-12-21-best-point-vertical-share, section 7, A4): the clip's time map is the head the replay on screen has with its automatic slow
    // motion, frame by frame at 30 fps (within 1 ms).
    public sealed class ZClipTimelineTests
    {
        private const float Step = 1f / 30f;

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            var app = AppBootstrap.Instance;
            var player = app != null ? app.GetComponent<ReplayPlayer>() : null;
            if (player != null) player.Cut();
            return PlayModeTestWorld.ClearApp();
        }

        private static ReplayBuffer Point(float seconds, float stroke, float end)
        {
            var b = new ReplayBuffer(1300, 40f, 64);
            int frames = Mathf.RoundToInt(seconds * 60f) + 1;
            for (int k = 0; k < frames; k++)
            {
                b.Append(k == 0 ? 0f : 1f / 60f, new Vector3(3f, 1f, 4f), false);
                for (int f = 0; f < ReplayBuffer.Figures; f++)
                {
                    b.SetRoot(f, new Vector3(2f + f, 0f, 5f), Quaternion.identity);
                    for (int p = 0; p < ReplayBuffer.Parts; p++) b.SetPart(f, p, Vector3.zero, Quaternion.identity, Vector3.one);
                    b.SetTrail(f, false, 0f);
                }
                if (k == Mathf.RoundToInt(stroke * 60f)) b.AddHumanStroke(true, false, false);
                if (k == Mathf.RoundToInt(end * 60f)) b.AddPointEnd();
            }
            return b;
        }

        [UnityTest]
        public IEnumerator SourceAt_IsTheHeadOfTheReplayWithAutomaticSlowMotion()
        {
            yield return PlayModeTestWorld.ClearApp();
            yield return SceneManager.LoadSceneAsync("Main");
            yield return null; yield return null;
            var app = AppBootstrap.Instance;
            app.GetComponent<ResumeOverlay>().Continue();
            app.Clock.Paused = false;
            var player = app.GetComponent<ReplayPlayer>();
            player.enabled = false;
            foreach (var clip in new[] { Point(14f, 12f, 12.9f), Point(9f, 3f, 8.5f) })
            {
                var timeline = ClipTimeline.For(clip, true);
                Assert.That(player.Play(clip, ReplayPlayer.NormalSpeed, autoSlow: true), Is.True, "the point plays");
                Assert.That(player.AutoSlowActive, Is.True, "not vacuous: it has a slow window");
                int checkedFrames = 0;
                for (int k = 0; k < timeline.FrameCount; k++)
                {
                    if (k * Step >= timeline.PlaySeconds) break;
                    Assert.That(timeline.SourceAt(k), Is.EqualTo(player.Head).Within(.001f), "frame " + k);
                    checkedFrames++;
                    player.Tick(Step);
                }
                Assert.That(checkedFrames, Is.GreaterThan(200), "not vacuous");
                player.Cut();
            }
        }
    }
}

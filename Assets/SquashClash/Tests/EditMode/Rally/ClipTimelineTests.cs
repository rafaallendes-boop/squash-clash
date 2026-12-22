using System.Collections.Generic;
using NUnit.Framework;
using SquashClash.Core.Court;
using SquashClash.Core.Rally;
using UnityEngine;

namespace SquashClash.Core.Tests.Rally
{
    // RAL-212 (spec 2026-12-21-best-point-vertical-share, section 7, A1 to A3): which stretch of the best point goes into the clip and which recorded
    // second each video frame shows. Synthetic buffers: one frame every 1/fps s; front-wall contacts at the odd seconds of the rally.
    public sealed class ClipTimelineTests
    {
        private const int Fps = 60;

        // frontAt: recorded seconds of the front-wall contacts. strokeAt: the human strokes. pointEnd: NaN for none.
        private static ReplayBuffer Clip(float seconds, IEnumerable<float> frontAt, float[] strokeAt, float pointEnd, int fps = Fps)
        {
            int frames = Mathf.RoundToInt(seconds * fps) + 1;
            var clip = new ReplayBuffer(frames + 8, 60f, 256);
            var front = new HashSet<int>();
            foreach (float at in frontAt) front.Add(Mathf.RoundToInt(at * fps));
            var strokes = new HashSet<int>();
            foreach (float at in strokeAt) strokes.Add(Mathf.RoundToInt(at * fps));
            for (int k = 0; k < frames; k++)
            {
                clip.Append(k == 0 ? 0f : 1f / fps, new Vector3(3f, 1f, 4f), false);
                for (int f = 0; f < ReplayBuffer.Figures; f++)
                {
                    clip.SetRoot(f, new Vector3(f, 0, 5), Quaternion.identity);
                    for (int p = 0; p < ReplayBuffer.Parts; p++) clip.SetPart(f, p, Vector3.zero, Quaternion.identity, Vector3.one);
                    clip.SetTrail(f, false, 0f);
                }
                if (front.Contains(k)) clip.AddContact((int)SurfaceId.FrontWall, 12f);
                if (strokes.Contains(k)) clip.AddHumanStroke(true, false, false);
                if (!float.IsNaN(pointEnd) && k == Mathf.RoundToInt(pointEnd * fps)) clip.AddPointEnd();
            }
            return clip;
        }
        private static IEnumerable<float> OddSeconds(float upTo) { for (float t = 1f; t < upTo; t += 2f) yield return t; }
        // The rally of the spec's example: 14 s, last human stroke at 12, the point ends at 12.9.
        private static ReplayBuffer Main() => Clip(14f, OddSeconds(12f), new[] { 2f, 6f, 10f, 12f }, 12.9f);

        // ---- A1: the example worked by hand in section 6.1 ----
        [Test]
        public void TheExampleOfTheSpec_Gives510Frames_AndTheSecondsOfTheSlowMotion()
        {
            var t = ClipTimeline.For(Main(), true);
            Assert.That(t.From, Is.EqualTo(0f).Within(1e-4f), "a point of 14 s is not trimmed");
            Assert.That(t.To, Is.EqualTo(14f).Within(.01f));
            Assert.That(t.SlowFrom, Is.EqualTo(11.5f).Within(.01f), "half a second before the last stroke");
            Assert.That(t.SlowTo, Is.EqualTo(12.9f).Within(.01f), "to the end of the point");
            Assert.That(t.PlaySeconds, Is.EqualTo(15.4f).Within(.02f), "14 s plus the 1.4 s the slow motion adds");
            Assert.That(t.FrameCount, Is.EqualTo(510), "15.4 + 1.6 s of closing at 30 fps");
            Assert.That(t.SourceAt(390), Is.EqualTo(12.25f).Within(.02f), "at 13.0 s of the video");
            Assert.That(t.SourceAt(429), Is.EqualTo(12.9f).Within(.02f), "at 14.3 s of the video");
        }

        // ---- A2: the trim of a long point ----
        [Test]
        public void APointOf40Seconds_OpensAtTheFirstCutOfTheLast20Seconds()
        {
            var clip = Clip(40f, OddSeconds(40f), new float[0], float.NaN);
            var t = ClipTimeline.For(clip, false);
            Assert.That(clip.Duration, Is.EqualTo(40f).Within(.05f), "not vacuous");
            Assert.That(t.From, Is.EqualTo(21f).Within(.02f), "the cut at 21 s is the first one in [Duration-20, Duration-15]");
            Assert.That(t.To, Is.EqualTo(clip.Duration).Within(1e-4f));
        }

        [Test]
        public void ALongPointWithNoCutInTheWindow_OpensExactly20SecondsFromTheEnd()
        {
            var clip = Clip(40f, new[] { 3f, 5f }, new float[0], float.NaN);
            Assert.That(ClipTimeline.For(clip, false).From, Is.EqualTo(clip.Duration - 20f).Within(.02f));
        }

        [TestCase(20f)]
        [TestCase(8f)]
        public void APointOf20SecondsOrLess_IsNotTrimmed(float seconds)
        {
            var clip = Clip(seconds, OddSeconds(seconds), new float[0], float.NaN);
            var t = ClipTimeline.For(clip, false);
            Assert.That(t.From, Is.EqualTo(0f));
            Assert.That(t.To, Is.EqualTo(clip.Duration).Within(1e-4f), "not vacuous: it runs to the end");
            Assert.That(t.PlaySeconds, Is.EqualTo(clip.Duration).Within(1e-4f));
        }

        // ---- A3: the map from video frames to recorded seconds ----
        private static void AssertMonotonic(ClipTimeline t, ReplayBuffer clip, string why)
        {
            Assert.That(t.FrameCount, Is.GreaterThan(0), why + ": not vacuous");
            Assert.That(t.SourceAt(0), Is.EqualTo(t.From).Within(1e-3f), why + ": starts at the beginning of the stretch");
            float previous = t.SourceAt(0);
            for (int k = 1; k < t.FrameCount; k++)
            {
                float at = t.SourceAt(k);
                Assert.That(at, Is.GreaterThanOrEqualTo(previous - 1e-4f), why + ": frame " + k + " goes back");
                Assert.That(at, Is.LessThanOrEqualTo(clip.Duration + 1e-3f), why + ": frame " + k + " past the end");
                previous = at;
            }
            Assert.That(t.SourceAt(t.FrameCount - 1), Is.EqualTo(clip.Duration).Within(1e-3f), why + ": the closing holds the last frame");
        }

        [Test]
        public void SourceAt_NeverGoesBack_WithAndWithoutSlowMotion()
        {
            var clip = Main();
            AssertMonotonic(ClipTimeline.For(clip, true), clip, "slow");
            AssertMonotonic(ClipTimeline.For(clip, false), clip, "not slow");
            var longClip = Clip(40f, OddSeconds(40f), new[] { 39f }, 39.6f);
            AssertMonotonic(ClipTimeline.For(longClip, true), longClip, "trimmed");
        }

        [Test]
        public void WithoutSlow_OrWithoutAnAnchor_ThereIsNoWindow()
        {
            var off = ClipTimeline.For(Main(), false);
            Assert.That(off.SlowFrom, Is.NaN);
            Assert.That(off.SlowTo, Is.NaN);
            Assert.That(off.PlaySeconds, Is.EqualTo(14f).Within(.02f));
            var noAnchor = ClipTimeline.For(Clip(14f, OddSeconds(12f), new float[0], 12.9f), true);
            Assert.That(noAnchor.SlowFrom, Is.NaN);
            Assert.That(noAnchor.PlaySeconds, Is.EqualTo(14f).Within(.02f));
        }

        [Test]
        public void NoClip_IsLongerThan723Frames()
        {
            // The widest slow window (0.5 s before the stroke and 2 s after it) on a trimmed point.
            foreach (float seconds in new[] { 19.99f, 20f, 25f, 40f })
            {
                var clip = Clip(seconds, OddSeconds(seconds), new[] { seconds - 2.6f }, seconds - .1f);
                var t = ClipTimeline.For(clip, true);
                Assert.That(t.SlowFrom, Is.Not.NaN, "not vacuous: it has a window at " + seconds);
                Assert.That(t.FrameCount, Is.LessThanOrEqualTo(723), "at " + seconds);
                Assert.That(t.FrameCount, Is.GreaterThan(seconds > 20f ? 450 : 500), "not vacuous at " + seconds);
            }
        }

        [Test]
        public void TheClosingFades_InAQuarterSecond_AfterThePlay()
        {
            var t = ClipTimeline.For(Main(), true);
            int play = Mathf.RoundToInt(t.PlaySeconds * 30f);
            Assert.That(t.ClosingAt(0), Is.EqualTo(0f));
            Assert.That(t.ClosingAt(play - 1), Is.EqualTo(0f), "the play is not covered");
            Assert.That(t.ClosingAt(play + 4), Is.InRange(.3f, .8f), "mid fade");
            Assert.That(t.ClosingAt(play + 8), Is.EqualTo(1f).Within(1e-4f), "fully in after 0.25 s");
            Assert.That(t.ClosingAt(t.FrameCount - 1), Is.EqualTo(1f));
        }

        [Test]
        public void TheFormat_IsTheOneOfTheSpec()
        {
            Assert.That(ClipFormat.Width, Is.EqualTo(1080));
            Assert.That(ClipFormat.Height, Is.EqualTo(1920));
            Assert.That(ClipFormat.Fps, Is.EqualTo(30));
            Assert.That(ClipFormat.BitRate, Is.EqualTo(8000000));
            Assert.That(ClipFormat.KeyframeSeconds, Is.EqualTo(1));
            Assert.That(ClipTimeline.ClosingSeconds, Is.EqualTo(1.6f));
            Assert.That(ClipTimeline.ClosingFadeSeconds, Is.EqualTo(.25f));
        }
    }
}

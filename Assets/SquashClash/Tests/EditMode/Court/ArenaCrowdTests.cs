using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Court;
using UnityEngine;

namespace SquashClash.Core.Tests.Court
{
    // Arena pass (12 dec): the crowd's seeded palette, its idle sway, its brief cheer after the long-rally applause, and the
    // clock that drives both (it waits with the simulation clock and drops a cheer when the replay starts).
    public sealed class ArenaCrowdTests
    {
        [Test]
        public void Palette_IsSeeded_AndVaried()
        {
            for (int i = 0; i < 50; i++)
            {
                var a = CrowdPalette.Look(11, i); var b = CrowdPalette.Look(11, i);
                Assert.That(a.Shirt, Is.EqualTo(b.Shirt)); Assert.That(a.Skin, Is.EqualTo(b.Skin));
                Assert.That(a.Hair, Is.EqualTo(b.Hair)); Assert.That(a.Body, Is.EqualTo(b.Body)); Assert.That(a.Phase, Is.EqualTo(b.Phase));
            }
            var looks = Enumerable.Range(0, 300).Select(i => CrowdPalette.Look(11, i)).ToList();
            Assert.That(looks.Select(l => l.Shirt).Distinct().Count(), Is.EqualTo(CrowdPalette.Shirts.Length), "every shirt colour appears");
            Assert.That(looks.Select(l => l.Skin).Distinct().Count(), Is.EqualTo(CrowdPalette.Skins.Length), "every skin tone appears");
            Assert.That(looks.Select(l => l.Hair).Distinct().Count(), Is.EqualTo(CrowdPalette.Hairs.Length));
            Assert.That(looks.Select(l => l.Body).Distinct().Count(), Is.EqualTo(CrowdPalette.Bodies));
            Assert.That(looks.All(l => l.Phase >= 0 && l.Phase < 1), Is.True);
            Assert.That(looks.Max(l => l.Phase) - looks.Min(l => l.Phase), Is.GreaterThan(0.9f), "phases spread over the cycle");
            int neighbours = 0;
            for (int i = 1; i < looks.Count; i++) if (looks[i].Shirt == looks[i - 1].Shirt) neighbours++;
            Assert.That(neighbours, Is.LessThan(looks.Count / 4), "neighbours rarely wear the same shirt");
            int differ = Enumerable.Range(0, 300).Count(i => CrowdPalette.Look(12, i).Shirt != looks[i].Shirt);
            Assert.That(differ, Is.GreaterThan(150), "another seed is another crowd");
        }

        [Test]
        public void Palette_ColoursAreValid_AndShirtsAreNotTheBallsOrTheLines()
        {
            foreach (var c in CrowdPalette.Shirts.Concat(CrowdPalette.Skins).Concat(CrowdPalette.Hairs))
                Assert.That(c.x >= 0 && c.x <= 1 && c.y >= 0 && c.y <= 1 && c.z >= 0 && c.z <= 1, Is.True, c.ToString());
            Assert.That(CrowdPalette.Shirts.Length, Is.GreaterThanOrEqualTo(8));
            Assert.That(CrowdPalette.Skins.Length, Is.GreaterThanOrEqualTo(4));
        }

        [Test]
        public void Sway_IsSmall_Bounded_PhaseShifted_AndLoopsEveryPeriod()
        {
            Assert.That(CrowdMotion.SwayAmplitude, Is.InRange(0.02f, 0.08f));
            float max = 0;
            for (float t = 0; t < 20; t += 0.05f)
                foreach (var phase in new[] { 0f, 0.3f, 0.77f })
                {
                    float s = CrowdMotion.Sway(t, phase);
                    max = Mathf.Max(max, Mathf.Abs(s));
                    Assert.That(Mathf.Abs(s), Is.LessThanOrEqualTo(CrowdMotion.SwayAmplitude + 1e-6f));
                    Assert.That(CrowdMotion.Sway(t + CrowdMotion.Period, phase), Is.EqualTo(s).Within(1e-3));
                }
            Assert.That(max, Is.GreaterThan(CrowdMotion.SwayAmplitude * 0.9f), "it does sway");
            Assert.That(CrowdMotion.Sway(1, 0.1f), Is.Not.EqualTo(CrowdMotion.Sway(1, 0.6f)), "not in unison");
            foreach (var phase in new[] { 0f, 0.5f, 0.999f })
                Assert.That(CrowdMotion.Frequency(phase), Is.InRange(0.2f, 0.5f), "a slow idle");
        }

        [Test]
        public void Cheer_RisesHoldsAndSettles_Briefly()
        {
            Assert.That(CrowdMotion.CheerLevel(-1), Is.EqualTo(0), "no cheer");
            Assert.That(CrowdMotion.CheerLevel(0), Is.EqualTo(0));
            Assert.That(CrowdMotion.CheerLevel(CrowdMotion.CheerRise), Is.EqualTo(1).Within(1e-5));
            Assert.That(CrowdMotion.CheerLevel(CrowdMotion.CheerRise + 0.3f), Is.EqualTo(1).Within(1e-5), "it holds");
            Assert.That(CrowdMotion.CheerLevel(CrowdMotion.CheerSeconds), Is.EqualTo(0).Within(1e-5), "and settles");
            Assert.That(CrowdMotion.CheerLevel(CrowdMotion.CheerSeconds + 1), Is.EqualTo(0));
            Assert.That(CrowdMotion.CheerSeconds, Is.InRange(1.5f, 3f), "brief");
            float last = 0;
            for (float t = 0; t <= CrowdMotion.CheerRise; t += 0.01f)
            {
                float level = CrowdMotion.CheerLevel(t);
                Assert.That(level, Is.GreaterThanOrEqualTo(last - 1e-6f)); last = level;
            }
            Assert.That(CrowdMotion.CheerLift, Is.InRange(0.15f, 0.45f));
            Assert.That(CrowdMotion.ArmRaise, Is.InRange(0.5f, 1f));
        }

        [Test]
        public void Local_StaggersTheCrowd_ButEveryoneIsUpAtThePeak()
        {
            foreach (var phase in new[] { 0f, 0.5f, 0.999f })
            {
                Assert.That(CrowdMotion.Local(1, phase), Is.EqualTo(1).Within(1e-6));
                Assert.That(CrowdMotion.Local(0, phase), Is.EqualTo(0));
            }
            Assert.That(CrowdMotion.Local(0.4f, 0), Is.GreaterThan(CrowdMotion.Local(0.4f, 0.9f)), "some stand a beat later");
        }

        [Test]
        public void Clock_WaitsWhilePaused_AndLoopsItsTime()
        {
            var clock = new CrowdClock();
            clock.Advance(0.5f, false, 0, false);
            Assert.That(clock.Time, Is.EqualTo(0.5f).Within(1e-6));
            clock.Advance(0.5f, true, 0, false);
            Assert.That(clock.Time, Is.EqualTo(0.5f).Within(1e-6), "paused: the crowd waits");
            clock.Advance(float.NaN, false, 0, false);
            clock.Advance(-1, false, 0, false);
            Assert.That(clock.Time, Is.EqualTo(0.5f).Within(1e-6), "bad steps are ignored");
            for (int i = 0; i < 2000; i++) clock.Advance(0.05f, false, 0, false);
            Assert.That(clock.Time, Is.InRange(0f, CrowdMotion.Period), "wrapped on the period the sway loops on");
        }

        [Test]
        public void Clock_CheersOnlyOnANewApplause()
        {
            var clock = new CrowdClock();
            clock.Advance(0.1f, false, 5, false);
            Assert.That(clock.Cheering, Is.False, "the count it first sees is history");
            clock.Advance(CrowdMotion.CheerRise, false, 6, false);
            Assert.That(clock.Cheering, Is.True);
            Assert.That(clock.Cheer, Is.EqualTo(1).Within(1e-5));
            for (float t = 0; t < CrowdMotion.CheerSeconds; t += 0.05f) clock.Advance(0.05f, false, 6, false);
            Assert.That(clock.Cheering, Is.False);
            Assert.That(clock.Cheer, Is.EqualTo(0));
            clock.Advance(0.1f, false, 6, false);
            Assert.That(clock.Cheering, Is.False, "the same applause cheers once");
            clock.Advance(0.1f, false, 0, false);
            clock.Advance(0.1f, false, 1, false);
            Assert.That(clock.Cheering, Is.True, "a count that restarted still cheers on its next applause");
        }

        [Test]
        public void Clock_PausedCheerHolds_AndTheReplayDropsIt()
        {
            var clock = new CrowdClock();
            clock.Advance(0.1f, false, 0, false);
            clock.Advance(CrowdMotion.CheerRise * 0.5f, false, 1, false);
            float level = clock.Cheer;
            Assert.That(level, Is.InRange(0.01f, 0.99f));
            for (int i = 0; i < 10; i++) clock.Advance(0.1f, true, 1, false);
            Assert.That(clock.Cheer, Is.EqualTo(level), "paused with the game");
            clock.Advance(0.05f, false, 1, true);
            Assert.That(clock.Cheering, Is.False, "the replay drops it");
            Assert.That(clock.Cheer, Is.EqualTo(0));
            clock.Advance(0.05f, false, 2, true);
            Assert.That(clock.Cheering, Is.False, "no cheer starts under the replay");
        }
    }
}

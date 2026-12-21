using NUnit.Framework;
using UnityEngine;

namespace SquashClash.Runtime.Tests
{
    // SP-98 (spec 2026-12-21-assisted-shot-default-pause-tutorial.md §3.1): the assist is on when no choice is stored, so the PlayMode
    // suite runs with «sc.shot.assisted» pinned to 0 (AssistedShotSuitePin). The scenarios written when «no key» meant off keep measuring
    // exactly what they measured; the tests of a first launch delete the key themselves.
    public sealed class ZAssistedShotPinTests
    {
        [Test] public void WithoutAnExplicitChoice_TheSuiteRunsWithTheAssistOff()
        {
            Assert.That(PlayerPrefs.HasKey("sc.shot.assisted"), Is.True, "the suite stores an explicit choice");
            Assert.That(PlayerPrefs.GetInt("sc.shot.assisted", -1), Is.Zero, "and that choice is off");
        }
    }
}

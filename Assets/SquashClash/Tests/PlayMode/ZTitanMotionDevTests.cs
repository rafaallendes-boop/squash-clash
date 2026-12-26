#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using SquashClash.Runtime.Visual;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace SquashClash.Runtime.Tests
{
    // The DEV panel compares the new drawing of the players with the previous one on the phone, in the middle of a rally.
    public sealed class ZTitanMotionDevTests : ZFirstRunFixture
    {
        [UnitySetUp] public IEnumerator SetUp() => Boot(false);
        [UnityTearDown] public IEnumerator TearDown()
        {
            AthleteMotion.Enabled = AthleteLight.Silhouettes = true; AthleteMotion.RacketMeetsTheBall = false;
            VisualKit.Silhouette.SetShaderPassEnabled("SRPDefaultUnlit", true);
            return Shutdown();
        }

        [UnityTest] public IEnumerator TheDevPanel_SwitchesTheNewDrawing_AtOnce()
        {
            Toggle motion = Find<Toggle>("titan-motion-new"), floor = Find<Toggle>("titan-motion-silhouettes"), racket = Find<Toggle>("titan-motion-racket");
            Assert.That(motion, Is.Not.Null, "the new movement has its switch"); Assert.That(floor, Is.Not.Null); Assert.That(racket, Is.Not.Null);
            Assert.That(motion.value, Is.True); Assert.That(floor.value, Is.True); Assert.That(racket.value, Is.False, "the proposal about rule E1 waits for the PO");
            Assert.That(rally.StartMatch(), Is.True); yield return null;
            motion.value = false; floor.value = false; racket.value = true; yield return null; yield return null;
            Assert.That(AthleteMotion.Enabled, Is.False); Assert.That(AthleteMotion.RacketMeetsTheBall, Is.True);
            Assert.That(VisualKit.Silhouette.GetShaderPassEnabled("SRPDefaultUnlit"), Is.False, "without building the court again");
            motion.value = true; floor.value = true; racket.value = false; yield return null; yield return null;
            Assert.That(AthleteMotion.Enabled, Is.True); Assert.That(AthleteMotion.RacketMeetsTheBall, Is.False);
            Assert.That(VisualKit.Silhouette.GetShaderPassEnabled("SRPDefaultUnlit"), Is.True);
        }
    }
}
#endif

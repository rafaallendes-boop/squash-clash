using NUnit.Framework;
namespace SquashClash.Runtime.Tests
{
    // RED first (spec 2026-11-22-front-4-vs-plate §4). NOT RUN: no Unity window (SET38). Skeleton of criteria 1-7 on ZFirstRunFixture;
    // bodies are Assert.Ignore until implemented, so nothing here is a green claim.
    public sealed class ZVsPlateTests : ZFirstRunFixture
    {
        [Test] public void C1_VisibleInFirstRivalReceptionFrame_WithTuVsRivalAndStyle(){Assert.Fail("RED: VsPlate not implemented");}
        [Test] public void C2_AddsNoTime_SameSimStepSameElapsedSamePointResults_OnVsOff(){Assert.Fail("RED: VsPlate not implemented");}
        [Test] public void C3_ClosesInOneFrame_WhenClockAdvances1500ms_AndWhenHumanReceptionStarts(){Assert.Fail("RED: VsPlate not implemented");}
        [Test] public void C4_TapSuppressesGesture_UntilRelease_ThenNewBeganOpensGesture(){Assert.Fail("RED: VsPlate not implemented");}
        [Test] public void C5_PauseTap_PausesHidesAndLogsPause(){Assert.Fail("RED: VsPlate not implemented");}
        [Test] public void C6_NotShown_OnRematch_DevMatch_Practice(){Assert.Fail("RED: VsPlate not implemented");}
        [Test] public void C7_Metrics_OneShownAndOneCloseLine_PerReason(){Assert.Fail("RED: VsPlate not implemented");}
    }
}

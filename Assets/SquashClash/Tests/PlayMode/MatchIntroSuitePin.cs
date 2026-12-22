using NUnit.Framework;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Visual;

namespace SquashClash.Runtime.Tests
{
    // Match intro (spec 2026-12-21-match-intro-vs-psa §12): the scenarios written before the intro tap «Jugar» and expect the match in that
    // frame, so the whole SquashClash.Runtime.Tests run keeps the screen off; the intro's own tests turn on what they test and put it back.
    // The match celebration (§9) is off too: the greeting's scenarios read the figures as the greeting leaves them.
    // What the switch was before is remembered for the test of the default. It lives in the tests' namespace because NUnit applies one
    // setup fixture per namespace, and the global namespace's is AssistedShotSuitePin's.
    [SetUpFixture]
    public sealed class MatchIntroSuitePin
    {
        public static bool IntroWasOn { get; private set; }
        public static bool CelebrationWasOn { get; private set; }

        [OneTimeSetUp] public void PinOff()
        {
            IntroWasOn = MatchIntroView.On;
            MatchIntroView.On = false;
            CelebrationWasOn = MatchCelebrationPose.On;
            MatchCelebrationPose.On = false;
        }

        [OneTimeTearDown] public void Restore()
        {
            MatchIntroView.On = IntroWasOn;
            MatchCelebrationPose.On = CelebrationWasOn;
        }
    }
}

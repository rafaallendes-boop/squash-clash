using NUnit.Framework;
using SquashClash.Runtime.Menu;

namespace SquashClash.Runtime.Tests
{
    // Match intro (spec 2026-12-21-match-intro-vs-psa §12): the scenarios written before the intro tap «Jugar» and expect the match in that
    // frame, so the whole SquashClash.Runtime.Tests run keeps the screen off; the intro's own tests turn on what they test and put it back.
    // What the switch was before is remembered for the test of the default. It lives in the tests' namespace because NUnit applies one
    // setup fixture per namespace, and the global namespace's is AssistedShotSuitePin's.
    [SetUpFixture]
    public sealed class MatchIntroSuitePin
    {
        public static bool IntroWasOn { get; private set; }

        [OneTimeSetUp] public void PinOff()
        {
            IntroWasOn = MatchIntroView.On;
            MatchIntroView.On = false;
        }

        [OneTimeTearDown] public void Restore() => MatchIntroView.On = IntroWasOn;
    }
}

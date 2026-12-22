using NUnit.Framework;
using SquashClash.Runtime.Menu;

namespace SquashClash.Capture
{
    // The captures written before the match intro expect the match in the frame «Jugar» is tapped (spec 2026-12-21-match-intro-vs-psa §12).
    // The intro's own captures turn it on and put it back.
    [SetUpFixture]
    public sealed class MatchIntroSuitePin
    {
        private bool was;

        [OneTimeSetUp] public void PinOff()
        {
            was = MatchIntroView.On;
            MatchIntroView.On = false;
        }

        [OneTimeTearDown] public void Restore() => MatchIntroView.On = was;
    }
}

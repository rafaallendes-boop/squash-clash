using System.Collections;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace SquashClash.Runtime.Tests
{
    // Clean match screen (2026-12-04): the header build version (build-label) and the strokes-and-turn line are developer lines, hidden in the player view like the DEV title and the FPS.
    public sealed class ZCleanMatchScreenTests : ZFirstRunFixture
    {
        [UnityTearDown] public IEnumerator Cleanup()=>Shutdown();
        [UnityTest] public IEnumerator BuildVersion_IsHiddenInThePlayerView_AndShownInDev()
        {
            yield return Boot(true);
            Assert.That(app.DevTools,Is.True);
            Assert.That(Shown(Find("build-label")),Is.True,"dev shows the version");
            app.DevTools=false;Refresh();yield return null;
            Assert.That(Shown(Find("build-label")),Is.False,"the player view on the menu hides the header version (build-label; the start menu keeps its own menu-build)");
            UnityEngine.PlayerPrefs.SetInt("sc.firstRun.tutorialSeen",1);
            Click("menu-play");Refresh();yield return null;
            Assert.That(rally.Match,Is.Not.Null);
            Assert.That(Shown(Find("build-label")),Is.False,"the player view during the match hides the version");
            Assert.That(Find<UnityEngine.UIElements.Label>("build-label").text,Does.StartWith("0.1.0+"),"the text is kept");
            app.DevTools=true;Refresh();yield return null;
            Assert.That(Shown(Find("build-label")),Is.True,"dev shows the version again");
        }
        [UnityTest] public IEnumerator StrokesAndTurnLine_IsHiddenInThePlayerView_AndShownInDev()
        {
            yield return Boot(true);
            app.DevTools=false;Refresh();yield return null;
            UnityEngine.PlayerPrefs.SetInt("sc.firstRun.tutorialSeen",1);
            Click("menu-play");Refresh();yield return null;
            Assert.That(rally.Match,Is.Not.Null);
            Assert.That(Shown(Find("rally-status")),Is.False,"the player view hides the line");
            Assert.That(Shown(Find("rally-score")),Is.True,"the score stays");
            Assert.That(Find<UnityEngine.UIElements.Label>("rally-status").text,Does.Contain("golpes"),"the text is kept");
            app.DevTools=true;Refresh();yield return null;
            Assert.That(Shown(Find("rally-status")),Is.True,"dev shows the line");
        }
    }
}

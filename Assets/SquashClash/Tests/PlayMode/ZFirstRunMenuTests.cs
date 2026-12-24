using System.Collections;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Rally;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Rally;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
namespace SquashClash.Runtime.Tests
{
    // First run, block A: the start menu is the normal way from launch to a match. Named to run last (see ZRallyHudTests).
    public sealed class ZFirstRunMenuTests : ZFirstRunFixture
    {
        [UnityTearDown] public IEnumerator Cleanup()=>Shutdown();
        private void MarkTutorialSeen(){PlayerPrefs.SetInt("sc.firstRun.tutorialSeen",1);}
        [UnityTest] public IEnumerator SlingStatus_DisplayFollowsTheCompiledDevDefine_WithoutStoppingUpdates()
        {
            yield return Boot(false);
            var status=Find<Label>("sling-status");
#if SQUASH_DEV
            Assert.That(status.resolvedStyle.display,Is.EqualTo(DisplayStyle.Flex));
            Assert.That(Shown(status),Is.False,"2026-11-21: hidden (visibility) while the DEV panel is closed");
#else
            Assert.That(status.resolvedStyle.display,Is.EqualTo(DisplayStyle.None),"prod has no technical line");
            Assert.That(status.worldBound.height,Is.EqualTo(0),"prod reserves no space");
#endif
        }
        [UnityTest] public IEnumerator LevelSelection_IsSaved_AndRestoredOnANewLaunch()
        {
            yield return Boot(true);
            foreach(var name in new[]{"easy","hard","medium"})
            {
                Click("menu-settings");Click("settings-difficulty");Click("difficulty-level-"+name);Click("difficulty-back");Click("settings-back");
                var selected=flow.Level;
                Assert.That(PlayerPrefs.GetInt("sc.firstRun.level",-1),Is.EqualTo((int)selected),"selection is saved");
                int saved=PlayerPrefs.GetInt("sc.firstRun.level",-1);
                yield return Shutdown();yield return Boot(true,saved);
                Assert.That(flow.Level,Is.EqualTo(selected),"a new flow reads the saved choice");
                Assert.That(Find<Button>("difficulty-level-"+name).ClassListContains("sc-level--selected"),Is.True);
                MarkTutorialSeen();Click("menu-play");Refresh();yield return null;
                Assert.That(rally.Level,Is.EqualTo(selected),"Jugar uses the restored level");
                flow.OpenMenu();Refresh();
            }
        }
        [UnityTest] public IEnumerator InvalidSavedLevel_FallsBackToMedium()
        {
            bool booted=false;
            foreach(int invalid in new[]{-1,3,int.MinValue,int.MaxValue})
            {
                if(booted)yield return Shutdown();
                yield return Boot(true,invalid);
                booted=true;
                Assert.That(flow.Level,Is.EqualTo(AiLevel.Medium));
                Assert.That(Find<Button>("difficulty-level-medium").ClassListContains("sc-level--selected"),Is.True);
            }
        }
        // TestFlight polish (Y1): the technical version is shown under the start menu only when the view is told to (DEV); the public build keeps it in Settings.
        [UnityTest] public IEnumerator MenuVersion_IsShownUnderTheMenuWhenTheViewIsToldTo()
        {
            yield return Boot(true,showMenuVersion:true);
            Assert.That(Find<Label>("menu-build").text,Is.EqualTo("v"+app.Build.Label));
            Assert.That(Shown(Find("menu-build")),Is.True);
        }
        [UnityTest] public IEnumerator MenuVersion_IsAbsentFromTheMenuInThePublicBuild_ButStaysInSettings()
        {
            yield return Boot(true,showMenuVersion:false);
            Assert.That(root.Q("menu-build"),Is.Null,"the public start menu has no technical version");
            Click("menu-settings");Refresh();
            Assert.That(flow.Screen,Is.EqualTo(FirstRunScreen.Settings));
            Assert.That(Find<Label>("settings-version").text,Is.EqualTo("v"+app.Build.Label));
        }
        [UnityTest] public IEnumerator SettingsVersion_IsAlsoShownInDev()
        {
            yield return Boot(true,showMenuVersion:true);
            Click("menu-settings");Refresh();
            Assert.That(Find<Label>("settings-version").text,Is.EqualTo("v"+app.Build.Label));
        }
        [UnityTest] public IEnumerator NormalLaunch_OpensTheMenu_WithTheGamePausedAndNoMatch()
        {
            yield return Boot(true);
            Assert.That(flow.Screen,Is.EqualTo(FirstRunScreen.Menu));
            Assert.That(Shown(Find("menu-layer")),Is.True);
            Assert.That(app.Clock.Paused,Is.True,"nothing plays behind the menu");Assert.That(rally.Active,Is.False);
            Assert.That(Find<Label>("menu-title").text+" "+Find<Label>("menu-title-2").text,Is.EqualTo("SQUASH TITANS"));
            Assert.That(Find<Button>("menu-play").text,Is.EqualTo("Jugar"));
            Assert.That(Find<Button>("menu-howto").text,Is.EqualTo("¿Cómo se juega?"));
            Assert.That(flow.Level,Is.EqualTo(AiLevel.Medium));
            Assert.That(Find<Button>("difficulty-level-medium").ClassListContains("sc-level--selected"),Is.True);
            Assert.That(Find<Button>("difficulty-level-easy").ClassListContains("sc-level--selected"),Is.False);
            Assert.That(Find<Button>("difficulty-level-hard").ClassListContains("sc-level--selected"),Is.False);
            Assert.That(Find<Button>("settings-difficulty").text,Is.EqualTo("Dificultad: Media"));
        }
        [UnityTest] public IEnumerator BatchLaunch_KeepsTheOldBoot_SoAutomationIsUntouched()
        {
            Assume.That(Application.isBatchMode,Is.True,"only meaningful under scripts/test.sh");
            yield return Boot(null);
            Assert.That(flow.Screen,Is.EqualTo(FirstRunScreen.None));Assert.That(app.Clock.Paused,Is.False);
            Assert.That(Shown(Find("menu-layer")),Is.False);
            Assert.That(app.Host.ActiveConfig.Hash,Is.EqualTo("ec3ff68ebdfa"));
            Assert.That(Find<Label>("boot-title").text,Is.EqualTo("Squash Titans — First Ball"));
            Assert.That(Shown(Find("rally-toggle")),Is.True);
        }
        [UnityTest] public IEnumerator Play_StartsAMatchAgainstTheChosenLevel_AndTheMenuIsGone()
        {
            MarkTutorialSeen();yield return Boot(true);MarkTutorialSeen();
            Click("menu-settings");Click("settings-difficulty");Click("difficulty-level-hard");Click("difficulty-back");Click("settings-back");Refresh();
            Assert.That(flow.Level,Is.EqualTo(AiLevel.Hard));
            Assert.That(Find<Button>("difficulty-level-hard").ClassListContains("sc-level--selected"),Is.True);
            Assert.That(Find<Button>("difficulty-level-medium").ClassListContains("sc-level--selected"),Is.False);
            Click("menu-play");Refresh();yield return null;
            Assert.That(flow.Screen,Is.EqualTo(FirstRunScreen.None));
            Assert.That(rally.Active,Is.True);Assert.That(rally.Match,Is.Not.Null,"Jugar starts a match, not an open rally");
            Assert.That(rally.Level,Is.EqualTo(AiLevel.Hard));Assert.That(app.Clock.Paused,Is.False);
            Assert.That(Shown(Find("menu-layer")),Is.False);
            // During play no first-run element is on screen, so none can take a touch.
            foreach(var name in new[]{"menu-layer","menu-play","menu-howto","settings-difficulty","difficulty-level-easy"})Assert.That(Shown(Find(name)),Is.False,name);
            long step=app.Host.Current.Step;Drive(()=>false,.2);Assert.That(app.Host.Current.Step,Is.GreaterThan(step),"the match is running");
        }
        [UnityTest] public IEnumerator EachLevelButton_SelectsItsLevel()
        {
            yield return Boot(true);
            Click("menu-settings");Click("settings-difficulty");
            Click("difficulty-level-easy");Assert.That(flow.Level,Is.EqualTo(AiLevel.Easy));
            Click("difficulty-level-hard");Assert.That(flow.Level,Is.EqualTo(AiLevel.Hard));
            Click("difficulty-level-medium");Assert.That(flow.Level,Is.EqualTo(AiLevel.Medium));
            Assert.That(Find<Button>("difficulty-level-easy").text,Is.EqualTo("Fácil"));
            Assert.That(Find<Button>("difficulty-level-medium").text,Is.EqualTo("Media"));
            Assert.That(Find<Button>("difficulty-level-hard").text,Is.EqualTo("Difícil"));
        }
        [UnityTest] public IEnumerator OpenMenu_DuringAMatch_StopsItAndPauses()
        {
            MarkTutorialSeen();yield return Boot(true);MarkTutorialSeen();
            Click("menu-play");Refresh();Drive(()=>app.Host.Current.Step>10,1);
            flow.OpenMenu();Refresh();yield return null;
            Assert.That(flow.Screen,Is.EqualTo(FirstRunScreen.Menu));Assert.That(rally.Active,Is.False);
            Assert.That(app.Clock.Paused,Is.True);Assert.That(Shown(Find("menu-layer")),Is.True);
        }
        [UnityTest] public IEnumerator Prod_ShowsOnlyThePlayersControls_DevKeepsDemoAndPractice()
        {
            yield return Boot(true);
            // Editor and dev builds carry the developer tools.
            Assert.That(app.DevTools,Is.True);
            Assert.That(Shown(Find("menu-practice")),Is.True,"dev can leave the menu for practice");
            app.DevTools=false;Refresh();yield return null;
            Assert.That(Shown(Find("menu-practice")),Is.False);
            Assert.That(Find<Label>("boot-title").text,Is.EqualTo("Squash Titans"));
            Assert.That(Shown(Find("fps-label")),Is.False);
            PlayerPrefs.SetInt("sc.firstRun.tutorialSeen",1);
            Click("menu-play");Refresh();yield return null;
            Assert.That(rally.Match,Is.Not.Null);
            foreach(var name in new[]{"rally-toggle","rally-demo","rally-rematch","rally-match"})Assert.That(Shown(Find(name)),Is.False,name+" is a developer control");
            foreach(var name in new[]{"rally-pause","rally-score"})Assert.That(Shown(Find(name)),Is.True,name);
            Assert.That(Shown(Find("rally-status")),Is.False,"2026-12-04: the strokes and turn line is a developer line (PO: change :131)");
            app.DevTools=true;Refresh();yield return null;
            Assert.That(Shown(Find("rally-status")),Is.True,"dev shows the strokes and turn line");
            foreach(var name in new[]{"rally-toggle","rally-demo","rally-rematch"})Assert.That(Shown(Find(name)),Is.True,name);
            Assert.That(Find<Label>("boot-title").text,Is.EqualTo("Squash Titans — First Ball"));
        }
        [UnityTest] public IEnumerator DevPracticeButton_ClosesTheMenu_IntoTheOldPractice()
        {
            yield return Boot(true);
            Click("menu-practice");Refresh();yield return null;
            Assert.That(flow.Screen,Is.EqualTo(FirstRunScreen.None));Assert.That(app.Clock.Paused,Is.False);
            Assert.That(rally.Active,Is.False);Assert.That(Shown(Find("menu-layer")),Is.False);
            Assert.That(app.Host.ActiveConfig.Hash,Is.EqualTo("ec3ff68ebdfa"));
        }
        // Performance ceiling: the flow runs every frame and must cost no garbage, with the menu open and during a match.
        [UnityTest] public IEnumerator Refresh_AllocatesNothing_InTheMenuAndDuringAMatch()
        {
            MarkTutorialSeen();yield return Boot(true);MarkTutorialSeen();
            for(int i=0;i<10;i++)flow.Refresh();
            long before=System.GC.GetAllocatedBytesForCurrentThread();
            for(int i=0;i<2000;i++)flow.Refresh();
            Assert.That(System.GC.GetAllocatedBytesForCurrentThread()-before,Is.EqualTo(0),"bytes for 2000 refreshes with the menu open");
            Click("menu-play");Refresh();Drive(()=>app.Host.Current.Step>50,2);
            Assert.That(rally.Active,Is.True);
            before=System.GC.GetAllocatedBytesForCurrentThread();
            for(int i=0;i<2000;i++)flow.Refresh();
            Assert.That(System.GC.GetAllocatedBytesForCurrentThread()-before,Is.EqualTo(0),"bytes for 2000 refreshes during a match");
        }
        [UnityTest] public IEnumerator Menu_FitsThePortraitScreen_WithFingerSizedButtons()
        {
            yield return Boot(true);yield return null;
            Assert.That(Screen.width,Is.EqualTo(Width));Assert.That(Screen.height,Is.EqualTo(Height));
            var layer=Find("menu-layer");
            Assert.That(layer.worldBound.width,Is.EqualTo(root.worldBound.width).Within(1));Assert.That(layer.worldBound.height,Is.EqualTo(root.worldBound.height).Within(1));
            foreach(var e in ShownUnder("menu-layer"))
            {
                Assert.That(e.worldBound.xMin,Is.GreaterThanOrEqualTo(root.worldBound.xMin-.5f),e.name);Assert.That(e.worldBound.xMax,Is.LessThanOrEqualTo(root.worldBound.xMax+.5f),e.name);
                Assert.That(e.worldBound.yMin,Is.GreaterThanOrEqualTo(root.worldBound.yMin-.5f),e.name);Assert.That(e.worldBound.yMax,Is.LessThanOrEqualTo(root.worldBound.yMax+.5f),e.name);
            }
            foreach(var name in new[]{"menu-play","menu-howto","menu-drill"})
                Assert.That(Find(name).worldBound.height,Is.GreaterThanOrEqualTo(44),name+" is at least 44 pt tall");
        }
        // Menu redesign (19 nov): the credits a published game owes, in Ajustes. The Rubik line is the font's own
        // copyright (name table, ID 0, also in Visual/Fonts/OFL.txt); the audio line restates Resources/Audio/PROVENANCE.md.
        public const string RubikCopyright="Copyright (c) 2015 by Hubert & Fischer. All rights reserved. Hebrew characters (c) 2016 by Meir Sadan.";
        [UnityTest] public IEnumerator Credits_OpenFromSettings_NameTheFontLicenceAndTheAudio_AndVolverComesBack()
        {
            yield return Boot(true);
            Assert.That(root.Q("menu-credits"),Is.Null,"the credits left the menu (24 Dec)");
            Click("menu-settings");
            Assert.That(Find<Button>("settings-credits").text,Is.EqualTo("Créditos"));
            Click("settings-credits");Refresh();yield return null;
            Assert.That(flow.Screen.ToString(),Is.EqualTo("Credits"));
            Assert.That(Shown(Find("credits-layer")),Is.True);Assert.That(Shown(Find("menu-layer")),Is.False);
            Assert.That(app.Clock.Paused,Is.True,"nothing plays behind the credits");Assert.That(rally.Active,Is.False);
            Assert.That(Find<Label>("credits-title").text,Is.EqualTo("Créditos"));
            Assert.That(Find<Label>("credits-font").text,Does.Contain("Rubik"));
            Assert.That(Find<Label>("credits-font-copyright").text,Is.EqualTo(RubikCopyright));
            Assert.That(Find<Label>("credits-font-license").text,Does.Contain("SIL Open Font License 1.1"));
            Assert.That(Find<Label>("credits-audio").text,Does.Contain("sin grabaciones"));
            Assert.That(Find<Button>("credits-back").text,Is.EqualTo("Volver"));
            Click("credits-back");Refresh();yield return null;
            Assert.That(flow.Screen,Is.EqualTo(FirstRunScreen.Settings),"back to where they were opened");
            Click("settings-back");Refresh();yield return null;
            Assert.That(flow.Screen,Is.EqualTo(FirstRunScreen.Menu));
            Assert.That(Shown(Find("menu-layer")),Is.True);Assert.That(Shown(Find("credits-layer")),Is.False);
            Assert.That(app.Clock.Paused,Is.True);Assert.That(rally.Active,Is.False);
        }
        // Every control a player can touch on the menu and the credits is at least 44 x 44 pt (Apple HIG), in dev and prod.
        [UnityTest] public IEnumerator MenuAndCredits_EveryButtonIsAtLeast44PtBothWays()
        {
            yield return Boot(true);
            foreach(bool dev in new[]{true,false})
            {
                app.DevTools=dev;Refresh();yield return null;yield return null;
                AssertFingerSized("menu-layer",dev?"dev":"prod");
            }
            Click("menu-settings");Refresh();yield return null;yield return null;
            AssertFingerSized("settings-layer","settings");
            Click("settings-credits");Refresh();yield return null;yield return null;
            AssertFingerSized("credits-layer","credits");
        }
        private void AssertFingerSized(string layer,string context)
        {
            int seen=0;
            foreach(var b in ShownUnder(layer).OfType<Button>())
            {
                seen++;
                Assert.That(b.worldBound.height,Is.GreaterThanOrEqualTo(44),context+": "+b.name+" height");
                Assert.That(b.worldBound.width,Is.GreaterThanOrEqualTo(44),context+": "+b.name+" width");
            }
            Assert.That(seen,Is.GreaterThan(0),context+": "+layer+" has buttons");
        }
    }
}

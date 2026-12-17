using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Localization;
using SquashClash.Core.Rally;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Rally;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
namespace SquashClash.Runtime.Tests
{
    // Device robustness, block A: on every phone from the 16:9 SE to the Pro Max, nothing a player reads or touches
    // (menu, tutorial, HUD, point banner, pause card, result card) sits under the notch, the Dynamic Island or the home
    // indicator, leaves the screen, gets squashed or overlaps another button.
    public sealed class ZDeviceLayoutTests : ZDeviceFixture
    {
        private (Language language, int? stored)? previousLanguage;

        [UnityTearDown] public IEnumerator Cleanup()
        {
            if(previousLanguage is { } previous)
            {
                Loc.Current=previous.language;
                if(previous.stored.HasValue)PlayerPrefs.SetInt(LanguageSettings.Key,previous.stored.Value);
                else PlayerPrefs.DeleteKey(LanguageSettings.Key);
                PlayerPrefs.Save();
                previousLanguage=null;
            }
            yield return Shutdown();
        }
        private IEnumerator Settle(){Refresh();yield return null;yield return null;Refresh();yield return null;}
        private IEnumerator StartMatch()
        {
            PlayerPrefs.SetInt("sc.firstRun.tutorialSeen",1);
            rally.Autopilot=true;rally.AutopilotTimingSigmaMs=30;rally.Seed=9;
            Click("menu-play");yield return Settle();
            Assert.That(rally.Match,Is.Not.Null,"the match must start");
        }
        [UnityTest] public IEnumerator ServeGuideLabelsFitInsideTheSafeFrontWall([ValueSource(nameof(Phones))] PhoneScreen screen)
        {
            yield return Boot(screen, false);
            app.Tuning.Set("fatigue.enabled", 0);
            app.Clock.Paused = false;
            rally.SetNewServe(true);
            rally.Autopilot = true;
            rally.AutopilotTimingSigmaMs = 0;
            rally.Level = AiLevel.Easy;
            rally.Seed = 3;
            Assert.That(rally.StartMatch(), Is.True);
            Assert.That(Drive(() => rally.Phase == RallyPhase.PointOver && rally.Match.Server == PlayerId.Human, 900), Is.True);
            Assert.That(Drive(() => root.Q("serve-guide")?.style.opacity.value >= 1, .25), Is.True);
            yield return Settle();

            var camera = UnityEngine.Camera.main;
            var court = app.Host.ActiveConfig.Court;
            Vector2 Panel(float x, float y)
            {
                var p = camera.WorldToScreenPoint(new Vector3(x, y, 0));
                return new Vector2(p.x / phone.Width * root.layout.width, (1 - p.y / phone.Height) * root.layout.height);
            }
            var topAtZero = Panel(0, court.WallHeight);
            var topAtWidth = Panel(court.Width, court.WallHeight);
            var bottom = Panel(court.Width, 0);
            float left = Mathf.Min(topAtZero.x, topAtWidth.x);
            float right = Mathf.Max(topAtZero.x, topAtWidth.x);
            AssertFits("serve-guide", phone.ToString());
            var labels = new[] { Find("serve-guide-lob"), Find("serve-guide-drive") };
            foreach (var label in labels)
            {
                Assert.That(label.worldBound.xMin, Is.GreaterThanOrEqualTo(left - 1));
                Assert.That(label.worldBound.xMax, Is.LessThanOrEqualTo(right + 1));
                Assert.That(label.worldBound.yMin, Is.GreaterThanOrEqualTo(topAtZero.y - 1));
                Assert.That(label.worldBound.yMax, Is.LessThanOrEqualTo(bottom.y + 1));
            }
            var line = Find("serve-guide-line").worldBound;
            Assert.That(labels[0].worldBound.yMax, Is.EqualTo(line.center.y - 7.5f).Within(1));
            Assert.That(labels[1].worldBound.yMin, Is.EqualTo(line.center.y + 7.5f).Within(1));
        }

        [UnityTest] public IEnumerator SafeArea_IsMeasuredInPanelUnits_AndTheHeaderStartsBelowIt([ValueSource(nameof(Phones))] PhoneScreen screen)
        {
            yield return Boot(screen,true);yield return Settle();
            var layout=app.GetComponent<SafeAreaLayout>();Assert.That(layout,Is.Not.Null,"the app owns the safe-area layout");
            float unit=root.worldBound.height/phone.Height;
            Assert.That(layout.Top,Is.EqualTo(phone.Top*unit).Within(.5f),"top inset in panel units");
            Assert.That(layout.Bottom,Is.EqualTo(phone.Bottom*unit).Within(.5f),"bottom inset in panel units");
            float edge=Mathf.Max(SafeAreaLayout.MinTop,phone.Top*unit);
            Assert.That(root.resolvedStyle.paddingTop,Is.InRange(edge-.06f,edge+1f),"the HUD starts right under the inset, or at a small margin without one");
            Assert.That(Find("boot-header").worldBound.yMin,Is.GreaterThanOrEqualTo(Safe.yMin-.5f));
        }
        // Every full-screen layer the menu and the match ask to fit gets the safe-area padding: none is dropped for lack of room.
        [UnityTest] public IEnumerator SafeArea_FitsEveryLayer_NoneIsDropped()
        {
            yield return Boot(Phones[2],true);yield return Settle();
            var layout=app.GetComponent<SafeAreaLayout>();Assert.That(layout,Is.Not.Null);
            yield return StartMatch();yield return Settle();
            Assert.That(layout.Dropped,Is.EqualTo(0),"layers fitted without padding");
            Assert.That(Find("career-layer").style.paddingTop.value.value,Is.GreaterThanOrEqualTo(layout.TopEdge),"Camino a Los Ángeles sits under the inset");
            Assert.That(Find("settings-layer").style.paddingTop.value.value,Is.GreaterThanOrEqualTo(layout.TopEdge),"the last menu layer sits under the inset");
        }
        // The mechanism, not a real phone: no 16:9 iPhone has insets. With the player's menu (the developer one has a
        // button more and would not fit a 16:9 screen that also had a notch and a home indicator).
        [UnityTest] public IEnumerator SafeArea_FollowsAChangeOfInsets([Values(false,true)] bool settingsOpen)
        {
            yield return Boot(Phones[0],true);app.DevTools=false;yield return Settle();
            if(settingsOpen){Click("menu-settings");yield return Settle();}
            float before=Find("boot-header").worldBound.yMin;
            phone=new PhoneScreen("SE with insets",phone.Width,phone.Height,100,60);
            SafeAreaLayout.Simulate(new Vector2(phone.Width,phone.Height),phone.SafePixels);yield return Settle();
            Assert.That(Find("boot-header").worldBound.yMin,Is.GreaterThan(before+30),"the header moved down with the inset");
            AssertFits(settingsOpen?"settings-layer":"menu-layer","after the insets changed");
        }
        [UnityTest] public IEnumerator Menu_FitsInsideTheSafeArea([ValueSource(nameof(Phones))] PhoneScreen screen)
        {
            yield return Boot(screen,true);
            foreach(bool dev in new[]{true,false})
            {
                app.DevTools=dev;yield return Settle();
                AssertFits("menu-layer",phone+(dev?" dev":" prod"));
            }
        }

        [UnityTest]
        public IEnumerator SettingsFitOnTheSE([Values(false,true)] bool dev,[Values(Language.Spanish,Language.English)] Language language)
        {
            previousLanguage=(Loc.Current,PlayerPrefs.HasKey(LanguageSettings.Key)?PlayerPrefs.GetInt(LanguageSettings.Key):(int?)null);
            yield return Boot(Phones[0],true);
            app.DevTools=dev;
            string context=$"{phone}, {(dev?"dev":"prod")}, {language}";
            yield return Settle();

            Click("menu-settings");
            Click(language==Language.English?"settings-language-english":"settings-language-spanish");
            yield return Settle();
            Assert.That(Find<Label>("settings-title").text,Is.EqualTo(Loc.Get("menu.settings",language)));
            AssertFits("settings-layer",context);
            foreach(var choice in LanguageSettings.Choices)
            {
                var segment=Find<Button>("settings-language-"+choice.ToString().ToLowerInvariant());
                var size=segment.MeasureTextSize(segment.text,0,VisualElement.MeasureMode.Undefined,0,VisualElement.MeasureMode.Undefined);
                Assert.That(size.x,Is.LessThanOrEqualTo(segment.contentRect.width+1.5f),context+": "+segment.text+" fits its segment");
            }

            Click("settings-back");
            yield return Settle();
            var pill=Find<Button>("menu-settings");
            var more=Find("menu-more");
            Assert.That(Shown(pill)&&Shown(more),Is.True,context);
            Assert.That(pill.text,Is.EqualTo(Loc.Get("menu.settings",language)));
            // The entry sits in the menu-more slot of the Cobre menu (it used to share a corner row above the wordmark).
            Assert.That(pill.parent,Is.SameAs(more),context+": «Ajustes» lives in menu-more");
            Assert.That(pill.worldBound.yMin,Is.GreaterThanOrEqualTo(Find("menu-links").worldBound.yMax),context+": "+pill.worldBound+" below the links row");
            AssertFits("menu-layer",context);
        }

        [UnityTest]
        public IEnumerator StoreLinks_OpenLocalizedUrlsOnTheSE(
            [Values("credits", "settings")] string screen,
            [Values(Language.Spanish, Language.English)] Language language)
        {
            yield return OpenStoreScreenOnTheSE(screen, language);
            bool english = language == Language.English;
            string context = $"{phone}, {screen}, {language}";
            string layerName = screen + "-layer";
            var layer = Find(layerName);
            var privacy = layer.Q<Button>(screen + "-privacy");
            var support = layer.Q<Button>(screen + "-support");
            Assert.That(Shown(privacy), Is.True, "privacy is visible");
            Assert.That(Shown(support), Is.True, "support is visible");
            Assert.That(privacy.text, Is.EqualTo(english ? "Privacy" : "Privacidad"));
            Assert.That(support.text, Is.EqualTo(english ? "Support" : "Soporte"));
            AssertFits(layerName, context);
            AssertStoreTextFits(privacy, context);
            AssertStoreTextFits(support, context);

            if (screen == "settings")
            {
                Assert.That(layer.Q("settings-privacy-url"), Is.Null);
                Assert.That(layer.Q("settings-support-url"), Is.Null);
                Assert.That(layer.Q("settings-support-email"), Is.Null);
                Assert.That(layer.Q("settings-link-notice"), Is.Null);
            }

            const string site = "https://rafaallendes-boop.github.io/squash-clash/";
            string privacyUrl = site + (english ? "#english" : "#privacidad");
            string supportUrl = site + (english ? "#english" : "#soporte");
            var opened = new List<string>();
            var previousOpener = StoreLinks.BrowserOpenOverride;
            string previousClipboard = GUIUtility.systemCopyBuffer;
            const string clipboard = "Store links clipboard sentinel";
            StoreLinks.BrowserOpenOverride = opened.Add;
            try
            {
                GUIUtility.systemCopyBuffer = clipboard;
                Click(privacy.name);
                var privacyRequests = opened.ToArray();
                string clipboardAfterPrivacy = GUIUtility.systemCopyBuffer;
                Click(support.name);
                Assert.That(privacyRequests, Is.EqualTo(new[] { privacyUrl }), "privacy browser request");
                Assert.That(opened, Is.EqualTo(new[] { privacyUrl, supportUrl }), "support browser request");
                Assert.That(clipboardAfterPrivacy, Is.EqualTo(clipboard), "clipboard after privacy");
                Assert.That(GUIUtility.systemCopyBuffer, Is.EqualTo(clipboard), "clipboard after support");
            }
            finally
            {
                StoreLinks.BrowserOpenOverride = previousOpener;
                GUIUtility.systemCopyBuffer = previousClipboard;
            }
        }

        [UnityTest]
        public IEnumerator StoreLinks_ShowSafariNoticeOnlyInCreditsOnTheSE(
            [Values("credits", "settings")] string screen,
            [Values(Language.Spanish, Language.English)] Language language)
        {
            yield return OpenStoreScreenOnTheSE(screen, language);
            var footer = Find(screen + "-store-footer");
            var previousOpener = StoreLinks.BrowserOpenOverride;
            string previousClipboard = GUIUtility.systemCopyBuffer;
            StoreLinks.BrowserOpenOverride = _ => { };
            try
            {
                Click(screen + "-privacy");
                yield return Settle();
                var visibleText = footer.Query<Label>().ToList().Where(Shown).Select(label => label.text);
                string expected = language == Language.English ? "Opening in Safari…" : "Abriendo en Safari…";
                if (screen == "credits")
                    Assert.That(visibleText, Does.Contain(expected));
                else
                    Assert.That(visibleText, Does.Not.Contain(expected));
            }
            finally
            {
                StoreLinks.BrowserOpenOverride = previousOpener;
                GUIUtility.systemCopyBuffer = previousClipboard;
            }
        }

        [UnityTest]
        public IEnumerator Credits_ExplainThatTheFullLicenseIsIncludedOnTheSE(
            [Values(Language.Spanish, Language.English)] Language language)
        {
            yield return OpenStoreScreenOnTheSE("credits", language);
            var notice = Find("credits-layer").Q<Label>("credits-license-included");
            Assert.That(Shown(notice), Is.True, "the full license notice is visible");
            Assert.That(notice.text, Is.EqualTo(language == Language.English
                ? "The full license is included in the app."
                : "La licencia completa está incluida en la app."));
            string context = $"{phone}, credits, {language}";
            AssertFits("credits-layer", context);
            AssertStoreTextFits(notice, context);
        }

        private IEnumerator OpenStoreScreenOnTheSE(string screen, Language language)
        {
            previousLanguage = (Loc.Current, PlayerPrefs.HasKey(LanguageSettings.Key)
                ? PlayerPrefs.GetInt(LanguageSettings.Key) : (int?)null);
            yield return Boot(Phones[0], true);
            app.DevTools = false;
            Click("menu-settings");
            Click(language == Language.English ? "settings-language-english" : "settings-language-spanish");
            Assert.That(Loc.Current, Is.EqualTo(language));
            if (screen == "credits")
            {
                Click("settings-back");
                Click("menu-credits");
            }
            yield return Settle();
        }

        private static void AssertStoreTextFits(TextElement text, string context)
        {
            var size = text.contentRect.size;
            var width = text.resolvedStyle.whiteSpace == WhiteSpace.Normal
                ? VisualElement.MeasureMode.AtMost : VisualElement.MeasureMode.Undefined;
            var needed = text.MeasureTextSize(text.text, size.x, width, 0, VisualElement.MeasureMode.Undefined);
            Assert.That(needed.x, Is.LessThanOrEqualTo(size.x + 1.5f), $"{context}, {text.name} width");
            Assert.That(needed.y, Is.LessThanOrEqualTo(size.y + 1.5f), $"{context}, {text.name} height");
        }

        // Menu redesign (19 nov): the credits screen, from the 16:9 SE to the Pro Max.
        [UnityTest] public IEnumerator Credits_FitInsideTheSafeArea([ValueSource(nameof(Phones))] PhoneScreen screen)
        {
            yield return Boot(screen,true);app.DevTools=false;yield return Settle();
            Click("menu-credits");yield return Settle();
            AssertFits("credits-layer",phone+" credits");
        }
        // Personal records (20 nov): the "Tus récords" screen, and the menu with its third link, from the 16:9 SE to the Pro Max.
        [UnityTest] public IEnumerator Records_FitInsideTheSafeArea([ValueSource(nameof(Phones))] PhoneScreen screen)
        {
            yield return Boot(screen,true);app.DevTools=false;yield return Settle();
            Click("menu-records");yield return Settle();
            AssertFits("records-layer",phone+" records");
        }
        [UnityTest] public IEnumerator Tutorial_EveryStepFitsInsideTheSafeArea([ValueSource(nameof(Phones))] PhoneScreen screen)
        {
            yield return Boot(screen,true);
            Click("menu-howto");
            for(int step=0;step<6;step++)
            {
                yield return Settle();
                Assert.That(flow.TutorialStep,Is.EqualTo(step));
                AssertFits("tutorial-layer",phone+" step "+(step+1));
                Click("tutorial-next");
            }
        }
        [UnityTest] public IEnumerator Match_HeaderBannerPauseAndResultFitInsideTheSafeArea([ValueSource(nameof(Phones))] PhoneScreen screen)
        {
            yield return Boot(screen,true);
            rally.SetNewServe(false); // Exercise the ordinary point banner. The serve guide has its own layout test.
            // The developer header carries the most buttons; the player's header must fit as well.
            yield return StartMatch();Drive(()=>app.Host.Current.Step>10,1);yield return Settle();
            AssertFits("boot-header",phone+" dev header");
            app.DevTools=false;yield return Settle();
            AssertFits("boot-header",phone+" player header");
            var score=Find("rally-score").worldBound;
            var pauseButton=Find("rally-pause").worldBound;
            Assert.That(score.xMax,Is.LessThanOrEqualTo(pauseButton.xMin+.5f),phone+": score and pause have separate columns");
            Assert.That(score.center.y,Is.InRange(pauseButton.yMin,pauseButton.yMax),phone+": one row above the wall");
            var header=Find("boot-header");

            Click("rally-pause");yield return Settle();
            AssertFits("pause-layer",phone+" pause");
            Assert.That(Find("pause-card").worldBound.yMin,Is.GreaterThanOrEqualTo(header.worldBound.yMax),"the pause card does not cover the header");
            Click("pause-continue");yield return Settle();

            Assert.That(Drive(()=>rally.Phase==RallyPhase.PointOver,300),Is.True,"a point must end");
            hud.Tick(RallyHud.BannerInSeconds);yield return Settle();
            AssertFits("rally-banner",phone+" banner");
            AssertFits("boot-header",phone+" header between points");
            Assert.That(Find("rally-banner-card").worldBound.yMin,Is.GreaterThanOrEqualTo(header.worldBound.yMax),"the banner does not cover the header");

            Assert.That(Drive(()=>rally.Phase==RallyPhase.MatchOver,1500),Is.True,"the demo match must finish");
            hud.Tick(RallyHud.ResultInSeconds);yield return Settle();
            AssertFits("match-result",phone+" result");
            Assert.That(Find("match-result-card").worldBound.yMin,Is.GreaterThanOrEqualTo(header.worldBound.yMax),"the result card does not cover the header");
        }
        // Performance ceiling: the layout is checked every frame and must cost no garbage while nothing changes.
        [UnityTest] public IEnumerator Apply_AllocatesNothing_WhileNothingChanges()
        {
            yield return Boot(Phones[3],true);yield return Settle();
            var layout=app.GetComponent<SafeAreaLayout>();Assert.That(layout,Is.Not.Null);
            for(int i=0;i<10;i++)layout.Apply();
            long before=System.GC.GetAllocatedBytesForCurrentThread();
            for(int i=0;i<2000;i++)layout.Apply();
            Assert.That(System.GC.GetAllocatedBytesForCurrentThread()-before,Is.EqualTo(0),"bytes for 2000 checks");
        }
        // Front 4, criterion 8: the «vs» plate (settled, after its 0.18 s entrance) fits the safe area on every phone and stays under the header.
        [UnityTest] public IEnumerator VsPlate_FitsInsideTheSafeArea_AndDoesNotOverlapTheHeader([ValueSource(nameof(Phones))] PhoneScreen screen)
        {
            yield return Boot(screen,true);
            double clock=1000;VsPlate.Now=()=>clock;
            try
            {
                rally.SetNewServe(true);yield return StartMatch();
                clock+=RallyText.VsInSeconds;yield return Settle();
                Assert.That(rally.Phase,Is.EqualTo(RallyPhase.RivalReception),phone+": the plate sits over the first serve");
                AssertFits("vs-plate-layer",phone+" vs plate");
                var plate=Find("vs-plate-card").worldBound;var header=Find("boot-header").worldBound;
                Assert.That(plate.yMin,Is.GreaterThanOrEqualTo(header.yMax),phone+": the plate does not overlap the header");
                Assert.That(Find("vs-plate-layer").worldBound.yMin,Is.GreaterThanOrEqualTo(header.yMax-.5f),phone+": the layer starts under the header");
            }
            finally {VsPlate.Now=()=>Time.unscaledTimeAsDouble;}
        }
        // SET38c: the style name stays at 34 and fits inside its half (measured text width, no wrap, no cut) for every style on every phone.
        [UnityTest] public IEnumerator VsPlate_StyleStaysAt34_AndFitsItsHalf([ValueSource(nameof(Phones))] PhoneScreen screen,[Values("Fondista","Definidor","Completo","Retriever","Attacker","All-rounder")] string styleName)
        {
            yield return Boot(screen,true);
            double clock=1000;VsPlate.Now=()=>clock;
            try
            {
                rally.SetNewServe(true);yield return StartMatch();
                var style=(Label)Find("vs-plate-style");style.text=styleName;
                clock+=RallyText.VsInSeconds;yield return Settle();yield return Settle();
                Assert.That(style.resolvedStyle.fontSize,Is.EqualTo(34),phone+" "+styleName+": the style stays at 34");
                var half=Find("vs-plate-right");
                float textWidth=style.MeasureTextSize(styleName,0,VisualElement.MeasureMode.Undefined,0,VisualElement.MeasureMode.Undefined).x;
                float room=half.resolvedStyle.width-half.resolvedStyle.paddingLeft-half.resolvedStyle.paddingRight;
                Assert.That(textWidth,Is.LessThanOrEqualTo(room+.5f),phone+" "+styleName+": measured text width fits its half (no wrap, no cut)");
                Assert.That(style.worldBound.xMin,Is.GreaterThanOrEqualTo(half.worldBound.xMin-.5f),phone+" "+styleName+" left edge");
                Assert.That(style.worldBound.xMax,Is.LessThanOrEqualTo(half.worldBound.xMax+.5f),phone+" "+styleName+" right edge");
                Assert.That(style.worldBound.width,Is.GreaterThanOrEqualTo(textWidth-.5f),phone+" "+styleName+": the label is not squeezed below its text");
            }
            finally {VsPlate.Now=()=>Time.unscaledTimeAsDouble;}
        }
    }
}

using System.Collections;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Court;
using SquashClash.Core.Localization;
using SquashClash.Runtime.Court;
using SquashClash.Runtime.Menu;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
namespace SquashClash.Runtime.Tests
{
    // The Show Court's selectors on the phones (spec 2026-12-21-show-court-trails-shadows, section 4): «Cancha» in Ajustes and the fourth card of
    // «Prepara el partido», whole and clear of everything else on the SE and the Pro, in both languages.
    public sealed class ZShowCourtDeviceTests : ZDeviceFixture
    {
        private (Language language,int? stored)? previousLanguage;
        [SetUp] public void SavePrefs(){ZCareerPrefs.SaveAndClear();}
        [OneTimeTearDown] public void RestorePrefs(){ZCareerPrefs.Restore();}
        [UnityTearDown] public IEnumerator Cleanup()
        {
            try
            {
                if(previousLanguage is {} previous)
                {
                    Loc.Current=previous.language;
                    if(previous.stored.HasValue)PlayerPrefs.SetInt(LanguageSettings.Key,previous.stored.Value);else PlayerPrefs.DeleteKey(LanguageSettings.Key);
                    PlayerPrefs.Save();previousLanguage=null;
                }
                yield return Shutdown();
            }
            finally{ZCareerPrefs.Restore();}
        }
        private IEnumerator Settle(){Refresh();yield return null;yield return null;Refresh();yield return null;}
        private IEnumerator OpenMenu(PhoneScreen screen,Language language,bool showSetup)
        {
            previousLanguage=(Loc.Current,PlayerPrefs.HasKey(LanguageSettings.Key)?PlayerPrefs.GetInt(LanguageSettings.Key):(int?)null);
            yield return Boot(screen,true);
            if(showSetup)PlayerPrefs.DeleteKey(MatchSetup.Key);
            PlayerPrefs.SetInt(FirstRunFlow.TutorialSeenKey,1);
            CourtChoice.Set(CourtThemeId.Show);
            yield return Settle();
            Click("menu-settings");
            Click(language==Language.English?"settings-language-english":"settings-language-spanish");
            yield return Settle();
        }

        [UnityTest] public IEnumerator SettingsCourt_ShowsShowCourt_AndFits([Values(0,2)] int phoneIndex,[Values(Language.Spanish,Language.English)] Language language)
        {
            yield return OpenMenu(Phones[phoneIndex],language,false);
            string context=Phones[phoneIndex]+", "+language;
            var button=Find<Button>("settings-court");
            Assert.That(button.text,Is.EqualTo(language==Language.English?"Court: Show Court":"Cancha: Show Court"),context);
            Assert.That(Shown(button),Is.True,context);
            var need=button.MeasureTextSize(button.text,0,VisualElement.MeasureMode.Undefined,0,VisualElement.MeasureMode.Undefined);
            Assert.That(need.x,Is.LessThanOrEqualTo(button.contentRect.width+1.5f),context+": not cut");
            foreach(var other in Find("settings-layer").Query<Button>().ToList().Where(Shown))
                if(other!=button)Assert.That(other.worldBound.Overlaps(button.worldBound),Is.False,context+": overlaps "+other.name);
            if(phoneIndex==0)AssertFits("settings-layer",context);
        }

        [UnityTest] public IEnumerator MatchSetup_HasAShowCourtCard_ThatFits_AndPlaysIt([Values(0,2)] int phoneIndex,[Values(Language.Spanish,Language.English)] Language language)
        {
            yield return OpenMenu(Phones[phoneIndex],language,true);
            CourtChoice.Set(CourtThemeId.Cobre);
            Click("settings-back");yield return Settle();
            Click("menu-play");yield return Settle();
            Assert.That(flow.Screen,Is.EqualTo(FirstRunScreen.MatchSetup));
            string context=Phones[phoneIndex]+", "+language;
            var card=root.Q<Button>("match-setup-court-show");
            Assert.That(card,Is.Not.Null,context+": the fourth card");
            Assert.That(Shown(card),Is.True,context);
            Assert.That(card.Query<Label>().ToList().Select(l=>l.text),Does.Contain("Show Court"),context);
            Click("match-setup-court-show");yield return Settle();
            Assert.That(card.ClassListContains("sc-level--selected"),Is.True,context);
            Assert.That(Find("match-setup-court-cobre").ClassListContains("sc-level--selected"),Is.False,context);
            AssertFits("match-setup-layer",context);
            foreach(var key in new[]{"barrio","cobre","noche","show"})
            {
                var each=Find("match-setup-court-"+key);
                Assert.That(each.worldBound.width,Is.GreaterThanOrEqualTo(44),context+": "+key+" is finger sized");
                foreach(var label in each.Query<Label>().ToList())
                {
                    Assert.That(label.worldBound.yMax,Is.LessThanOrEqualTo(each.worldBound.yMax+.5f),context+": "+label.text+" leaves its card");
                    var need=label.MeasureTextSize(label.text,label.contentRect.width+2,VisualElement.MeasureMode.Exactly,0,VisualElement.MeasureMode.Undefined);
                    Assert.That(need.y,Is.LessThanOrEqualTo(label.contentRect.height+1.5f),context+": "+label.text+" is cut");
                }
            }
            rally.Autopilot=true;rally.AutopilotTimingSigmaMs=30;rally.Seed=9;
            Click("match-setup-play");yield return Settle();
            Assert.That(rally.Match,Is.Not.Null,context);
            Assert.That(Object.FindFirstObjectByType<CourtView>().Theme,Is.EqualTo(CourtThemeId.Show),context);
            Assert.That(PlayerPrefs.GetString(CourtChoice.Key),Is.EqualTo("show"),context);
        }
    }
}

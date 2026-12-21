using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Court;
using SquashClash.Core.Localization;
using SquashClash.Core.Rally;
using SquashClash.Runtime.Court;
using SquashClash.Runtime.Menu;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
namespace SquashClash.Runtime.Tests
{
    // «Cancha» in Ajustes (spec 2026-12-13-canchas): one switch that cycles the courts the player has reached.
    public sealed class ZCourtSettingsTests : ZDeviceFixture
    {
        [Serializable] private sealed class Line {public string kind,payload;}
        [Serializable] private sealed class Payload {public string screen,action;}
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
        private IEnumerator OpenSettings(PhoneScreen screen,int stagesWon=0,Language? language=null)
        {
            if(stagesWon>0)ZCareerPrefs.Seed(stagesWon);
            previousLanguage=(Loc.Current,PlayerPrefs.HasKey(LanguageSettings.Key)?PlayerPrefs.GetInt(LanguageSettings.Key):(int?)null);
            yield return Boot(screen,true);
            PlayerPrefs.SetInt("sc.firstRun.tutorialSeen",1);
            yield return Settle();
            Click("menu-settings");
            if(language.HasValue)Click(language==Language.English?"settings-language-english":"settings-language-spanish");
            yield return Settle();
        }
        private string CourtText=>Find<Button>("settings-court").text;
        private static string Name(CourtThemeId id,Language language)=>Loc.Get("court.theme."+CourtThemes.Key(id),language);

        // 13 Dec (PO: «Abierta desde el inicio»): the three courts cycle on a fresh install and after the road alike.
        // 21 Dec (SP-93): the Show Court joins the cycle between Noche and Cobre (spec 2026-12-21-show-court-trails-shadows, section 4).
        [UnityTest] public IEnumerator SettingsCourt_CyclesAllThree([Values(0,6)] int stagesWon)
        {
            yield return OpenSettings(Phones[2],stagesWon);
            var expected=new[]{CourtThemeId.Cobre,CourtThemeId.Barrio,CourtThemeId.Noche,CourtThemeId.Show,CourtThemeId.Cobre};
            for(int i=0;i<expected.Length;i++)
            {
                Assert.That(CourtText,Is.EqualTo("Cancha: "+Name(expected[i],Language.Spanish)),"step "+i);
                Assert.That(CourtChoice.Current,Is.EqualTo(expected[i]),"step "+i);
                Click("settings-court");yield return Settle();
            }
        }

        [UnityTest] public IEnumerator SettingsCourt_IsSavedAndUsedByPlay()
        {
            yield return OpenSettings(Phones[2]);
            int baseline=File.ReadAllLines(app.Metrics.CurrentFilePath).Length;
            Click("settings-court");yield return Settle();
            Assert.That(PlayerPrefs.GetString(CourtChoice.Key),Is.EqualTo("barrio"));
            var actions=File.ReadAllLines(app.Metrics.CurrentFilePath).Skip(baseline).Select(JsonUtility.FromJson<Line>)
                .Where(l=>l.kind=="menu").Select(l=>JsonUtility.FromJson<Payload>(l.payload)).Where(p=>p.screen=="settings").Select(p=>p.action).ToList();
            Assert.That(actions,Does.Contain("court-barrio"));
            Click("settings-back");yield return Settle();
            rally.Autopilot=true;rally.AutopilotTimingSigmaMs=30;rally.Seed=9;
            Click("menu-play");yield return Settle();
            Assert.That(rally.Match,Is.Not.Null);
            Assert.That(UnityEngine.Object.FindFirstObjectByType<CourtView>().Theme,Is.EqualTo(CourtThemeId.Barrio));
        }

        // The button on its own: inside the safe area, finger sized, its text not cut, and clear of every other button of the screen.
        private void AssertCourtButtonFits(string context)
        {
            var button=Find<Button>("settings-court");
            Assert.That(Shown(button),Is.True,context+": shown");
            var safe=Safe;var box=button.worldBound;
            Assert.That(box.xMin>=safe.xMin-.5f&&box.xMax<=safe.xMax+.5f&&box.yMin>=safe.yMin-.5f&&box.yMax<=safe.yMax+.5f,Is.True,context+": "+box+" inside the safe area "+safe);
            Assert.That(box.height,Is.GreaterThanOrEqualTo(43.5f),context+": finger sized");
            var need=button.MeasureTextSize(button.text,0,VisualElement.MeasureMode.Undefined,0,VisualElement.MeasureMode.Undefined);
            Assert.That(need.x,Is.LessThanOrEqualTo(button.contentRect.width+1.5f),context+": "+button.text+" is not cut");
            foreach(var other in Find("settings-layer").Query<Button>().ToList().Where(Shown))
                if(other!=button)Assert.That(other.worldBound.Overlaps(box),Is.False,context+": overlaps "+other.name);
        }

        // On the SE the whole screen must fit. On the Pro only the new button is held to it: there the existing «Automático (iPhone)» segment is
        // already cut in Spanish without this change (measured on the commit before it: 155.5 against 147.0), which is recorded in the report.
        [UnityTest] public IEnumerator SettingsCourt_FitsOnSEAndPro_InBothLanguages([Values(0,2)] int phoneIndex,[Values(Language.Spanish,Language.English)] Language language)
        {
            // The longest name, on both phones: Noche is unlocked and chosen.
            CourtChoice.Set(CourtThemeId.Noche);
            yield return OpenSettings(Phones[phoneIndex],7,language);
            string context=Phones[phoneIndex]+", "+language;
            Assert.That(CourtText,Is.EqualTo(Loc.Format("settings.court",Name(CourtThemeId.Noche,language))),context);
            AssertCourtButtonFits(context);
            if(phoneIndex==0)AssertFits("settings-layer",context);
            Click("settings-court");yield return Settle();
            AssertCourtButtonFits(context+" after a tap");
            if(phoneIndex==0)AssertFits("settings-layer",context+" after a tap");
        }
    }
}

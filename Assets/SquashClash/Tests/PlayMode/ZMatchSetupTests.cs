using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Court;
using SquashClash.Core.Localization;
using SquashClash.Core.Rally;
using SquashClash.Runtime.Court;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Players;
using SquashClash.Runtime.Visual;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
namespace SquashClash.Runtime.Tests
{
    // «Prepara el partido» (brief 2026-12-13-t): Jugar opens a screen with the player and the court before a free match; Saltar plays with the
    // saved choice; «Mostrar antes de jugar» turns the screen off (and Settings turns it back on). The existing scenarios run with it off.
    public sealed class ZMatchSetupTests : ZDeviceFixture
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
        private static readonly string[] CourtKeys={"barrio","cobre","noche"};
        private static readonly string[] LevelKeys={"easy","medium","hard"};
        private const string LevelPref="sc.firstRun.level";
        // The menu of a returning player (tutorial seen, a confirmed player), with «Mostrar antes de jugar» at its default (yes).
        private IEnumerator OpenMenu(PhoneScreen screen,Language? language=null,CourtThemeId? court=null,bool tutorialSeen=true,int stagesWon=0)
        {
            previousLanguage=(Loc.Current,PlayerPrefs.HasKey(LanguageSettings.Key)?PlayerPrefs.GetInt(LanguageSettings.Key):(int?)null);
            if(stagesWon>0)PlayerPrefs.SetString(CareerProgress.Key,CareerLadder.Version+":"+stagesWon);
            yield return Boot(screen,true);
            PlayerPrefs.DeleteKey(MatchSetup.Key);
            if(tutorialSeen)PlayerPrefs.SetInt(FirstRunFlow.TutorialSeenKey,1);
            if(court.HasValue)CourtChoice.Set(court.Value);
            yield return Settle();
            if(language.HasValue)
            {
                Click("menu-settings");
                Click(language==Language.English?"settings-language-english":"settings-language-spanish");
                yield return Settle();
                Click("settings-back");yield return Settle();
            }
        }
        private IEnumerator OpenSetup(PhoneScreen screen,Language? language=null,CourtThemeId? court=null)
        {
            yield return OpenMenu(screen,language,court);
            Click("menu-play");yield return Settle();
            Assert.That(flow.Screen,Is.EqualTo(FirstRunScreen.MatchSetup));
        }
        private void Autopilot(){rally.Autopilot=true;rally.AutopilotTimingSigmaMs=30;rally.Seed=9;}
        private static string NextPlayerId(string id)
        {
            var players=MatchPlayerMobility.Catalog.Players;
            int at=0;while(players[at].Id!=MatchPlayerMobility.Catalog.Resolve(id).Id)at++;
            return players[(at+1)%players.Count].Id;
        }
        private static string SavedPlayer=>PlayerPrefs.GetString(PlayerSelection.PublicPreferenceKey,"");
        private List<string> Actions(int baseline,string screen)=>File.ReadAllLines(app.Metrics.CurrentFilePath).Skip(baseline).Select(JsonUtility.FromJson<Line>)
            .Where(l=>l.kind=="menu").Select(l=>JsonUtility.FromJson<Payload>(l.payload)).Where(p=>p.screen==screen).Select(p=>p.action).ToList();
        private CourtThemeId PlayedCourt=>UnityEngine.Object.FindFirstObjectByType<CourtView>().Theme;

        [UnityTest] public IEnumerator Jugar_OpensTheSetup_NotAMatch()
        {
            yield return OpenSetup(Phones[2]);
            Assert.That(rally.Match,Is.Null,"no match yet");
            Assert.That(Shown(Find("match-setup-layer")),Is.True);
            Assert.That(Shown(Find("menu-layer")),Is.False);
            Assert.That(Find<Label>("match-setup-title").text,Is.EqualTo("Prepara el partido"));
            foreach(string name in new[]{"match-setup-play","match-setup-skip","match-setup-back","match-setup-show","match-setup-prev","match-setup-next"})Assert.That(Shown(Find(name)),Is.True,name);
            foreach(string key in CourtKeys)Assert.That(Shown(Find("match-setup-court-"+key)),Is.True,key);
        }

        [UnityTest] public IEnumerator BeforeTheTutorial_JugarGoesToTheTutorial_NotTheSetup()
        {
            yield return OpenMenu(Phones[2],tutorialSeen:false);
            Click("menu-play");yield return Settle();
            Assert.That(flow.Screen,Is.EqualTo(FirstRunScreen.Tutorial),"nothing stands between the first Jugar and the tutorial");
            Assert.That(Shown(Find("match-setup-layer")),Is.False);
        }

        [UnityTest] public IEnumerator TheCourtCards_ShowTheSavedCourt_AndTheNameOfEach()
        {
            yield return OpenSetup(Phones[2],court:CourtThemeId.Noche);
            Assert.That(Find("match-setup-court-noche").ClassListContains("sc-level--selected"),Is.True);
            Assert.That(Find("match-setup-court-cobre").ClassListContains("sc-level--selected"),Is.False);
            foreach(var id in new[]{CourtThemeId.Barrio,CourtThemeId.Cobre,CourtThemeId.Noche})
                Assert.That(Find("match-setup-court-"+CourtThemes.Key(id)).Query<Label>().ToList().Select(l=>l.text),Does.Contain(CourtThemes.DisplayName(id)));
            Click("match-setup-court-barrio");yield return Settle();
            Assert.That(Find("match-setup-court-barrio").ClassListContains("sc-level--selected"),Is.True);
            Assert.That(Find("match-setup-court-noche").ClassListContains("sc-level--selected"),Is.False);
            Assert.That(PlayerPrefs.GetString(CourtChoice.Key,"noche"),Is.EqualTo("noche"),"a card is only a pending choice until Jugar");
        }

        [UnityTest] public IEnumerator Jugar_PlaysWithTheChosenPlayerAndCourt_AndSavesBoth()
        {
            yield return OpenSetup(Phones[2],court:CourtThemeId.Cobre);
            string before=SavedPlayer,expected=NextPlayerId(before);
            Click("match-setup-next");yield return Settle();
            Assert.That(SavedPlayer,Is.EqualTo(before),"browsing does not save");
            Click("match-setup-court-noche");yield return Settle();
            Autopilot();
            Click("match-setup-play");yield return Settle();
            Assert.That(rally.Match,Is.Not.Null,"the match starts");
            Assert.That(flow.Screen,Is.EqualTo(FirstRunScreen.None));
            Assert.That(PlayedCourt,Is.EqualTo(CourtThemeId.Noche));
            Assert.That(CourtChoice.Current,Is.EqualTo(CourtThemeId.Noche),"the court is the one Settings shows");
            Assert.That(SavedPlayer,Is.EqualTo(expected),"the same saved player as «Tu jugador»");
        }

        [UnityTest] public IEnumerator Saltar_PlaysWithTheSavedChoice_AndDropsWhatWasNotConfirmed()
        {
            yield return OpenSetup(Phones[2],court:CourtThemeId.Barrio);
            string before=SavedPlayer;
            Click("match-setup-next");Click("match-setup-court-noche");yield return Settle();
            Autopilot();
            Click("match-setup-skip");yield return Settle();
            Assert.That(rally.Match,Is.Not.Null,"the match starts");
            Assert.That(PlayedCourt,Is.EqualTo(CourtThemeId.Barrio),"the last saved court");
            Assert.That(PlayerPrefs.GetString(CourtChoice.Key),Is.EqualTo("barrio"));
            Assert.That(SavedPlayer,Is.EqualTo(before),"the last saved player");
            flow.OpenMenu();yield return Settle();
            Click("menu-play");yield return Settle();
            Assert.That(Find("match-setup-court-barrio").ClassListContains("sc-level--selected"),Is.True,"the next opening starts from the saved choice, not the dropped one");
        }

        [UnityTest] public IEnumerator Volver_GoesBackToTheMenu_WithoutAMatchOrSaving()
        {
            yield return OpenSetup(Phones[2],court:CourtThemeId.Cobre);
            string before=SavedPlayer;
            Click("match-setup-next");Click("match-setup-court-barrio");yield return Settle();
            Click("match-setup-back");yield return Settle();
            Assert.That(flow.Screen,Is.EqualTo(FirstRunScreen.Menu));
            Assert.That(rally.Match,Is.Null);
            Assert.That(Shown(Find("menu-layer")),Is.True);
            Assert.That(PlayerPrefs.GetString(CourtChoice.Key,"cobre"),Is.EqualTo("cobre"));
            Assert.That(SavedPlayer,Is.EqualTo(before));
        }

        [UnityTest] public IEnumerator TheSwitch_TurnsTheScreenOff_AndJugarPlaysAtOnce()
        {
            yield return OpenSetup(Phones[2]);
            Assert.That(Find<Button>("match-setup-show").text,Is.EqualTo("Mostrar antes de jugar: sí"));
            Click("match-setup-show");yield return Settle();
            Assert.That(Find<Button>("match-setup-show").text,Is.EqualTo("Mostrar antes de jugar: no"));
            Assert.That(PlayerPrefs.GetInt(MatchSetup.Key,1),Is.EqualTo(0),"saved at once");
            Click("match-setup-back");yield return Settle();
            Autopilot();
            Click("menu-play");yield return Settle();
            Assert.That(flow.Screen,Is.EqualTo(FirstRunScreen.None));
            Assert.That(rally.Match,Is.Not.Null,"Jugar starts the match, as before");
        }

        [UnityTest] public IEnumerator SettingsSwitch_TurnsItBackOn_InBothLanguages([Values(Language.Spanish,Language.English)] Language language)
        {
            yield return OpenMenu(Phones[2],language);
            PlayerPrefs.SetInt(MatchSetup.Key,0);
            Click("menu-settings");yield return Settle();
            Assert.That(Find<Button>("settings-match-setup").text,Is.EqualTo(Loc.Get("matchSetup.showOff",language)));
            Click("settings-match-setup");yield return Settle();
            Assert.That(PlayerPrefs.GetInt(MatchSetup.Key,0),Is.EqualTo(1));
            Assert.That(Find<Button>("settings-match-setup").text,Is.EqualTo(Loc.Get("matchSetup.showOn",language)));
            Click("settings-back");yield return Settle();
            Click("menu-play");yield return Settle();
            Assert.That(flow.Screen,Is.EqualTo(FirstRunScreen.MatchSetup));
            Assert.That(Find<Label>("match-setup-title").text,Is.EqualTo(Loc.Get("matchSetup.title",language)));
        }

        [UnityTest] public IEnumerator TheRoad_DoesNotShowTheSetup()
        {
            yield return OpenMenu(Phones[2]);
            Autopilot();
            Click("menu-career");yield return Settle();
            Click("career-stage-1");yield return Settle();
            Assert.That(flow.Screen,Is.EqualTo(FirstRunScreen.None));
            Assert.That(rally.Match,Is.Not.Null,"the stage's match starts at once");
            Assert.That(flow.CareerStagePlaying,Is.EqualTo(0));
        }

        [UnityTest] public IEnumerator Metrics_RecordOpenPlaySkipBackChoicesAndTheSwitch()
        {
            yield return OpenMenu(Phones[2],court:CourtThemeId.Cobre);
            int baseline=File.ReadAllLines(app.Metrics.CurrentFilePath).Length;
            string expectedPlayer=NextPlayerId(SavedPlayer);
            Click("menu-play");yield return Settle();
            Click("match-setup-show");yield return Settle();
            Click("match-setup-show");yield return Settle();
            Click("match-setup-back");yield return Settle();
            Click("menu-play");yield return Settle();
            Click("match-setup-next");Click("match-setup-court-barrio");yield return Settle();
            Autopilot();
            Click("match-setup-play");yield return Settle();
            var play=Actions(baseline,"match-setup");
            Assert.That(play,Is.EqualTo(new[]{"open","show-off","show-on","back","open","player-"+expectedPlayer,"level-medium","court-barrio","play"}));
            flow.OpenMenu();yield return Settle();
            baseline=File.ReadAllLines(app.Metrics.CurrentFilePath).Length;
            Click("menu-play");yield return Settle();
            Click("match-setup-skip");yield return Settle();
            Assert.That(Actions(baseline,"match-setup"),Is.EqualTo(new[]{"open","skip"}));
        }

        private static bool Selected(VisualElement e)=>e.ClassListContains("sc-level--selected");
        private int[] SelectedLevels=>LevelKeys.Select((k,i)=>Selected(Find("match-setup-level-"+k))?i:-1).Where(i=>i>=0).ToArray();

        // 14 Dec (W): the rival's level moved to this screen, between the player and the court.
        [UnityTest] public IEnumerator Difficulty_RowIsBetweenPlayerAndCourt_WithTheThreeLevels_InBothLanguages([Values(Language.Spanish,Language.English)] Language language)
        {
            yield return OpenMenu(Phones[2],language);
            flow.SelectLevel(AiLevel.Hard);
            Click("menu-play");yield return Settle();
            Assert.That(flow.Screen,Is.EqualTo(FirstRunScreen.MatchSetup));
            Assert.That(Find<Label>("match-setup-level-title").text,Is.EqualTo(Loc.Get("menu.difficulty",language)));
            for(int i=0;i<3;i++)
            {
                var level=Find<Button>("match-setup-level-"+LevelKeys[i]);
                Assert.That(Shown(level),Is.True,LevelKeys[i]);
                Assert.That(level.text,Is.EqualTo(CareerLadder.LevelName((AiLevel)i)),LevelKeys[i]);
            }
            Assert.That(SelectedLevels,Is.EqualTo(new[]{2}),"the saved level is the marked one on opening");
            Assert.That(Find("match-setup-level-title").worldBound.yMin,Is.GreaterThanOrEqualTo(Find("match-setup-player").worldBound.yMax-.5f),"under the player");
            Assert.That(Find("match-setup-levels").worldBound.yMax,Is.LessThanOrEqualTo(Find("match-setup-court-title").worldBound.yMin+.5f),"above the court");
            Assert.That(Find("match-setup-levels").ClassListContains("sc-level-row"),Is.True,"a row of three");
        }

        [UnityTest] public IEnumerator Difficulty_ATapMarksTheLevel_ButSavesNothingUntilJugar()
        {
            yield return OpenSetup(Phones[2]);
            PlayerPrefs.SetInt(LevelPref,1);flow.SelectLevel(AiLevel.Medium);
            Click("match-setup-level-hard");yield return Settle();
            Assert.That(SelectedLevels,Is.EqualTo(new[]{2}));
            Click("match-setup-level-easy");yield return Settle();
            Assert.That(SelectedLevels,Is.EqualTo(new[]{0}));
            Assert.That(flow.Level,Is.EqualTo(AiLevel.Medium),"a tap is only a pending choice");
            Assert.That(PlayerPrefs.GetInt(LevelPref,-1),Is.EqualTo(1));
        }

        [UnityTest] public IEnumerator Jugar_PlaysAtTheChosenLevel_AndSavesIt()
        {
            yield return OpenSetup(Phones[2]);
            Click("match-setup-level-hard");yield return Settle();
            Autopilot();
            Click("match-setup-play");yield return Settle();
            Assert.That(rally.Match,Is.Not.Null,"the match starts");
            Assert.That(rally.Level,Is.EqualTo(AiLevel.Hard),"the match runs at the level chosen here");
            Assert.That(flow.Level,Is.EqualTo(AiLevel.Hard));
            Assert.That(PlayerPrefs.GetInt(LevelPref,-1),Is.EqualTo((int)AiLevel.Hard),"the same key as before");
            flow.OpenMenu();yield return Settle();
            Click("menu-settings");yield return Settle();
            Assert.That(Find<Button>("settings-difficulty").text,Is.EqualTo(Loc.Format("menu.difficultyLevel",CareerLadder.LevelName(AiLevel.Hard))),"Ajustes shows the saved level");
        }

        [UnityTest] public IEnumerator Saltar_PlaysAtTheSavedLevel_AndDropsTheTap()
        {
            yield return OpenSetup(Phones[2]);
            Click("match-setup-level-hard");yield return Settle();
            Autopilot();
            Click("match-setup-skip");yield return Settle();
            Assert.That(rally.Match,Is.Not.Null,"the match starts");
            Assert.That(rally.Level,Is.EqualTo(AiLevel.Medium),"the saved level, not the tapped one");
            Assert.That(PlayerPrefs.GetInt(LevelPref,(int)AiLevel.Medium),Is.EqualTo((int)AiLevel.Medium));
            flow.OpenMenu();yield return Settle();
            Click("menu-play");yield return Settle();
            Assert.That(SelectedLevels,Is.EqualTo(new[]{1}),"the next opening starts from the saved level");
        }

        [UnityTest] public IEnumerator Volver_DoesNotSaveTheLevel()
        {
            yield return OpenSetup(Phones[2]);
            Click("match-setup-level-easy");yield return Settle();
            Click("match-setup-back");yield return Settle();
            Assert.That(flow.Screen,Is.EqualTo(FirstRunScreen.Menu));
            Assert.That(rally.Match,Is.Null);
            Assert.That(flow.Level,Is.EqualTo(AiLevel.Medium));
            Assert.That(PlayerPrefs.GetInt(LevelPref,(int)AiLevel.Medium),Is.EqualTo((int)AiLevel.Medium));
            Click("menu-play");yield return Settle();
            Assert.That(SelectedLevels,Is.EqualTo(new[]{1}),"reopening starts from the saved level");
        }

        [UnityTest] public IEnumerator Menu_HasNoDifficultyButton_AndSettingsReachesTheOldScreen([Values(Language.Spanish,Language.English)] Language language)
        {
            yield return OpenMenu(Phones[2],language);
            Assert.That(flow.Level,Is.EqualTo(AiLevel.Medium));
            Assert.That(root.Q("menu-difficulty"),Is.Null,"the menu has no difficulty button");
            PlayerPrefs.SetInt(MatchSetup.Key,0);
            Click("menu-settings");yield return Settle();
            var entry=Find<Button>("settings-difficulty");
            Assert.That(Shown(entry),Is.True);
            Assert.That(entry.text,Is.EqualTo(Loc.Format("menu.difficultyLevel",CareerLadder.LevelName(AiLevel.Medium))));
            Click("settings-difficulty");yield return Settle();
            Assert.That(flow.Screen,Is.EqualTo(FirstRunScreen.Difficulty));
            Assert.That(Shown(Find("difficulty-layer")),Is.True);
            Click("difficulty-level-hard");yield return Settle();
            Click("difficulty-back");yield return Settle();
            Assert.That(flow.Screen,Is.EqualTo(FirstRunScreen.Settings),"Volver goes back to Ajustes");
            Assert.That(Shown(Find("settings-layer")),Is.True);
            Assert.That(Find<Button>("settings-difficulty").text,Is.EqualTo(Loc.Format("menu.difficultyLevel",CareerLadder.LevelName(AiLevel.Hard))));
            Click("settings-back");yield return Settle();
            Assert.That(flow.Screen,Is.EqualTo(FirstRunScreen.Menu));
            Autopilot();
            Click("menu-play");yield return Settle();
            Assert.That(rally.Level,Is.EqualTo(AiLevel.Hard),"with the setup off, Jugar plays at the level chosen from Ajustes");
        }

        [UnityTest] public IEnumerator OpenDifficulty_RefusesToOpenFromTheMenu()
        {
            // The only way in is Ajustes: the flow refuses to open it from the menu.
            yield return OpenMenu(Phones[2]);
            var open=typeof(FirstRunFlow).GetMethod("OpenDifficulty");
            Assert.That(open,Is.Not.Null);
            open.Invoke(flow,null);Refresh();yield return null;
            Assert.That(flow.Screen,Is.EqualTo(FirstRunScreen.Menu),"not from the menu");
        }

        [UnityTest] public IEnumerator Metrics_RecordTheLevelWithTheOtherChoices()
        {
            yield return OpenMenu(Phones[2],court:CourtThemeId.Cobre);
            int baseline=File.ReadAllLines(app.Metrics.CurrentFilePath).Length;
            string expectedPlayer=SavedPlayer;
            Click("menu-play");yield return Settle();
            Click("match-setup-level-hard");yield return Settle();
            Autopilot();
            Click("match-setup-play");yield return Settle();
            Assert.That(Actions(baseline,"match-setup"),Is.EqualTo(new[]{"open","player-"+MatchPlayerMobility.Catalog.Resolve(expectedPlayer).Id,"level-hard","court-cobre","play"}));
        }

        private void AssertSetupFits(string context)
        {
            AssertFits("match-setup-layer",context);
            foreach(string name in new[]{"match-setup-play","match-setup-skip","match-setup-back","match-setup-show"})
            {
                var button=Find<Button>(name);
                var need=button.MeasureTextSize(button.text,0,VisualElement.MeasureMode.Undefined,0,VisualElement.MeasureMode.Undefined);
                Assert.That(need.x,Is.LessThanOrEqualTo(button.contentRect.width+1.5f),context+": "+name+" text is cut");
            }
            // The level row (14 Dec): three whole labels, hit targets of at least 44 pt, between the player and the courts, nothing overlapping.
            foreach(string key in LevelKeys)
            {
                var level=Find<Button>("match-setup-level-"+key);
                var need=level.MeasureTextSize(level.text,0,VisualElement.MeasureMode.Undefined,0,VisualElement.MeasureMode.Undefined);
                Assert.That(need.x,Is.LessThanOrEqualTo(level.contentRect.width+1.5f),context+": level "+key+" text is cut");
                Assert.That(level.worldBound.height,Is.GreaterThanOrEqualTo(44),context+": level "+key+" height");
                Assert.That(level.worldBound.width,Is.GreaterThanOrEqualTo(44),context+": level "+key+" width");
            }
            Assert.That(Find("match-setup-level-title").worldBound.yMin,Is.GreaterThanOrEqualTo(Find("match-setup-player").worldBound.yMax-.5f),context+": the level title is under the player");
            Assert.That(Find("match-setup-levels").worldBound.yMax,Is.LessThanOrEqualTo(Find("match-setup-court-title").worldBound.yMin+.5f),context+": the levels are above the court title");
            Assert.That(Find("match-setup-court-title").worldBound.yMin,Is.GreaterThanOrEqualTo(Find("match-setup-levels").worldBound.yMax-.5f),context+": the court title is under the levels");
            // Every label inside a court card is whole: it wraps or fits, and it is never taller than its card.
            foreach(string key in CourtKeys)
            {
                var card=Find("match-setup-court-"+key);
                foreach(var label in card.Query<Label>().ToList())
                {
                    Assert.That(label.worldBound.yMax,Is.LessThanOrEqualTo(card.worldBound.yMax+.5f),context+": "+label.text+" leaves its card");
                    Assert.That(label.worldBound.xMin>=card.worldBound.xMin-.5f&&label.worldBound.xMax<=card.worldBound.xMax+.5f,Is.True,context+": "+label.text+" is wider than its card");
                    var need=label.MeasureTextSize(label.text,label.contentRect.width+2,VisualElement.MeasureMode.Exactly,0,VisualElement.MeasureMode.Undefined);
                    Assert.That(need.y,Is.LessThanOrEqualTo(label.contentRect.height+1.5f),context+": "+label.text+" is cut");
                }
            }
        }

        [UnityTest] public IEnumerator Setup_FitsOnSEAndPro_InBothLanguages([Values(0,2)] int phoneIndex,[Values(Language.Spanish,Language.English)] Language language)
        {
            yield return OpenSetup(Phones[phoneIndex],language,CourtThemeId.Noche);
            string context=Phones[phoneIndex]+", "+language;
            foreach(string key in CourtKeys)
            {
                Click("match-setup-court-"+key);yield return Settle();
                AssertSetupFits(context+", "+key);
            }
            foreach(string key in LevelKeys)
            {
                Click("match-setup-level-"+key);yield return Settle();
                AssertSetupFits(context+", level "+key);
            }
            Click("match-setup-next");yield return Settle();
            AssertSetupFits(context+", next player");
            Click("match-setup-show");yield return Settle();
            AssertSetupFits(context+", switch off");
        }

        // The whole of Ajustes on both phones: the new switch, and the language segments, «Automático (iPhone)» included (it was cut on the Pro in Spanish).
        [UnityTest] public IEnumerator Settings_FitsOnSEAndPro_InBothLanguages([Values(0,2)] int phoneIndex,[Values(Language.Spanish,Language.English)] Language language)
        {
            yield return OpenMenu(Phones[phoneIndex],language,CourtThemeId.Noche,stagesWon:7);
            Click("menu-settings");yield return Settle();
            string context=Phones[phoneIndex]+", "+language;
            AssertFits("settings-layer",context);
            foreach(var name in new[]{"settings-language-automatic","settings-language-spanish","settings-language-english"})
            {
                var segment=Find<Button>(name);
                var need=segment.MeasureTextSize(segment.text,0,VisualElement.MeasureMode.Undefined,0,VisualElement.MeasureMode.Undefined);
                Assert.That(need.x,Is.LessThanOrEqualTo(segment.contentRect.width+1.5f),context+": "+name+" is cut ("+need.x+" against "+segment.contentRect.width+")");
            }
            var entry=Find<Button>("settings-difficulty");
            foreach(string key in LevelKeys)
            {
                flow.SelectLevel((AiLevel)Array.IndexOf(LevelKeys,key));yield return Settle();
                var need=entry.MeasureTextSize(entry.text,0,VisualElement.MeasureMode.Undefined,0,VisualElement.MeasureMode.Undefined);
                Assert.That(need.x,Is.LessThanOrEqualTo(entry.contentRect.width+1.5f),context+": settings-difficulty ("+entry.text+") is cut");
                Assert.That(entry.worldBound.height,Is.GreaterThanOrEqualTo(44),context+": settings-difficulty height");
                AssertFits("settings-layer",context+" level "+key);
            }
            Click("settings-match-setup");yield return Settle();
            AssertFits("settings-layer",context+" after a tap");
        }
    }
}

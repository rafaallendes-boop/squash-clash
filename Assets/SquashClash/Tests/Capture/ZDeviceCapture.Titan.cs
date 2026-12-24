using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Court;
using SquashClash.Core.Localization;
using SquashClash.Core.Players;
using SquashClash.Core.Rally;
using SquashClash.Core.Shot;
using SquashClash.Core.Titan;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Players;
using SquashClash.Runtime.Rally;
using SquashClash.Runtime.Titan;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
namespace SquashClash.Capture
{
    // My Titan (spec 2026-12-22-my-titan): its sheet in use and not, the creator's four tabs and its first opening, the picker with its
    // new button and the Titan on court, at 375x667 and 402x874 in both languages. Not a regression test:
    // scripts/capture.sh my-titan Logs/captures SquashClash.Capture.ZDeviceCapture.TitanScreens (never versioned).
    public sealed partial class ZDeviceCapture
    {
        private static TitanSave CapturedTitan(bool active)
        {
            var save = new TitanSave
            {
                Name = "Nico", Active = active, Xp = 304, CoinsEarned = 120, Matches = 7, Wins = 4, Drills = 2,
                Look = TitanLook.Default.With(TitanSlot.Hair, "curls").With(TitanSlot.Shirt, "violet").With(TitanSlot.Shorts, "wine")
            };
            var points = new[] { 110, 70, 140, 190, 60, 40, 230, 25 };
            for (int i = 0; i < points.Length; i++) save.AddPoints(TitanSave.Attributes[i], points[i]);
            return save;
        }

        [UnityTest]
        public IEnumerator TitanScreens()
        {
            string baseDir = Environment.GetEnvironmentVariable("SQUASH_CAPTURE_DIR") ?? Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Logs", "captures");
            directory = Path.Combine(baseDir, Environment.GetEnvironmentVariable("SQUASH_CAPTURE_SET") ?? "my-titan");
            Directory.CreateDirectory(directory);
            var intKeys = new[] { FirstRunFlow.TutorialSeenKey, FirstRunFlow.RivalMatchesKey, FirstRunFlow.ReceivingPracticeSeenKey,
                LanguageSettings.Key, "sc.firstRun.guidedRally" }.Concat(FirstMatchHints.AllKeys()).ToArray();
            var previous = Array.ConvertAll(intKeys, key => PlayerPrefs.HasKey(key) ? (int?)PlayerPrefs.GetInt(key) : null);
            var textKeys = new[] { PlayerSelection.PublicPreferenceKey, CourtChoice.Key, TitanProfile.Key, TitanProfile.BrokenKey };
            var previousText = Array.ConvertAll(textKeys, key => PlayerPrefs.HasKey(key) ? PlayerPrefs.GetString(key) : null);
            var oldLanguage = Loc.Current;
            try
            {
                foreach (var each in new[] { new Phone("375x667", 750, 1334, 0, 0, 1, false), new Phone("402x874", 1206, 2622, 186, 102, 2, true) })
                    foreach (var language in new[] { Language.Spanish, Language.English })
                    {
                        phone = each;
                        phone.Name = each.Name + (language == Language.English ? "-en" : "-es");
                        index = 0;
                        PlayerPrefs.SetInt(FirstRunFlow.TutorialSeenKey, 1);
                        PlayerPrefs.SetInt("sc.firstRun.guidedRally", 2);
                        PlayerPrefs.SetString(PlayerSelection.PublicPreferenceKey, PlayerCatalog.ReferenceId);
                        PlayerPrefs.DeleteKey(TitanProfile.Key);
                        CourtChoice.Set(CourtThemeId.Cobre);
                        yield return Boot();
                        Click("menu-settings");
                        Click(language == Language.English ? "settings-language-english" : "settings-language-spanish");
                        yield return Frames(30);
                        Click("settings-back");
                        yield return Frames(2);

                        Click("menu-player");
                        yield return Frames(30);
                        yield return Shoot("picker");
                        Click("picker-titan");
                        yield return Frames(30);
                        yield return Shoot("creator-new");
                        Click("titan-editor-cancel");
                        yield return Frames(5);

                        PlayerPrefs.SetString(TitanProfile.Key, CapturedTitan(false).Serialize());
                        Click("picker-titan");
                        yield return Frames(30);
                        yield return Shoot("sheet-not-in-use");
                        Click("titan-use");
                        yield return Frames(30);
                        yield return Shoot("sheet");
                        Click("titan-edit");
                        yield return Frames(30);
                        foreach (var tab in new[] { "body", "hair", "kit", "style" })
                        {
                            Click("titan-tab-" + tab);
                            yield return Frames(10);
                            yield return Shoot("editor-" + tab);
                        }
                        Click("titan-editor-cancel");
                        yield return Frames(5);
                        Click("titan-back");
                        yield return Frames(5);
                        Click("menu-play");
                        yield return Frames(90);
                        Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.None));
                        yield return Shoot("match");
                        yield return Shutdown();
                    }
                foreach (string file in written) Assert.That(new FileInfo(file).Length, Is.GreaterThan(2000), file);
            }
            finally
            {
                FirstRunFlow.ResetOpenAtBoot();
                SafeAreaLayout.StopSimulating();
                Loc.Current = oldLanguage;
                for (int i = 0; i < intKeys.Length; i++)
                {
                    if (previous[i].HasValue) PlayerPrefs.SetInt(intKeys[i], previous[i].Value);
                    else PlayerPrefs.DeleteKey(intKeys[i]);
                }
                for (int i = 0; i < textKeys.Length; i++)
                {
                    if (previousText[i] == null) PlayerPrefs.DeleteKey(textKeys[i]);
                    else PlayerPrefs.SetString(textKeys[i], previousText[i]);
                }
                PlayerPrefs.Save();
            }
        }

        // The start menu with its own way into My Titan, before and after creating one, on the smallest phone and the 16 Pro.
        // scripts/capture.sh my-titan-menu Logs/captures SquashClash.Capture.ZDeviceCapture.TitanMenuScreens
        [UnityTest]
        public IEnumerator TitanMenuScreens()
        {
            PersonaDirectory();
            written.Clear();
            var restore = PersonaPreferences();
            string stored = PlayerPrefs.HasKey(TitanProfile.Key) ? PlayerPrefs.GetString(TitanProfile.Key) : null;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += SelectCareerLanguage;
            try
            {
                foreach (var each in new[] { new Phone("375x667", 750, 1334, 0, 0, 1, false), new Phone("402x874", 1206, 2622, 186, 102, 1, true) })
                    foreach (var language in new[] { Language.Spanish, Language.English })
                    {
                        careerLanguage = language;
                        phone = each;
                        phone.Name = each.Name + (language == Language.English ? "-en" : "-es");
                        index = 0;
                        PlayerPrefs.DeleteKey(TitanProfile.Key);
                        yield return Boot();
                        yield return Frames(10);
                        yield return Shoot("menu-without");
                        Click("menu-titan");
                        yield return Frames(30);
                        yield return Shoot("creator");
                        PlayerPrefs.SetString(TitanProfile.Key, CapturedTitan(true).Serialize());
                        Click("titan-editor-cancel");
                        yield return Frames(30);
                        Click("titan-back");
                        yield return Frames(10);
                        yield return Shoot("menu-with");
                        Click("menu-titan");
                        yield return Frames(30);
                        yield return Shoot("sheet");
                        yield return Shutdown();
                    }
            }
            finally
            {
                UnityEngine.SceneManagement.SceneManager.sceneLoaded -= SelectCareerLanguage;
                if (stored == null) PlayerPrefs.DeleteKey(TitanProfile.Key); else PlayerPrefs.SetString(TitanProfile.Key, stored);
                restore();
            }
        }

        // The wardrobe (spec 2026-12-22-my-titan-vestuario): the sheet with its three buttons, each tab, a piece tried on with and without
        // the coins for it, each eyewear up close and a figure wearing everything bought.
        // scripts/capture.sh my-titan-i2 Logs/captures SquashClash.Capture.ZDeviceCapture.TitanWardrobeScreens
        [UnityTest]
        public IEnumerator TitanWardrobeScreens()
        {
            string baseDir = Environment.GetEnvironmentVariable("SQUASH_CAPTURE_DIR") ?? Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Logs", "captures");
            directory = Path.Combine(baseDir, Environment.GetEnvironmentVariable("SQUASH_CAPTURE_SET") ?? "my-titan-i2");
            Directory.CreateDirectory(directory);
            var intKeys = new[] { FirstRunFlow.TutorialSeenKey, LanguageSettings.Key, "sc.firstRun.guidedRally" }.Concat(FirstMatchHints.AllKeys()).ToArray();
            var previous = Array.ConvertAll(intKeys, key => PlayerPrefs.HasKey(key) ? (int?)PlayerPrefs.GetInt(key) : null);
            var textKeys = new[] { PlayerSelection.PublicPreferenceKey, TitanProfile.Key, TitanProfile.BrokenKey };
            var previousText = Array.ConvertAll(textKeys, key => PlayerPrefs.HasKey(key) ? PlayerPrefs.GetString(key) : null);
            var oldLanguage = Loc.Current;
            try
            {
                foreach (var each in new[] { new Phone("375x667", 750, 1334, 0, 0, 1, false), new Phone("402x874", 1206, 2622, 186, 102, 2, true) })
                    foreach (var language in new[] { Language.Spanish, Language.English })
                    {
                        phone = each;
                        phone.Name = each.Name + (language == Language.English ? "-en" : "-es");
                        index = 0;
                        PlayerPrefs.SetInt(FirstRunFlow.TutorialSeenKey, 1);
                        PlayerPrefs.SetInt("sc.firstRun.guidedRally", 2);
                        PlayerPrefs.SetString(PlayerSelection.PublicPreferenceKey, PlayerCatalog.ReferenceId);
                        var titan = CapturedTitan(true);
                        titan.CoinsEarned = 165;
                        PlayerPrefs.SetString(TitanProfile.Key, titan.Serialize());
                        yield return Boot();
                        Click("menu-settings");
                        Click(language == Language.English ? "settings-language-english" : "settings-language-spanish");
                        yield return Frames(30);
                        Click("settings-back");
                        yield return Frames(2);
                        Click("menu-player");
                        yield return Frames(30);
                        yield return Shoot("sheet-three-buttons");
                        Click("titan-wardrobe");
                        yield return Frames(30);
                        yield return Shoot("wear");
                        Click("titan-item-shirt-rust");
                        yield return Frames(10);
                        yield return Shoot("wear-tried-enough");
                        Click("titan-item-shirt-black");
                        Click("titan-wtab-racket");
                        yield return Frames(10);
                        yield return Shoot("racket");
                        Click("titan-item-racket-violet");
                        yield return Frames(10);
                        yield return Shoot("racket-tried-short");
                        Click("titan-wtab-shoes");
                        yield return Frames(10);
                        yield return Shoot("shoes");
                        Click("titan-wtab-extras");
                        yield return Frames(10);
                        yield return Shoot("extras");
                        foreach (var id in new[] { "clear", "smoke", "amber" })
                        {
                            Click("titan-item-eyewear-" + id);
                            yield return Frames(5);
                            CloseUp();
                            yield return Frames(5);
                            yield return Shoot("eyewear-" + id + "-close");
                            // A new studio frames the whole figure again.
                            Click("titan-wardrobe-back");
                            Click("titan-wardrobe");
                            Click("titan-wtab-extras");
                            yield return Frames(5);
                        }

                        var rich = TitanProfile.Load();
                        rich.CoinsEarned = 2000;
                        foreach (var (slot, id) in new[] { (TitanSlot.Shirt, "burgundy"), (TitanSlot.Shorts, "ochre"), (TitanSlot.Racket, "lime"),
                                     (TitanSlot.Shoes, "yellow"), (TitanSlot.Bands, "chalk"), (TitanSlot.Eyewear, "amber") })
                            Assert.That(TitanShop.Buy(rich, slot, id), Is.EqualTo(TitanPurchase.Bought), id);
                        PlayerPrefs.SetString(TitanProfile.Key, rich.Serialize());
                        Click("titan-wardrobe-back");
                        yield return Frames(20);
                        yield return Shoot("sheet-all-bought");
                        Click("titan-wardrobe");
                        Click("titan-wtab-extras");
                        yield return Frames(20);
                        yield return Shoot("extras-all-bought");
                        yield return Shutdown();
                    }
                foreach (string file in written) Assert.That(new FileInfo(file).Length, Is.GreaterThan(2000), file);
            }
            finally
            {
                FirstRunFlow.ResetOpenAtBoot();
                SafeAreaLayout.StopSimulating();
                Loc.Current = oldLanguage;
                for (int i = 0; i < intKeys.Length; i++)
                {
                    if (previous[i].HasValue) PlayerPrefs.SetInt(intKeys[i], previous[i].Value);
                    else PlayerPrefs.DeleteKey(intKeys[i]);
                }
                for (int i = 0; i < textKeys.Length; i++)
                {
                    if (previousText[i] == null) PlayerPrefs.DeleteKey(textKeys[i]);
                    else PlayerPrefs.SetString(textKeys[i], previousText[i]);
                }
                PlayerPrefs.Save();
            }
        }

        // The studio's lens brought to the head.
        private void CloseUp()
        {
            var studio = app.transform.Find("Player studio");
            var lens = studio.GetComponentInChildren<UnityEngine.Camera>();
            var head = studio.Find("Portrait/Head").GetComponent<Renderer>().bounds.center;
            lens.transform.localPosition = new Vector3(0, head.y - studio.position.y, -4f);
            lens.transform.localRotation = Quaternion.identity;
            lens.orthographicSize = .36f;
        }

        // What a match and a drill pay: the intro with the Titan, a normal result, the fullest one (stage won, records, the boss
        // note, the sides row, a long name and a new level) and the drill's end card.
        // scripts/capture.sh my-titan Logs/captures SquashClash.Capture.ZDeviceCapture.TitanResults
        [UnityTest]
        public IEnumerator TitanResults()
        {
            string baseDir = Environment.GetEnvironmentVariable("SQUASH_CAPTURE_DIR") ?? Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Logs", "captures");
            directory = Path.Combine(baseDir, Environment.GetEnvironmentVariable("SQUASH_CAPTURE_SET") ?? "my-titan");
            Directory.CreateDirectory(directory);
            var intKeys = new[] { FirstRunFlow.TutorialSeenKey, FirstRunFlow.RivalMatchesKey, FirstRunFlow.ReceivingPracticeSeenKey,
                FirstRunFlow.LevelKey, LanguageSettings.Key, "sc.firstRun.guidedRally" }
                .Concat(FirstMatchHints.AllKeys()).Concat(PersonalRecords.AllKeys().Where(k => k != PersonalRecords.FastestWinKey)).ToArray();
            var previous = Array.ConvertAll(intKeys, key => PlayerPrefs.HasKey(key) ? (int?)PlayerPrefs.GetInt(key) : null);
            var fastest = PlayerPrefs.HasKey(PersonalRecords.FastestWinKey) ? (float?)PlayerPrefs.GetFloat(PersonalRecords.FastestWinKey) : null;
            var textKeys = new[] { PlayerSelection.PublicPreferenceKey, CourtChoice.Key, TitanProfile.Key, TitanProfile.BrokenKey, CareerProgress.Key };
            var previousText = Array.ConvertAll(textKeys, key => PlayerPrefs.HasKey(key) ? PlayerPrefs.GetString(key) : null);
            var oldLanguage = Loc.Current;
            bool intro = MatchIntroView.On;
            try
            {
                foreach (var each in new[] { new Phone("375x667", 750, 1334, 0, 0, 1, false), new Phone("402x874", 1206, 2622, 186, 102, 2, true) })
                    foreach (var language in new[] { Language.Spanish, Language.English })
                    {
                        phone = each;
                        phone.Name = each.Name + (language == Language.English ? "-en" : "-es");
                        index = 9;
                        foreach (var key in PersonalRecords.AllKeys()) PlayerPrefs.DeleteKey(key);
                        PlayerPrefs.DeleteKey(CareerProgress.Key);
                        PlayerPrefs.SetInt(FirstRunFlow.TutorialSeenKey, 1);
                        PlayerPrefs.SetInt("sc.firstRun.guidedRally", 2);
                        PlayerPrefs.SetString(PlayerSelection.PublicPreferenceKey, PlayerCatalog.ReferenceId);
                        PlayerPrefs.SetString(TitanProfile.Key, CapturedTitan(true).Serialize());
                        CourtChoice.Set(CourtThemeId.Cobre);
                        MatchIntroView.On = false;
                        yield return Boot();
                        Click("menu-settings");
                        Click(language == Language.English ? "settings-language-english" : "settings-language-spanish");
                        yield return Frames(30);
                        Click("settings-back");
                        yield return Frames(2);

                        MatchIntroView.On = true;
                        Click("menu-play");
                        Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.MatchIntro));
                        float until = Time.realtimeSinceStartup + 2.2f;
                        while (Time.realtimeSinceStartup < until && flow.Screen == FirstRunScreen.MatchIntro) yield return null;
                        yield return Shoot("intro");
                        MatchIntroView.On = false;
                        flow.OpenMenu();
                        yield return Frames(5);

                        Click("menu-play");
                        yield return Frames(30);
                        for (int i = 0; i < 5; i++) rally.Match.PointWon(PlayerId.Rival);
                        for (int i = 0; i < 7; i++) rally.Match.PointWon(PlayerId.Human);
                        yield return CardUp();
                        yield return Shoot("result");
                        flow.OpenMenu();
                        yield return Frames(5);

                        var ladder = new CareerLadder();
                        for (int i = 0; i < 7; i++) ladder.Record(i, true);
                        CareerProgress.Save(ladder);
                        var titan = CapturedTitan(true);
                        titan.Name = new string('W', TitanName.MaxLength);
                        // 10 XP short of level 3.
                        titan.Xp = 230;
                        PlayerPrefs.SetString(TitanProfile.Key, titan.Serialize());
                        Click("menu-career");
                        yield return Frames(5);
                        Click("career-stage-8");
                        yield return Frames(5);
                        using (var tap = ClickEvent.GetPooled())
                        {
                            var poster = root.Q("career-presentation");
                            tap.target = poster;
                            poster.SendEvent(tap);
                        }
                        yield return Frames(5);
                        Assert.That(flow.CareerStagePlaying, Is.EqualTo(7));
                        // A point or two of real play, so there is a best point to replay.
                        for (int i = 0; i < 6000 && rally.PointsPlayed < 2; i++) yield return Frames(1);
                        foreach (var side in new[] { StrokeSide.Drive, StrokeSide.Drive, StrokeSide.Backhand })
                        {
                            rally.SidePoints.OnCandidate(side, true);
                            rally.SidePoints.EndPoint(PlayerId.Human);
                        }
                        while (!rally.Match.Finished) rally.Match.PointWon(PlayerId.Human);
                        yield return CardUp();
                        var record = root.Q<Label>("match-result-record");
                        var note = new Label(Loc.Format("persona.result.unread", 12)) { name = "match-result-persona" };
                        note.AddToClassList("sc-result-record");
                        record.parent.Insert(record.parent.IndexOf(record) + 1, note);
                        yield return Frames(20);
                        yield return Shoot("result-fullest");
                        flow.OpenMenu();
                        yield return Frames(5);

                        PlayerPrefs.SetString(TitanProfile.Key, titan.Serialize());
                        app.Tuning.Set("practice.launch", 2);
                        app.LaunchCurrent();
                        Click("menu-drill");
                        Click("drills-item-drive");
                        Click("drills-start");
                        yield return Frames(30);
                        yield return Shoot("drill");
                        for (int i = 0; i < 20000 && flow.Screen != FirstRunScreen.DrillEnd; i++)
                        {
                            Step(8);
                            if (!app.Host.IsRunning) app.Practice.Tick(app.Tuning.Applied.Get("practice.repeatSeconds") + .1);
                            yield return null;
                        }
                        Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.DrillEnd));
                        yield return Frames(20);
                        yield return Shoot("drill-end");
                        yield return Shutdown();
                    }
                foreach (string file in written) Assert.That(new FileInfo(file).Length, Is.GreaterThan(2000), file);
            }
            finally
            {
                MatchIntroView.On = intro;
                FirstRunFlow.ResetOpenAtBoot();
                SafeAreaLayout.StopSimulating();
                Loc.Current = oldLanguage;
                for (int i = 0; i < intKeys.Length; i++)
                {
                    if (previous[i].HasValue) PlayerPrefs.SetInt(intKeys[i], previous[i].Value);
                    else PlayerPrefs.DeleteKey(intKeys[i]);
                }
                if (fastest.HasValue) PlayerPrefs.SetFloat(PersonalRecords.FastestWinKey, fastest.Value);
                else PlayerPrefs.DeleteKey(PersonalRecords.FastestWinKey);
                for (int i = 0; i < textKeys.Length; i++)
                {
                    if (previousText[i] == null) PlayerPrefs.DeleteKey(textKeys[i]);
                    else PlayerPrefs.SetString(textKeys[i], previousText[i]);
                }
                PlayerPrefs.Save();
            }
        }

        // The match ends and its card, the replay pill included, is up.
        private IEnumerator CardUp()
        {
            for (int i = 0; i < 6000 && rally.Phase != RallyPhase.MatchOver; i++) Step(1);
            Assert.That(rally.Phase, Is.EqualTo(RallyPhase.MatchOver), "the match ends");
            yield return null;
            hud.Tick(RallyHud.ResultInSeconds);
            float until = Time.realtimeSinceStartup + 4f;
            while (Time.realtimeSinceStartup < until) { Step(2); yield return null; }
        }
    }
}

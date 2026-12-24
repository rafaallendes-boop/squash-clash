using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Localization;
using SquashClash.Core.Players;
using SquashClash.Core.Titan;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Players;
using SquashClash.Runtime.Titan;
using SquashClash.Runtime.Visual;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace SquashClash.Runtime.Tests
{
    // My Titan (spec 2026-12-22-my-titan, criteria 4, 5, 9 and 11): the stored Titan and where it is worn.
    public sealed class ZTitanDressTests : ZDeviceFixture
    {
        private const string Newer = "{\"version\":3,\"name\":\"Nico\",\"active\":true}";
        private static readonly string[] Parts = { "Head", "Torso", "ThighL", "ShinL", "ShoeL", "UpperArmL", "ForearmL" };
        private static readonly string[] TextKeys =
            { PlayerSelection.PublicPreferenceKey, PlayerSelection.PreferenceKey };
        private readonly Dictionary<string, string> saved = new Dictionary<string, string>();
        private int? lab;
        private Language language;
        private bool introWasOn, booted;
        private GameObject scratch;

        [SetUp]
        public void Keep()
        {
            ZCareerPrefs.SaveAndClear();
            saved.Clear();
            foreach (string key in TextKeys) saved[key] = PlayerPrefs.HasKey(key) ? PlayerPrefs.GetString(key) : null;
            lab = PlayerPrefs.HasKey(MatchPlayerMobility.EnabledKey)
                ? PlayerPrefs.GetInt(MatchPlayerMobility.EnabledKey) : (int?)null;
            language = Loc.Current;
            introWasOn = MatchIntroView.On;
            MatchIntroView.On = false;
            booted = false;
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            MatchIntroView.On = introWasOn;
            Loc.Current = language;
            if (scratch != null) Object.Destroy(scratch);
            if (booted) yield return Shutdown();
            Restore();
        }

        [OneTimeTearDown]
        public void Restore()
        {
            ZCareerPrefs.Restore();
            foreach (var entry in saved)
                if (entry.Value != null) PlayerPrefs.SetString(entry.Key, entry.Value); else PlayerPrefs.DeleteKey(entry.Key);
            if (saved.Count > 0)
            {
                if (lab.HasValue) PlayerPrefs.SetInt(MatchPlayerMobility.EnabledKey, lab.Value);
                else PlayerPrefs.DeleteKey(MatchPlayerMobility.EnabledKey);
            }
            saved.Clear();
            PlayerPrefs.Save();
        }

        private static TitanLook Dressed() => TitanLook.Default
            .With(TitanSlot.Skin, "deep").With(TitanSlot.Build, "strong").With(TitanSlot.Hair, "curls")
            .With(TitanSlot.HairColor, "blond").With(TitanSlot.Beard, "yes").With(TitanSlot.Cut, "runner")
            .With(TitanSlot.Shirt, "pink").With(TitanSlot.Shorts, "plum");

        private static Color32 Pink => new Color32(0xd9, 0x3a, 0x7c, 255);

        // Written straight to the key, so a match test does not depend on the code that saves.
        private static TitanSave Store(string name = "Nico", bool active = true)
        {
            var save = new TitanSave { Name = name, Active = active, Look = Dressed(), Xp = 130 };
            PlayerPrefs.SetString(TitanProfile.Key, save.Serialize());
            return save;
        }

        private static string Stored => PlayerPrefs.GetString(TitanProfile.Key, "");

        private IEnumerator Begin(int screen = 2, bool devTools = false)
        {
            booted = true;
            yield return Boot(Phones[screen], true, 2);
            app.DevTools = devTools;
            PlayerPrefs.SetInt(FirstRunFlow.TutorialSeenKey, 1);
            Refresh();
            yield return null;
        }

        private static string Drawing(CharacterView figure) => string.Join("|", Parts.Select(part =>
        {
            var mesh = figure.transform.Find(part).GetComponent<MeshFilter>().sharedMesh;
            var points = string.Join(";", mesh.vertices.Select(v => v.ToString("F4")));
            var colours = string.Join(";", mesh.colors32.Select(c => c.r + "," + c.g + "," + c.b));
            return (points + "/" + colours).GetHashCode().ToString();
        }));

        private CharacterView Reference(string profile, bool away = false, TitanLook titan = null)
        {
            // Made on demand: the scene load in Boot would destroy one made earlier.
            if (scratch == null) scratch = new GameObject("Titan reference figures");
            var figure = new GameObject("Reference").AddComponent<CharacterView>();
            figure.transform.SetParent(scratch.transform, false);
            if (titan != null) figure.InitializePortrait(profile, titan); else figure.InitializePortrait(profile, away);
            return figure;
        }

        private CharacterView Human => app.Players.Human.GetComponentInChildren<CharacterView>(true);
        private CharacterView Rival => app.Players.Rival.GetComponentInChildren<CharacterView>(true);
        private Color MenuSymbol => Find("menu-player").Q(className: "sc-menu-face").style.backgroundColor.value;
        private Color Chip => root.Q(className: "sc-chip--human").style.backgroundColor.value;

        private void StartMatch()
        {
            Click("menu-play");
            Refresh();
            Assert.That(rally.Match, Is.Not.Null, "a match");
        }

        // The first pick: no style confirmed yet, so Jugar asks with the classic picker.
        private void ConfirmClassicOnTheWayToAMatch()
        {
            PlayerPrefs.DeleteKey(PlayerSelection.PublicPreferenceKey);
            Click("menu-play");
            Refresh();
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Player));
            Click("picker-confirm");
            Refresh();
            Assert.That(rally.Match, Is.Not.Null, "a match");
        }

        // ---- The stored Titan ----

        [Test]
        public void WithoutASave_NothingIsInUse_AndNothingIsWritten()
        {
            Assert.That(TitanProfile.State, Is.EqualTo(TitanSaveState.None));
            Assert.That(TitanProfile.Load(), Is.Null);
            Assert.That(TitanProfile.InUse, Is.Null);
            Assert.That(TitanProfile.CanWrite, Is.True);
            TitanProfile.SetActive(true);
            TitanProfile.SetActive(false);
            Assert.That(PlayerPrefs.HasKey(TitanProfile.Key), Is.False);
            foreach (var player in MatchPlayerMobility.Catalog.Players)
                Assert.That(TitanProfile.Shirt(player.Id), Is.EqualTo(PlayerPicker.Shirt(player.Id)), player.Id);
        }

        [Test]
        public void Create_SavesItInUse_WithTheWelcomeXp_Once()
        {
            ZCareerPrefs.Seed(3);
            PlayerPrefs.SetInt(PersonalRecords.WinsKeyPrefix + "easy", 3);
            PlayerPrefs.SetInt(PersonalRecords.WinsKeyPrefix + "hard", 1);

            var made = TitanProfile.Create("  Nico  ", Dressed());

            Assert.That(made, Is.Not.Null);
            var back = TitanProfile.Load();
            Assert.That(back, Is.Not.Null);
            Assert.That(back.Name, Is.EqualTo("Nico"));
            Assert.That(back.Active, Is.True);
            Assert.That(back.Look[TitanSlot.Shirt], Is.EqualTo("pink"));
            Assert.That(back.Xp, Is.EqualTo(100), "3 stages and 4 wins");
            Assert.That(back.CoinsEarned, Is.Zero);
            Assert.That(TitanProfile.State, Is.EqualTo(TitanSaveState.Ready));
            Assert.That(TitanProfile.Shirt(PlayerCatalog.ReferenceId), Is.EqualTo((Color)Pink));

            string text = Stored;
            Assert.That(TitanProfile.Create("Otro", TitanLook.Default), Is.Null, "a Titan is never created over another");
            Assert.That(Stored, Is.EqualTo(text));
        }

        [Test]
        public void SetActive_TurnsItOffAndOn_WithoutLosingAnything()
        {
            Store();
            TitanProfile.SetActive(false);
            Assert.That(TitanProfile.InUse, Is.Null);
            var back = TitanProfile.Load();
            Assert.That(back, Is.Not.Null);
            Assert.That((back.Name, back.Xp, back.Active), Is.EqualTo(("Nico", 130, false)));
            Assert.That(TitanProfile.Shirt(PlayerCatalog.ReferenceId),
                Is.EqualTo(PlayerPicker.Shirt(PlayerCatalog.ReferenceId)));
            TitanProfile.SetActive(true);
            Assert.That(TitanProfile.InUse, Is.Not.Null);
        }

        [Test]
        public void InUse_IsKeptUntilTheStoredTextChanges()
        {
            Store();
            var first = TitanProfile.InUse;
            Assert.That(first, Is.Not.Null);
            Assert.That(TitanProfile.InUse, Is.SameAs(first), "not parsed again");
            Assert.That(TitanProfile.Load(), Is.Not.SameAs(first), "Load gives a copy to change");
            Store("Ana");
            Assert.That(TitanProfile.InUse?.Name, Is.EqualTo("Ana"));
        }

        [Test]
        public void UnreadableText_IsBackedUpBeforeANewSaveReplacesIt()
        {
            PlayerPrefs.SetString(TitanProfile.Key, "hola");
            Assert.That(TitanProfile.State, Is.EqualTo(TitanSaveState.Broken));
            Assert.That(TitanProfile.InUse, Is.Null);
            TitanProfile.SetActive(true);
            Assert.That(Stored, Is.EqualTo("hola"));

            Assert.That(TitanProfile.Create("Nico", Dressed()), Is.Not.Null);
            Assert.That(PlayerPrefs.GetString(TitanProfile.BrokenKey, ""), Is.EqualTo("hola"));
            Assert.That(TitanProfile.InUse?.Name, Is.EqualTo("Nico"));
        }

        [Test]
        public void ANewerSave_IsNeverWritten()
        {
            PlayerPrefs.SetString(TitanProfile.Key, Newer);
            Assert.That(TitanProfile.State, Is.EqualTo(TitanSaveState.Newer));
            Assert.That(TitanProfile.CanWrite, Is.False);
            Assert.That(TitanProfile.InUse, Is.Null);
            Assert.That(TitanProfile.Load(), Is.Null);
            Assert.That(TitanProfile.Save(new TitanSave { Name = "Ana", Active = true }), Is.False);
            Assert.That(TitanProfile.Create("Ana", Dressed()), Is.Null);
            TitanProfile.SetActive(true);
            TitanProfile.SetActive(false);
            Assert.That(Stored, Is.EqualTo(Newer));
            Assert.That(PlayerPrefs.HasKey(TitanProfile.BrokenKey), Is.False);
        }

        // ---- Where it is worn ----

        [UnityTest]
        public IEnumerator OnCourtItWearsTheTitan_TheRivalDoesNot_AndARematchKeepsIt()
        {
            Store();
            yield return Begin();
            PlayerPrefs.SetString(PlayerSelection.PublicPreferenceKey, PlayerCatalog.FinisherId);
            string titan = Drawing(Reference(PlayerCatalog.FinisherId, titan: Dressed()));
            StartMatch();
            for (int match = 0; match < 2; match++)
            {
                Assert.That(Human.ProfileId, Is.EqualTo(PlayerCatalog.FinisherId), "the pose follows the style");
                Assert.That(Drawing(Human), Is.EqualTo(titan), "match " + match);
                string opponent = Core.Rally.MatchIntroCard.RivalProfileId(rally.Style);
                Assert.That(Drawing(Rival), Is.EqualTo(Drawing(Reference(opponent, away: true))), "rival, match " + match);
                Assert.That(Chip, Is.EqualTo((Color)Pink), "chip, match " + match);
                Assert.That(rally.StartMatch(), Is.True, "rematch");
                Refresh();
            }
        }

        [UnityTest]
        public IEnumerator TheMatchReadsOnlyTheCatalogProfile(
            [Values(PlayerCatalog.ReferenceId, PlayerCatalog.RetrieverId, PlayerCatalog.FinisherId, PlayerCatalog.TacticianId)] string id)
        {
            yield return Begin();
            PlayerPrefs.SetString(PlayerSelection.PublicPreferenceKey, id);
            StartMatch();
            string profile = rally.MatchProfileId;
            var traits = rally.HumanTraits;
            flow.OpenMenu();
            Refresh();

            Store();
            StartMatch();

            Assert.That(TitanProfile.InUse, Is.Not.Null);
            Assert.That(Chip, Is.EqualTo((Color)Pink), "the Titan is in use");
            Assert.That(profile, Is.EqualTo(id));
            Assert.That(rally.MatchProfileId, Is.EqualTo(profile));
            Assert.That(rally.HumanTraits, Is.EqualTo(traits));
        }

        [UnityTest]
        public IEnumerator ConfirmingAClassicPlayer_StopsUsingTheTitan_AndTakesItsLookOff()
        {
            Store();
            yield return Begin();
            StartMatch();
            Assert.That(Drawing(Human), Is.EqualTo(Drawing(Reference(PlayerCatalog.ReferenceId, titan: Dressed()))));
            flow.OpenMenu();
            Refresh();

            ConfirmClassicOnTheWayToAMatch();

            Assert.That(TitanProfile.InUse, Is.Null);
            var back = TitanProfile.Load();
            Assert.That((back.Name, back.Xp, back.Look[TitanSlot.Shirt]), Is.EqualTo(("Nico", 130, "pink")), "nothing deleted");
            Assert.That(Drawing(Human), Is.EqualTo(Drawing(Reference(PlayerCatalog.ReferenceId))));
            Assert.That(Chip, Is.EqualTo(PlayerPicker.Shirt(PlayerCatalog.ReferenceId)));
            flow.OpenMenu();
            Refresh();
            Assert.That(MenuSymbol, Is.EqualTo(PlayerPicker.Shirt(PlayerCatalog.ReferenceId)));
        }

        [UnityTest]
        public IEnumerator TheMenuSymbol_WearsItsShirt()
        {
            Store();
            yield return Begin();
            Assert.That(MenuSymbol, Is.EqualTo((Color)Pink));
        }

        [UnityTest]
        public IEnumerator AStandaloneRally_KeepsTodaysDrawing()
        {
            Store();
            yield return Begin();
            flow.OpenMenu();
            string before = Drawing(Human);
            Assert.That(rally.StartMode(), Is.True);
            Refresh();
            Assert.That(Drawing(Human), Is.EqualTo(before));
            Assert.That(Chip, Is.EqualTo(PlayerPicker.Shirt(PlayerCatalog.ReferenceId)));
        }

        [UnityTest]
        public IEnumerator PreparaElPartido_NamesIt_AndChangingTheStyleKeepsIt()
        {
            Store();
            yield return Begin();
            MatchSetup.Show = true;
            Click("menu-play");
            Refresh();
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.MatchSetup));
            var name = Find<Label>("match-setup-player-name");
            var swatch = Find("match-setup-swatch");
            Assert.That(name.text, Is.EqualTo("Nico, " + Loc.Get("picker.all-round.name")));
            Assert.That(swatch.style.backgroundColor.value, Is.EqualTo((Color)Pink));
            Click("match-setup-next");
            Assert.That(name.text, Is.EqualTo("Nico, " + Loc.Get("picker.retriever.name")));
            Assert.That(swatch.style.backgroundColor.value, Is.EqualTo((Color)Pink));
            Click("match-setup-play");
            Refresh();
            Assert.That(PlayerPicker.SavedId, Is.EqualTo(PlayerCatalog.RetrieverId));
            Assert.That(TitanProfile.InUse, Is.Not.Null);
            Assert.That(Drawing(Human), Is.EqualTo(Drawing(Reference(PlayerCatalog.RetrieverId, titan: Dressed()))));
        }

        [UnityTest]
        public IEnumerator TheIntro_ShowsItsNameAndItsFigure()
        {
            Store();
            yield return Begin();
            MatchIntroView.On = true;
            Click("menu-play");
            Refresh();
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.MatchIntro));
            yield return null;
            for (int i = 0; i < 30; i++) flow.TickMatchIntro(1f / 60);
            Assert.That(Find<Label>("match-intro-player-name").text, Is.EqualTo("Nico"));
            Assert.That(Find<Label>("match-intro-player-detail").text, Is.EqualTo(Loc.Get("picker.all-round.name")));
            var studio = flow.IntroStudio;
            Assert.That(studio, Is.Not.Null);
            Assert.That(Drawing(studio.Player), Is.EqualTo(Drawing(Reference(PlayerCatalog.ReferenceId, titan: Dressed()))));
            string opponent = studio.Rival.ProfileId;
            Assert.That(Drawing(studio.Rival), Is.EqualTo(Drawing(Reference(opponent, away: true))));
        }

        [UnityTest]
        public IEnumerator ALongName_IsNotCut([Values(Language.Spanish, Language.English)] Language selected)
        {
            Store(new string('W', TitanName.MaxLength));
            Loc.Current = selected;
            yield return Begin(0);
            Loc.Current = selected;
            MatchSetup.Show = true;
            MatchIntroView.On = true;
            Click("menu-play");
            Refresh();
            yield return null;
            yield return null;
            yield return null;
            var row = Find<Label>("match-setup-player-name");
            Assert.That(row.text, Does.StartWith("WWWWWWWWWWWW, "));
            float word = row.MeasureTextSize("WWWWWWWWWWWW,", 0, VisualElement.MeasureMode.Undefined,
                0, VisualElement.MeasureMode.Undefined).x;
            Assert.That(word, Is.LessThanOrEqualTo(row.contentRect.width + 1.5f), "the name is not broken in two");
            AssertFits("match-setup-layer", selected.ToString());

            Click("match-setup-play");
            Refresh();
            yield return null;
            for (int i = 0; i < 40; i++)
            {
                flow.TickMatchIntro(1f / 60);
                yield return null;
            }
            var label = Find<Label>("match-intro-player-name");
            Assert.That(label.text, Is.EqualTo("WWWWWWWWWWWW"));
            float wide = label.MeasureTextSize(label.text, 0, VisualElement.MeasureMode.Undefined,
                0, VisualElement.MeasureMode.Undefined).x;
            Assert.That(wide, Is.LessThanOrEqualTo(label.contentRect.width + 1.5f), "the name fits its half");
            var half = Find("match-intro-player").worldBound;
            Assert.That(label.worldBound.xMax, Is.LessThanOrEqualTo(half.xMax + .5f));
        }

        [UnityTest]
        public IEnumerator UnderTheDevTools_TheLabProfileShows()
        {
            Store();
            PlayerPrefs.SetString(PlayerSelection.PreferenceKey, PlayerCatalog.TacticianId);
            PlayerPrefs.SetInt(MatchPlayerMobility.EnabledKey, 1);
            yield return Begin(devTools: true);
            Assert.That(MenuSymbol, Is.EqualTo(PlayerPicker.Shirt(PlayerCatalog.ReferenceId)));
            MatchSetup.Show = true;
            Click("menu-play");
            Refresh();
            Assert.That(Find<Label>("match-setup-player-name").text, Is.EqualTo(Loc.Get("picker.all-round.name")));
            Click("match-setup-skip");
            Refresh();
            Assert.That(rally.MatchProfileId, Is.EqualTo(PlayerCatalog.TacticianId));
            Assert.That(Drawing(Human), Is.EqualTo(Drawing(Reference(PlayerCatalog.TacticianId))));
            Assert.That(Chip, Is.EqualTo(PlayerPicker.Shirt(PlayerCatalog.TacticianId)));
            Assert.That(TitanProfile.InUse, Is.Not.Null, "the lab changes nothing stored");
        }

        [UnityTest]
        public IEnumerator ANewerOrUnreadableSave_PlaysAsTheClassic_AndStaysAsItWas(
            [Values(Newer, "hola")] string text)
        {
            PlayerPrefs.SetString(TitanProfile.Key, text);
            yield return Begin();
            Assert.That(MenuSymbol, Is.EqualTo(PlayerPicker.Shirt(PlayerCatalog.ReferenceId)));
            ConfirmClassicOnTheWayToAMatch();
            Assert.That(Drawing(Human), Is.EqualTo(Drawing(Reference(PlayerCatalog.ReferenceId))));
            Assert.That(Stored, Is.EqualTo(text));
            Assert.That(PlayerPrefs.HasKey(TitanProfile.BrokenKey), Is.False);
        }
    }
}

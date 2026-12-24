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
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace SquashClash.Runtime.Tests
{
    // My Titan (spec 2026-12-22-my-titan, sections 4 and 7; criteria 2, 3, 10 and 11): the sheet, the creator and the way in and out.
    public sealed class ZTitanScreenTests : ZDeviceFixture
    {
        private const string Newer = "{\"version\":3,\"name\":\"Nico\",\"active\":true}";
        private static readonly string[] TextKeys = { PlayerSelection.PublicPreferenceKey, PlayerSelection.PreferenceKey };
        private static readonly string[] Parts = { "Head", "Torso", "ThighL", "ShinL", "ShoeL", "UpperArmL", "ForearmL" };
        private static readonly string[] Tabs = { "body", "hair", "kit", "style" };
        private static readonly (string tab, TitanSlot slot, string id)[] Slots =
        {
            ("body", TitanSlot.Skin, "skin"), ("body", TitanSlot.Build, "build"),
            ("hair", TitanSlot.Hair, "hair"), ("hair", TitanSlot.HairColor, "hairColor"), ("hair", TitanSlot.Beard, "beard"),
            ("kit", TitanSlot.Cut, "cut"), ("kit", TitanSlot.Shirt, "shirt"), ("kit", TitanSlot.Shorts, "shorts")
        };
        private readonly Dictionary<string, string> saved = new Dictionary<string, string>();
        private int? lab, storedLanguage;
        private Language previous, language;
        private bool booted;

        [SetUp]
        public void Keep()
        {
            ZCareerPrefs.SaveAndClear();
            saved.Clear();
            foreach (string key in TextKeys) saved[key] = PlayerPrefs.HasKey(key) ? PlayerPrefs.GetString(key) : null;
            lab = PlayerPrefs.HasKey(MatchPlayerMobility.EnabledKey) ? PlayerPrefs.GetInt(MatchPlayerMobility.EnabledKey) : (int?)null;
            storedLanguage = PlayerPrefs.HasKey(LanguageSettings.Key) ? PlayerPrefs.GetInt(LanguageSettings.Key) : (int?)null;
            previous = Loc.Current;
            booted = false;
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            SceneManager.sceneLoaded -= UseLanguage;
            // The caret test boots nothing: a shutdown would undo the last boot twice.
            if (booted) yield return Shutdown();
            Loc.Current = previous;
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
                if (storedLanguage.HasValue) PlayerPrefs.SetInt(LanguageSettings.Key, storedLanguage.Value);
                else PlayerPrefs.DeleteKey(LanguageSettings.Key);
            }
            saved.Clear();
            PlayerPrefs.Save();
        }

        private void UseLanguage(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == "Main") Loc.Current = language;
        }

        private IEnumerator Begin(PhoneScreen screen, Language selected = Language.Spanish, bool devTools = false)
        {
            language = selected;
            SceneManager.sceneLoaded += UseLanguage;
            booted = true;
            yield return Boot(screen, true, 2);
            SceneManager.sceneLoaded -= UseLanguage;
            app.DevTools = devTools;
            PlayerPrefs.SetInt(FirstRunFlow.TutorialSeenKey, 1);
            yield return Settle();
        }

        private IEnumerator Settle()
        {
            Refresh();
            var toggle = root.Q("dev-toggle");
            if (toggle != null) toggle.style.display = DisplayStyle.None;
            yield return null;
            yield return null;
            Refresh();
            yield return null;
        }

        private IEnumerator Tap(string name)
        {
            Click(name);
            yield return Settle();
        }

        private static TitanSave Store(string name = "Nico", bool active = true, int xp = 304, int coins = 120)
        {
            var save = new TitanSave
            {
                Name = name, Active = active, Xp = xp, CoinsEarned = coins + 30, CoinsSpent = 30, Matches = 7, Wins = 3, Drills = 2,
                Look = TitanLook.Default.With(TitanSlot.Hair, "curls").With(TitanSlot.Shirt, "violet")
            };
            save.AddPoints(PlayerAttribute.Speed, 200);
            save.AddPoints(PlayerAttribute.Backhand, 900);
            PlayerPrefs.SetString(TitanProfile.Key, save.Serialize());
            return save;
        }

        private static string Stored => PlayerPrefs.GetString(TitanProfile.Key, "");
        private static string Style => PlayerPrefs.GetString(PlayerSelection.PublicPreferenceKey, "");
        private Transform Studio => app.transform.Find("Player studio");
        private CharacterView Athlete => app.transform.Find("Player studio/Portrait").GetComponent<CharacterView>();
        private int Studios => app.transform.Cast<Transform>().Count(t => t.name == "Player studio");

        private string Drawing() => string.Join("|", Parts.Select(part =>
        {
            var mesh = Athlete.transform.Find(part).GetComponent<MeshFilter>().sharedMesh;
            var points = string.Join(";", mesh.vertices.Select(v => v.ToString("F4")));
            var colours = string.Join(";", mesh.colors32.Select(c => c.r + "," + c.g + "," + c.b));
            return (points + "/" + colours).GetHashCode().ToString();
        })) + Athlete.ProfileId;

        private string Text(string name) => Find<TextElement>(name).text;
        private bool OnScreen(string name) => Shown(root.Q(name));

        // Every shown button under the layer takes a 44 pt square around its centre (the SE draws 2 pixels per point).
        private void AssertFingerSized(string layer, string context)
        {
            const int need = 88;
            float s = phone.Height / root.worldBound.height;
            var missing = new List<string>();
            foreach (var button in Find(layer).Query<Button>().ToList().Where(Shown))
            {
                var centre = button.worldBound.center - root.worldBound.min;
                int i = Mathf.FloorToInt(centre.x * s), j = Mathf.FloorToInt(centre.y * s), missed = 0;
                for (int a = 0; a < 5; a++)
                    for (int b = 0; b < 5; b++)
                    {
                        float x = i - need / 2 + a * (need - 1) / 4f, y = j - need / 2 + b * (need - 1) / 4f;
                        var at = root.worldBound.min + new Vector2(Mathf.Floor(x) + .5f, Mathf.Floor(y) + .5f) / s;
                        var picked = root.panel.Pick(at);
                        while (picked != null && picked != button) picked = picked.parent;
                        if (picked == null) missed++;
                    }
                if (missed > 0) missing.Add(button.name + " " + missed + "/25");
            }
            Assert.That(missing, Is.Empty, context + ": under 44 pt");
        }

        private void AssertScreen(string layer, string context)
        {
            AssertFits(layer, context);
            if (phone.Name == Phones[0].Name) AssertFingerSized(layer, context);
        }

        // The feet as the portrait's own camera sees them, on the screen.
        private float FeetY(VisualElement image)
        {
            var lens = Studio.GetComponentInChildren<UnityEngine.Camera>();
            float up = lens.WorldToViewportPoint(Athlete.transform.position).y;
            return image.worldBound.yMax - up * image.worldBound.height;
        }

        [UnityTest]
        public IEnumerator TheSheetAndTheEditorFit(
            [ValueSource(nameof(Phones))] PhoneScreen device, [Values(Language.Spanish, Language.English)] Language selected)
        {
            yield return Begin(device, selected);
            Store();
            string context = device + " " + selected;

            yield return Tap("menu-player");
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Titan));
            AssertScreen("titan-layer", context + " sheet");
            Assert.That(app.Clock.Paused, Is.True);
            Assert.That(Text("titan-back"), Is.EqualTo(Loc.Get("common.back", selected)));
            Assert.That(Text("titan-name"), Is.EqualTo("Nico"));
            Assert.That(Text("titan-level"), Is.EqualTo(string.Format(Loc.Get("titan.level", selected), 3)));
            Assert.That(Text("titan-xp"), Is.EqualTo(string.Format(Loc.Get("titan.xp", selected), 64, 180)));
            Assert.That(Text("titan-style"), Is.EqualTo(Loc.Get("picker.all-round.name", selected)));
            Assert.That(Text("titan-coins"), Is.EqualTo(string.Format(Loc.Get("titan.coins.other", selected), 120)));
            Assert.That(Text("titan-note"), Is.EqualTo(Loc.Get("titan.note", selected)));
            Assert.That(Text("titan-edit"), Is.EqualTo(Loc.Get("titan.edit", selected)));
            Assert.That(Text("titan-classics"), Is.EqualTo(Loc.Get("titan.classics", selected)));
            Assert.That(OnScreen("titan-use"), Is.False, "in use already");
            var save = TitanProfile.Load();
            foreach (var axis in TitanSave.Attributes)
            {
                string row = "titan-attr-" + axis;
                Assert.That(Text(row + "-name"), Is.EqualTo(Loc.Get("trait." + axis.ToString().ToLowerInvariant(), selected)));
                Assert.That(Text(row + "-value"), Is.EqualTo(save.Rating(axis).ToString()));
                var track = Find(row + "-bar");
                Assert.That(track[0].worldBound.width, Is.EqualTo(track.worldBound.width * save.Rating(axis) / 99f).Within(2f), row);
            }
            var tin = Find("titan-tin");
            Assert.That(tin.worldBound.width, Is.EqualTo(Find("titan-layer").worldBound.width).Within(.5f), "edge to edge");
            Assert.That(Find("titan-tin-fill").worldBound.width, Is.EqualTo(tin.contentRect.width * 64 / 180f).Within(2f));
            var portrait = Find<Image>("titan-portrait");
            Assert.That(((RenderTexture)portrait.image).IsCreated(), Is.True);
            Assert.That(FeetY(portrait), Is.EqualTo(tin.worldBound.yMin).Within(2f), "standing on the tin");
            Assert.That(portrait.worldBound.height, Is.GreaterThanOrEqualTo(220f), "portrait too small");
            Assert.That(Studios, Is.EqualTo(1));

            yield return Tap("titan-edit");
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.TitanEditor));
            Assert.That(OnScreen("titan-layer"), Is.False);
            Assert.That(Studios, Is.EqualTo(1), "one studio at a time");
            Assert.That(Text("titan-editor-cancel"), Is.EqualTo(Loc.Get("titan.cancel", selected)));
            Assert.That(Text("titan-editor-confirm"), Is.EqualTo(Loc.Get("titan.save", selected)));
            float options = 0, portraitHeight = 0;
            foreach (string tab in Tabs)
            {
                yield return Tap("titan-tab-" + tab);
                AssertScreen("titan-editor-layer", context + " " + tab);
                Assert.That(Text("titan-tab-" + tab), Is.EqualTo(Loc.Get("titan.tab." + tab, selected)));
                var area = Find("titan-editor-options");
                var image = Find("titan-editor-portrait");
                if (options > 0)
                {
                    Assert.That(area.worldBound.height, Is.EqualTo(options).Within(.5f), "constant options height, " + tab);
                    Assert.That(image.worldBound.height, Is.EqualTo(portraitHeight).Within(.5f), "the portrait does not jump, " + tab);
                }
                options = area.worldBound.height;
                portraitHeight = image.worldBound.height;
                foreach (var button in area.Query<Button>().ToList().Where(Shown))
                {
                    Assert.That(button.worldBound.yMax, Is.LessThanOrEqualTo(area.worldBound.yMax + .5f), button.name + " in the area");
                    Assert.That(button.worldBound.xMax, Is.LessThanOrEqualTo(area.worldBound.xMax + .5f), button.name + " in the area");
                }
            }
            Assert.That(portraitHeight, Is.GreaterThanOrEqualTo(200f), "portrait too small");
        }

        // Unity's default name is empty, never null: tree walkers call name.StartsWith on every element.
        private void AssertNamesAreNotNull(string context)
        {
            var nulls = root.Query<VisualElement>().ToList().Where(e => e.name == null)
                .Select(e => e.GetType().Name + "." + string.Join(".", e.GetClasses())).ToList();
            Assert.That(nulls, Is.Empty, context + ": null names");
        }

        [UnityTest]
        public IEnumerator NoElementHasANullName()
        {
            yield return Begin(Phones[0]);
            Store();
            AssertNamesAreNotNull("menu");

            yield return Tap("menu-player");
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Titan));
            AssertNamesAreNotNull("sheet");

            yield return Tap("titan-edit");
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.TitanEditor));
            foreach (string tab in Tabs)
            {
                yield return Tap("titan-tab-" + tab);
                AssertNamesAreNotNull(tab);
            }
        }

        [UnityTest]
        public IEnumerator TwelveWideLettersAreNotCut_AndLevelFiftySaysSo([Values(0, 2)] int screen)
        {
            yield return Begin(Phones[screen], Language.English);
            Store("WWWWWWWWWWWW", xp: int.MaxValue, coins: 1);
            yield return Tap("menu-player");
            yield return Settle();
            var name = Find<Label>("titan-name");
            Assert.That(name.text, Is.EqualTo("WWWWWWWWWWWW"));
            var need = name.MeasureTextSize(name.text, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined);
            Assert.That(need.x, Is.LessThanOrEqualTo(name.contentRect.width + 1));
            Assert.That(Text("titan-level"), Is.EqualTo("Level 50"));
            Assert.That(Text("titan-xp"), Is.EqualTo("Max level"));
            Assert.That(Text("titan-coins"), Is.EqualTo("1 coin"));
            AssertScreen("titan-layer", "wide name " + phone);
            Assert.That(Find("titan-tin-fill").worldBound.width, Is.EqualTo(Find("titan-tin").contentRect.width).Within(1f));
        }

        [UnityTest]
        public IEnumerator CreatingSavesTheTitan_PutsItInUse_AndOpensItsSheet()
        {
            yield return Begin(Phones[2]);
            yield return Tap("menu-player");
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Player), "no Titan: the picker of today");
            Assert.That(Text("picker-titan"), Is.EqualTo("Mi Titán"));
            AssertFits("picker-layer", "picker with the Titan button");
            yield return Tap("picker-titan");
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.TitanEditor));
            Assert.That(Shown(root.Q("picker-layer")), Is.False);
            Assert.That(Studios, Is.EqualTo(1));
            Assert.That(Find<TextField>("titan-editor-name").value, Is.EqualTo("Titán"));
            Assert.That(Text("titan-editor-confirm"), Is.EqualTo("Crear mi Titán"));

            Find<TextField>("titan-editor-name").value = "Ana";
            yield return Tap("titan-opt-skin-deep");
            yield return Tap("titan-tab-kit");
            yield return Tap("titan-opt-shirt-pink");
            yield return Tap("titan-tab-style");
            yield return Tap("titan-style-" + PlayerCatalog.FinisherId);
            Assert.That(Stored, Is.Empty, "nothing before confirming");
            Assert.That(Style, Is.EqualTo(PlayerCatalog.ReferenceId), "the style is written only on confirm");

            yield return Tap("titan-editor-confirm");
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Titan));
            var save = TitanProfile.InUse;
            Assert.That(save, Is.Not.Null);
            Assert.That((save.Name, save.Look[TitanSlot.Skin], save.Look[TitanSlot.Shirt]), Is.EqualTo(("Ana", "deep", "pink")));
            Assert.That(Style, Is.EqualTo(PlayerCatalog.FinisherId));
            Assert.That(Text("titan-name"), Is.EqualTo("Ana"));
            Assert.That(Text("titan-style"), Is.EqualTo("Definidor"));
            Assert.That(Athlete.ProfileId, Is.EqualTo(PlayerCatalog.FinisherId));

            yield return Tap("titan-back");
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Menu));
            Assert.That(Studio, Is.Null);
            yield return Tap("menu-player");
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Titan), "with a Titan in use, Tu jugador is its sheet");
        }

        [UnityTest]
        public IEnumerator CancellingSavesNothing_NotEvenTheStyle()
        {
            yield return Begin(Phones[2]);
            yield return Tap("menu-player");
            yield return Tap("picker-titan");
            yield return Tap("titan-tab-style");
            yield return Tap("titan-style-" + PlayerCatalog.TacticianId);
            yield return Tap("titan-editor-cancel");
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Player), "back where the creator was opened");
            Assert.That(Stored, Is.Empty);
            Assert.That(Style, Is.EqualTo(PlayerCatalog.ReferenceId));

            Store();
            string before = Stored;
            yield return Tap("picker-titan");
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Titan), "with a Titan, the button opens its sheet");
            yield return Tap("titan-edit");
            Find<TextField>("titan-editor-name").value = "Otro";
            yield return Tap("titan-opt-skin-fair");
            yield return Tap("titan-tab-style");
            yield return Tap("titan-style-" + PlayerCatalog.RetrieverId);
            yield return Tap("titan-editor-cancel");
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Titan));
            Assert.That(Stored, Is.EqualTo(before));
            Assert.That(Style, Is.EqualTo(PlayerCatalog.ReferenceId));
            Assert.That(Athlete.Look.Kit.Shirt, Is.EqualTo(AthleteLook.Of(TitanProfile.Load().Look).Kit.Shirt));
            Assert.That(Text("titan-name"), Is.EqualTo("Nico"));
        }

        [UnityTest]
        public IEnumerator EditingKeepsTheProgress()
        {
            yield return Begin(Phones[2]);
            Store();
            yield return Tap("menu-player");
            yield return Tap("titan-edit");
            Assert.That(Find<TextField>("titan-editor-name").value, Is.EqualTo("Nico"));
            Find<TextField>("titan-editor-name").value = "Nicolas";
            yield return Tap("titan-tab-hair");
            yield return Tap("titan-opt-hair-bun");
            yield return Tap("titan-editor-confirm");
            var save = TitanProfile.InUse;
            Assert.That((save.Name, save.Look[TitanSlot.Hair], save.Look[TitanSlot.Shirt]), Is.EqualTo(("Nicolas", "bun", "violet")));
            Assert.That((save.Xp, save.CoinsEarned, save.CoinsSpent, save.Matches, save.Wins, save.Drills),
                Is.EqualTo((304, 150, 30, 7, 3, 2)));
            Assert.That((save.Points(PlayerAttribute.Speed), save.Points(PlayerAttribute.Backhand)), Is.EqualTo((200, 900)));
        }

        [UnityTest]
        public IEnumerator EveryOptionRedrawsThePortrait()
        {
            yield return Begin(Phones[2]);
            yield return Tap("menu-player");
            yield return Tap("picker-titan");
            foreach (var (tab, slot, id) in Slots)
            {
                yield return Tap("titan-tab-" + tab);
                var options = TitanLookCatalog.Options(slot);
                // From the second option round to the first, so every tap changes the figure.
                for (int i = 1; i <= options.Count; i++)
                {
                    string option = options[i % options.Count], name = "titan-opt-" + id + "-" + option;
                    string before = Drawing();
                    Click(name);
                    Assert.That(Drawing(), Is.Not.EqualTo(before), name);
                    Assert.That(Find(name).ClassListContains("titan-on"), Is.True, name + " is marked");
                    Assert.That(Find(name).parent.Children().Count(e => e.ClassListContains("titan-on")), Is.LessThanOrEqualTo(1), name);
                }
            }
            foreach (var (tab, slot, id) in Slots.Where(s => s.id == "skin" || s.id == "hairColor" || s.id == "shirt" || s.id == "shorts"))
                foreach (string option in TitanLookCatalog.Options(slot))
                {
                    var swatch = Find<Button>("titan-opt-" + id + "-" + option);
                    Assert.That(swatch.tooltip, Is.EqualTo(Loc.Get("titan." + id + "." + option)), swatch.name + " has a name");
                    Assert.That(swatch.tooltip, Does.Not.StartWith("titan."), swatch.name);
                }
            yield return Tap("titan-tab-style");
            foreach (var player in MatchPlayerMobility.Catalog.Players.Reverse())
            {
                Click("titan-style-" + player.Id);
                Assert.That(Athlete.ProfileId, Is.EqualTo(player.Id), "the pose follows the style");
            }
        }

        [UnityTest]
        public IEnumerator AnyTypedNameEndsInAValidOne()
        {
            yield return Begin(Phones[2], Language.English);
            yield return Tap("menu-player");
            yield return Tap("picker-titan");
            var field = Find<TextField>("titan-editor-name");
            field.value = "Ni\U0001F600co@";
            Assert.That(field.value, Is.EqualTo("Nico"), "filtered while typing");
            field.value = new string('a', 500);
            Assert.That(field.value, Is.EqualTo(new string('a', 12)));
            field.value = "\U0001F600\U0001F600";
            Assert.That(field.value, Is.Empty);
            yield return Tap("titan-editor-confirm");
            Assert.That(TitanProfile.InUse?.Name, Is.EqualTo("Titan"));
        }

        [Test]
        public void TheCaretStaysWhereTheTextWasTyped()
        {
            Assert.That(TitanEditor.CaretAfterFilter("Nico", "Ni\U0001F600co"), Is.EqualTo(2), "a rejected character in the middle");
            Assert.That(TitanEditor.CaretAfterFilter("Nico", "Nixco"), Is.EqualTo(3), "an accepted one");
            Assert.That(TitanEditor.CaretAfterFilter("Nico", "Nico@"), Is.EqualTo(4), "at the end");
            Assert.That(TitanEditor.CaretAfterFilter("", "@@@Ana"), Is.EqualTo(3), "a paste");
        }

        [UnityTest]
        public IEnumerator ATitanNotInUse_IsPutInUseFromItsSheet()
        {
            yield return Begin(Phones[0]);
            Store(active: false);
            yield return Tap("menu-player");
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Player), "not in use: the picker of today");
            yield return Tap("picker-titan");
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Titan));
            Assert.That(Text("titan-use"), Is.EqualTo("Jugar con mi Titán"));
            AssertScreen("titan-layer", "sheet not in use");
            yield return Tap("titan-use");
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Titan));
            Assert.That(TitanProfile.InUse, Is.Not.Null);
            Assert.That(OnScreen("titan-use"), Is.False);
        }

        [UnityTest]
        public IEnumerator ClassicPlayers_ReturnToTheSheet_AndChoosingOneStopsUsingTheTitan()
        {
            yield return Begin(Phones[2]);
            Store();
            yield return Tap("menu-player");
            yield return Tap("titan-classics");
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Player));
            Assert.That(OnScreen("titan-layer"), Is.False);
            Assert.That(Studios, Is.EqualTo(1));
            yield return Tap("picker-back");
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Titan), "back returns to the sheet");

            yield return Tap("titan-classics");
            yield return Tap("picker-next");
            yield return Tap("picker-confirm");
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Menu));
            Assert.That(TitanProfile.InUse, Is.Null);
            Assert.That(TitanProfile.Load()?.Xp, Is.EqualTo(304), "nothing deleted");
            Assert.That(Studio, Is.Null);

            // The way back from the picker no longer leads to the sheet.
            yield return Tap("menu-player");
            yield return Tap("picker-back");
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Menu));
        }

        // Its own button on the start menu (amendment of 23 Dec to D-2).
        [UnityTest]
        public IEnumerator TheMenuButton_CreatesTheFirstTitan_AndThenOpensItsSheet()
        {
            yield return Begin(Phones[0]);
            Assert.That(Text("menu-titan"), Is.EqualTo("Crear mi Titán"));
            yield return Tap("menu-titan");
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.TitanEditor));
            yield return Tap("titan-editor-cancel");
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Menu), "cancel goes back where it came from");
            Assert.That(Stored, Is.Empty);
            Assert.That(Text("menu-titan"), Is.EqualTo("Crear mi Titán"));
            yield return Tap("menu-titan");
            yield return Tap("titan-editor-confirm");
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Titan));
            yield return Tap("titan-back");
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Menu));
            Assert.That(Text("menu-titan"), Is.EqualTo("Mi Titán"));
            yield return Tap("menu-titan");
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Titan));
        }

        [UnityTest]
        public IEnumerator TheMenuButton_OpensTheSheetOfATitanNotInUse_WhileYourPlayerStaysOnThePicker()
        {
            Store(active: false);
            yield return Begin(Phones[2], Language.English);
            Store(active: false);
            yield return Tap("menu-titan");
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Titan));
            Assert.That(TitanProfile.InUse, Is.Null, "looking does not put it in use");
            yield return Tap("titan-back");
            Assert.That(Text("menu-titan"), Is.EqualTo("My Titan"));
            yield return Tap("menu-player");
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Player));
        }

        [UnityTest]
        public IEnumerator TheMenuButton_IsHiddenWithDevTools_AndForANewerSave([Values(false, true)] bool devTools)
        {
            if (!devTools) PlayerPrefs.SetString(TitanProfile.Key, Newer);
            yield return Begin(Phones[2], devTools: devTools);
            if (!devTools) PlayerPrefs.SetString(TitanProfile.Key, Newer);
            yield return Tap("menu-records");
            yield return Tap("records-back");
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Menu));
            Assert.That(root.Q("menu-titan"), Is.Not.Null);
            Assert.That(OnScreen("menu-titan"), Is.False);
        }

        [UnityTest]
        public IEnumerator BeforeTheFirstMatchThereIsNoTitanButton()
        {
            yield return Begin(Phones[2]);
            PlayerPrefs.DeleteKey(PlayerSelection.PublicPreferenceKey);
            yield return Tap("menu-play");
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Player));
            Assert.That(root.Q("picker-titan"), Is.Not.Null);
            Assert.That(OnScreen("picker-titan"), Is.False);
            Click("picker-back");
            yield return Settle();
            yield return Tap("menu-player");
            Assert.That(OnScreen("picker-titan"), Is.True, "from the menu it is there");
        }

        [UnityTest]
        public IEnumerator ANewerSave_HidesTheButton_AndNothingWritesIt()
        {
            PlayerPrefs.SetString(TitanProfile.Key, Newer);
            yield return Begin(Phones[2]);
            PlayerPrefs.SetString(TitanProfile.Key, Newer);
            yield return Tap("menu-player");
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Player));
            Assert.That(root.Q("picker-titan"), Is.Not.Null);
            Assert.That(OnScreen("picker-titan"), Is.False);
            yield return Tap("picker-confirm");
            Assert.That(Stored, Is.EqualTo(Newer));
        }

        [UnityTest]
        public IEnumerator ABrokenSave_OpensTheCreator_AndCreatingBacksItUp()
        {
            yield return Begin(Phones[2]);
            PlayerPrefs.SetString(TitanProfile.Key, "hola");
            yield return Tap("menu-player");
            yield return Tap("picker-titan");
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.TitanEditor));
            yield return Tap("titan-editor-confirm");
            Assert.That(PlayerPrefs.GetString(TitanProfile.BrokenKey, ""), Is.EqualTo("hola"));
            Assert.That(TitanProfile.InUse, Is.Not.Null);
        }

        [UnityTest]
        public IEnumerator WithDevTools_ThePickerStaysAsToday()
        {
            yield return Begin(Phones[2], devTools: true);
            Store();
            yield return Tap("menu-player");
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Player));
            Assert.That(root.Q("picker-titan"), Is.Not.Null);
            Assert.That(OnScreen("picker-titan"), Is.False);
        }

        [UnityTest]
        public IEnumerator ChangingTheLanguageRereadsTheSheetAndTheEditor()
        {
            yield return Begin(Phones[2]);
            // A name that is also a word of the game must stay as it was typed.
            Store("Rojo");
            yield return Tap("menu-player");
            yield return Tap("titan-edit");
            yield return Tap("titan-editor-cancel");
            flow.ChooseLanguage(LanguageChoice.English);
            yield return Settle();
            Assert.That(Text("titan-back"), Is.EqualTo("Back"));
            Assert.That(Text("titan-name"), Is.EqualTo("Rojo"));
            Assert.That(Text("titan-level"), Is.EqualTo("Level 3"));
            Assert.That(Text("titan-xp"), Is.EqualTo("64 of 180 XP"));
            Assert.That(Text("titan-coins"), Is.EqualTo("120 coins"));
            Assert.That(Text("titan-style"), Is.EqualTo("All-rounder"));
            Assert.That(Text("titan-attr-Speed-name"), Is.EqualTo("Speed"));
            Assert.That(Text("titan-note"), Is.EqualTo(Loc.Get("titan.note", Language.English)));
            Assert.That(Text("titan-edit"), Is.EqualTo("Edit"));
            Assert.That(Text("titan-classics"), Is.EqualTo("Classic players"));
            Assert.That(Text("titan-use"), Is.EqualTo("Play as my Titan"));
            yield return Tap("titan-edit");
            Assert.That(Text("titan-editor-cancel"), Is.EqualTo("Cancel"));
            Assert.That(Text("titan-editor-confirm"), Is.EqualTo("Save changes"));
            Assert.That(Text("titan-tab-kit"), Is.EqualTo("Kit"));
            Assert.That(Text("titan-opt-build-slim"), Is.EqualTo("Slim"));
            Assert.That(Find("titan-opt-skin-fair").tooltip, Is.EqualTo("Fair"));
            Assert.That(Text("titan-row-skin"), Is.EqualTo("Skin"));
            Assert.That(Find("titan-style-" + PlayerCatalog.RetrieverId).Query<Label>().ToList().Select(l => l.text),
                Is.EqualTo(new[] { "Retriever", Loc.Get("picker.retriever.style", Language.English) }));
        }

        [UnityTest]
        public IEnumerator LeavingClosesTheStudio_AndAMatchOpensNeitherScreen()
        {
            yield return Begin(Phones[2]);
            Store();
            yield return Tap("menu-player");
            flow.OpenMenu();
            yield return Settle();
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Menu));
            Assert.That(OnScreen("titan-layer"), Is.False);
            Assert.That(Studio, Is.Null);
            yield return Tap("menu-player");
            yield return Tap("titan-edit");
            flow.OpenMenu();
            yield return Settle();
            Assert.That(OnScreen("titan-editor-layer"), Is.False);
            Assert.That(Studio, Is.Null);

            yield return Tap("menu-play");
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.None));
            flow.OpenPlayer();
            yield return Settle();
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.None));
            Assert.That(OnScreen("titan-layer"), Is.False);
            Assert.That(Studio, Is.Null);
        }
    }
}

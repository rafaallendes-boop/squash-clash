using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Localization;
using SquashClash.Core.Players;
using SquashClash.Core.Titan;
using SquashClash.Runtime.Ball;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Players;
using SquashClash.Runtime.Titan;
using SquashClash.Runtime.Visual;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace SquashClash.Runtime.Tests
{
    // The wardrobe (spec 2026-12-22-my-titan-vestuario, section 5; criteria 2, 3, 5, 6 and 9): trying on, wearing and buying.
    public sealed class ZTitanWardrobeTests : ZDeviceFixture
    {
        private const string Newer = "{\"version\":3,\"name\":\"Nico\",\"active\":true}";
        private static readonly string[] Tabs = { "wear", "racket", "shoes", "extras" };
        private static readonly (string tab, TitanSlot slot)[] Slots =
        {
            ("wear", TitanSlot.Shirt), ("wear", TitanSlot.Shorts), ("racket", TitanSlot.Racket), ("shoes", TitanSlot.Shoes),
            ("extras", TitanSlot.Bands), ("extras", TitanSlot.Eyewear)
        };
        private readonly Dictionary<string, string> saved = new Dictionary<string, string>();
        private int? storedLanguage;
        private Language previous, language;
        private bool booted;

        [SetUp]
        public void Keep()
        {
            ZCareerPrefs.SaveAndClear();
            saved.Clear();
            foreach (string key in new[] { PlayerSelection.PublicPreferenceKey, PlayerSelection.PreferenceKey })
                saved[key] = PlayerPrefs.HasKey(key) ? PlayerPrefs.GetString(key) : null;
            storedLanguage = PlayerPrefs.HasKey(LanguageSettings.Key) ? PlayerPrefs.GetInt(LanguageSettings.Key) : (int?)null;
            previous = Loc.Current;
            booted = false;
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            SceneManager.sceneLoaded -= UseLanguage;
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

        private IEnumerator Begin(PhoneScreen screen, Language selected = Language.Spanish)
        {
            language = selected;
            SceneManager.sceneLoaded += UseLanguage;
            booted = true;
            yield return Boot(screen, true, 2);
            SceneManager.sceneLoaded -= UseLanguage;
            app.DevTools = false;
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

        private IEnumerator Open()
        {
            yield return Tap("menu-player");
            yield return Tap("titan-wardrobe");
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.TitanWardrobe));
        }

        private static TitanSave Store(int coins = 500, bool active = true)
        {
            var save = new TitanSave
            {
                Name = "Nico", Active = active, Xp = 304, CoinsEarned = coins, Look = TitanLook.Default.With(TitanSlot.Hair, "curls")
            };
            PlayerPrefs.SetString(TitanProfile.Key, save.Serialize());
            return save;
        }

        private static string Stored => PlayerPrefs.GetString(TitanProfile.Key, "");
        private Transform Studio => app.transform.Find("Player studio");
        private CharacterView Athlete => app.transform.Find("Player studio/Portrait").GetComponent<CharacterView>();
        private int Studios => app.transform.Cast<Transform>().Count(t => t.name == "Player studio");
        private string Text(string name) => Find<TextElement>(name).text;
        private static string Item(TitanSlot slot, string id) => "titan-item-" + slot.ToString().ToLowerInvariant() + "-" + id;
        private static string Price(TitanSlot slot, string id) => "titan-price-" + slot.ToString().ToLowerInvariant() + "-" + id;
        private bool Worn(TitanSlot slot, string id) => Find(Item(slot, id)).ClassListContains("titan-on");
        private bool Tried(TitanSlot slot, string id) => Find(Item(slot, id)).ClassListContains("titan-try");
        private bool Offered => Shown(root.Q("titan-wardrobe-buy"));
        private string Plate(TitanSlot slot, string id) => Find(Item(slot, id)).Q<Label>(null, "titan-face-text").text;
        private static string Coins(int count) => Loc.Count("titan.coins", count);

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

        private void AssertNamesAreNotNull(string context) =>
            Assert.That(root.Query<VisualElement>().ToList().Count(e => e.name == null), Is.Zero, context + ": null names");

        private Dictionary<string, Rect> Grid() => Slots.SelectMany(s => TitanShop.Items(s.slot))
            .Select(item => Find(Item(item.Slot, item.Id))).Where(Shown).ToDictionary(e => e.name, e => e.worldBound);

        [UnityTest]
        public IEnumerator TheSheetAndTheWardrobeFit(
            [ValueSource(nameof(Phones))] PhoneScreen device, [Values(Language.Spanish, Language.English)] Language selected)
        {
            yield return Begin(device, selected);
            // Enough for the cheapest only, so one tab shows the long "you need" text.
            Store(100);
            string context = device + " " + selected;
            yield return Tap("menu-player");
            AssertFits("titan-layer", context + " sheet");
            var three = new[] { "titan-wardrobe", "titan-edit", "titan-classics" }.Select(n => Find(n).worldBound).ToArray();
            Assert.That(three.Select(r => r.y).Distinct().Count(), Is.EqualTo(1), context + ": one row");
            Assert.That(three.Max(r => r.width) - three.Min(r => r.width), Is.LessThanOrEqualTo(1f), context + ": equal plates");
            Assert.That(Text("titan-wardrobe"), Is.EqualTo(Loc.Get("titan.wardrobe", selected)));

            yield return Tap("titan-edit");
            float editorPortrait = Find("titan-editor-portrait").worldBound.height;
            yield return Tap("titan-editor-cancel");
            yield return Tap("titan-wardrobe");
            Assert.That(Studios, Is.EqualTo(1));
            Assert.That(Text("titan-wardrobe-back"), Is.EqualTo(Loc.Get("common.back", selected)));
            Assert.That(Text("titan-wardrobe-coins"), Is.EqualTo(string.Format(Loc.Get("titan.coins.other", selected), 100)));
            float portrait = Find("titan-wardrobe-portrait").worldBound.height;
            Assert.That(portrait, Is.GreaterThanOrEqualTo(editorPortrait - .5f), context + ": at least the editor's portrait");
            foreach (var (tab, slot) in Slots)
            {
                yield return Tap("titan-wtab-" + tab);
                Assert.That(Text("titan-wtab-" + tab), Is.EqualTo(Loc.Get("titan.wtab." + tab, selected)));
                var grid = Grid();
                Assert.That(Offered, Is.False, "nothing tried on");
                var last = TitanShop.Items(slot).Last();
                yield return Tap(Item(slot, last.Id));
                Assert.That(Offered, Is.True, context + " " + tab);
                AssertFits("titan-wardrobe-layer", context + " " + tab);
                if (phone.Name == Phones[0].Name) AssertFingerSized("titan-wardrobe-layer", context + " " + tab);
                Assert.That(Find("titan-wardrobe-portrait").worldBound.height, Is.EqualTo(portrait).Within(.5f), "no jump, " + tab);
                Assert.That(Grid(), Is.EqualTo(grid), "the swatches stay, " + tab);
                var bottom = Find("titan-wardrobe-options").worldBound.yMax;
                foreach (var each in grid) Assert.That(each.Value.yMax, Is.LessThanOrEqualTo(bottom + .5f), each.Key + " in the area");
                foreach (var item in TitanShop.Items(slot))
                {
                    var price = Find<Label>(Price(slot, item.Id));
                    Assert.That(Shown(price), Is.EqualTo(item.Origin == TitanOrigin.Coins), price.name);
                    if (item.Origin == TitanOrigin.Coins) Assert.That(price.text, Is.EqualTo(item.Price.ToString()));
                }
            }
        }

        [UnityTest]
        public IEnumerator APreviewIsNeverSaved_AndBackOrAnotherTabDiscardIt()
        {
            yield return Begin(Phones[2]);
            Store();
            yield return Open();
            string before = Stored;
            var teal = AthleteLook.Of(TitanProfile.Load().Look).Kit.Shirt;
            yield return Tap(Item(TitanSlot.Shirt, "black"));
            Assert.That((Worn(TitanSlot.Shirt, "teal"), Tried(TitanSlot.Shirt, "teal")), Is.EqualTo((true, false)), "what is worn");
            Assert.That((Worn(TitanSlot.Shirt, "black"), Tried(TitanSlot.Shirt, "black")), Is.EqualTo((false, true)), "what is tried");
            Assert.That(Athlete.Look.Kit.Shirt, Is.Not.EqualTo(teal));
            Assert.That(Text("titan-wardrobe-buy"), Is.EqualTo(Loc.Format("titan.buy", 150)));
            Assert.That(Stored, Is.EqualTo(before));

            // Another piece replaces the preview.
            yield return Tap(Item(TitanSlot.Shorts, "coral"));
            Assert.That(Tried(TitanSlot.Shirt, "black"), Is.False);
            Assert.That(Athlete.Look.Kit.Shirt, Is.EqualTo(teal));
            Assert.That(Text("titan-wardrobe-buy"), Is.EqualTo(Loc.Format("titan.buy", 80)));

            yield return Tap("titan-wtab-racket");
            Assert.That(Offered, Is.False, "another tab");
            yield return Tap("titan-wtab-wear");
            Assert.That(Tried(TitanSlot.Shorts, "coral"), Is.False);

            yield return Tap(Item(TitanSlot.Shirt, "black"));
            yield return Tap("titan-wardrobe-back");
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Titan));
            Assert.That(Athlete.Look.Kit.Shirt, Is.EqualTo(teal), "not on the sheet");
            Assert.That(Studios, Is.EqualTo(1));
            Assert.That(Stored, Is.EqualTo(before));

            yield return Tap("titan-wardrobe");
            Assert.That(Offered, Is.False, "not kept for the next visit");
            yield return Tap("titan-wtab-racket");
            var racket = AthleteLook.Of(TitanProfile.Load().Look).Frame;
            yield return Tap(Item(TitanSlot.Racket, "violet"));
            Assert.That(Athlete.Look.Frame, Is.Not.EqualTo(racket));
            flow.OpenMenu();
            yield return Settle();
            Assert.That(Studio, Is.Null);
            yield return Tap("menu-play");
            Assert.That(app.Players.Human.GetComponentInChildren<CharacterView>(true).Look.Frame, Is.EqualTo(racket), "not on court");
        }

        private static string Drawn(Transform figure) => string.Join("|", new[] { "Head", "ShoeL", "Racket", "Torso" }.Select(part =>
        {
            var mesh = figure.Find(part).GetComponent<MeshFilter>().sharedMesh;
            return (string.Join(";", mesh.vertices.Select(v => v.ToString("F4"))) + "/" +
                string.Join(";", mesh.colors32.Select(c => c.r + "," + c.g + "," + c.b))).GetHashCode().ToString();
        }));

        // Criterion 6: what was bought and is worn shows in the intro's figure and in the replay's, and the rival is the rival of always.
        [UnityTest]
        public IEnumerator BoughtPieces_ShowInTheIntroAndTheReplay_AndTheRivalIsUntouched()
        {
            bool intro = MatchIntroView.On;
            var scratch = new List<GameObject>();
            ReplayStage stage = null;
            yield return Begin(Phones[2]);
            try
            {
                var save = Store(1000);
                foreach (var (slot, id) in new[] { (TitanSlot.Racket, "violet"), (TitanSlot.Shoes, "coral"), (TitanSlot.Eyewear, "amber") })
                    Assert.That(TitanShop.Buy(save, slot, id), Is.EqualTo(TitanPurchase.Bought), id);
                Assert.That(TitanProfile.Save(save), Is.True);
                MatchIntroView.On = true;
                Click("menu-play");
                Refresh();
                yield return null;
                for (int i = 0; i < 30; i++) flow.TickMatchIntro(1f / 60);
                var studio = flow.IntroStudio;
                Assert.That(studio, Is.Not.Null);

                Transform Reference(string profile, TitanLook titan)
                {
                    var figure = new GameObject("Wardrobe reference").AddComponent<CharacterView>();
                    scratch.Add(figure.gameObject);
                    if (titan != null) figure.InitializePortrait(profile, titan); else figure.InitializePortrait(profile, true);
                    return figure.transform;
                }
                string dressed = Drawn(Reference(PlayerCatalog.ReferenceId, save.Look));
                Assert.That(dressed, Is.Not.EqualTo(Drawn(Reference(PlayerCatalog.ReferenceId, TitanLook.Default.With(TitanSlot.Hair, "curls")))),
                    "scenario: the pieces change the figure");
                Assert.That(Drawn(studio.Player.transform), Is.EqualTo(dressed), "intro");
                string opponent = studio.Rival.ProfileId;
                Assert.That(Drawn(studio.Rival.transform), Is.EqualTo(Drawn(Reference(opponent, null))), "intro rival");

                // The court figure is dressed as the match starts, once the intro is over; the replay copies it.
                for (int i = 0; i < 1200 && flow.Screen == FirstRunScreen.MatchIntro; i++) flow.TickMatchIntro(1f / 60);
                Refresh();
                Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.None), "scenario: the match is on");
                stage = ReplayStage.TryCreate(Object.FindFirstObjectByType<BallView>(), app.Players);
                Assert.That(stage, Is.Not.Null);
                Assert.That(Drawn(stage.Figure(0)), Is.EqualTo(dressed), "replay");
                string rival = Core.Rally.MatchIntroCard.RivalProfileId(rally.Style);
                Assert.That(Drawn(stage.Figure(1)), Is.EqualTo(Drawn(Reference(rival, null))), "replay rival");
            }
            finally
            {
                stage?.Dispose();
                foreach (var each in scratch) Object.Destroy(each);
                MatchIntroView.On = intro;
            }
        }

        [UnityTest]
        public IEnumerator BuyingChargesOnce_WearsIt_AndStays()
        {
            yield return Begin(Phones[2]);
            Store(200);
            yield return Open();
            yield return Tap("titan-wtab-racket");
            yield return Tap(Item(TitanSlot.Racket, "lime"));
            Click("titan-wardrobe-buy");
            Click("titan-wardrobe-buy");
            yield return Settle();
            var save = TitanProfile.Load();
            Assert.That((save.CoinsSpent, save.Coins, save.Look[TitanSlot.Racket]), Is.EqualTo((120, 80, "lime")));
            Assert.That(TitanShop.Owns(save, TitanSlot.Racket, "lime"), Is.True);
            Assert.That(Text("titan-wardrobe-coins"), Is.EqualTo(Coins(80)));
            Assert.That(Offered, Is.False);
            Assert.That(Worn(TitanSlot.Racket, "lime"), Is.True);
            Assert.That(Shown(root.Q(Price(TitanSlot.Racket, "lime"))), Is.False, "owned: no price");

            // What is owned is worn and saved at a tap, both ways, for free.
            yield return Tap(Item(TitanSlot.Racket, "ember"));
            Assert.That(TitanProfile.Load().Look[TitanSlot.Racket], Is.EqualTo("ember"));
            yield return Tap(Item(TitanSlot.Racket, "lime"));
            Assert.That((TitanProfile.Load().Look[TitanSlot.Racket], TitanProfile.Load().Coins), Is.EqualTo(("lime", 80)));

            yield return Tap("titan-wardrobe-back");
            Assert.That(Text("titan-coins"), Is.EqualTo(Coins(80)));
            var lime = AthleteLook.Of(TitanProfile.Load().Look).Frame;
            Assert.That(Athlete.Look.Frame, Is.EqualTo(lime), "on the sheet");
            flow.OpenMenu();
            yield return Settle();
            yield return Tap("menu-play");
            Assert.That(app.Players.Human.GetComponentInChildren<CharacterView>(true).Look.Frame, Is.EqualTo(lime), "on court");
        }

        [UnityTest]
        public IEnumerator WithoutEnoughCoins_TheButtonSaysHowManyAreMissing([Values(Language.Spanish, Language.English)] Language selected)
        {
            yield return Begin(Phones[0], selected);
            Store(110);
            yield return Open();
            string before = Stored;
            yield return Tap(Item(TitanSlot.Shirt, "black"));
            var buy = Find<Button>("titan-wardrobe-buy");
            Assert.That(buy.text, Is.EqualTo(selected == Language.Spanish ? "Te faltan 40 monedas" : "You need 40 more coins"));
            Assert.That(buy.enabledSelf, Is.False);
            Click("titan-wardrobe-buy");
            Assert.That(Stored, Is.EqualTo(before));
            Store(79);
            yield return Tap("titan-wardrobe-back");
            yield return Tap("titan-wardrobe");
            yield return Tap(Item(TitanSlot.Shorts, "coral"));
            Assert.That(buy.text,
                Is.EqualTo(selected == Language.Spanish ? "Te falta 1 moneda" : "You need 1 more coin"));
        }

        [UnityTest]
        public IEnumerator ABoughtShirtSurvivesTheCreator_AndATitanNotInUseStaysSo()
        {
            yield return Begin(Phones[2]);
            Store(active: false);
            yield return Tap("menu-player");
            yield return Tap("picker-titan");
            yield return Tap("titan-wardrobe");
            yield return Tap(Item(TitanSlot.Shirt, "rust"));
            yield return Tap("titan-wardrobe-buy");
            yield return Tap(Item(TitanSlot.Shirt, "teal"));
            yield return Tap(Item(TitanSlot.Shirt, "rust"));
            Assert.That(TitanProfile.InUse, Is.Null, "the wardrobe does not put it in use");
            yield return Tap("titan-wardrobe-back");
            yield return Tap("titan-edit");
            yield return Tap("titan-opt-skin-deep");
            yield return Tap("titan-editor-confirm");
            var save = TitanProfile.Load();
            Assert.That((save.Look[TitanSlot.Shirt], save.Look[TitanSlot.Skin]), Is.EqualTo(("rust", "deep")));
            Assert.That(TitanShop.Owns(save, TitanSlot.Shirt, "rust"), Is.True);
        }

        [UnityTest]
        public IEnumerator ANewerSaveIsNotWritten_NorCharged()
        {
            yield return Begin(Phones[2]);
            Store();
            yield return Open();
            yield return Tap(Item(TitanSlot.Shirt, "black"));
            PlayerPrefs.SetString(TitanProfile.Key, Newer);
            yield return Tap("titan-wardrobe-buy");
            Assert.That(Stored, Is.EqualTo(Newer));
            Assert.That(Text("titan-wardrobe-coins"), Is.EqualTo(Coins(500)));
            Assert.That(Tried(TitanSlot.Shirt, "black"), Is.True, "nothing changes on screen");
            yield return Tap(Item(TitanSlot.Shirt, "amber"));
            Assert.That(Stored, Is.EqualTo(Newer));
            Assert.That(Worn(TitanSlot.Shirt, "teal"), Is.True);
        }

        [UnityTest]
        public IEnumerator ChangingTheLanguageRereadsTheWardrobe_AndNoNameIsNull()
        {
            yield return Begin(Phones[2]);
            Store(100);
            yield return Open();
            foreach (string tab in Tabs)
            {
                yield return Tap("titan-wtab-" + tab);
                AssertNamesAreNotNull(tab);
            }
            yield return Tap(Item(TitanSlot.Eyewear, "smoke"));
            flow.ChooseLanguage(LanguageChoice.English);
            yield return Settle();
            Assert.That(Text("titan-wardrobe-back"), Is.EqualTo("Back"));
            Assert.That(Text("titan-wardrobe-coins"), Is.EqualTo("100 coins"));
            Assert.That(Tabs.Select(t => Text("titan-wtab-" + t)), Is.EqualTo(new[] { "Clothes", "Racket", "Shoes", "Extras" }));
            Assert.That(Text("titan-wardrobe-buy"), Is.EqualTo("You need 120 more coins"));
            Assert.That(Plate(TitanSlot.Bands, "kit"), Is.EqualTo("Match kit"));
            Assert.That(Plate(TitanSlot.Eyewear, "none"), Is.EqualTo("None"));
            Assert.That(Find(Item(TitanSlot.Eyewear, "amber")).tooltip, Is.EqualTo("Amber"));
            foreach (var (_, slot) in Slots)
                foreach (var item in TitanShop.Items(slot))
                {
                    var button = Find<Button>(Item(slot, item.Id));
                    Assert.That(button.tooltip, Is.Not.Empty.And.Not.StartWith("titan."), button.name);
                }
        }
    }
}

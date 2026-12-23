using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using SquashClash.Core.Players;
using SquashClash.Core.Titan;

namespace SquashClash.Core.Tests.Titan
{
    // Spec 2026-12-22-my-titan-vestuario: what can be bought with game coins, and the version 2 save that keeps it.
    public sealed class TitanShopTests
    {
        // A version 1 save exactly as increment 1 writes it.
        private const string VersionOne = "{\"version\":1,\"name\":\"Nico\",\"active\":true,\"look\":{\"skin\":\"deep\",\"build\":\"strong\","
            + "\"hair\":\"bun\",\"hairColor\":\"blond\",\"beard\":\"yes\",\"cut\":\"runner\",\"shirt\":\"pink\",\"shorts\":\"plum\"},"
            + "\"xp\":304,\"coinsEarned\":150,\"coinsSpent\":30,\"points\":[{\"id\":\"Speed\",\"value\":200},{\"id\":\"Power\",\"value\":11},"
            + "{\"id\":\"Control\",\"value\":12},{\"id\":\"Volley\",\"value\":13},{\"id\":\"Positioning\",\"value\":14},"
            + "{\"id\":\"Endurance\",\"value\":15},{\"id\":\"Forehand\",\"value\":16},{\"id\":\"Backhand\",\"value\":900}],"
            + "\"matches\":7,\"wins\":3,\"drills\":2}";

        // Starters first, at no price; then what the spec's table sells.
        [TestCase(TitanSlot.Skin, "tan,umber,olive,peach,deep,fair")]
        [TestCase(TitanSlot.Build, "medium,slim,strong")]
        [TestCase(TitanSlot.Hair, "quiff,curls,crop,bun")]
        [TestCase(TitanSlot.HairColor, "black,brown,auburn,copper,blond,silver")]
        [TestCase(TitanSlot.Beard, "no,yes")]
        [TestCase(TitanSlot.Cut, "classic,runner,attack,tactic")]
        [TestCase(TitanSlot.Shirt, "teal,amber,red,violet,blue,pink,green,navy,forest:100,rust:120,burgundy:120,black:150")]
        [TestCase(TitanSlot.Shorts, "ink,wine,night,plum,coral:80,ochre:80")]
        [TestCase(TitanSlot.Racket, "ember,crimson:80,lime:120,magenta:160,violet:200")]
        [TestCase(TitanSlot.Shoes, "white,black:60,coral:90,yellow:120,violet:120")]
        [TestCase(TitanSlot.Bands, "kit,chalk:60,yellow:60,coral:60")]
        [TestCase(TitanSlot.Eyewear, "none,clear:150,smoke:220,amber:220")]
        public void EverySlot_SellsWhatTheSpecSays(TitanSlot slot, string table)
        {
            var items = TitanShop.Items(slot);

            Assert.That(items.Select(i => i.Price == 0 ? i.Id : i.Id + ":" + i.Price), Is.EqualTo(table.Split(',')));
            Assert.That(items.Select(i => i.Slot), Is.All.EqualTo(slot));
            Assert.That(items.Select(i => i.Origin),
                Is.EqualTo(items.Select(i => i.Price == 0 ? TitanOrigin.Starter : TitanOrigin.Coins)));
            foreach (var item in items) Assert.That(TitanLookCatalog.Resolve(slot, item.Id), Is.EqualTo(item.Id), "can be worn");
        }

        [Test]
        public void AnItem_HasNothingThatCouldCarryAGameEffect()
        {
            const BindingFlags all = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
            Assert.That(typeof(TitanItem).GetFields(all).Select(f => f.Name), Is.EquivalentTo(new[] { "Slot", "Id", "Origin", "Price" }));
            Assert.That(typeof(TitanItem).GetProperties(all), Is.Empty);
        }

        [Test]
        public void AVersionOneSave_LoadsCompletely_WithTheNewPiecesAsStartersAndNothingBought()
        {
            var save = TitanSave.Parse(VersionOne, out var state);

            Assert.That(state, Is.EqualTo(TitanSaveState.Ready));
            Assert.That(save, Is.Not.Null);
            Assert.That((save.Name, save.Active), Is.EqualTo(("Nico", true)));
            Assert.That(Enum.GetValues(typeof(TitanSlot)).Cast<TitanSlot>().Select(s => save.Look[s]), Is.EqualTo(new[]
                { "deep", "strong", "bun", "blond", "yes", "runner", "pink", "plum", "ember", "white", "kit", "none" }));
            Assert.That((save.Xp, save.CoinsEarned, save.CoinsSpent, save.Coins, save.Matches, save.Wins, save.Drills),
                Is.EqualTo((304, 150, 30, 120, 7, 3, 2)));
            Assert.That(PlayerTraits.RadarAxes.Select(save.Points),
                Is.EquivalentTo(new[] { 200, 11, 12, 13, 14, 15, 16, 900 }));
            Assert.That(save.Points(PlayerAttribute.Backhand), Is.EqualTo(900));
            Assert.That(TitanShop.Items(TitanSlot.Racket).Where(i => TitanShop.Owns(save, i.Slot, i.Id)).Select(i => i.Id),
                Is.EqualTo(new[] { "ember" }), "only the starter");
            Assert.That(save.Serialize(), Does.Contain("\"version\":2"), "written as 2 the next time");
        }

        [Test]
        public void AVersionThreeSave_IsNewer_AndGivesNothingToBuyWith()
        {
            var save = TitanSave.Parse("{\"version\":3,\"name\":\"Nico\",\"coinsEarned\":999}", out var state);
            Assert.That((state, save), Is.EqualTo((TitanSaveState.Newer, (TitanSave)null)));
            TitanSave.Parse("{\"version\":2,\"name\":\"Nico\"}", out state);
            Assert.That(state, Is.EqualTo(TitanSaveState.Ready));
        }

        private static TitanSave Rich(int coins) => new TitanSave { Name = "Nico", CoinsEarned = coins };

        [Test]
        public void Buy_PaysTheExactPriceOnce_OwnsAndWears_AndSurvivesAReload()
        {
            var save = Rich(500);

            Assert.That(TitanShop.Buy(save, TitanSlot.Shirt, "rust"), Is.EqualTo(TitanPurchase.Bought));
            Assert.That(TitanShop.Buy(save, TitanSlot.Shirt, "rust"), Is.EqualTo(TitanPurchase.AlreadyOwned));

            Assert.That((save.CoinsSpent, save.Coins, save.CoinsEarned), Is.EqualTo((120, 380, 500)));
            Assert.That(save.Look[TitanSlot.Shirt], Is.EqualTo("rust"));
            var back = TitanSave.Parse(save.Serialize(), out _);
            Assert.That(back.Look[TitanSlot.Shirt], Is.EqualTo("rust"));
            Assert.That(TitanShop.Owns(back, TitanSlot.Shirt, "rust"), Is.True);
            Assert.That(TitanShop.Owns(back, TitanSlot.Shirt, "black"), Is.False);
            Assert.That(back.Coins, Is.EqualTo(380));
        }

        // The same id in two pieces is two items.
        [Test]
        public void Owning_IsPerPiece()
        {
            var save = Rich(500);
            Assert.That(TitanShop.Buy(save, TitanSlot.Shoes, "violet"), Is.EqualTo(TitanPurchase.Bought));
            Assert.That(TitanShop.Owns(save, TitanSlot.Shoes, "violet"), Is.True);
            Assert.That(TitanShop.Owns(save, TitanSlot.Racket, "violet"), Is.False);
        }

        [Test]
        public void Buy_WithTheExactBalance_LeavesZero()
        {
            var save = Rich(80);
            Assert.That(TitanShop.Buy(save, TitanSlot.Racket, "crimson"), Is.EqualTo(TitanPurchase.Bought));
            Assert.That((save.Coins, save.CoinsSpent), Is.EqualTo((0, 80)));
        }

        [TestCase(79, TitanSlot.Racket, "crimson", TitanPurchase.NotEnoughCoins)]
        [TestCase(0, TitanSlot.Eyewear, "clear", TitanPurchase.NotEnoughCoins)]
        [TestCase(999, TitanSlot.Racket, "gold", TitanPurchase.Unknown)]
        [TestCase(999, TitanSlot.Racket, "forest", TitanPurchase.Unknown)]
        [TestCase(999, TitanSlot.Racket, null, TitanPurchase.Unknown)]
        [TestCase(999, TitanSlot.Racket, "ember", TitanPurchase.AlreadyOwned)]
        [TestCase(0, TitanSlot.Shirt, "teal", TitanPurchase.AlreadyOwned)]
        public void Buy_ThatDoesNotHappen_ChangesNothing(int coins, TitanSlot slot, string id, TitanPurchase expected)
        {
            var save = Rich(coins);
            save.Look = TitanLook.Default.With(TitanSlot.Shirt, "pink");
            string before = save.Serialize();

            Assert.That(TitanShop.Buy(save, slot, id), Is.EqualTo(expected));
            Assert.That(save.Serialize(), Is.EqualTo(before));
            Assert.That(save.Coins, Is.GreaterThanOrEqualTo(0));
        }

        [Test]
        public void AWornPieceNobodyBought_ReadsAsTheStarter()
        {
            const string text = "{\"version\":2,\"name\":\"Nico\",\"owned\":[\"racket.lime\"],"
                + "\"look\":{\"shirt\":\"black\",\"racket\":\"lime\",\"shoes\":\"yellow\",\"eyewear\":\"amber\",\"bands\":\"chalk\"}}";

            var save = TitanSave.Parse(text, out var state);

            Assert.That(state, Is.EqualTo(TitanSaveState.Ready));
            Assert.That(new[]
            {
                save.Look[TitanSlot.Shirt], save.Look[TitanSlot.Racket], save.Look[TitanSlot.Shoes],
                save.Look[TitanSlot.Eyewear], save.Look[TitanSlot.Bands]
            }, Is.EqualTo(new[] { "teal", "lime", "white", "none", "kit" }));
        }

        // An id from another build is kept: it may be something that was paid for.
        [Test]
        public void Owned_KeepsUnknownIds_AndDoesNotMultiplyRepeatedOnes()
        {
            const string text = "{\"version\":2,\"name\":\"Nico\",\"coinsEarned\":500,"
                + "\"owned\":[\"hat.crown\",\"shirt.gold\",\"racket.lime\",\"racket.lime\",\"hat.crown\"]}";

            var save = TitanSave.Parse(text, out var state);
            Assert.That(state, Is.EqualTo(TitanSaveState.Ready));
            TitanShop.Buy(save, TitanSlot.Racket, "lime");
            TitanShop.Buy(save, TitanSlot.Bands, "chalk");
            string written = TitanSave.Parse(save.Serialize(), out _).Serialize();

            Assert.That(written, Does.Contain("\"owned\":[\"hat.crown\",\"shirt.gold\",\"racket.lime\",\"bands.chalk\"]"));
            Assert.That(save.Coins, Is.EqualTo(440), "lime was already owned");
        }
    }
}

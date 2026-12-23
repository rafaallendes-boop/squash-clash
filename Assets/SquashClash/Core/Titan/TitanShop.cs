using System;
using System.Collections.Generic;

namespace SquashClash.Core.Titan
{
    public enum TitanOrigin { Starter, Coins }

    // Something to wear. A piece, an id, where it comes from and what it costs: there is no room for a game effect.
    public readonly struct TitanItem
    {
        public readonly TitanSlot Slot;
        public readonly string Id;
        public readonly TitanOrigin Origin;
        public readonly int Price;

        public TitanItem(TitanSlot slot, string id, TitanOrigin origin, int price)
        {
            Slot = slot;
            Id = id;
            Origin = origin;
            Price = price;
        }
    }

    public enum TitanPurchase { Bought, AlreadyOwned, NotEnoughCoins, Unknown }

    // What can be worn and what it costs (spec 2026-12-22-my-titan-vestuario, section 3). Game coins only.
    public static class TitanShop
    {
        // In TitanSlot order: the starters of the catalog, then what is sold.
        private static readonly IReadOnlyList<TitanItem>[] All = Stock();

        public static IReadOnlyList<TitanItem> Items(TitanSlot slot) => All[(int)slot];

        public static bool Owns(TitanSave save, TitanSlot slot, string id) =>
            Find(slot, id, out var item) && (item.Origin == TitanOrigin.Starter || save.Owned.Contains(Key(slot, id)));

        // Pays, owns and wears it. Anything but Bought leaves the save as it was.
        public static TitanPurchase Buy(TitanSave save, TitanSlot slot, string id)
        {
            if (!Find(slot, id, out var item)) return TitanPurchase.Unknown;
            if (Owns(save, slot, id)) return TitanPurchase.AlreadyOwned;
            if (save.Coins < item.Price) return TitanPurchase.NotEnoughCoins;
            save.CoinsSpent += item.Price;
            save.Owned.Add(Key(slot, id));
            save.Look = save.Look.With(slot, id);
            return TitanPurchase.Bought;
        }

        // How a bought piece is written down.
        private static string Key(TitanSlot slot, string id) => slot.ToString().ToLowerInvariant() + "." + id;

        private static bool Find(TitanSlot slot, string id, out TitanItem found)
        {
            foreach (var item in Items(slot))
                if (item.Id == id)
                {
                    found = item;
                    return true;
                }
            found = default;
            return false;
        }

        private static IReadOnlyList<TitanItem>[] Stock()
        {
            var slots = (TitanSlot[])Enum.GetValues(typeof(TitanSlot));
            var stock = new IReadOnlyList<TitanItem>[slots.Length];
            foreach (var slot in slots)
            {
                var items = new List<TitanItem>();
                foreach (string id in TitanLookCatalog.Options(slot)) items.Add(new TitanItem(slot, id, TitanOrigin.Starter, 0));
                foreach (var (id, price) in Sold(slot)) items.Add(new TitanItem(slot, id, TitanOrigin.Coins, price));
                stock[(int)slot] = items.AsReadOnly();
            }
            return stock;
        }

        private static (string id, int price)[] Sold(TitanSlot slot)
        {
            switch (slot)
            {
                case TitanSlot.Shirt: return new[] { ("forest", 100), ("rust", 120), ("burgundy", 120), ("black", 150) };
                case TitanSlot.Shorts: return new[] { ("coral", 80), ("ochre", 80) };
                case TitanSlot.Racket: return new[] { ("crimson", 80), ("lime", 120), ("magenta", 160), ("violet", 200) };
                case TitanSlot.Shoes: return new[] { ("black", 60), ("coral", 90), ("yellow", 120), ("violet", 120) };
                case TitanSlot.Bands: return new[] { ("chalk", 60), ("yellow", 60), ("coral", 60) };
                case TitanSlot.Eyewear: return new[] { ("clear", 150), ("smoke", 220), ("amber", 220) };
                default: return Array.Empty<(string, int)>();
            }
        }
    }
}

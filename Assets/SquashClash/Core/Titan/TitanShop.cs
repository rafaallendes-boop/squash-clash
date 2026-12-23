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

    public static class TitanShop
    {
        public static IReadOnlyList<TitanItem> Items(TitanSlot slot) => Array.Empty<TitanItem>();

        public static bool Owns(TitanSave save, TitanSlot slot, string id) => false;

        public static TitanPurchase Buy(TitanSave save, TitanSlot slot, string id) => TitanPurchase.Unknown;
    }
}

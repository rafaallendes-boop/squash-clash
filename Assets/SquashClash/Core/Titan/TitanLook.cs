using System;
using System.Collections.Generic;

namespace SquashClash.Core.Titan
{
    public enum TitanSlot { Skin, Build, Hair, HairColor, Beard, Cut, Shirt, Shorts, Racket, Shoes, Bands, Eyewear }

    // The pieces a Titan is put together from. Ids only: nothing here can carry a game effect. The drawing owns the colours and shapes.
    public static class TitanLookCatalog
    {
        // The pieces everyone starts with, in TitanSlot order; the first id of each slot is the default. TitanShop sells the rest.
        private static readonly IReadOnlyList<string>[] All =
        {
            Array.AsReadOnly(new[] { "tan", "umber", "olive", "peach", "deep", "fair" }),
            Array.AsReadOnly(new[] { "medium", "slim", "strong" }),
            Array.AsReadOnly(new[] { "quiff", "curls", "crop", "bun" }),
            Array.AsReadOnly(new[] { "black", "brown", "auburn", "copper", "blond", "silver" }),
            Array.AsReadOnly(new[] { "no", "yes" }),
            Array.AsReadOnly(new[] { "classic", "runner", "attack", "tactic" }),
            Array.AsReadOnly(new[] { "teal", "amber", "red", "violet", "blue", "pink", "green", "navy" }),
            Array.AsReadOnly(new[] { "ink", "wine", "night", "plum" }),
            Array.AsReadOnly(new[] { "ember" }),
            Array.AsReadOnly(new[] { "white" }),
            Array.AsReadOnly(new[] { "kit" }),
            Array.AsReadOnly(new[] { "none" })
        };

        public static IReadOnlyList<string> Options(TitanSlot slot) => All[(int)slot];

        // Starters and paid pieces alike. A save from another build may name a piece this one does not have: draw the default instead.
        public static string Resolve(TitanSlot slot, string id)
        {
            foreach (var item in TitanShop.Items(slot))
                if (item.Id == id) return item.Id;
            return Options(slot)[0];
        }
    }

    public sealed class TitanLook
    {
        private readonly string[] ids;

        public static TitanLook Default { get; } = new TitanLook(Defaults());

        private TitanLook(string[] ids) => this.ids = ids;

        public string this[TitanSlot slot] => ids[(int)slot];

        public TitanLook With(TitanSlot slot, string id)
        {
            var copy = (string[])ids.Clone();
            copy[(int)slot] = TitanLookCatalog.Resolve(slot, id);
            return new TitanLook(copy);
        }

        private static string[] Defaults()
        {
            var slots = (TitanSlot[])Enum.GetValues(typeof(TitanSlot));
            var defaults = new string[slots.Length];
            foreach (var slot in slots) defaults[(int)slot] = TitanLookCatalog.Options(slot)[0];
            return defaults;
        }
    }
}

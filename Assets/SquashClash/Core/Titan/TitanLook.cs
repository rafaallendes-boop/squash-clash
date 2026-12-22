using System;
using System.Collections.Generic;

namespace SquashClash.Core.Titan
{
    public enum TitanSlot { Skin, Build, Hair, HairColor, Beard, Cut, Shirt, Shorts }

    public static class TitanLookCatalog
    {
        public static IReadOnlyList<string> Options(TitanSlot slot) => Array.Empty<string>();
        public static string Resolve(TitanSlot slot, string id) => "";
    }

    public sealed class TitanLook
    {
        public static TitanLook Default { get; } = new TitanLook();
        public string this[TitanSlot slot] => "";
        public TitanLook With(TitanSlot slot, string id) => this;
    }
}

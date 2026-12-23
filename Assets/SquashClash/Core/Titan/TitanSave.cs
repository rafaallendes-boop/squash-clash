using System;
using System.Collections.Generic;
using SquashClash.Core.Players;
using UnityEngine;

namespace SquashClash.Core.Titan
{
    public enum TitanSaveState { None, Ready, Broken, Newer }

    // Everything the Titan keeps (spec 2026-12-22-my-titan, section 5). The level and the ratings are worked out, never stored.
    public sealed class TitanSave
    {
        public const int Version = 2;
        public static readonly PlayerAttribute[] Attributes = (PlayerAttribute[])PlayerTraits.RadarAxes.Clone();
        // Only for a save whose name was lost; the screens always give one.
        private const string LostName = "Titan";

        public string Name;
        public bool Active;
        public TitanLook Look = TitanLook.Default;
        public int Xp, CoinsEarned, CoinsSpent, Matches, Wins, Drills;
        private readonly int[] points = new int[Attributes.Length];
        // The bought pieces, as TitanShop writes them down. Ids from another build stay: they may have been paid for.
        internal readonly List<string> Owned = new List<string>();

        public int Coins => Math.Max(0, CoinsEarned - CoinsSpent);
        public int Level => TitanLevel.Of(Xp);

        public int Points(PlayerAttribute a) => points[Array.IndexOf(Attributes, a)];

        public void AddPoints(PlayerAttribute a, int added)
        {
            int i = Array.IndexOf(Attributes, a);
            points[i] = Saturate((long)points[i] + added);
        }

        // 40 with no points, closing in on 99 without reaching it.
        public int Rating(PlayerAttribute a)
        {
            long p = Points(a);
            return 40 + (int)(59 * p / (p + 400));
        }

        internal static int Saturate(long value) => value > int.MaxValue ? int.MaxValue : value < 0 ? 0 : (int)value;

        [Serializable]
        private sealed class Header
        {
            public int version;
        }

        [Serializable]
        private sealed class Entry
        {
            public string id;
            public int value;
        }

        [Serializable]
        private sealed class LookData
        {
            public string skin, build, hair, hairColor, beard, cut, shirt, shorts, racket, shoes, bands, eyewear;
        }

        [Serializable]
        private sealed class FileData
        {
            public int version;
            public string name;
            public bool active;
            public LookData look;
            public List<string> owned;
            public int xp, coinsEarned, coinsSpent;
            public List<Entry> points;
            public int matches, wins, drills;
        }

        public string Serialize()
        {
            var data = new FileData
            {
                version = Version, name = Name, active = Active,
                look = new LookData
                {
                    skin = Look[TitanSlot.Skin], build = Look[TitanSlot.Build], hair = Look[TitanSlot.Hair],
                    hairColor = Look[TitanSlot.HairColor], beard = Look[TitanSlot.Beard], cut = Look[TitanSlot.Cut],
                    shirt = Look[TitanSlot.Shirt], shorts = Look[TitanSlot.Shorts], racket = Look[TitanSlot.Racket],
                    shoes = Look[TitanSlot.Shoes], bands = Look[TitanSlot.Bands], eyewear = Look[TitanSlot.Eyewear]
                },
                owned = Owned,
                xp = Xp, coinsEarned = CoinsEarned, coinsSpent = CoinsSpent, matches = Matches, wins = Wins, drills = Drills,
                points = new List<Entry>()
            };
            foreach (var axis in Attributes) data.points.Add(new Entry { id = axis.ToString(), value = Points(axis) });
            return JsonUtility.ToJson(data);
        }

        // Null unless Ready. A newer version is told apart first, whatever its shape, so it is never taken for damage and overwritten.
        public static TitanSave Parse(string text, out TitanSaveState state)
        {
            state = TitanSaveState.None;
            if (string.IsNullOrEmpty(text)) return null;
            state = TitanSaveState.Broken;
            FileData data;
            try
            {
                var header = JsonUtility.FromJson<Header>(text);
                if (header != null && header.version > Version) state = TitanSaveState.Newer;
                // Version 1 lacks only what 2 added, so it reads as it is.
                if (header == null || header.version < 1 || header.version > Version) return null;
                data = JsonUtility.FromJson<FileData>(text);
            }
            catch (ArgumentException)
            {
                return null;
            }

            var save = new TitanSave
            {
                Name = TitanName.Clean(data.name, LostName), Active = data.active,
                Xp = Saturate(data.xp), CoinsEarned = Saturate(data.coinsEarned), CoinsSpent = Saturate(data.coinsSpent),
                Matches = Saturate(data.matches), Wins = Saturate(data.wins), Drills = Saturate(data.drills)
            };
            var look = data.look ?? new LookData();
            save.Look = TitanLook.Default
                .With(TitanSlot.Skin, look.skin).With(TitanSlot.Build, look.build).With(TitanSlot.Hair, look.hair)
                .With(TitanSlot.HairColor, look.hairColor).With(TitanSlot.Beard, look.beard).With(TitanSlot.Cut, look.cut)
                .With(TitanSlot.Shirt, look.shirt).With(TitanSlot.Shorts, look.shorts).With(TitanSlot.Racket, look.racket)
                .With(TitanSlot.Shoes, look.shoes).With(TitanSlot.Bands, look.bands).With(TitanSlot.Eyewear, look.eyewear);
            if (data.owned != null)
                foreach (string bought in data.owned)
                    if (!save.Owned.Contains(bought)) save.Owned.Add(bought);
            // A paid piece is worn only once bought.
            foreach (TitanSlot slot in Enum.GetValues(typeof(TitanSlot)))
                if (!TitanShop.Owns(save, slot, save.Look[slot])) save.Look = save.Look.With(slot, TitanLookCatalog.Options(slot)[0]);
            if (data.points != null)
                foreach (var entry in data.points)
                    for (int i = 0; i < Attributes.Length; i++)
                        if (entry.id == Attributes[i].ToString()) save.points[i] = Saturate(entry.value);
            state = TitanSaveState.Ready;
            return save;
        }
    }
}

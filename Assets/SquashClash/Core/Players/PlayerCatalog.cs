using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace SquashClash.Core.Players
{
    public enum PlayerAttribute
    {
        Speed, Acceleration, Agility, Endurance, Reach,
        Control, Power, Forehand, Backhand, Drive, Volley, Drop, Lob, Deception,
        Anticipation, Positioning, Recovery, OpponentReading, ShotSelection,
        Focus, Resilience, Consistency
    }

    public sealed class PlayerProfile
    {
        private readonly int[] ratings;
        public string Id { get; }
        public string Name { get; }
        public string Identity { get; }
        public string Strength { get; }
        public string Weakness { get; }

        internal PlayerProfile(PlayerCatalog.Entry entry, int[] ratings)
        {
            Id = entry.id;
            Name = entry.name;
            Identity = entry.identity;
            Strength = entry.strength;
            Weakness = entry.weakness;
            this.ratings = ratings;
        }

        public int Rating(PlayerAttribute attribute) => ratings[(int)attribute];
    }

    public sealed class PlayerCatalog
    {
        public const string ReferenceId = "all-round";
        public const string RetrieverId = "retriever";
        public const string FinisherId = "finisher";
        public const string TacticianId = "tactician";
        public const int Neutral = 50;
        private readonly Dictionary<string, PlayerProfile> byId = new Dictionary<string, PlayerProfile>(StringComparer.Ordinal);
        public IReadOnlyList<PlayerProfile> Players { get; }

        [Serializable]
        internal sealed class Entry
        {
            public string id, name, identity, strength, weakness;
            public int[] ratings;
        }

        [Serializable]
        private sealed class FileData
        {
            public int version;
            public string[] axes;
            public Entry[] players;
        }

        public static PlayerCatalog Parse(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) throw new InvalidDataException("Missing player catalog.");
            return new PlayerCatalog(JsonUtility.FromJson<FileData>(json));
        }

        private PlayerCatalog(FileData data)
        {
            if (data == null || data.version != 1 || data.players == null)
                throw new InvalidDataException("Expected a V1 player catalog.");
            int count = Enum.GetValues(typeof(PlayerAttribute)).Length;
            if (data.axes == null || data.axes.Length != count)
                throw new InvalidDataException("The catalog must declare every attribute.");

            var axes = new PlayerAttribute[count];
            var seen = new HashSet<PlayerAttribute>();
            for (int i = 0; i < count; i++)
            {
                string key = data.axes[i];
                if (!Enum.TryParse(key, out axes[i]) || axes[i].ToString() != key ||
                    !Enum.IsDefined(typeof(PlayerAttribute), axes[i]) || !seen.Add(axes[i]))
                    throw new InvalidDataException("Invalid or duplicate attribute: " + key);
            }

            var players = new List<PlayerProfile>();
            foreach (var entry in data.players)
            {
                if (entry == null || string.IsNullOrWhiteSpace(entry.id) || entry.id.Trim() != entry.id ||
                    string.IsNullOrWhiteSpace(entry.name) || string.IsNullOrWhiteSpace(entry.identity) ||
                    string.IsNullOrWhiteSpace(entry.strength) || string.IsNullOrWhiteSpace(entry.weakness) ||
                    byId.ContainsKey(entry.id) || entry.ratings == null || entry.ratings.Length != count)
                    throw new InvalidDataException("Invalid player entry: " + entry?.id);

                var ratings = new int[count];
                for (int i = 0; i < count; i++)
                {
                    int score = entry.ratings[i];
                    if (score < 0 || score > 100 || (entry.id == ReferenceId && score != Neutral))
                        throw new InvalidDataException("Invalid rating: " + entry.id + "/" + axes[i]);
                    ratings[(int)axes[i]] = score;
                }
                if (ratings[(int)PlayerAttribute.Forehand] + ratings[(int)PlayerAttribute.Backhand] != 2 * Neutral)
                    throw new InvalidDataException("Forehand and backhand must add up to 100: " + entry.id);
                var player = new PlayerProfile(entry, ratings);
                players.Add(player);
                byId.Add(player.Id, player);
            }
            if (!byId.ContainsKey(ReferenceId)) throw new InvalidDataException("Missing reference player.");
            Players = players.AsReadOnly();
        }

        // Old installations and retired IDs always open on the reference player.
        public PlayerProfile Resolve(string id) =>
            id != null && byId.TryGetValue(id, out var player) ? player : byId[ReferenceId];
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using SquashClash.Core.Court;
using SquashClash.Core.Localization;
using UnityEngine;

namespace SquashClash.Core.Rally
{
    public enum WorldLandscape { Skyline, Foothills, Mountains, Coast, Pyramids }
    public enum WorldMetric { Perfects, Volleys, BoastWinners, PointStreak, Conceded, ForehandPoints, BackhandPoints }

    public sealed class WorldGoal
    {
        public string Id { get; }
        public WorldMetric Metric { get; }
        public int Target { get; }

        internal WorldGoal(WorldTourCatalog.Goal data, MatchFormat format, bool mastery, string stage)
        {
            if (data == null || !WorldTourCatalog.ValidId(data.id) || data.id == "win")
                throw new InvalidDataException("Missing or reserved objective ID in " + stage);
            Id = data.id;
            Metric = WorldTourCatalog.ReadEnum<WorldMetric>(data.metric, stage);
            Target = data.target;
            int game = format == MatchFormat.Eleven ? 11 : 7;
            int points = format == MatchFormat.BestOfThree ? 2 * game : game;
            // A winning player must not need to lose a point, force deuce or take a third game to meet a target.
            int limit = Metric == WorldMetric.PointStreak ? game : points;
            if (mastery != (Metric == WorldMetric.PointStreak || Metric == WorldMetric.Conceded)
                || Target < (Metric == WorldMetric.Conceded ? 0 : 1) || Target > limit)
                throw new InvalidDataException("Invalid objective or target in " + stage + "/" + Id);
        }
    }

    public sealed class WorldDestination
    {
        private readonly WorldTourCatalog.Tour data;
        public string Id => data.id;
        public string Country => data.country;
        public string Name => data.name.Current;
        public string Tagline => data.tagline.Current;
        public string Reward => data.reward.Current;
        public string Accent => data.accent;
        public WorldLandscape Landscape { get; }
        public int RequiredCups => data.requiredCups;
        public int FirstIndex { get; }
        public int Count => data.stages.Length;

        internal WorldDestination(WorldTourCatalog.Tour tour, int first)
        {
            data = tour;
            FirstIndex = first;
            Landscape = string.IsNullOrEmpty(tour.landscape) ? WorldLandscape.Skyline :
                WorldTourCatalog.ReadEnum<WorldLandscape>(tour.landscape, Id);
            if (string.IsNullOrWhiteSpace(Country) || !WorldTourCatalog.Bilingual(data.name)
                || !WorldTourCatalog.Bilingual(data.tagline) || !WorldTourCatalog.Bilingual(data.reward)
                || data.stages == null || Count < 1 || Accent == null || Accent.Length != 7
                || Accent[0] != '#' || !ColorUtility.TryParseHtmlString(Accent, out _))
                throw new InvalidDataException("Incomplete destination " + Id);
            // Dependencies are ordered. A gate may only draw on earlier stages, leaving at least one optional cup.
            if (first == 0 ? RequiredCups != 0 : RequiredCups <= first || RequiredCups >= first * 3)
                throw new InvalidDataException("Unreachable or trivial cup gate for " + Id);
        }
    }

    public sealed class WorldStage
    {
        private readonly WorldTourCatalog.Stage data;
        public string Id => data.id;
        public int LegacyNumber => data.legacy;
        public int TourIndex { get; }
        public CareerStage Match { get; }
        public MatchFormat Format { get; }
        public WorldGoal Technical { get; }
        public WorldGoal Mastery { get; }

        internal WorldDestination Tour { get; }
        internal CourtThemeId Venue { get; }
        internal RivalPersonaId Persona { get; }
        internal double Accuracy { get; }
        internal bool Champion { get; }
        internal CareerStage Legacy => LegacyNumber == 0 ? null : CareerLadder.Stages[LegacyNumber - 1];
        internal string City => Legacy?.City ?? data.city.Current;
        internal string Event => Legacy?.Event ?? data.@event.Current;
        internal string Scout => Legacy?.Scout ?? data.scout.Current;
        internal string Quote => Legacy?.Quote ?? data.quote?.Current ?? "";

        internal WorldStage(WorldTourCatalog.Stage entry, WorldTourCatalog.Opponent rival, WorldDestination tour, int tourIndex, int index)
        {
            data = entry;
            Tour = tour;
            TourIndex = tourIndex;
            Format = WorldTourCatalog.ReadEnum<MatchFormat>(data.format, Id);
            Venue = WorldTourCatalog.ReadEnum<CourtThemeId>(data.venue, Id);
            Technical = new WorldGoal(data.technical, Format, false, Id);
            Mastery = new WorldGoal(data.mastery, Format, true, Id);
            if (Technical.Id == Mastery.Id) throw new InvalidDataException("Duplicate objective in " + Id);

            Champion = index == tour.FirstIndex + tour.Count - 1;
            Persona = rival.Persona;
            Accuracy = rival.Accuracy;
            // Only featured rivals use a custom brain in the director. OwnsTheT includes Santi's signature animation.
            bool featured = Champion || Persona != RivalPersonaId.None;
            if ((!featured && Accuracy != 1) || (Persona == RivalPersonaId.OwnsTheT && LegacyNumber != 4)
                || (Persona == RivalPersonaId.Champion && Format != MatchFormat.BestOfThree))
                throw new InvalidDataException("Profile incompatible with stage " + Id);

            var old = Legacy;
            if (old == null && (string.IsNullOrWhiteSpace(data.rival) || !WorldTourCatalog.Bilingual(data.city)
                || !WorldTourCatalog.Bilingual(data.@event) || !WorldTourCatalog.Bilingual(data.scout)
                || (featured && !WorldTourCatalog.Bilingual(data.quote))))
                throw new InvalidDataException("Incomplete rival in " + Id);
            if (old != null && featured && !old.IsBossMatch)
                throw new InvalidDataException("Missing legacy rival quote in " + Id);

            // Reuse the original object when all its match settings agree. A retuned stage still retains its identity and texts.
            bool unchanged = old != null && old.Number == index + 1 && old.Chapter == tourIndex + 1 && old.IsBoss == Champion
                && old.IsBossMatch == featured && old.Format == Format && old.Venue == Venue
                && old.Style == rival.Style && old.Level == rival.Level && Math.Abs(old.Accuracy - Accuracy) < 1e-10
                && (RivalPersona.For(old)?.Id ?? RivalPersonaId.None) == Persona;
            Match = unchanged ? old : new CareerStage(this, index + 1, old?.Rival ?? data.rival, rival.Style, rival.Level);
        }
    }

    // WorldTour.json follows the player catalog convention. The runtime consumes a validated, read-only snapshot.
    public sealed class WorldTourCatalog
    {
        private static WorldTourCatalog cached;
        public static WorldTourCatalog Default => cached ??= Parse(Resources.Load<TextAsset>("WorldTour")?.text);
        public int Version { get; }
        public IReadOnlyList<WorldDestination> Tours { get; }
        public IReadOnlyList<WorldStage> Stages { get; }

        [Serializable] internal sealed class Text
        {
            public string es, en;
            public string Current => Loc.Current == Language.English ? en : es;
        }
        [Serializable] internal sealed class Goal
        {
            public string id, metric;
            public int target;
        }
        [Serializable] internal sealed class Stage
        {
            public string id, profile, format, venue, rival;
            public int legacy;
            public Text city, @event, scout, quote;
            public Goal technical, mastery;
        }
        [Serializable] internal sealed class Tour
        {
            public string id, country, accent, landscape;
            public Text name, tagline, reward;
            public int requiredCups;
            public Stage[] stages;
        }
        [Serializable] internal sealed class Profile
        {
            public string id, style, level, persona;
            public double accuracyPermille;
        }
        [Serializable] internal sealed class FileData
        {
            public int version;
            public Tour[] tours;
            public Profile[] profiles;
        }

        internal readonly struct Opponent
        {
            public readonly AiLevel Level;
            public readonly RivalStyleId Style;
            public readonly RivalPersonaId Persona;
            public readonly double Accuracy;
            public Opponent(AiLevel level, RivalStyleId style, RivalPersonaId persona, double accuracy)
            {
                Level = level;
                Style = style;
                Persona = persona;
                Accuracy = accuracy;
            }
        }

        public static WorldTourCatalog Parse(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) throw new InvalidDataException("Missing WorldTour.json.");
            FileData data;
            try { data = JsonUtility.FromJson<FileData>(json); }
            catch (ArgumentException error) { throw new InvalidDataException("Malformed WorldTour.json.", error); }
            if (data == null || data.version < 1 || data.tours == null || data.profiles == null)
                throw new InvalidDataException("Missing content version, destinations or profiles.");
            return new WorldTourCatalog(data);
        }

        private WorldTourCatalog(FileData data)
        {
            Version = data.version;
            var opponents = new Dictionary<string, Opponent>(StringComparer.Ordinal);
            foreach (var profile in data.profiles)
            {
                if (!ValidId(profile?.id) || opponents.ContainsKey(profile.id)
                    || !(profile.accuracyPermille >= 750 && profile.accuracyPermille <= 1000))
                    throw new InvalidDataException("Invalid or duplicate opponent profile " + profile?.id);
                opponents.Add(profile.id, new Opponent(ReadEnum<AiLevel>(profile.level, profile.id),
                    ReadEnum<RivalStyleId>(profile.style, profile.id), ReadEnum<RivalPersonaId>(profile.persona, profile.id),
                    profile.accuracyPermille / 1000));
            }
            var tours = new List<WorldDestination>();
            var stages = new List<WorldStage>();
            var tourIds = new HashSet<string>();
            var stageIds = new HashSet<string>();
            var mapped = new HashSet<int>();
            foreach (var tour in data.tours)
            {
                if (!ValidId(tour?.id) || !tourIds.Add(tour.id))
                    throw new InvalidDataException("Invalid or duplicate destination " + tour?.id);
                var destination = new WorldDestination(tour, stages.Count);
                foreach (var stage in tour.stages)
                {
                    if (!ValidId(stage?.id) || !stageIds.Add(stage.id) || !ValidId(stage.profile)
                        || !opponents.TryGetValue(stage.profile, out var opponent))
                        throw new InvalidDataException("Invalid stage or profile in " + tour.id + "/" + stage?.id);
                    if (stage.legacy < 0 || stage.legacy > CareerLadder.Stages.Count || (stage.legacy != 0 && !mapped.Add(stage.legacy)))
                        throw new InvalidDataException("Invalid or duplicate legacy link in " + stage.id);
                    stages.Add(new WorldStage(stage, opponent, destination, tours.Count, stages.Count));
                }
                tours.Add(destination);
            }
            if (mapped.Count != CareerLadder.Stages.Count)
                throw new InvalidDataException("Every original stage needs one migration link.");
            Tours = tours.AsReadOnly();
            Stages = stages.AsReadOnly();
        }

        internal static bool ValidId(string id)
        {
            if (string.IsNullOrEmpty(id) || id.Length > 48) return false;
            foreach (char c in id)
                if (!(c >= 'a' && c <= 'z' || c >= '0' && c <= '9' || c == '-')) return false;
            return true;
        }

        internal static bool Bilingual(Text text) =>
            !string.IsNullOrWhiteSpace(text?.es) && !string.IsNullOrWhiteSpace(text.en);

        internal static T ReadEnum<T>(string value, string owner) where T : struct, Enum
        {
            if (!Enum.TryParse(value, out T result) || !Enum.IsDefined(typeof(T), result) || result.ToString() != value)
                throw new InvalidDataException("Invalid " + typeof(T).Name + " in " + owner + ": " + value);
            return result;
        }
    }
}

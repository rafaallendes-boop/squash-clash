using System;
using System.Collections.Generic;
using SquashClash.Core.Court;
using SquashClash.Core.Localization;
using SquashClash.Core.Players;

namespace SquashClash.Core.Rally
{
    // The three poses of §7, in the order a matching pair moves the player along, and after them a boss's own (spec 2026-12-22-jefes-personalidad).
    public enum MatchIntroStance { CrossedArms, RacketSpin, WarmUpHops, OwnsTheT }

    public sealed class MatchIntroSide
    {
        // The line above the name: a career rival's given name, empty otherwise.
        public string FirstName { get; internal set; } = "";
        public string Name { get; internal set; } = "";
        public string Detail { get; internal set; } = "";
        // The catalog profile the figure is dressed with and the bars read.
        public string ProfileId { get; internal set; } = "";
        public MatchIntroStance Stance { get; internal set; }
    }

    public readonly struct MatchIntroBar
    {
        public readonly PlayerAttribute Attribute;
        public readonly string Label;
        public readonly int Player, Rival;
        public MatchIntroBar(PlayerAttribute attribute, string label, int player, int rival)
        { Attribute = attribute; Label = label; Player = player; Rival = rival; }
    }

    // Match intro (spec 2026-12-21-match-intro-vs-psa, §3, §7 and §8): everything the screen shows, read in the current language when
    // it is built. The attributes of the bars come from the caller.
    public sealed class MatchIntroCard
    {
        // The band: the court in a classic match, the tournament in a career one, and the format.
        public string Place { get; private set; }
        public string Format { get; private set; }
        public string Versus { get; private set; }
        public string Skip { get; private set; }
        // The sub-boss's line, empty otherwise.
        public string Quote { get; private set; } = "";
        public CourtThemeId Court { get; private set; }
        public RivalStyleId Style { get; private set; }
        public AiLevel Level { get; private set; }
        public MatchIntroSide Player { get; } = new MatchIntroSide();
        public MatchIntroSide Rival { get; } = new MatchIntroSide();
        public IReadOnlyList<MatchIntroBar> Bars { get; private set; }

        // player null: a match with no profile, which plays and looks like the reference player.
        public static MatchIntroCard Classic(PlayerCatalog catalog, PlayerProfile player, RivalStyleId style, AiLevel level,
            MatchFormat format, CourtThemeId court, IReadOnlyList<PlayerAttribute> bars, string playerName = null)
        {
            var card = Build(catalog, player, style, level, format, court, bars, playerName);
            card.Place = CourtThemes.DisplayName(court);
            card.Rival.Name = Loc.Get("vs.rival");
            return card;
        }

        public static MatchIntroCard Career(PlayerCatalog catalog, PlayerProfile player, CareerStage stage,
            IReadOnlyList<PlayerAttribute> bars, string playerName = null)
        {
            var card = Build(catalog, player, stage.Style, stage.Level,
                stage.BestOfThree ? MatchFormat.BestOfThree : MatchFormat.Seven, stage.Venue, bars, playerName);
            card.Place = stage.Event;
            int space = stage.Rival.IndexOf(' ');
            card.Rival.FirstName = space < 0 ? "" : stage.Rival.Substring(0, space);
            card.Rival.Name = stage.Rival.Substring(space + 1);
            if (BossGestures.Has(stage))
            {
                card.Rival.Stance = MatchIntroStance.OwnsTheT;
                card.Player.Stance = StanceForProfile(card.Player.ProfileId);
            }
            if (stage.IsMiniBoss) card.Quote = Loc.Get("career.quote." + stage.Number);
            return card;
        }

        // What a style is dressed with: the rule of PlaceholderPlayers.DressForMatch.
        public static string RivalProfileId(RivalStyleId style) => style == RivalStyleId.Definidor ? PlayerCatalog.FinisherId :
            style == RivalStyleId.Fondista ? PlayerCatalog.RetrieverId : PlayerCatalog.ReferenceId;

        private static MatchIntroStance StanceForProfile(string id) => id == PlayerCatalog.FinisherId ? MatchIntroStance.RacketSpin :
            id == PlayerCatalog.RetrieverId ? MatchIntroStance.WarmUpHops : MatchIntroStance.CrossedArms;

        private static MatchIntroStance StanceForStyle(RivalStyleId style) => style == RivalStyleId.Definidor ? MatchIntroStance.RacketSpin :
            style == RivalStyleId.Fondista ? MatchIntroStance.WarmUpHops : MatchIntroStance.CrossedArms;

        private static MatchIntroCard Build(PlayerCatalog catalog, PlayerProfile player, RivalStyleId style, AiLevel level,
            MatchFormat format, CourtThemeId court, IReadOnlyList<PlayerAttribute> bars, string playerName)
        {
            var mine = player ?? catalog.Resolve(PlayerCatalog.ReferenceId);
            var theirs = catalog.Resolve(RivalProfileId(style));
            var card = new MatchIntroCard
            {
                Court = court, Style = style, Level = level,
                Format = Loc.Get(format == MatchFormat.Eleven ? "matchSetup.eleven" :
                    format == MatchFormat.BestOfThree ? "matchSetup.bestOfThree" : "matchSetup.seven"),
                Versus = Loc.Get("vs.versus"),
                Skip = Loc.Get("career.skip")
            };
            // playerName: a name of the player's own instead of «You».
            card.Player.Name = playerName ?? Loc.Get("vs.you");
            card.Player.Detail = Loc.Get("picker." + mine.Id + ".name");
            card.Player.ProfileId = mine.Id;
            card.Rival.Detail = RivalStyle.DisplayName(style) + ", " + CareerLadder.LevelName(level);
            card.Rival.ProfileId = theirs.Id;
            // The rival keeps its pose; a matching player takes the next one.
            var stance = StanceForProfile(mine.Id);
            card.Rival.Stance = StanceForStyle(style);
            card.Player.Stance = stance == card.Rival.Stance ? (MatchIntroStance)(((int)stance + 1) % 3) : stance;
            var rows = new MatchIntroBar[bars.Count];
            for (int i = 0; i < rows.Length; i++)
                rows[i] = new MatchIntroBar(bars[i], Loc.Get("trait." + bars[i].ToString().ToLowerInvariant()),
                    mine.Rating(bars[i]), theirs.Rating(bars[i]));
            card.Bars = rows;
            return card;
        }
    }
}

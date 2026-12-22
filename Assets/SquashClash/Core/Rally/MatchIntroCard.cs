using System;
using System.Collections.Generic;
using SquashClash.Core.Court;
using SquashClash.Core.Players;

namespace SquashClash.Core.Rally
{
    public enum MatchIntroStance { CrossedArms, RacketSpin, WarmUpHops }

    public sealed class MatchIntroSide
    {
        public string FirstName { get; internal set; } = "";
        public string Name { get; internal set; } = "";
        public string Detail { get; internal set; } = "";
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

    public sealed class MatchIntroCard
    {
        public string Place { get; private set; } = "";
        public string Format { get; private set; } = "";
        public string Versus { get; private set; } = "";
        public string Skip { get; private set; } = "";
        public string Quote { get; private set; } = "";
        public CourtThemeId Court { get; private set; }
        public RivalStyleId Style { get; private set; }
        public AiLevel Level { get; private set; }
        public MatchIntroSide Player { get; } = new MatchIntroSide();
        public MatchIntroSide Rival { get; } = new MatchIntroSide();
        public IReadOnlyList<MatchIntroBar> Bars { get; private set; } = Array.Empty<MatchIntroBar>();

        public static MatchIntroCard Classic(PlayerCatalog catalog, PlayerProfile player, RivalStyleId style, AiLevel level,
            MatchFormat format, CourtThemeId court, IReadOnlyList<PlayerAttribute> bars) => new MatchIntroCard();

        public static MatchIntroCard Career(PlayerCatalog catalog, PlayerProfile player, CareerStage stage,
            IReadOnlyList<PlayerAttribute> bars) => new MatchIntroCard();
    }
}

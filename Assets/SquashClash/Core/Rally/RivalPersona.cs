using System;
namespace SquashClash.Core.Rally
{
    // Rival personalities (spec docs/superpowers/specs/2026-12-22-rivales-con-personalidad.md). A persona is a layer over a stage's style:
    // it changes only how the rival chooses (the RivalStyle weights), never noise, reach, physics, rules, timing or what the rival knows,
    // exactly like a style (spec 2026-11-19, 11.2). Its values live here, outside RallyParams, so the RallyParams hash does not move.
    public enum RivalPersonaId { None, OwnsTheT, FrontAttacker, Reader, Champion }
    // Base: the persona's own weights. Hot: Santi on a run. Reckless: Cote two points down. Reading: Nate has read a deep opponent.
    // Patient, Attacking, Decider: Lucho's plan for games 1, 2 and 3. Clutch: Lucho on his own game ball.
    public enum RivalPersonaMode { Base, Hot, Reckless, Reading, Patient, Attacking, Decider, Clutch }

    // What a persona reads before a point: the current game from the rival's side, the games, the runs of consecutive points, the game's
    // rule (to tell a game ball) and the rival's read of how often the opponent plays deep (RivalAi.OpponentRead).
    public readonly struct PersonaSituation
    {
        public readonly int Own, Opponent, OwnGames, OpponentGames, OwnRun, OpponentRun, Target, Margin;
        public readonly bool BestOfThree;
        public readonly double OpponentRead;
        public PersonaSituation(int own, int opponent, int ownGames, int opponentGames, int ownRun, int opponentRun, int target, int margin, bool bestOfThree, double opponentRead)
        {
            Own = own; Opponent = opponent; OwnGames = ownGames; OpponentGames = opponentGames; OwnRun = ownRun; OpponentRun = opponentRun;
            Target = target; Margin = margin; BestOfThree = bestOfThree; OpponentRead = opponentRead;
        }
        // 1-based number of the game being played.
        public int Game => OwnGames + OpponentGames + 1;
        // The rival wins the game with the next point.
        public bool OwnGameBall => Own + 1 >= Target && Own + 1 - Opponent >= Margin;
    }

    public sealed class RivalPersona
    {
        public RivalPersonaId Id { get; }
        private RivalPersona(RivalPersonaId id) { Id = id; }
        // RED skeleton (TDD): the surface the tests need, without behaviour.
        public static RivalPersona Get(RivalPersonaId id) => id == RivalPersonaId.None ? null : new RivalPersona(id);
        public static RivalPersona For(CareerStage stage) => null;
        public const int HotRun = 2;
        public const int RecklessDeficit = 2;
        public const double ReadingFrom = .75;
        public RivalPersonaMode Mode(in PersonaSituation s) => RivalPersonaMode.Base;
        public RivalStyle Apply(in RivalStyle style, in PersonaSituation s) => style;
    }

    // Runs of consecutive points for the personas (Santi's run). A point with no winner is replayed and changes nothing.
    public sealed class PersonaRuns
    {
        public int Rival { get; private set; }
        public int Human { get; private set; }
        public void Reset() { Rival = Human = 0; }
        public void OnPoint(PlayerId? winner)
        {
            // RED skeleton (TDD): not counted yet.
        }
        // The situation from the rival's side, with the match as it stands before the point (after BeginNextGame).
        public PersonaSituation Situation(MatchScore match, double opponentRead)
            => new PersonaSituation(match.Rival, match.Human, match.RivalGames, match.HumanGames, Rival, Human, match.Target, match.Margin, match.BestOfThree, opponentRead);
    }
}

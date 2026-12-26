using System;
namespace SquashClash.Core.Rally
{
    // Rival personalities (spec docs/superpowers/specs/2026-12-22-rivales-con-personalidad.md). A persona is a layer over a stage's style:
    // it changes only how the rival chooses (the RivalStyle weights), never noise, reach, physics, rules, timing or what the rival knows,
    // exactly like a style (spec 2026-11-19, 11.2). Its values live here, outside RallyParams, so the RallyParams hash does not move.
    public enum RivalPersonaId { None, OwnsTheT, FrontAttacker, Reader, Champion, Mover, MidcourtAttacker, Volleyer, Marathoner }
    // Base: the persona's own weights. Hot: Santi on a run. Reckless: Cote two points down. Reading: Nate has read a deep opponent.
    // Patient, Attacking, Decider: Lucho's plan for games 1, 2 and 3 (Decider is his base weights on purpose: the champion as he is).
    // Clutch: Lucho on his own game ball.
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

        private static readonly RivalPersona OwnsTheTPersona = new RivalPersona(RivalPersonaId.OwnsTheT);
        private static readonly RivalPersona FrontAttackerPersona = new RivalPersona(RivalPersonaId.FrontAttacker);
        private static readonly RivalPersona ReaderPersona = new RivalPersona(RivalPersonaId.Reader);
        private static readonly RivalPersona ChampionPersona = new RivalPersona(RivalPersonaId.Champion);
        private static readonly RivalPersona MoverPersona = new RivalPersona(RivalPersonaId.Mover);
        private static readonly RivalPersona MidcourtAttackerPersona = new RivalPersona(RivalPersonaId.MidcourtAttacker);
        private static readonly RivalPersona VolleyerPersona = new RivalPersona(RivalPersonaId.Volleyer);
        private static readonly RivalPersona MarathonerPersona = new RivalPersona(RivalPersonaId.Marathoner);

        public static RivalPersona Get(RivalPersonaId id)
        {
            switch (id)
            {
                case RivalPersonaId.OwnsTheT: return OwnsTheTPersona;
                case RivalPersonaId.FrontAttacker: return FrontAttackerPersona;
                case RivalPersonaId.Reader: return ReaderPersona;
                case RivalPersonaId.Champion: return ChampionPersona;
                case RivalPersonaId.Mover: return MoverPersona;
                case RivalPersonaId.MidcourtAttacker: return MidcourtAttackerPersona;
                case RivalPersonaId.Volleyer: return VolleyerPersona;
                case RivalPersonaId.Marathoner: return MarathonerPersona;
                default: return null;
            }
        }

        // The four chapter bosses and, one habit each and no modes, the four mini-bosses (spec 2026-12-22-jefes-personalidad, §4.2). Every
        // ordinary stage has none and decides as before.
        public static RivalPersona For(CareerStage stage)
        {
            if (stage == null) return null;
            if (stage.ConfiguredPersona is RivalPersonaId id) return Get(id);
            switch (stage.Number)
            {
                case 3: return MoverPersona;         // Pancho Sanhueza: «Si me das la T, te hago correr.»
                case 4: return OwnsTheTPersona;      // Santi Tongoy: «Déjame la T, chico»
                case 7: return MidcourtAttackerPersona; // Tomi Peralta: «A la primera, ataco.»
                case 8: return FrontAttackerPersona; // Cote Errázuriz
                case 11: return VolleyerPersona;     // Marcus Reed: «En el muelle mando yo.»
                case 12: return ReaderPersona;       // Nate Holloway
                case 15: return MarathonerPersona;   // Leo Cruz: «Llego a todas.»
                case 16: return ChampionPersona;     // Lucho Paredes, the best-of-three final
                default: return null;
            }
        }

        // Thresholds (DELEGADA a Claude, 22 dic; spec §2).
        public const int HotRun = 2;
        public const int RecklessDeficit = 2;
        public const double ReadingFrom = .75;

        public RivalPersonaMode Mode(in PersonaSituation s)
        {
            switch (Id)
            {
                case RivalPersonaId.OwnsTheT: return s.OwnRun >= HotRun ? RivalPersonaMode.Hot : RivalPersonaMode.Base;
                case RivalPersonaId.FrontAttacker: return s.Opponent - s.Own >= RecklessDeficit ? RivalPersonaMode.Reckless : RivalPersonaMode.Base;
                case RivalPersonaId.Reader: return s.OpponentRead >= ReadingFrom ? RivalPersonaMode.Reading : RivalPersonaMode.Base;
                case RivalPersonaId.Champion:
                    if (s.OwnGameBall) return RivalPersonaMode.Clutch;
                    return GamePlan(s);
                default: return RivalPersonaMode.Base;
            }
        }

        private static RivalPersonaMode GamePlan(in PersonaSituation s)
            => s.Game <= 1 ? RivalPersonaMode.Patient : s.Game == 2 ? RivalPersonaMode.Attacking : RivalPersonaMode.Decider;

        // The style this rival plays the point with. Absolute values, set over the stage's style (Completo for the four chapter bosses; a
        // mini-boss's own Fondista or Definidor, of which he changes only his habit).
        public RivalStyle Apply(in RivalStyle style, in PersonaSituation s)
        {
            var k = new Knobs(style);
            var mode = Mode(s);
            switch (Id)
            {
                case RivalPersonaId.OwnsTheT:
                    // On the T and after the volley. Pushed behind the T he is a plain Completo: his weakness is the deep, high ball.
                    k.Wait = 0; k.VolleyBias = .4; k.VolleyMinK = .05; k.VolleySteal = 1;
                    if (mode == RivalPersonaMode.Hot) { k.VolleyBias = .9; k.AttackAhead = 1.5; }
                    break;
                case RivalPersonaId.FrontAttacker:
                    // In front of the T he attacks (drop and low shots); from the back he plays like the Completo. Two down, he goes for broke.
                    k.AttackAhead = 2.2; k.DropZone = .5; k.Drop = 1.4;
                    if (mode == RivalPersonaMode.Reckless) { k.Risk = .5; k.AttackBase = .6; }
                    break;
                case RivalPersonaId.Reader:
                    // Varied play leaves him a plain Completo. A predictable deep game is read: he waits for it behind the T, answers long with long
                    // and is never rushed into a forced reply (Defense); after a short ball he goes back to his wait, not up to the T (Cover), where
                    // the next deep ball passed him. Two-wall shots only now and then: from the corner they gave points back (PO, 22 Dec).
                    if (mode == RivalPersonaMode.Reading) { k.Wait = .75; k.Long = 1.4; k.Boast = .5; k.Defense = 0; k.Cover = 0; }
                    break;
                case RivalPersonaId.Champion:
                    // Every corner (away weight) and more attack the further up he strikes; one plan per game, safe on his game ball.
                    k.Away = 1.2; k.AttackAhead = 1.8;
                    switch (GamePlan(s))
                    {
                        case RivalPersonaMode.Patient: k.Long = 1.3; k.Risk = 1.4; k.Drop = .9; break;
                        case RivalPersonaMode.Attacking: k.AttackBase = .5; k.Drop = 1.5; k.VolleyBias = 0; break;
                    }
                    if (mode == RivalPersonaMode.Clutch) k.Risk += .5;
                    break;
                case RivalPersonaId.Mover:
                    // Looks for the side you are not on. He keeps the Fondista's wait, so short balls still hurt him.
                    k.Away = 2.5;
                    break;
                case RivalPersonaId.MidcourtAttacker:
                    // The drop stays open two metres behind the T instead of one; from the back corner he is the plain Definidor.
                    k.DropZone = 2;
                    break;
                case RivalPersonaId.Volleyer:
                    // Takes early almost everything offered. A ball over him is never offered, so high lobs still pass him.
                    k.VolleyBias = 1.6; k.VolleySteal = 1; k.VolleyMinK = 0;
                    break;
                case RivalPersonaId.Marathoner:
                    // Waits deeper and keeps the point long; the drop is what takes him out of the back. Wait .7 is exactly the lower bound of
                    // criterion 17 (0.2 m over the Fondista): at .9 the semifinal came out far harder than the final (spec §4.4 calibration).
                    k.Wait = .7; k.Long = 1.7;
                    break;
            }
            return k.Build(style.Id);
        }

        // A mutable copy of a RivalStyle's weights, in the constructor's order.
        private sealed class Knobs
        {
            public double Long, Away, Time, Drop, Risk, Defense, DropSlack, DropZone, AttackBase, AttackAhead, VolleyBias, VolleyMinK, VolleySteal, Wait, Cover, Boast;
            public Knobs(in RivalStyle s)
            {
                Long = s.LongWeight; Away = s.AwayWeight; Time = s.TimeWeight; Drop = s.DropWeight; Risk = s.RiskAversion; Defense = s.DefenseSlackS;
                DropSlack = s.DropMinSlackS; DropZone = s.DropZoneAhead; AttackBase = s.AttackBase; AttackAhead = s.AttackAhead; VolleyBias = s.VolleyBias;
                VolleyMinK = s.VolleyMinKS; VolleySteal = s.VolleySteal; Wait = s.WaitBehindT; Cover = s.CoverDepth; Boast = s.BoastWeight;
            }
            public RivalStyle Build(RivalStyleId id)
                => new RivalStyle(id, Long, Away, Time, Drop, Risk, Defense, DropSlack, DropZone, AttackBase, AttackAhead, VolleyBias, VolleyMinK, VolleySteal, Wait, Cover, Boast);
        }
    }

    // Runs of consecutive points for the personas (Santi's run). A point with no winner is replayed and changes nothing.
    public sealed class PersonaRuns
    {
        public int Rival { get; private set; }
        public int Human { get; private set; }
        public void Reset() { Rival = Human = 0; }
        public void OnPoint(PlayerId? winner)
        {
            if (!winner.HasValue) return;
            if (winner.Value == PlayerId.Rival) { Rival++; Human = 0; }
            else { Human++; Rival = 0; }
        }
        // The situation from the rival's side for the point to come. In the pause of a finished game the score still shows that game
        // (BeginNextGame clears it when the next point starts), so the point to come is read as the new game's 0-0; the match is not touched.
        public PersonaSituation Situation(MatchScore match, double opponentRead)
        {
            bool newGame = match.BetweenGames;
            return new PersonaSituation(newGame ? 0 : match.Rival, newGame ? 0 : match.Human, match.RivalGames, match.HumanGames, Rival, Human,
                match.Target, match.Margin, match.BestOfThree, opponentRead);
        }
    }
}

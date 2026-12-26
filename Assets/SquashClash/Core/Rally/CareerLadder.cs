using System.Collections.Generic;
using SquashClash.Core.Court;
using SquashClash.Core.Localization;
namespace SquashClash.Core.Rally
{
    public enum CareerStageState { Locked, Open, Won }
    // What one finished match did to the ladder. None: it did not count (a locked or unknown stage).
    public enum CareerOutcome { None, Lost, StageWon, Champion, WonAgain }
    // One stage of «Camino a Los Ángeles»: a rival at a fixed style and level, at an event in a city.
    public sealed class CareerStage
    {
        private readonly WorldStage world;
        private readonly string city, spanishEvent;
        public readonly int Number;
        public readonly string Rival;
        public readonly RivalStyleId Style;
        public readonly AiLevel Level;
        public string City => world?.City ?? city;
        public string Event => world?.Event ?? (Loc.Has("career.event." + Number) ? Loc.Get("career.event." + Number) : spanishEvent);
        public string Scout => world?.Scout ?? Loc.Get("career.scout." + Number);
        public string Quote => world?.Quote ?? (IsBossMatch ? Loc.Get("career.quote." + Number) : "");
        public CourtThemeId Court => world?.Legacy?.Court ?? world?.Venue ?? CourtThemes.ForStage(Number - 1);
        public CourtThemeId Venue => world?.Venue ?? (BestOfThree ? CourtThemeId.Show : Court);
        public int Chapter => world != null ? world.TourIndex + 1 : (Number - 1) / CareerLadder.StagesPerChapter + 1;
        public string ChapterName => world?.Tour.Name ?? Loc.Get("career.chapter." + Chapter);
        public MatchFormat Format => world?.Format ?? (Number == CareerLadder.Stages.Count ? MatchFormat.BestOfThree : MatchFormat.Seven);
        public bool BestOfThree => Format == MatchFormat.BestOfThree;
        public bool IsBoss => world?.Champion ?? (BestOfThree || Number % CareerLadder.StagesPerChapter == 0);
        public bool IsMiniBoss => !IsBoss && (world != null ? world.Persona != RivalPersonaId.None : CareerLadder.Stages[Number].IsBoss);
        public bool IsBossMatch => IsBoss || IsMiniBoss;
        internal RivalPersonaId? ConfiguredPersona => world?.Persona;

        // Keep the original crowd curve and cap later events at the Los Angeles final's volume.
        public float CrowdScale => world != null ? world.Legacy?.CrowdScale ?? (IsBoss ? 1.08f : IsMiniBoss ? 1.06f : 1.02f)
            : Number <= 8 ? .68f + .05f * (Number - (Chapter - 1) - (IsBoss ? 1f : IsMiniBoss ? .5f : 0f))
            : .98f + .0125f * (Number - 8);

        private static readonly double[] BossFactors = { .85, .80, .775, .75 };
        internal double Accuracy => world?.Accuracy ?? (!IsBossMatch ? 1 :
            IsMiniBoss ? (1 + BossFactors[Chapter - 1]) / 2 : BossFactors[Chapter - 1]);

        // The per-point brain receives this value. The shared style and match parameters stay intact.
        public AiDifficulty Difficulty(RallyParams p)
        {
            var d = RivalStyle.Difficulty(p, Style, Level);
            if (!IsBossMatch) return d;
            double factor = Accuracy;
            return new AiDifficulty(d.PerceptionS, d.StanceSigma, d.AimSigma * factor,
                d.PowerSigma * factor, d.TimingSigmaMs, d.Temperature);
        }

        public CareerStage(int number, string @event, string city, string rival, RivalStyleId style, AiLevel level)
        {
            Number = number;
            spanishEvent = @event;
            this.city = city;
            Rival = rival;
            Style = style;
            Level = level;
        }

        internal CareerStage(WorldStage world, int number, string rival, RivalStyleId style, AiLevel level)
            : this(number, null, null, rival, style, level) => this.world = world;
    }
    // «Camino a Los Ángeles» (spec 2026-12-11-camino-a-lima, grown by 2026-12-21-camino-los-angeles-expansion): sixteen matches in four chapters, from
    // the club to the final in Los Ángeles. Stage 1 is open; winning a
    // stage's match opens the next; a loss changes nothing; any open stage can be replayed. Stages open in order, so the whole state is
    // how many stages are won from the first one (Won). The star record represents this contiguous count.
    public sealed class CareerLadder
    {
        public static string Title=>Loc.Get("career.title");
        public static string ChampionText=>Loc.Get("career.champion");
        public const int Version = 4;
        public const int StagesPerChapter = 4;
        public const int Chapters = 4;
        private static readonly string[] Numerals = { "I", "II", "III", "IV" };
        public static string ChapterNumeral(int chapter) => Numerals[chapter - 1];
        // Santi Tongoy appears with permission. Every other name is fictional.
        public static readonly IReadOnlyList<CareerStage> Stages=new[]
        {
            new CareerStage(1,"Liga del barrio","Ñuñoa","Checho Valdivia",RivalStyleId.Fondista,AiLevel.Easy),
            new CareerStage(2,"Abierto de verano","Viña del Mar","Nico Araneda",RivalStyleId.Definidor,AiLevel.Easy),
            new CareerStage(3,"Copa del Biobío","Concepción","Pancho Sanhueza",RivalStyleId.Fondista,AiLevel.Easy),
            new CareerStage(4,"Copa de Chile","Santiago","Santi Tongoy",RivalStyleId.Completo,AiLevel.Easy),
            new CareerStage(5,"Regional Metropolitano","Santiago","Feña Riquelme",RivalStyleId.Definidor,AiLevel.Medium),
            new CareerStage(6,"Abierto de Cuyo","Mendoza","Facu Giménez",RivalStyleId.Fondista,AiLevel.Medium),
            new CareerStage(7,"Copa del Plata","Córdoba","Tomi Peralta",RivalStyleId.Definidor,AiLevel.Medium),
            new CareerStage(8,"Nacional","Santiago","Cote Errázuriz",RivalStyleId.Completo,AiLevel.Medium),
            new CareerStage(9,"Abierto del Puerto","Long Beach","Danny Herrera",RivalStyleId.Definidor,AiLevel.Hard),
            new CareerStage(10,"Clásico de Pasadena","Pasadena","Kenji Sato",RivalStyleId.Fondista,AiLevel.Hard),
            new CareerStage(11,"Copa del Muelle","Santa Mónica","Marcus Reed",RivalStyleId.Definidor,AiLevel.Hard),
            new CareerStage(12,"Abierto de California","Malibú","Nate Holloway",RivalStyleId.Completo,AiLevel.Hard),
            new CareerStage(13,"Octavos de final","Los Ángeles","Gonza Ibarra",RivalStyleId.Fondista,AiLevel.Hard),
            new CareerStage(14,"Cuartos de final","Los Ángeles","Juanca Villacís",RivalStyleId.Definidor,AiLevel.Hard),
            new CareerStage(15,"Semifinal internacional","Los Ángeles","Leo Cruz",RivalStyleId.Fondista,AiLevel.Hard),
            new CareerStage(16,"Gran final","Los Ángeles","Lucho Paredes",RivalStyleId.Completo,AiLevel.Hard)
        };
        private static readonly string[] LevelKeys={"level.easy","level.medium","level.hard"};
        public static string NextStageText=>Loc.Get("career.next");
        public static string RestartText=>Loc.Get("career.restart");
        public static string RestartConfirmText=>Loc.Get("career.restart.confirm");
        public static string RestartYesText=>Loc.Get("career.restart.yes");
        public static string RestartNoText=>Loc.Get("career.restart.no");
        public int Won {get;private set;}
        public bool Complete=>Won==Stages.Count;
        // The stage to play next: the first one not won yet; -1 once the final is won.
        public int NextStage=>Complete?-1:Won;
        public bool IsUnlocked(int index)=>index>=0&&index<Stages.Count&&index<=Won;
        public CareerStageState State(int index)=>!IsUnlocked(index)?CareerStageState.Locked:index<Won?CareerStageState.Won:CareerStageState.Open;
        // «Siguiente etapa» on the result card: the stage after this one exists and is open (a stage just won, or an old one won again).
        public bool HasOpenStageAfter(int index)=>index>=0&&index+1<Stages.Count&&IsUnlocked(index+1);
        // «Empezar de nuevo»: back to stage 1. The caller saves it; records are not the ladder's business.
        public void Restart(){Won=0;}
        public CareerOutcome Record(int index,bool humanWon)
        {
            if(!IsUnlocked(index))return CareerOutcome.None;
            if(!humanWon)return CareerOutcome.Lost;
            if(index<Won)return CareerOutcome.WonAgain;
            Won++;
            return Complete?CareerOutcome.Champion:CareerOutcome.StageWon;
        }
        // Keep reset compatible. Only a new win rewrites an old save.
        public string Serialize() => Won == 0 ? "1:0" : Version + ":" + new string('1', Won).PadRight(Stages.Count, '0');

        // Old saves (spec 2026-12-21-camino-los-angeles-expansion, §4): the last stage won keeps its star where it is now, and every stage before it
        // counts as won. No star, finished chapter, open stage or title is lost. Read only: the next new win writes version 4.
        // v1 and v2 (eight stages) are #257's migration to eleven followed by this one.
        private static readonly int[] EightStageWins = { 0, 1, 3, 4, 5, 7, 8, 15, 16 };
        private static readonly int[] ElevenStageWins = { 0, 1, 2, 3, 4, 5, 6, 7, 8, 14, 15, 16 };
        public static CareerLadder Parse(string text)
        {
            var ladder = new CareerLadder();
            if (string.IsNullOrEmpty(text)) return ladder;
            var parts = text.Split(':');
            if (parts.Length != 2 || !AllDigits(parts[1])) return ladder;
            string value = parts[1];
            if (parts[0] == "1")
            {
                if (int.TryParse(value, out int old) && old < EightStageWins.Length) ladder.Won = EightStageWins[old];
                return ladder;
            }
            int[] map;
            if (parts[0] == "2") map = EightStageWins;
            else if (parts[0] == "3") map = ElevenStageWins;
            else if (parts[0] == Version.ToString()) map = null;
            else return ladder;
            // One mark per stage of that version, the won ones first.
            if (value.Length != (map == null ? Stages.Count : map.Length - 1)) return ladder;
            int won = 0;
            while (won < value.Length && value[won] == '1') won++;
            for (int i = won; i < value.Length; i++) if (value[i] != '0') return ladder;
            ladder.Won = map == null ? won : map[won];
            return ladder;
        }
        // Only ASCII digits: int.TryParse would also accept trailing NULs ("1:3\0"), which is corrupt data.
        private static bool AllDigits(string text)
        {
            if(text.Length==0)return false;
            foreach(char c in text)if(c<'0'||c>'9')return false;
            return true;
        }
        public static string LevelName(AiLevel level)=>Loc.Get(LevelKeys[(int)level]);
        private static string StateText(CareerStageState state)=>Loc.Get(state==CareerStageState.Won?"career.state.won":state==CareerStageState.Open?"career.state.open":"career.state.locked");
        // Two lines for the stage list: «5. Regional Metropolitano · Santiago» and «Feña Riquelme · Definidor · Media · Por jugar».
        public string RowText(int index)
        {
            var stage=Stages[index];
            return stage.Number+". "+stage.Event+" · "+stage.City+"\n"+stage.Rival+" · "+RivalStyle.DisplayName(stage.Style)+" · "+LevelName(stage.Level)+" · "+StateText(State(index));
        }
        // The final opens nothing: its line says what winning it means instead (career.lead.final).
        public string Lead=>Complete?ChampionText:Loc.Format(NextStage==Stages.Count-1?"career.lead.final":"career.lead",NextStage+1,Stages.Count);
        // The result card's line for a finished stage match.
        public static string ResultLine(int index,CareerOutcome outcome)
        {
            switch(outcome)
            {
                case CareerOutcome.StageWon:return Loc.Format("career.stageWon",index+1,index+2,Stages[index+1].Event);
                case CareerOutcome.Champion:return ChampionText;
                case CareerOutcome.Lost:return Loc.Format("career.lost",Title,index+1);
                case CareerOutcome.WonAgain:return Loc.Format("career.wonAgain",Title,index+1);
                default:return "";
            }
        }
    }
}

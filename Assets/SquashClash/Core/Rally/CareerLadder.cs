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
        public readonly int Number;public readonly string City,Rival;public readonly RivalStyleId Style;public readonly AiLevel Level;
        public CourtThemeId Court => CourtThemes.ForStage(Number - 1);
        // Where the match is drawn: the grand final on the Show Court (spec 2026-12-21-show-court-trails-shadows), every other stage on its
        // stretch. Looks only: the rules below read Court, never Venue.
        public CourtThemeId Venue => BestOfThree ? CourtThemeId.Show : Court;
        public int Chapter => Court == CourtThemeId.Barrio ? 1 : Court == CourtThemeId.Cobre ? 2 : 3;
        public string ChapterName => Loc.Get("career.chapter." + Chapter);
        public bool BestOfThree => Number == CareerLadder.Stages.Count;
        public bool IsBoss => BestOfThree || Court != CourtThemes.ForStage(Number);
        public bool IsMiniBoss => !IsBoss && CareerLadder.Stages[Number].IsBoss;
        public bool IsBossMatch => IsBoss || IsMiniBoss;

        // Keep the original crowd at each existing match. Insert the new step halfway to the boss.
        public float CrowdScale => .68f + .05f * (Number - (Chapter - 1) - (IsBoss ? 1f : IsMiniBoss ? .5f : 0f));

        // The per-point brain receives this value. The shared style and match parameters stay intact.
        public AiDifficulty Difficulty(RallyParams p)
        {
            var d = RivalStyle.Difficulty(p, Style, Level);
            if (!IsBossMatch) return d;
            double factor = Chapter == 1 ? .85 : Chapter == 2 ? .80 : .75;
            if (IsMiniBoss) factor = (1 + factor) / 2;
            return new AiDifficulty(d.PerceptionS, d.StanceSigma, d.AimSigma * factor,
                d.PowerSigma * factor, d.TimingSigmaMs, d.Temperature);
        }

        private readonly string spanishEvent;
        // The event's name in the player's language (career.event.N); cities and rivals are names and stay as they are.
        public string Event=>Loc.Has("career.event."+Number)?Loc.Get("career.event."+Number):spanishEvent;
        // One line of advice against this stage's rival, in the player's language (career.scout.N).
        public string Scout=>Loc.Get("career.scout."+Number);
        public CareerStage(int number,string @event,string city,string rival,RivalStyleId style,AiLevel level)
        {Number=number;spanishEvent=@event;City=city;Rival=rival;Style=style;Level=level;}
    }
    // «Camino a Los Ángeles» (spec 2026-12-11-camino-a-lima): eleven matches from the club to the final in Los Ángeles. Stage 1 is open; winning a
    // stage's match opens the next; a loss changes nothing; any open stage can be replayed. Stages open in order, so the whole state is
    // how many stages are won from the first one (Won). The star record represents this contiguous count.
    public sealed class CareerLadder
    {
        public static string Title=>Loc.Get("career.title");
        public static string ChampionText=>Loc.Get("career.champion");
        public const int Version = 3;
        // Santi Tongoy appears with permission. The other two chapter boss names are provisional.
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
            new CareerStage(9,"Cuartos de final","Los Ángeles","Juanca Villacís",RivalStyleId.Definidor,AiLevel.Hard),
            new CareerStage(10,"Semifinal internacional","Los Ángeles","Leo Cruz",RivalStyleId.Fondista,AiLevel.Hard),
            new CareerStage(11,"Gran final","Los Ángeles","Lucho Paredes",RivalStyleId.Completo,AiLevel.Hard)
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

        // Keep the old open stage (including each boss) unlocked, and a champion crowned.
        // An inserted mini-boss behind that frontier is credited once, on reading v1 or v2.
        private static readonly int[] LegacyWins = { 0, 1, 3, 4, 5, 7, 8, 10, 11 };
        public static CareerLadder Parse(string text)
        {
            var ladder = new CareerLadder();
            if (string.IsNullOrEmpty(text)) return ladder;
            var parts = text.Split(':');
            if (parts.Length != 2 || !AllDigits(parts[1])) return ladder;
            string value = parts[1];
            if (parts[0] == "1")
            {
                if (int.TryParse(value, out int old) && old < LegacyWins.Length) ladder.Won = LegacyWins[old];
                return ladder;
            }
            bool legacy = parts[0] == "2";
            if (!legacy && parts[0] != Version.ToString()) return ladder;
            if (value.Length != (legacy ? LegacyWins.Length - 1 : Stages.Count)) return ladder;
            int won = 0;
            while (won < value.Length && value[won] == '1') won++;
            for (int i = won; i < value.Length; i++) if (value[i] != '0') return ladder;
            ladder.Won = legacy ? LegacyWins[won] : won;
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

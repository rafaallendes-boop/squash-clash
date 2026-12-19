using System.Collections.Generic;
using SquashClash.Core.Court;
using SquashClash.Core.Localization;
namespace SquashClash.Core.Rally
{
    public enum CareerStageState { Locked, Open, Won }
    // What one finished match did to the ladder. None: it did not count (a locked or unknown stage).
    public enum CareerOutcome { None, Lost, StageWon, Champion, WonAgain }
    // One stage of «Camino a Los Ángeles»: a fictional rival at a fixed style and level, at an event in a city.
    public sealed class CareerStage
    {
        public readonly int Number;public readonly string City,Rival;public readonly RivalStyleId Style;public readonly AiLevel Level;
        public CourtThemeId Court => CourtThemes.ForStage(Number - 1);
        public int Chapter => Court == CourtThemeId.Barrio ? 1 : Court == CourtThemeId.Cobre ? 2 : 3;
        public string ChapterName => Loc.Get("career.chapter." + Chapter);
        public bool BestOfThree => Number == CareerLadder.Stages.Count;
        public bool IsBoss => BestOfThree || Court != CourtThemes.ForStage(Number);
        public float CrowdScale => .68f + .05f * Number;

        // The per-point brain receives this value. The shared style and match parameters stay intact.
        public AiDifficulty Difficulty(RallyParams p)
        {
            var d = RivalStyle.Difficulty(p, Style, Level);
            if (!IsBoss) return d;
            double factor = Chapter == 1 ? .85 : Chapter == 2 ? .80 : .75;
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
    // «Camino a Los Ángeles» (spec 2026-12-11-camino-a-lima): eight matches from the club to the final in Los Ángeles. Stage 1 is open; winning a
    // stage's match opens the next; a loss changes nothing; any open stage can be replayed. Stages open in order, so the whole state is
    // how many stages are won from the first one (Won). CareerProgress maps the device star record to this contiguous count.
    public sealed class CareerLadder
    {
        public static string Title=>Loc.Get("career.title");
        public static string ChampionText=>Loc.Get("career.champion");
        public const int Version=1;
        // Invented rivals and events (DELEGADA a Claude); never real people.
        public static readonly IReadOnlyList<CareerStage> Stages=new[]
        {
            new CareerStage(1,"Liga del barrio","Ñuñoa","Checho Valdivia",RivalStyleId.Fondista,AiLevel.Easy),
            new CareerStage(2,"Abierto de verano","Viña del Mar","Nico Araneda",RivalStyleId.Definidor,AiLevel.Easy),
            new CareerStage(3,"Copa del Biobío","Concepción","Pancho Sanhueza",RivalStyleId.Completo,AiLevel.Easy),
            new CareerStage(4,"Regional Metropolitano","Santiago","Feña Riquelme",RivalStyleId.Definidor,AiLevel.Medium),
            new CareerStage(5,"Abierto de Cuyo","Mendoza","Facu Giménez",RivalStyleId.Fondista,AiLevel.Medium),
            new CareerStage(6,"Nacional","Santiago","Cote Errázuriz",RivalStyleId.Completo,AiLevel.Medium),
            new CareerStage(7,"Semifinal internacional","Los Ángeles","Juanca Villacís",RivalStyleId.Definidor,AiLevel.Hard),
            new CareerStage(8,"Gran final","Los Ángeles","Lucho Paredes",RivalStyleId.Completo,AiLevel.Hard)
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
        // "1:3": the format's version, then the stages won.
        public string Serialize()=>Version+":"+Won;
        // Missing, corrupt, out of range or another version's data: a new ladder, never an exception.
        public static CareerLadder Parse(string text)
        {
            var ladder=new CareerLadder();
            if(string.IsNullOrEmpty(text))return ladder;
            var parts=text.Split(':');
            if(parts.Length!=2||parts[0]!=Version.ToString()||!AllDigits(parts[1]))return ladder;
            if(!int.TryParse(parts[1],System.Globalization.NumberStyles.None,System.Globalization.CultureInfo.InvariantCulture,out int won)||won>Stages.Count)return ladder;
            ladder.Won=won;return ladder;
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
        // Two lines for the stage list: «4. Regional Metropolitano · Santiago» and «Feña Riquelme · Definidor · Media · Por jugar».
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

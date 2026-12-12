using System.Collections.Generic;
namespace SquashClash.Core.Rally
{
    public enum CareerStageState { Locked, Open, Won }
    // What one finished match did to the ladder. None: it did not count (a locked or unknown stage).
    public enum CareerOutcome { None, Lost, StageWon, Champion, WonAgain }
    // One stage of «Camino a Lima»: a fictional rival at a fixed style and level, at an event in a city.
    public sealed class CareerStage
    {
        public readonly int Number;public readonly string Event,City,Rival;public readonly RivalStyleId Style;public readonly AiLevel Level;
        public CareerStage(int number,string @event,string city,string rival,RivalStyleId style,AiLevel level)
        {Number=number;Event=@event;City=city;Rival=rival;Style=style;Level=level;}
    }
    // «Camino a Lima» (spec 2026-12-11-camino-a-lima): eight matches from the club to the final in Lima. Stage 1 is open; winning a
    // stage's match opens the next; a loss changes nothing; any open stage can be replayed. Stages open in order, so the whole state is
    // how many stages are won from the first one (Won). Pure logic: the device keeps Serialize() and gives it back to Parse().
    public sealed class CareerLadder
    {
        public const string Title="Camino a Lima",ChampionText="¡Campeón en Lima!";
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
            new CareerStage(7,"Semifinal sudamericana","Lima","Juanca Villacís",RivalStyleId.Definidor,AiLevel.Hard),
            new CareerStage(8,"Final sudamericana","Lima","Lucho Paredes",RivalStyleId.Completo,AiLevel.Hard)
        };
        private static readonly string[] LevelNames={"Fácil","Media","Difícil"};
        public int Won {get;private set;}
        public bool Complete=>Won==Stages.Count;
        // The stage to play next: the first one not won yet; -1 once the final is won.
        public int NextStage=>Complete?-1:Won;
        public bool IsUnlocked(int index)=>index>=0&&index<Stages.Count&&index<=Won;
        public CareerStageState State(int index)=>!IsUnlocked(index)?CareerStageState.Locked:index<Won?CareerStageState.Won:CareerStageState.Open;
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
        public static string LevelName(AiLevel level)=>LevelNames[(int)level];
        private static string StateText(CareerStageState state)=>state==CareerStageState.Won?"Ganada":state==CareerStageState.Open?"Por jugar":"Bloqueada";
        // Two lines for the stage list: «4. Regional Metropolitano · Santiago» and «Feña Riquelme · Definidor · Media · Por jugar».
        public string RowText(int index)
        {
            var stage=Stages[index];
            return stage.Number+". "+stage.Event+" · "+stage.City+"\n"+stage.Rival+" · "+RivalStyle.Name(stage.Style)+" · "+LevelName(stage.Level)+" · "+StateText(State(index));
        }
        // The final opens nothing: its line says what winning it means instead.
        public string Lead=>Complete?ChampionText:"Etapa "+(NextStage+1)+" de "+Stages.Count+". "+(NextStage==Stages.Count-1?"Gana la final para ser campeón en Lima.":"Gana el partido para abrir la siguiente.");
        // The result card's line for a finished stage match.
        public static string ResultLine(int index,CareerOutcome outcome)
        {
            switch(outcome)
            {
                case CareerOutcome.StageWon:return "¡Etapa "+(index+1)+" superada! Se abre la etapa "+(index+2)+": "+Stages[index+1].Event+".";
                case CareerOutcome.Champion:return ChampionText;
                case CareerOutcome.Lost:return Title+" · Etapa "+(index+1)+": vuelve a intentarlo.";
                case CareerOutcome.WonAgain:return Title+" · Etapa "+(index+1)+" ganada otra vez.";
                default:return "";
            }
        }
    }
}

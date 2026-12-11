using System.Collections.Generic;
namespace SquashClash.Core.Rally
{
    public enum CareerStageState { Locked, Open, Won }
    public enum CareerOutcome { None, Lost, StageWon, Champion, WonAgain }
    public sealed class CareerStage
    {
        public readonly int Number;public readonly string Event,City,Rival;public readonly RivalStyleId Style;public readonly AiLevel Level;
        public CareerStage(int number,string @event,string city,string rival,RivalStyleId style,AiLevel level)
        {Number=number;Event=@event;City=city;Rival=rival;Style=style;Level=level;}
    }
    // RED stub: right shape, no behaviour.
    public sealed class CareerLadder
    {
        public static readonly IReadOnlyList<CareerStage> Stages=new[]{S(),S(),S(),S(),S(),S(),S(),S()};
        private static CareerStage S()=>new CareerStage(0,"","","",RivalStyleId.Fondista,AiLevel.Medium);
        public int Won {get;private set;}
        public bool Complete=>false;
        public int NextStage=>-2;
        public bool IsUnlocked(int index)=>true;
        public CareerStageState State(int index)=>CareerStageState.Won;
        public CareerOutcome Record(int index,bool humanWon)=>CareerOutcome.None;
        public string Serialize()=>"";
        public static CareerLadder Parse(string text)=>new CareerLadder{Won=-1};
        public static string LevelName(AiLevel level)=>"";
        public string RowText(int index)=>"";
        public string Lead=>"";
        public static string ResultLine(int index,CareerOutcome outcome)=>"x";
    }
}

namespace SquashClash.Core.Rally
{
    public enum BestPointKind { HumanWon, LongestRally }

    public sealed class BestPoint
    {
        public bool HasSelection {get;private set;}
        public BestPointKind Kind {get;private set;}
        public int PointNumber {get;private set;}
        public int Perfects {get;private set;}
        public bool BoastWinner {get;private set;}
        public int Volleys {get;private set;}
        public int Shots {get;private set;}
        public void Reset(){}
        public void OnStroke(bool applied,bool perfect,bool volley,bool boast){}
        public bool OnPointEnded(bool humanWon,int shots)=>false;
    }
}

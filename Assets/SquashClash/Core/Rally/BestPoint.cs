namespace SquashClash.Core.Rally
{
    public enum BestPointKind { HumanWon, LongestRally }

    // Best point of the match for the replay (spec 2026-12-04-repeticion-mejor-punto, §3 and §8). Pure tally, fed like StrokeOfTheMatch:
    // each resolved human stroke, then each finished point. Only points the human won compete, ordered by Perfects, then ending on a
    // two-wall winner, then volleys, then shots; the later point wins a tie. With no human win the longest rally is the fallback.
    // The selection is always the point that just ended or the previous one, so the recorder needs only two buffers.
    public sealed class BestPoint
    {
        public bool HasSelection {get;private set;}
        public BestPointKind Kind {get;private set;}
        // 1-based within the match.
        public int PointNumber {get;private set;}
        public int Perfects {get;private set;}
        public bool BoastWinner {get;private set;}
        public int Volleys {get;private set;}
        public int Shots {get;private set;}
        private int points,curPerfects,curVolleys;
        private bool pendingBoast;
        public void Reset()
        {
            HasSelection=false;Kind=BestPointKind.HumanWon;PointNumber=Perfects=Volleys=Shots=0;BoastWinner=false;
            points=curPerfects=curVolleys=0;pendingBoast=false;
        }
        // applied: the stroke was Perfect or Valid and went out. Anything else counts nothing and leaves nothing pending.
        public void OnStroke(bool applied,bool perfect,bool volley,bool boast)
        {
            if(!applied){pendingBoast=false;return;}
            if(perfect)curPerfects++;
            if(volley)curVolleys++;
            pendingBoast=boast;
        }
        // True when the point that just ended is now the selection (the recorder keeps its buffer).
        public bool OnPointEnded(bool humanWon,int shots)
        {
            points++;
            bool boastWinner=humanWon&&pendingBoast;
            int perfects=curPerfects,volleys=curVolleys;
            curPerfects=curVolleys=0;pendingBoast=false;
            bool takes;
            if(humanWon)takes=!HasSelection||Kind==BestPointKind.LongestRally||AtLeast(perfects,boastWinner,volleys,shots,Perfects,BoastWinner,Volleys,Shots);
            else takes=!HasSelection||(Kind==BestPointKind.LongestRally&&shots>=Shots);
            if(!takes)return false;
            HasSelection=true;Kind=humanWon?BestPointKind.HumanWon:BestPointKind.LongestRally;PointNumber=points;
            Perfects=perfects;BoastWinner=boastWinner;Volleys=volleys;Shots=shots;
            return true;
        }
        // Lexicographic: Perfects, then a two-wall winner, then volleys, then shots; equal counts as at least (the later point wins).
        private static bool AtLeast(int p,bool b,int v,int s,int p0,bool b0,int v0,int s0)
        {
            if(p!=p0)return p>p0;
            if(b!=b0)return b;
            if(v!=v0)return v>v0;
            return s>=s0;
        }
    }
}

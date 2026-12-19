using System;
namespace SquashClash.Core.Rally
{
    // Right box: the one beside the right wall seen from behind the court (x near 0). The first serve of a hand
    // is from the right by default (spec 8.5).
    public enum ServiceBox { Right, Left }
    // Point-a-rally game to a target with a margin (spec 5.4: to 7, by 2, no cap) and serve rotation (spec 8.5).
    public sealed class MatchScore
    {
        private readonly int target,margin;
        public int Human {get;private set;}
        public int Rival {get;private set;}
        public PlayerId Server {get;private set;}
        public ServiceBox Box {get;private set;}
        public int PointsPlayed {get;private set;}
        public bool BestOfThree { get; }
        private int GamesToWin => BestOfThree ? 2 : 1;
        public bool Finished => HumanGames == GamesToWin || RivalGames == GamesToWin;
        public int HumanGames { get; private set; }
        public int RivalGames { get; private set; }
        public int Target=>target;
        public int Margin=>margin;
        // A game ball in the opening game of a series is never a match ball.
        public bool MatchBall => !Finished && ((HumanGames + 1 == GamesToWin && Closes(Human + 1, Rival))
            || (RivalGames + 1 == GamesToWin && Closes(Rival + 1, Human)));
        // True when both players have reached target-1, the game is tied and no point can close it: it is played by margin.
        public bool TiedAtTarget=>!Finished&&!MatchBall&&Human==Rival&&Human>=target-1;
        private bool Closes(int a,int b)=>Closes(a,b,target,margin);
        private static bool Closes(int a,int b,int target,int margin)=>a>=target&&a-b>=margin;
        internal static bool IsFinalScore(int human, int rival, int target, int margin)
        {
            int winner = Math.Max(human, rival);
            int loser = Math.Min(human, rival);
            // The winning point must end the match for the first time.
            return loser >= 0 && Closes(winner, loser, target, margin)
                && !Closes(winner - 1, loser, target, margin);
        }
        public PlayerId? Winner=>!Finished?(PlayerId?)null:Human>Rival?PlayerId.Human:PlayerId.Rival;
        public MatchScore(int target,int margin,PlayerId firstServer) : this(target, margin, firstServer, false) { }
        public MatchScore(int target, int margin, PlayerId firstServer, bool bestOfThree)
        {
            BestOfThree = bestOfThree;
            if(target<1||margin<1)throw new ArgumentOutOfRangeException(nameof(target));
            this.target=target;this.margin=margin;Server=firstServer;Box=ServiceBox.Right;
        }
        // False (and ignored) once the game is over: the score never changes after the end.
        public bool PointWon(PlayerId winner)
        {
            if(Finished)return false;
            if(winner==PlayerId.Human)Human++;else Rival++;
            PointsPlayed++;
            // The winner serves: the same server changes box, a new server starts from the right.
            if(winner==Server)Box=Box==ServiceBox.Right?ServiceBox.Left:ServiceBox.Right;
            else{Server=winner;Box=ServiceBox.Right;}
            if (Closes(Math.Max(Human, Rival), Math.Min(Human, Rival)))
            {
                if (Human > Rival) HumanGames++; else RivalGames++;
                // Keep the deciding score. Between games only the points and service box reset.
                if (!Finished)
                {
                    Human = Rival = 0;
                    Box = ServiceBox.Right;
                }
            }
            return true;
        }
    }
}

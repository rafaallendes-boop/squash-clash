using System;
using System.Collections.Generic;
namespace SquashClash.Core.Rally
{
    // Right box: the one beside the right wall seen from behind the court (x near 0). The first serve of a hand
    // is from the right by default (spec 8.5).
    public enum ServiceBox { Right, Left }
    public enum MatchFormat { Seven, Eleven, BestOfThree }
    // Point-a-rally game to a target with a margin (spec 5.4: to 7, by 2, no cap) and serve rotation (spec 8.5).
    public sealed class MatchScore
    {
        private readonly int target,margin;
        private readonly bool startNextGameImmediately;
        private readonly List<(int Human, int Rival)> games = new List<(int, int)>(3);
        public int Human {get;private set;}
        public int Rival {get;private set;}
        public PlayerId Server {get;private set;}
        public ServiceBox Box {get;private set;}
        public int PointsPlayed {get;private set;}
        public int HumanGames {get;private set;}
        public int RivalGames {get;private set;}
        public int GamesToWin {get;}
        public bool IsSeries=>GamesToWin>1;
        public bool BestOfThree=>GamesToWin==2;
        public IReadOnlyList<(int Human, int Rival)> CompletedGames {get;}
        public bool Finished=>HumanGames==GamesToWin||RivalGames==GamesToWin;
        public bool BetweenGames=>GameFinished&&!Finished;
        public bool IsStandardGame=>GamesToWin==1&&target==RallyParams.DefaultMatchTarget&&margin==RallyParams.DefaultMatchMargin;
        private bool GameFinished=>Closes(Math.Max(Human,Rival),Math.Min(Human,Rival));
        public int Target=>target;
        public int Margin=>margin;
        public bool MatchBall=>!GameFinished&&
            ((HumanGames+1==GamesToWin&&Closes(Human+1,Rival))||(RivalGames+1==GamesToWin&&Closes(Rival+1,Human)));
        // True when both players have reached target-1, the game is tied and no point can close it: it is played by margin.
        public bool TiedAtTarget=>!GameFinished&&Human==Rival&&Human>=target-1&&!Closes(Human+1,Rival);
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
        public PlayerId? Winner=>!Finished?(PlayerId?)null:HumanGames>RivalGames?PlayerId.Human:PlayerId.Rival;

        public static MatchScore ForFormat(MatchFormat format, PlayerId firstServer) => format switch
        {
            MatchFormat.Seven => new MatchScore(RallyParams.DefaultMatchTarget, RallyParams.DefaultMatchMargin, firstServer),
            MatchFormat.Eleven => new MatchScore(11, RallyParams.DefaultMatchMargin, firstServer),
            MatchFormat.BestOfThree => new MatchScore(RallyParams.DefaultMatchTarget, RallyParams.DefaultMatchMargin, firstServer, 2),
            _ => throw new ArgumentOutOfRangeException(nameof(format))
        };

        public MatchScore(int target,int margin,PlayerId firstServer) : this(target,margin,firstServer,1) {}

        // Career series advance as soon as a game closes, as in the original ladder.
        public MatchScore(int target, int margin, PlayerId firstServer, bool bestOfThree)
            : this(target, margin, firstServer, gamesToWin: bestOfThree ? 2 : 1, startNextGameImmediately: bestOfThree) {}

        private MatchScore(int target,int margin,PlayerId firstServer,int gamesToWin,bool startNextGameImmediately=false)
        {
            if(target<1||margin<1)throw new ArgumentOutOfRangeException(nameof(target));
            this.target=target;this.margin=margin;Server=firstServer;Box=ServiceBox.Right;GamesToWin=gamesToWin;
            this.startNextGameImmediately=startNextGameImmediately;
            CompletedGames=games.AsReadOnly();
        }

        // Leave the last game's score visible through the point-end pause.
        public bool BeginNextGame()
        {
            if(!BetweenGames)return false;
            Human=Rival=0;
            return true;
        }
        // False (and ignored) once the game is over: the score never changes after the end.
        public bool PointWon(PlayerId winner)
        {
            if(GameFinished)return false;
            if(winner==PlayerId.Human)Human++;else Rival++;
            PointsPlayed++;
            // The winner serves: the same server changes box, a new server starts from the right.
            if(winner==Server)Box=Box==ServiceBox.Right?ServiceBox.Left:ServiceBox.Right;
            else{Server=winner;Box=ServiceBox.Right;}
            if(GameFinished)
            {
                games.Add((Human,Rival));
                if(winner==PlayerId.Human)HumanGames++;else RivalGames++;
                if(!Finished)
                {
                    Box=ServiceBox.Right;
                    if(startNextGameImmediately)BeginNextGame();
                }
            }
            return true;
        }
    }
}

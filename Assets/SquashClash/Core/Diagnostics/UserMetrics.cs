using System;
using UnityEngine;
namespace SquashClash.Core.Diagnostics
{
    // Product observation only. Its real-time durations never drive the simulation or the gesture.
    public sealed class UserMetrics
    {
        [Serializable] private sealed class SessionLine {public string action;public double durationSeconds,sessionDurationSeconds;}
        [Serializable] private sealed class MenuLine {public string screen,action;}
        [Serializable] private sealed class TutorialLine {public int step;public double durationSeconds;public bool completed,skipped;}
        [Serializable] private sealed class MatchLine {public string matchId,difficulty,hand,result;public int humanPoints,rivalPoints;public double durationSeconds;public bool abandoned;}
        [Serializable] private sealed class PauseLine {public string reason;}
        [Serializable] private sealed class HintLine {public string matchId,id,action,where;}
        [Serializable] private sealed class ServeChoiceLine {public string matchId,kind;public bool chosen,hintSeen;}
        [Serializable] private sealed class DrillRunLine {public string drill,reason;public int total,played,perfect,validEarly,validLate,early,late,noSwing,afterBounce,other;public double durationSeconds;}
        [Serializable] private sealed class PointEndLine {public string matchId;public int point;public string winner,cause,striker,bounce,reception;}
        [Serializable] private sealed class ReplayLine {public string matchId,kind;public int point,shots;public bool opened,skipped,slow;}
        [Serializable] private sealed class ClipLine {public string matchId,kind,result;public int point,shots;public bool shared;public double exportMs;}
        private ClipLine clip;
        private readonly Action<string,string> write;private readonly Func<double> readTime;
        private bool sessionOpen,background,paused,focused=true,matchOpen,drillOpen,replayOpen,replaySlow;
        private string replayMatchId,replayKind;private int replayPoint,replayShots;
        private string drillId;private int drillTotal;private int[] drillCounts=new int[9];private double drillAt;
        private double sessionAt,phaseAt,stepAt,matchAt;private int step,human,rival;
        private string matchId,difficulty,hand;
        private int point;
        public UserMetrics(Action<string,string> write,Func<double> readTime)
        {this.write=write??throw new ArgumentNullException(nameof(write));this.readTime=readTime??throw new ArgumentNullException(nameof(readTime));}
        private void Emit(string kind,object value)=>write(kind,JsonUtility.ToJson(value));
        private void Session(string action,double at,double duration)=>Emit("app-session",new SessionLine{action=action,durationSeconds=duration,sessionDurationSeconds=Math.Max(0,at-sessionAt)});
        public void StartSession()
        {
            if(sessionOpen)return;sessionOpen=true;sessionAt=phaseAt=readTime();background=paused||!focused;
            Session("start",sessionAt,0);
        }
        public void SetPaused(bool value){paused=value;ObserveBackground();}
        public void SetFocused(bool value){focused=value;ObserveBackground();}
        private void ObserveBackground()
        {
            bool next=paused||!focused;if(!sessionOpen||next==background)return;
            double at=readTime();Session(next?"background":"foreground",at,Math.Max(0,at-phaseAt));phaseAt=at;background=next;
        }
        public void EndSession()
        {
            EndTutorialStep(false,true);EndReplay(true);EndClip();EndMatch(true);{var c=drillCounts;EndDrill("quit",c[0],c[1],c[2],c[3],c[4],c[5],c[6],c[7],c[8]);}if(!sessionOpen)return;
            double at=readTime();Session("end",at,Math.Max(0,at-phaseAt));sessionOpen=false;
        }
        public void Menu(string screen,string action)=>Emit("menu",new MenuLine{screen=screen,action=action});
        public void StoreReviewRequested()=>write("review-prompt","{}");
        public void BeginTutorialStep(int value){step=value;stepAt=readTime();}
        public void EndTutorialStep(bool completed,bool skipped)
        {
            if(step<=0)return;
            Emit("tutorial-step",new TutorialLine{step=step,durationSeconds=Math.Max(0,readTime()-stepAt),completed=completed,skipped=skipped});step=0;
        }
        public void BeginMatch(string level,string selectedHand)
        {
            EndMatch(true);matchOpen=true;matchId=Guid.NewGuid().ToString("D");difficulty=level;hand=selectedHand;human=rival=0;matchAt=readTime();
            point=0;
            Emit("match-start",Match("pending",false,0));
        }
        public void UpdateMatchScore(int humanPoints,int rivalPoints){if(matchOpen){human=humanPoints;rival=rivalPoints;}}
        private MatchLine Match(string result,bool abandoned,double duration)=>new MatchLine{matchId=matchId,difficulty=difficulty,hand=hand,result=result,humanPoints=human,rivalPoints=rival,durationSeconds=duration,abandoned=abandoned};
        public void EndMatch(bool abandoned)
        {
            if(!matchOpen)return;matchOpen=false;
            Emit("match-end",Match(abandoned?"abandoned":human>rival?"win":human<rival?"loss":"draw",abandoned,Math.Max(0,readTime()-matchAt)));
        }
        // One additive line per shot drill run, finished or cut; nothing without an open run. Observation only: the game never reads it.
        public void BeginDrill(string drill,int total){drillOpen=true;drillId=drill;drillTotal=total;drillAt=readTime();drillCounts=new int[9];}
        // Like UpdateMatchScore: keeps the last totals so a run closed by quitting the app still reports them.
        public void UpdateDrill(int played,int perfect,int validEarly,int validLate,int early,int late,int noSwing,int afterBounce,int other)
        {
            if(!drillOpen)return;drillCounts=new[]{played,perfect,validEarly,validLate,early,late,noSwing,afterBounce,other};
        }
        public void EndDrill(string reason,int played,int perfect,int validEarly,int validLate,int early,int late,int noSwing,int afterBounce,int other)
        {
            if(!drillOpen)return;drillOpen=false;
            Emit("drill-run",new DrillRunLine{drill=drillId,reason=reason,total=drillTotal,played=played,perfect=perfect,validEarly=validEarly,validLate=validLate,early=early,late=late,noSwing=noSwing,afterBounce=afterBounce,other=other,durationSeconds=Math.Max(0,readTime()-drillAt)});
        }
        public void Pause(string reason)=>Emit("pause",new PauseLine{reason=reason});
        // First-match hints (spec front 2, sections 1.4 and 1.5). Additive lines: the current ones do not change. «where» is empty for a retired hint.
        public void Hint(string id,string action,string where)=>Emit("hint",new HintLine{matchId=matchId,id=id,action=action,where=where??""});
        public void ServeChoice(bool chosen,string kind,bool hintSeen)=>Emit("serve-choice",new ServeChoiceLine{matchId=matchId,chosen=chosen,kind=kind,hintSeen=hintSeen});
        // One additive line per replay of the best point (spec 2026-12-04-repeticion-mejor-punto, 8.8), written when it ends: kind is «best» or «longest» (the
        // rally that was shown), point and shots identify it, skipped is false when it was seen to the end, slow when slow motion was used at any time.
        // The match is already closed when a replay is watched, so the id is the one of the match the replay was OPENED on, kept here: a rematch can begin
        // another match (and change matchId) before the replay is cut. An orderly close of the session ends an open replay as skipped, like EndMatch and
        // EndDrill do, before the session's own end line. Observation only: the game never reads it.
        public void BeginReplay(string kind,int point,int shots)
        {
            EndReplay(true);
            replayOpen=true;replayMatchId=matchId;replayKind=kind;replayPoint=point;replayShots=shots;replaySlow=false;
        }
        public void ReplaySlowUsed(){if(replayOpen)replaySlow=true;}
        public void EndReplay(bool skipped)
        {
            if(!replayOpen)return;replayOpen=false;
            Emit("replay",new ReplayLine{matchId=replayMatchId,kind=replayKind,point=replayPoint,shots=replayShots,opened=true,skipped=skipped,slow=replaySlow});
        }
        // The whole replay in one call (a replay that was opened and has already ended).
        public void Replay(string kind,int point,int shots,bool skipped,bool slow){BeginReplay(kind,point,shots);if(slow)ReplaySlowUsed();EndReplay(skipped);}
        // One additive line per export of the best point's vertical video (spec 2026-12-21-best-point-vertical-share, 6.2). It is written when it can no
        // longer change: at once for a cancelled or failed export, and when the result screen is left (or the session closes) for a finished one, so that
        // «shared» says whether the share sheet ever completed. Which app it was shared to is not recorded. Observation only: the game never reads it.
        public void BeginClip(string kind,int point,int shots)
        {
            EndClip();
            clip=new ClipLine{matchId=matchId,kind=kind,point=point,shots=shots,result="cancelled"};
        }
        public void ClipResult(string result,double exportMs){if(clip==null)return;clip.result=result;clip.exportMs=exportMs;}
        public void ClipShared(){if(clip!=null)clip.shared=true;}
        public void EndClip()
        {
            if(clip==null)return;var line=clip;clip=null;
            Emit("clip",line);
        }
        // One line per closed point inside an open match; nothing without a match. Observation only: the game never reads it.
        public void PointEnd(string winner,string cause,string striker,string bounce,string reception)
        {
            if(!matchOpen)return;point++;
            Emit("point-end",new PointEndLine{matchId=matchId,point=point,winner=winner,cause=cause,striker=striker,bounce=bounce,reception=reception});
        }
    }
}

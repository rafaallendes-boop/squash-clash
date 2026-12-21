using SquashClash.Core.Rally;
using SquashClash.Core.Shot;
using SquashClash.Runtime.Rally;
using UnityEngine;
namespace SquashClash.Runtime.Shot
{
    // What the rhythm guide remembers between strokes (spec 2026-12-20-assisted-rhythm-guide.md): the compact streak (§3), the
    // one-line diagnosis of the point just lost (§6) and the graduation offer (§7). It only reads what the controller and the rally
    // already publish; it never touches a clock, a window, a contact or the ball. Rally and match only: drills never reach it.
    public sealed class AssistedCoach : MonoBehaviour
    {
        private ShotController controller;private RallyDirector rally;
        private readonly RhythmStreak streak=new RhythmStreak();
        private long countedLaunch=-1;private MatchScore match;private bool enabledSeen,matchAssisted=true;
        public bool Compact=>streak.Compact;
        // The diagnosis of the point that just ended, for the pause between points; None once play resumes.
        public RhythmMiss PointMiss {get;private set;}
        // The finished match whose result card offers to play without help.
        public MatchScore GraduationMatch {get;private set;}
        public void Initialize(ShotController controller,RallyDirector rally)
        {
            if(this.controller!=null)return;
            this.controller=controller;this.rally=rally;enabledSeen=AssistedShot.Enabled;
            controller.ShotResolved+=OnResolved;rally.PointEnded+=OnPointEnded;rally.RallyStarted+=OnRallyStarted;rally.ModeChanged+=_=>ResetAll();
            AssistedShot.Changed+=OnSwitched;
        }
        // One count per launch: a stroke applied (Perfect or Valid) is good; Failed or NoOrder is a miss; anything else is not judged.
        private void OnResolved(ShotRecord record)
        {
            SyncEnabled();
            if(!rally.Active||rally.Phase!=RallyPhase.HumanReception||record.LaunchId==countedLaunch)return;
            if(!rally.AssistedReception){matchAssisted=false;return;}
            bool good=record.Applied&&(record.Result==nameof(ShotResult.Perfect)||record.Result==nameof(ShotResult.Valid));
            bool miss=record.Result==nameof(ShotResult.Failed)||record.Result==nameof(ShotResult.NoOrder);
            if(!good&&!miss)return;
            countedLaunch=record.LaunchId;streak.Record(good);
        }
        private void OnPointEnded(PointResult point)
        {
            SyncEnabled();
            // Only the pause between points shows it: a finished match has no pause.
            PointMiss=rally.Phase==RallyPhase.PointOver
                ?RhythmGuide.Diagnose(rally.LastHumanReceptionAssisted,point.Winner==PlayerId.Rival,point.Cause==PointEndCause.DoubleBounce,point.Reception)
                :RhythmMiss.None;
            var finished=rally.Match;
            if(finished==null||!finished.Finished)return;
            // Demo at any moment of the match (not only at its end) keeps it out of the run, as the HUD keeps it out of the records.
            bool assisted=matchAssisted&&AssistedShot.Enabled&&!rally.Autopilot&&!rally.AutopilotInMatch,won=finished.Winner==PlayerId.Human;
            int run=RhythmGuide.NextWinStreak(AssistedShot.WinStreak,assisted,won);
            AssistedShot.WinStreak=run;
            GraduationMatch=assisted&&won&&RhythmGuide.InviteToGraduate(run)?finished:null;
        }
        private void OnRallyStarted()
        {
            SyncEnabled();PointMiss=RhythmMiss.None;
            if(ReferenceEquals(rally.Match,match))return;
            // A new match (or a rematch) starts the streak and the match record again: assisted only if it starts with the assist on.
            match=rally.Match;streak.Reset();matchAssisted=AssistedShot.Enabled;GraduationMatch=null;
        }
        private void ResetAll(){streak.Reset();PointMiss=RhythmMiss.None;GraduationMatch=null;match=null;matchAssisted=true;countedLaunch=-1;}
        // A change of the stored choice that did not come through the setter (read at the next stroke, point or rally).
        private void SyncEnabled(){bool on=AssistedShot.Enabled;if(on!=enabledSeen)OnSwitched(on);}
        // Every change of the switch, as it happens: the compact streak starts again (§3) and a match in which the assist changed, on or
        // off, never counts toward the graduation run (spec 2026-12-21 §3.3). A new match reads the switch again when it starts.
        private void OnSwitched(bool on){enabledSeen=on;streak.Reset();matchAssisted=false;}
        // The result card's «Jugar sin ayuda»: the assist goes off (which also clears the win run).
        public void PlayWithoutAssist(){AssistedShot.Enabled=false;SyncEnabled();}
        private void OnDestroy()
        {
            AssistedShot.Changed-=OnSwitched;
            if(controller!=null)controller.ShotResolved-=OnResolved;
            if(rally!=null){rally.PointEnded-=OnPointEnded;rally.RallyStarted-=OnRallyStarted;}
        }
    }
}

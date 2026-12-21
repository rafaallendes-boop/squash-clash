using System;
using SquashClash.Core.Court;
using SquashClash.Core.Rally;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Ball;
using SquashClash.Runtime.Rally;
using SquashClash.Runtime.Shot;
using UnityEngine;
namespace SquashClash.Runtime.Visual
{
    // Best-point replay, PR 4 (spec 2026-12-04-repeticion-mejor-punto, sections 4 and 6): plays a ReplayBuffer on a ReplayStage. VIEW ONLY.
    // It never calls the director, the host or the controller and never moves the main camera: it reads the buffer and the real clock, writes the
    // stage's own transforms and the live views' hiding (BallView by its own reason, PlaceholderPlayers.SetHidden), and asks AudioScape for the contacts.
    // The head runs in real time times the speed (1x or 0.5x) and does not run while the clock is paused (the app is in the background) nor jump on a hitch.
    // There is no way to start it in production: the DEV trigger is a DevPanel section (SquashClash.DevPanel, compiled only with SQUASH_DEV or in the editor),
    // and the button of PR 5 will be the shipping one. Not here: the button, the layer and its texts, the music, the metrics line, effects.
    public sealed class ReplayPlayer : MonoBehaviour
    {
        public const float NormalSpeed=1f,SlowSpeed=ReplaySlowWindow.Speed;
        // The automatic slow motion starts this many recorded seconds before the human's final stroke and lasts at most this many after it (spec P3, P4b).
        public const float AutoSlowBefore=ReplaySlowWindow.Before,AutoSlowMaxAfter=ReplaySlowWindow.MaxAfter;
        public bool Playing {get;private set;}
        // The speed the player chose (1x unless SetSpeed or Play said otherwise); the automatic slow motion does not change it, see EffectiveSpeed.
        public float Speed {get;private set;}=NormalSpeed;
        // The automatic slow motion is on for this replay: there is a window and SetSpeed has not been used. SlowFrom and SlowTo (recorded seconds, NaN without a window) bound it.
        public bool AutoSlowActive {get;private set;}
        public float SlowFrom=>slowFrom;
        public float SlowTo=>slowTo;
        // The speed the head runs at right now.
        public float EffectiveSpeed=>AutoSlowActive&&Head>=slowFrom&&Head<slowTo?SlowSpeed:Speed;
        // Seconds from the oldest frame of the buffer, the axis of ReplayBuffer.Sample, and the length of what is playing.
        public float Head {get;private set;}
        public float Duration {get;private set;}
        // RAL-212: the clip export is the one that moves the head (OpenDriven and ShowAt); Update leaves it alone and the contacts do not sound.
        public bool Driven {get;private set;}
        internal UnityEngine.Camera LensCamera=>lens?.Camera;
        public ReplayStage Stage {get;private set;}
        // RAL-210: the director that plans the camera of this replay (null when there was no main camera) and the angle on the air at the head.
        public ReplayDirector Director=>lens?.Director;
        public ReplayAngle Angle=>lens!=null?lens.Director.AngleAt(Head):ReplayAngle.BackGlass;
        // True: it was seen to the end. False: it was cut (Cut, a point that begins, the mode that changes).
        public event Action<bool> Ended;
        private AppBootstrap app;private RallyDirector rally;private ReplayRecorder recorder;private BallView ball;private PlaceholderPlayers players;
        private AimReticleView reticle;private LegibilityAids aids;private Func<Vector3?> previousStandIn,ownStandIn;private RivalServeRitualView ritual;
        private ReplayLens lens;
        private ReplayBuffer buffer;private readonly ReplayPose pose=new ReplayPose();private float eventsDone;private bool atEnd;private float slowFrom=float.NaN,slowTo=float.NaN;
        public void Initialize(AppBootstrap app,RallyDirector rally,ReplayRecorder recorder,BallView ball,PlaceholderPlayers players,LegibilityAids aids)
        {
            if(this.app!=null)return;
            this.app=app;this.rally=rally;this.recorder=recorder;this.ball=ball;this.players=players;this.aids=aids;
            rally.RallyStarted+=OnRallyStarted;rally.ModeChanged+=OnModeChanged;
            // The ball's shadow follows the copy while it plays; otherwise it is the ritual's stand-in, or nothing.
            previousStandIn=aids.StandIn;
            ownStandIn=()=>Stage!=null?Stage.BallPosition:(previousStandIn!=null?previousStandIn():(Vector3?)null);
            aids.StandIn=ownStandIn;
        }
        private void OnDestroy()
        {
            if(rally!=null){rally.RallyStarted-=OnRallyStarted;rally.ModeChanged-=OnModeChanged;}
            // The component goes while the scene may stay: give the live views back, and the shadow its previous stand-in (nothing is announced).
            Restore();
            if(aids!=null&&aids.StandIn==ownStandIn)aids.StandIn=previousStandIn;
        }
        // A point that begins, or a mode that changes, under a replay (DEV use mid-match): the live game goes on, so the replay yields to it.
        private void OnRallyStarted()=>Cut();
        private void OnModeChanged(bool active)=>Cut();
        private void Update()=>Tick(Time.unscaledDeltaTime);

        // Plays buffer from its start. autoSlow (PR 6, spec 2026-12-07-repeticion-pr6-camara-lenta-automatica): run the window of the human's final stroke at SlowSpeed
        // (ReplaySlowWindow), unless the speed is chosen with SetSpeed. With the default (false) it plays exactly as before: the DEV buttons and the old tests do not change.
        // False, and nothing touched, when there is nothing to play, the speed is not 1x or 0.5x, a point is being recorded, or the stage cannot be made.
        // A replay already playing is cut first.
        public bool Play(ReplayBuffer buffer,float speed=NormalSpeed,bool autoSlow=false)=>Open(buffer,speed,autoSlow,null);
        private bool Open(ReplayBuffer buffer,float speed,bool autoSlow,RenderTexture target)
        {
            if(app==null||buffer==null||buffer.Count<2||!ValidSpeed(speed))return false;
            if(recorder!=null&&recorder.Recording)return false;
            Cut();
            var stage=ReplayStage.TryCreate(ball,players);
            if(stage==null)return false;
            var camera = UnityEngine.Camera.main;
            if (camera == null && target != null) { stage.Dispose(); return false; }
            if (camera != null) lens = new ReplayLens(camera, app.Config.Court, buffer, target);
            Driven=target!=null;
            Stage=stage;this.buffer=buffer;Speed=speed;Duration=buffer.Duration;Head=0f;eventsDone=-1f;atEnd=false;Playing=true;
            AutoSlowActive=autoSlow&&ReplaySlowWindow.Find(buffer,AutoSlowBefore,AutoSlowMaxAfter,out slowFrom,out slowTo);
            if(!AutoSlowActive){slowFrom=float.NaN;slowTo=float.NaN;}
            ball.SetHidden(BallHideReason.Replay,true);players.SetHidden(true);
            // The live game's target marker (the frozen diamond of the last stroke) stays on after the point: it is not drawn over the copy (SP-56).
            reticle=app.GetComponentInChildren<AimReticleView>(true);if(reticle!=null)reticle.SetHidden(true);
            // The rival's serve ritual may be on (the pause outlasts the one second the recorder keeps after the point): it draws no second ball meanwhile.
            ritual=app.GetComponent<RivalServeRitualView>();if(ritual!=null)ritual.Suppressed=true;
            Show();
            return true;
        }
        // RAL-212, driven mode: the same scene and camera as Play, drawn into target; the head moves only with ShowAt. Cut, a point that begins, the mode
        // that changes and a recorder that forgot the point end it like any replay (Ended(false)).
        public bool OpenDriven(ReplayBuffer buffer,RenderTexture target)=>target!=null&&Open(buffer,NormalSpeed,false,target);
        public void ShowAt(float source)
        {
            if(!Playing||!Driven)return;
            Head=Mathf.Clamp(source,0f,Duration);
            Show();
        }
        // The best point the recorder kept. The automatic slow motion only applies to a point the human won (a confirmed stroke to anchor on): never to the longest rally.
        public bool PlayBest(float speed=NormalSpeed,bool autoSlow=false)=>recorder!=null&&Play(recorder.Best,speed,autoSlow&&recorder.Tally.Kind==BestPointKind.HumanWon);
        public bool SetSpeed(float speed)
        {
            if(!Playing||!ValidSpeed(speed))return false;
            Speed=speed;AutoSlowActive=false; // the player's choice wins for the rest of this replay
            return true;
        }
        private static bool ValidSpeed(float speed)=>speed==NormalSpeed||speed==SlowSpeed;
        // Stops it and gives the live views back. Harmless when nothing is playing.
        public void Cut(){if(Playing)End(false);}

        // What Update does with the real time since the last frame (public so a test can feed it frames).
        public void Tick(float unscaledDeltaTime)
        {
            if(!Playing)return;
            // The point must still exist, before any other exit (paused, last frame): the recorder forgets it when Demo is switched on (spec 8.6),
            // and a replay of a point that is gone is cut, never frozen on a stale pose nor reported as seen to the end.
            if(buffer==null||buffer.Count<2){End(false);return;}
            if(Driven||app.Clock.Paused)return;
            // The last frame was drawn on the previous Update and has been rendered: now the stage can go.
            if(atEnd){End(true);return;}
            // The recorder keeps at most MaxFrameSeconds of a frame, so a hitch (the app was in the background) skips no more than that.
            Head=Advanced(Head,Mathf.Clamp(unscaledDeltaTime,0f,ReplayRecorder.MaxFrameSeconds));
            if(Head>=Duration){Head=Duration;atEnd=true;}
            Show();
        }
        // The head after real seconds of playing. A frame that crosses an edge of the automatic window is split there, each part at its own speed, so the real time to
        // the end is Duration plus the window's length whatever the frame is. Window = [from, to): the speed is SlowSpeed from `from` and back to Speed at `to`.
        private float Advanced(float head,float real)
        {
            if(!AutoSlowActive)return head+real*Speed;
            if(head<slowFrom)
            {
                float need=(slowFrom-head)/Speed;
                if(real<=need)return head+real*Speed;
                real-=need;head=slowFrom;
            }
            if(head<slowTo)
            {
                float need=(slowTo-head)/SlowSpeed;
                if(real<=need)return head+real*SlowSpeed;
                real-=need;head=slowTo;
            }
            return head+real*Speed;
        }
        private void Show()
        {
            // The recorder forgot the point under an open replay (Demo was switched on: spec 8.6): there is nothing left to show, so it is cut, not frozen.
            if(!buffer.Sample(Head,pose)){End(false);return;}
            Stage.Apply(pose);
            lens?.Show(Head);
            // Each contact sounds once, at the first frame the head reaches it, whatever the speed. A driven replay is silent.
            if(!Driven)for(int i=0;i<buffer.EventCount;i++)
            {
                if(buffer.EventKind(i)!=ReplayEventKind.Contact)continue;
                float at=buffer.EventTime(i);
                if(at>eventsDone&&at<=Head)app.Scape?.BallContact((SurfaceId)buffer.EventSurface(i),buffer.EventSpeed(i));
            }
            eventsDone=Head;
        }
        private void End(bool completed)
        {
            Restore();
            Ended?.Invoke(completed);
        }
        // Gives back everything Play took: the live views, the ritual's drawing and the stage.
        private void Restore()
        {
            Playing=false;Driven=false;atEnd=false;AutoSlowActive=false;slowFrom=float.NaN;slowTo=float.NaN;
            if(ball!=null)ball.SetHidden(BallHideReason.Replay,false);
            if(players!=null)players.SetHidden(false);
            if(reticle!=null){reticle.SetHidden(false);reticle=null;}
            if(Stage!=null){Stage.Dispose();Stage=null;}
            lens?.Dispose();lens=null;
            buffer=null;
            if(ritual!=null){ritual.Suppressed=false;ritual=null;}
        }
    }
}

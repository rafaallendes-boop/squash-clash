using System;
using System.Collections.Generic;
using SquashClash.Core.Rally;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Rally;
using SquashClash.Runtime.Visual;
using UnityEngine;
namespace SquashClash.Runtime.Audio
{
    // Spec 2026-12-12-puntos-en-silencio: applause after a point with a winner. View only: listens to PointEnded,
    // RallyStarted and ModeChanged and reads the phase, pause and replay. Its own source on its own child
    // ("Applause"), with clips for three rally lengths and the match result. AudioScape,
    // its pool and its mix are untouched. It starts Delay after the point closes, once the end-of-point jingle has ended, and only
    // if that same point is still over; a new rally (next point, «Seguir», the serve, «Revancha»), leaving the match, the replay
    // or the pause cut it dry. Nothing plays in batch mode and nothing is allocated after Initialize.
    public sealed class RallyApplause : MonoBehaviour
    {
        public const string ClipName="scape-applause";
        private const float PitchSpread=.035f;
        // The jingle ends at AudioScape.JingleDelay + 420 ms = 0.60 s: 50 ms of air before the applause.
        public const float Delay=.65f;
        // Source volume per level (low, medium, high); a test keeps every level under the player's contact and under the jingle.
        public static readonly IReadOnlyList<float> Levels=new[]{.07f,.09f,.11f};
        public static readonly IReadOnlyList<string> LevelNames=new[]{"bajo","medio","alto"};
        // DEV switch (default on) and DEV level (default medium): not remembered between launches and not DefaultPreset keys.
        public static bool On=true;
        public static int Level=1;
        // The crowd's size scales the volume (CourtPalette.ApplauseGain: sparse Barrio softer, full Noche louder), never above the loudest
        // level, which the mix tests already keep under the contact and the jingle.
        public float Volume
        {
            get
            {
                float level=Levels[Mathf.Clamp(Level,0,Levels.Count-1)];
                float gain=app!=null?SquashClash.Runtime.Court.CourtPalette.For(app.ActiveCourtTheme).ApplauseGain:1f;
                return Mathf.Min(level*gain,Levels[Levels.Count-1]);
            }
        }
        public AudioClip Clip {get;private set;}
        // Applause asked (counted in batch mode too), applause that reached the source (always zero in batch mode), and cuts of a sounding one.
        public int Requests {get;private set;}
        public int Played {get;private set;}
        public int Cuts {get;private set;}
        public float LastVolume {get;private set;}
        public bool Sounding {get;private set;}
        public bool Pending=>pendingIn>=0;
        // Test seam: replaces ReplayPlayer.Playing when set.
        public Func<bool> ReplayProbe {get;set;}
        private AppBootstrap app;private RallyDirector rally;private ReplayPlayer replay;private ResumeOverlay overlay;private AudioSource source;
        private AudioClip light,medium,ovation,pendingClip;
        private uint pitchRandom=2412419u;
        private float pendingIn=-1,soundingFor;private int pendingPoint=-1;
        public void Initialize(AppBootstrap app)
        {
            if(this.app!=null)return;this.app=app;rally=app.Rally;replay=app.GetComponent<ReplayPlayer>();overlay=app.GetComponent<ResumeOverlay>();
            // Its own child, so the app object keeps only the contact audio's source and the scape's child keeps its exact count.
            var holder=new GameObject("Applause");holder.transform.SetParent(transform,false);
            source=holder.AddComponent<AudioSource>();source.playOnAwake=false;source.spatialBlend=0;source.loop=false;
            Clip=LoadClip(ClipName);source.clip=Clip;
            light=LoadClip("scape-applause-light");
            medium=LoadClip("scape-applause-medium");
            ovation=LoadClip("scape-applause-ovation");
            if(rally!=null){rally.PointEnded+=PointClosed;rally.RallyStarted+=Cut;rally.ModeChanged+=OnModeChanged;}
        }
        private static AudioClip LoadClip(string name)
        {
            var clip=Resources.Load<AudioClip>("Audio/"+name);
            if(clip!=null)clip.LoadAudioData();
            return clip;
        }
        // Same order as the rival's breath and the squeak: the DEV switch and «Sonido» off ask nothing at all.
        public void PointClosed(PointResult point)
        {
            if(app==null||rally==null||!point.Winner.HasValue||!On||!AudioScape.SoundOn)return;
            if(rally.Phase==RallyPhase.MatchOver)pendingClip=ovation;
            else if(LongRally.IsLong(point.Winner,point.Shots))pendingClip=Clip;
            else pendingClip=point.Shots<=3?light:medium;
            pendingIn=Delay;pendingPoint=rally.PointsPlayed;
        }
        private bool ReplayPlaying=>ReplayProbe!=null?ReplayProbe():replay!=null&&replay.Playing;
        private bool SamePointStillOver=>rally.Active&&(rally.Phase==RallyPhase.PointOver||rally.Phase==RallyPhase.MatchOver)&&rally.PointsPlayed==pendingPoint;
        public void Tick(float dt)
        {
            if(app==null)return;
            // Paused or behind the system layer: a sounding applause is cut, a pending one waits (like the jingle).
            if(app.Clock==null||app.Clock.Paused||overlay!=null&&overlay.IsVisible){if(Sounding)Cut();return;}
            // The replay cuts a sounding applause and drops a pending one on the first tick it is active (spec §3.2), so skipping
            // the replay never lets the applause start afterwards.
            if(ReplayPlaying){Cut();return;}
            if(Sounding)
            {
                soundingFor-=dt;if(soundingFor<=0)Sounding=false;
                return;
            }
            if(pendingIn<0||dt<=0)return;
            pendingIn-=dt;if(pendingIn>0)return;
            pendingIn=-1;
            // Everything is checked again at the start: otherwise it is dropped, never delayed.
            if(!SamePointStillOver||!On||!AudioScape.SoundOn||pendingClip==null)return;
            pitchRandom^=pitchRandom<<13;pitchRandom^=pitchRandom>>17;pitchRandom^=pitchRandom<<5;
            float pitch=1+((pitchRandom&0xFFFFFF)/(float)0x800000-1)*PitchSpread;
            Requests++;LastVolume=Volume;Sounding=true;soundingFor=pendingClip.length/pitch;
            source.clip=pendingClip;source.pitch=pitch;
            if(Application.isBatchMode)return;
            source.volume=LastVolume;source.Play();Played++;
        }
        // A dry stop, no tail: the applause is never heard once a rally starts.
        public void Cut()
        {
            if(Sounding){Sounding=false;Cuts++;if(!Application.isBatchMode&&source!=null)source.Stop();}
            pendingIn=-1;
        }
        private void OnModeChanged(bool active){if(!active)Cut();}
        private void LateUpdate()=>Tick(Mathf.Min(Time.unscaledDeltaTime,.05f));
        private void OnDestroy(){if(rally!=null){rally.PointEnded-=PointClosed;rally.RallyStarted-=Cut;rally.ModeChanged-=OnModeChanged;}}
    }
}

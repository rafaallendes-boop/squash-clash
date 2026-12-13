using SquashClash.Core.Court;
using SquashClash.Core.Rally;
using SquashClash.Core.Shot;
using SquashClash.Core.Simulation;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Ball;
using SquashClash.Runtime.Rally;
using UnityEngine;
using UnityEngine.UIElements;
namespace SquashClash.Runtime.Audio
{
    public enum ScapeSound {BounceFloor,BounceWall,FrontWall,RivalStep,RivalRacket,PointWon,PointLost,UiClick,BounceGlass,RivalBreath1,RivalBreath2,RivalBreath3,Squeak}
    // First run, sound layer: what the court sounds like around the player's own stroke. It only listens to events that
    // already exist (ball contacts, the rival's swing, the end of a point, button presses) and asks a fixed pool of
    // sources to play a synthesized clip (scripts/audio/make_audioscape.py). The player's contact audio is not here:
    // ShotFeedback keeps its own source, clips, moment and order, and this view never subscribes to its delivery.
    // Mix: at its loudest every court sound peaks at half the quietest contact clip or less (a test measures it).
    // Each repeat shifts pitch a little and harder contacts are slightly louder and higher. No sound in batch mode,
    // none of the court's while the game is paused, and no allocation after start.
    public sealed class AudioScape : MonoBehaviour
    {
        public const int Voices=6,Sounds=13;
        public const string SoundKey="sc.firstRun.sound";
        // PitchSpread: random shift per repeat (+-). PowerPitch: total shift from the softest to the hardest contact.
        public const float PitchSpread=.05f,PowerPitch=.06f,MaxVolume=.35f,StepMeters=.9f,JingleDelay=.18f,QuietSpeed=1.2f,AmbienceVolume=.14f;
        private const float FullSpeed=24f,FullRun=4.8f,TeleportMeters=.5f;
        private const float InPlayAmbienceVolume=.055f,AmbienceFadeSeconds=.5f;
        private static readonly string[] ClipNames={"scape-bounce-floor","scape-bounce-wall","scape-front-wall","scape-rival-step","scape-rival-racket","scape-point-won","scape-point-lost","scape-ui-click","scape-bounce-glass","scape-rival-breath-1","scape-rival-breath-2","scape-rival-breath-3","scape-squeak"};
        // Source volume at full power; the softest contact plays at 60 % of it.
        // Set against the quietest contact clip (impact-valid, peak 0.29 at full volume): each sound at its loudest
        // peaks at no more than half of that (front wall 0.14, squeak 0.132, floor 0.12, rival racket 0.11, walls 0.10, steps 0.06).
        private static readonly float[] BaseVolume={.18f,.21f,.20f,.16f,.33f,.32f,.30f,.30f,.19f,.10f,.10f,.10f,.17f};
        private static readonly string[] ClickPrefixes={"menu-","tutorial-","pause-","match-result-","rally-","difficulty-"};
        // DEV switch (default on): the back-wall glass has its own "toc"; off, it sounds like the side walls again. Not remembered.
        public static bool GlassSoundOn=true;
        public static bool PerfectOwnOn=true;
        // DEV switch (default on): the rival puffs when tired. Off: exactly as before. Not remembered.
        public static bool RivalBreathOn=true;
        // DEV switch (default on): the sneaker squeak when a body is stretched for the reception. Off: exactly as before. Not remembered.
        public static bool SqueakOn=true;
        private static bool? soundOn;
        // The "Sonido" switch: mutes the whole game (listener volume), remembered between launches.
        public static bool SoundOn
        {
            get=>soundOn??PlayerPrefs.GetInt(SoundKey,1)==1;
            set{soundOn=value;PlayerPrefs.SetInt(SoundKey,value?1:0);PlayerPrefs.Save();AudioListener.volume=value?1:0;}
        }
        private readonly AudioClip[] clips=new AudioClip[Sounds];private readonly int[] counts=new int[Sounds];
        private readonly AudioSource[] voices=new AudioSource[Voices];private AudioSource ambience;
        private AppBootstrap app;private BallSimulationHost host;private RallyDirector rally;private VisualElement root;
        private int nextVoice;private uint random=2891336453u;
        private bool rivalPending,ambienceOn,hasRival;private float jingleIn=-1,stepRun;private ScapeSound jingle;private Vector2 lastRival;
        public bool ClipsLoaded
        {
            get
            {
                if(ambience==null||ambience.clip==null||ambience.clip.loadState!=AudioDataLoadState.Loaded)return false;
                for(int i=0;i<Sounds;i++)if(clips[i]==null||clips[i].loadState!=AudioDataLoadState.Loaded)return false;
                return true;
            }
        }
        public int TotalRequests {get;private set;}
        // Rival breath: the tired rival exhales so the player can hear it (the energy bar's own energy and tone decide).
        // Below the onset (amber or red) after a point ends, after BreathPointDelay; in the red zone also after its own stroke,
        // at most one breath per BreathCooldown seconds. Dropped, never delayed, while the human swings; never for the human.
        public const float BreathPointDelay=.55f,BreathStrokeDelay=.3f,BreathCooldown=3f;
        public int BreathRequests=>counts[(int)ScapeSound.RivalBreath1]+counts[(int)ScapeSound.RivalBreath2]+counts[(int)ScapeSound.RivalBreath3];
        // Wanted breaths dropped because the human was swinging.
        public int BreathSuppressed {get;private set;}
        // Test seam: replaces the real swing state when set.
        public System.Func<bool> SwingBusyProbe {get;set;}
        // The human's swing window: the gesture is being drawn, the order was accepted (intention, impact, follow-through) or the contact is awaited.
        public bool HumanSwingBusy
        {
            get
            {
                if(SwingBusyProbe!=null)return SwingBusyProbe();
                if(app==null)return false;
                if(swingView==null)swingView=app.GetComponent<SquashClash.Runtime.Shot.SwingView>();
                if(shotController==null)shotController=app.GetComponent<SquashClash.Runtime.Shot.ShotController>();
                if(gesturePreview==null)gesturePreview=app.GetComponent<SquashClash.Runtime.Shot.GesturePreview>();
                return swingView!=null&&swingView.Phase!=SquashClash.Runtime.Shot.SwingPhase.Idle||shotController!=null&&shotController.WaitingForContact||gesturePreview!=null&&gesturePreview.Active;
            }
        }
        private SquashClash.Runtime.Shot.SwingView swingView;private SquashClash.Runtime.Shot.ShotController shotController;private SquashClash.Runtime.Shot.GesturePreview gesturePreview;
        private float breathIn=-1,sinceBreath=99;private bool breathAfterStroke;private int lastBreath=-1;
        // 0 off or at/above the onset, 1 amber, 2 red: read from the rival's energy exactly as the HUD bar does.
        private int RivalTone()
        {
            var fatigue=rally!=null&&rally.Active?rally.FatigueSettings:null;var energy=rally!=null?rally.RivalEnergy:null;
            return fatigue==null||!fatigue.Enabled||energy==null?0:fatigue.Tone(energy.Energy);
        }
        private bool BreathWanted(bool afterStroke)=>app!=null&&RivalBreathOn&&(afterStroke?RivalTone()==2&&sinceBreath>=BreathCooldown:RivalTone()>0);
        public void BreathAfterPoint(){if(BreathWanted(false)){breathIn=BreathPointDelay;breathAfterStroke=false;}}
        public void BreathAfterRivalStroke(){if(BreathWanted(true)&&breathIn<0){breathIn=BreathStrokeDelay;breathAfterStroke=true;}}
        private void PlayBreath()
        {
            if(!BreathWanted(breathAfterStroke)||!SoundOn)return;
            if(HumanSwingBusy){BreathSuppressed++;return;}
            // Never the same exhale twice in a row; a little level and pitch variety.
            int variant=lastBreath<0?(int)(Next()*3):(lastBreath+1+(int)(Next()*2))%3;if(variant>2)variant=2;
            lastBreath=variant;sinceBreath=0;
            var sound=(ScapeSound)((int)ScapeSound.RivalBreath1+variant);
            Request(sound,BaseVolume[(int)sound]*(.8f+.2f*Next()),1+(Next()*2-1)*.04f);
        }
        // Sneaker squeak: a body that enters a stretched reception (plan Reason "stretched", slack 0; ReceptionPlanner.cs) squeaks once.
        // Read from Tick (view layer): the last plan version seen per body, so one reception never asks twice.
        private int seenHumanPlan,seenRivalPlan;private int humanSqueaks,rivalSqueaks;
        public int SqueakRequests(PlayerId who)=>who==PlayerId.Human?humanSqueaks:rivalSqueaks;
        public void ReceptionPlanned(PlayerId who,ReceptionPlan plan)
        {
            if(app==null)return;
            ref int seen=ref (who==PlayerId.Human?ref seenHumanPlan:ref seenRivalPlan);
            if(plan.Contact.Version==seen)return;
            seen=plan.Contact.Version;
            // Same order as the breath: the DEV switch and the Sonido switch ask nothing at all when off.
            if(!plan.Reachable||plan.Reason!="stretched"||!SqueakOn||!SoundOn)return;
            if(who==PlayerId.Human)humanSqueaks++;else rivalSqueaks++;
            Request(ScapeSound.Squeak,BaseVolume[(int)ScapeSound.Squeak]*(.8f+.2f*Next()),1+(Next()*2-1)*PitchSpread);
        }
        // Requests that reached a source (always zero in batch mode).
        public int Played {get;private set;}
        public float LastVolume {get;private set;}
        public float LastPitch {get;private set;}
        public ScapeSound LastSound {get;private set;}
        // Court ambience: only while a rally or match is being played and the game is not paused.
        public bool AmbienceWanted=>app!=null&&rally!=null&&rally.Active&&app.Clock!=null&&!app.Clock.Paused;
        // How many times the ambience loop was asked to start (counted in batch mode too).
        public int AmbienceStarts {get;private set;}
        private bool audioReset;
        // Device robustness: the audio system came back from an interruption or a route change (call, alarm,
        // headphones): its sources may have been stopped without the game being paused, so the loop is asked for again.
        public void OnAudioConfigurationChanged(bool deviceWasChanged){audioReset=true;}
        public int Requests(ScapeSound sound)=>counts[(int)sound];
        public AudioClip ClipOf(ScapeSound sound)=>clips[(int)sound];
        public AudioClip AmbienceClip=>ambience!=null?ambience.clip:null;
        // The loudest a sound is ever asked to play (source volume).
        public static float TopVolume(ScapeSound sound)=>BaseVolume[(int)sound];
        public void Initialize(AppBootstrap app)
        {
            if(this.app!=null)return;this.app=app;host=app.Host;rally=app.Rally;
            // Sources live on a child so the app object keeps only the contact audio's own source.
            var holder=new GameObject("Audio scape");holder.transform.SetParent(transform,false);
            for(int i=0;i<Sounds;i++){clips[i]=Resources.Load<AudioClip>("Audio/"+ClipNames[i]);if(clips[i]!=null)clips[i].LoadAudioData();}
            for(int i=0;i<Voices;i++)voices[i]=Source(holder,false);
            ambience=Source(holder,true);ambience.clip=Resources.Load<AudioClip>("Audio/scape-ambience");ambience.volume=AmbienceVolume;
            if(ambience.clip!=null)ambience.clip.LoadAudioData();
            host.ContactRaised+=OnContact;
            if(rally!=null){rally.RivalSwing+=OnRivalSwing;rally.PointEnded+=OnPointEnded;}
            root=app.GetComponent<UIDocument>().rootVisualElement;
            root.RegisterCallback<ClickEvent>(OnUiClick,TrickleDown.TrickleDown);root.RegisterCallback<NavigationSubmitEvent>(OnUiSubmit,TrickleDown.TrickleDown);
            AudioListener.volume=SoundOn?1:0;
            AudioSettings.OnAudioConfigurationChanged+=OnAudioConfigurationChanged;
        }
        private static AudioSource Source(GameObject holder,bool loop)
        {
            var source=holder.AddComponent<AudioSource>();source.playOnAwake=false;source.spatialBlend=0;source.loop=loop;return source;
        }
        private float Next(){random^=random<<13;random^=random>>17;random^=random<<5;return (random&0xFFFFFF)/(float)0x1000000;}
        private void Request(ScapeSound sound,float volume,float pitch)
        {
            int index=(int)sound;counts[index]++;TotalRequests++;LastSound=sound;LastVolume=volume;LastPitch=pitch;
            if(Application.isBatchMode||clips[index]==null)return;
            var voice=voices[nextVoice];nextVoice=(nextVoice+1)%Voices;
            voice.clip=clips[index];voice.volume=volume;voice.pitch=pitch;voice.Play();Played++;
        }
        // strength 0..1: how hard the contact was. Slightly louder and higher with it; a small random shift on every repeat.
        private void RequestScaled(ScapeSound sound,float strength)
        {
            strength=Mathf.Clamp01(strength);
            Request(sound,BaseVolume[(int)sound]*(.6f+.4f*strength),1+(Next()*2-1)*PitchSpread+PowerPitch*(strength-.5f));
        }
        // speed: how fast the ball met the surface, along its normal (m/s).
        public void BallContact(SurfaceId surface,float speed)
        {
            if(app==null||speed<QuietSpeed)return; // rolling and dying bounces stay quiet, as in ImpactFx
            RequestScaled(SoundFor(surface),speed/FullSpeed);
        }
        // The back wall is the glass: its own toc, unless the DEV switch sends it back to the side-wall sound.
        private static ScapeSound SoundFor(SurfaceId surface)=>surface==SurfaceId.Floor?ScapeSound.BounceFloor:surface==SurfaceId.FrontWall?ScapeSound.FrontWall:
            surface==SurfaceId.BackWall&&GlassSoundOn?ScapeSound.BounceGlass:ScapeSound.BounceWall;
        public void Click(){if(app!=null)Request(ScapeSound.UiClick,BaseVolume[(int)ScapeSound.UiClick],1+(Next()*2-1)*PitchSpread*.5f);}
        private void OnContact(ContactEvent contact)
        {
            if(!contact.Persistent)BallContact(contact.Surface,Mathf.Abs(Vector3.Dot(contact.ApproachVelocity,contact.Normal)));
        }
        private void OnRivalSwing(StrokeSide side,bool contact){if(contact)rivalPending=true;}
        private void OnPointEnded(PointResult point)
        {
            BreathAfterPoint();
            if(!point.Winner.HasValue)return;
            jingle=point.Winner.Value==PlayerId.Human?ScapeSound.PointWon:ScapeSound.PointLost;jingleIn=JingleDelay;
        }
        private void OnUiClick(ClickEvent e)=>ClickFor(e.target as VisualElement);
        private void OnUiSubmit(NavigationSubmitEvent e)=>ClickFor(e.target as VisualElement);
        // Only the game's own buttons click; developer tools (the latency calibration among them) stay silent.
        private void ClickFor(VisualElement target)
        {
            for(var e=target;e!=null;e=e.parent)
            {
                if(!(e is Button)||string.IsNullOrEmpty(e.name))continue;
                for(int i=0;i<ClickPrefixes.Length;i++)if(e.name.StartsWith(ClickPrefixes[i],System.StringComparison.Ordinal)){Click();return;}
                return;
            }
        }
        public void Tick(float dt)
        {
            if(app==null)return;
            // The rival's stroke is judged once its velocity is in the ball (the director relaunches from the contact state).
            if(rivalPending)
            {
                rivalPending=false;BreathAfterRivalStroke();
                if(host.ActiveConfig!=null)RequestScaled(ScapeSound.RivalRacket,host.Current.Velocity.magnitude/(float)host.ActiveConfig.Source.Get("shot.vMax"));
            }
            bool paused=app.Clock==null||app.Clock.Paused,want=AmbienceWanted&&ambience.clip!=null,audible=!Application.isBatchMode;
            if(want&&dt>0)
            {
                bool ballInPlay=rally.Phase==RallyPhase.HumanReception||rally.Phase==RallyPhase.RivalReception;
                float targetVolume=ballInPlay?InPlayAmbienceVolume:AmbienceVolume;
                ambience.volume=Mathf.MoveTowards(ambience.volume,targetVolume,(AmbienceVolume-InPlayAmbienceVolume)*dt/AmbienceFadeSeconds);
            }
            if(audioReset){audioReset=false;ambienceOn=false;}
            if(want!=ambienceOn)
            {
                ambienceOn=want;
                if(want)AmbienceStarts++;
                if(audible){if(!want)ambience.Pause();else{ambience.UnPause();if(!ambience.isPlaying)ambience.Play();}}
            }
            // A source the system stopped behind the game's back starts again on its own.
            else if(want&&audible&&!ambience.isPlaying){AmbienceStarts++;ambience.Play();}
            if(paused)return;
            if(rally!=null&&rally.Active){ReceptionPlanned(PlayerId.Human,rally.HumanPlan);ReceptionPlanned(PlayerId.Rival,rally.RivalPlan);}
            sinceBreath+=dt;
            if(breathIn>=0&&dt>0){breathIn-=dt;if(breathIn<=0){breathIn=-1;PlayBreath();}}
            if(jingleIn>=0&&dt>0)
            {
                jingleIn-=dt;
                if(jingleIn<=0){jingleIn=-1;Request(jingle,BaseVolume[(int)jingle],1);}
            }
            // Rival footsteps: one per StepMeters actually run; a jump (the serve places the body) is not a run.
            var body=rally!=null&&rally.Active?rally.Rival:null;
            if(body==null){hasRival=false;stepRun=0;return;}
            var at=body.Position;
            if(!hasRival){hasRival=true;lastRival=at;return;}
            float moved=(at-lastRival).magnitude;lastRival=at;
            if(moved>TeleportMeters){stepRun=0;return;}
            stepRun+=moved;
            if(stepRun>=StepMeters){stepRun-=StepMeters;RequestScaled(ScapeSound.RivalStep,body.Speed/FullRun);}
        }
        private void LateUpdate()=>Tick(Mathf.Min(Time.unscaledDeltaTime,.05f));
        private void OnDestroy()
        {
            AudioSettings.OnAudioConfigurationChanged-=OnAudioConfigurationChanged;
            if(host!=null)host.ContactRaised-=OnContact;
            if(rally!=null){rally.RivalSwing-=OnRivalSwing;rally.PointEnded-=OnPointEnded;}
            if(root!=null){root.UnregisterCallback<ClickEvent>(OnUiClick,TrickleDown.TrickleDown);root.UnregisterCallback<NavigationSubmitEvent>(OnUiSubmit,TrickleDown.TrickleDown);}
        }
    }
}

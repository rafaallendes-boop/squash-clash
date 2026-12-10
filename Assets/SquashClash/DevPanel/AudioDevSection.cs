using SquashClash.Runtime.App;
using SquashClash.Runtime.Audio;
using UnityEngine.UIElements;
namespace SquashClash.DevPanel
{
    // DEV only (asmdef SQUASH_DEV || UNITY_EDITOR). Switches (default on): back-wall glass "toc" (off: like the side walls) and the player's own drier Perfect contact (off: impact-perfect as before) and the rival's tired breathing (off: silent as before) and the sneaker squeak on a stretched reception (off: silent as before) and the applause after a long rally (off: silent as before), plus its level (low/medium/high, default medium).
    // Not remembered between launches and not a DefaultPreset key.
    public sealed class AudioDevSection
    {
        public VisualElement Root {get;}=new Foldout{name="audio-dev-section",text="Audio de prueba",value=true};
        public AudioDevSection(AppBootstrap app)
        {
            Root.style.flexShrink=0;
            Button button=null;
            string Text()=>"Vidrio de fondo propio: "+(AudioScape.GlassSoundOn?"sí":"no");
            button=new Button(()=>DevControlLog.Run(app,"audio-glass-toggle",()=>{AudioScape.GlassSoundOn=!AudioScape.GlassSoundOn;button.text=Text();})){name="audio-glass-toggle",text=Text()};
            button.style.minHeight=44;button.style.whiteSpace=WhiteSpace.Normal;Root.Add(button);
            Button own=null;
            string OwnText()=>"Golpe Perfecto propio: "+(AudioScape.PerfectOwnOn?"sí":"no");
            own=new Button(()=>DevControlLog.Run(app,"audio-perfect-toggle",()=>{AudioScape.PerfectOwnOn=!AudioScape.PerfectOwnOn;own.text=OwnText();})){name="audio-perfect-toggle",text=OwnText()};
            own.style.minHeight=44;own.style.whiteSpace=WhiteSpace.Normal;Root.Add(own);
            Button breath=null;
            string BreathText()=>"Resoplido del rival: "+(AudioScape.RivalBreathOn?"sí":"no");
            breath=new Button(()=>DevControlLog.Run(app,"audio-breath-toggle",()=>{AudioScape.RivalBreathOn=!AudioScape.RivalBreathOn;breath.text=BreathText();})){name="audio-breath-toggle",text=BreathText()};
            breath.style.minHeight=44;breath.style.whiteSpace=WhiteSpace.Normal;Root.Add(breath);
            Button squeak=null;
            string SqueakText()=>"Chirrido de zapatillas: "+(AudioScape.SqueakOn?"sí":"no");
            squeak=new Button(()=>DevControlLog.Run(app,"audio-squeak-toggle",()=>{AudioScape.SqueakOn=!AudioScape.SqueakOn;squeak.text=SqueakText();})){name="audio-squeak-toggle",text=SqueakText()};
            squeak.style.minHeight=44;squeak.style.whiteSpace=WhiteSpace.Normal;Root.Add(squeak);
            Button applause=null;
            string ApplauseText()=>"Aplauso de rally largo: "+(RallyApplause.On?"sí":"no");
            applause=new Button(()=>DevControlLog.Run(app,"audio-applause-toggle",()=>{RallyApplause.On=!RallyApplause.On;applause.text=ApplauseText();})){name="audio-applause-toggle",text=ApplauseText()};
            applause.style.minHeight=44;applause.style.whiteSpace=WhiteSpace.Normal;Root.Add(applause);
            Button applauseVolume=null;
            string VolumeText()=>"Volumen del aplauso: "+RallyApplause.LevelNames[RallyApplause.Level];
            applauseVolume=new Button(()=>DevControlLog.Run(app,"audio-applause-volume",()=>{RallyApplause.Level=(RallyApplause.Level+1)%RallyApplause.Levels.Count;applauseVolume.text=VolumeText();})){name="audio-applause-volume",text=VolumeText()};
            applauseVolume.style.minHeight=44;applauseVolume.style.whiteSpace=WhiteSpace.Normal;Root.Add(applauseVolume);
        }
    }
}

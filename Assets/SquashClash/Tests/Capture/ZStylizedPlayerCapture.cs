// Editor only (SP-97 fix 2): the capture restores state through runtime seams that exist only in the editor.
#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using SquashClash.Core.Config;
using SquashClash.Core.Court;
using SquashClash.Core.Players;
using SquashClash.Core.Rally;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Rally;
using SquashClash.Runtime.Shot;
using SquashClash.Runtime.Visual;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
namespace SquashClash.Capture
{
    // SP-97 evidence (spec 2026-12-21-stylized-3d-player, section 8): both drawn players on the Show Court, at iPhone SE (375x667 pt) and
    // iPhone Pro (402x874 pt) with the safe area of each simulated. A seeded Demo rally through the unchanged match camera and HUD gives the
    // match view, a run and a lunge; a second camera (made here, never the match camera) frames each player at three quarters, the human's
    // racket and the four selector portraits. Run with scripts/capture.sh <set> <dir> ZStylizedPlayerCapture. Separate capture assembly:
    // no regression counts.
    // State (SP-97 fix 1, Codex r1 on PR #266): before the first boot the capture keeps everything it or the Main scene changes, and
    // Shutdown puts it all back in a finally, so a failed capture restores it too (the TearDown runs Shutdown as well): the value or absence
    // of sc.firstRun.level and sc.firstRun.guidedRally (FirstRunFlow writes them even with OpenAtBoot off; SetCourtTheme writes none),
    // Application.targetFrameRate (AppBootstrap.Awake sets 60), AudioListener.volume (AudioScape.Initialize), the raw OpenAtBoot override
    // and the simulated safe area as they were found (not their defaults). MetricsLog writes to a fresh temporary folder through
    // AppBootstrap.MetricsDirectoryOverride, so the app's own metrics are never pruned and its install-id.txt is never created or read;
    // the folder is deleted afterwards.
    public sealed class ZStylizedPlayerCapture
    {
        private readonly struct Phone
        {
            public readonly string Name;public readonly int Width,Height,Top,Bottom;
            public Phone(string name,int width,int height,int top,int bottom){Name=name;Width=width;Height=height;Top=top;Bottom=bottom;}
        }
        private static readonly Phone[] Phones={new Phone("se-375x667",750,1334,0,0),new Phone("pro-402x874",1206,2622,186,102)};
        private static readonly string[] Profiles={PlayerCatalog.ReferenceId,PlayerCatalog.RetrieverId,PlayerCatalog.FinisherId,PlayerCatalog.TacticianId};
        private Phone phone;private AppBootstrap app;private ShotController controller;private SwingView swing;private StrokeFx fx;private RallyDirector rally;
        private CharacterView human,rival;private UnityEngine.Camera camera,close;private RenderTexture target,closeTarget;private PanelSettings panel;
        private readonly List<GameObject> portraits=new List<GameObject>();
        private string directory;private readonly List<string> log=new List<string>();
        private double StepReal=>1d/app.Config.Physics.StepHz/app.Config.Tempo;
        private static readonly string[] TouchedPrefs={FirstRunFlow.LevelKey,"sc.firstRun.guidedRally"};
        private sealed class Saved
        {
            public int?[] Prefs; // an entry is null when that key did not exist
            public int FrameRate;public float Volume;public bool? OpenAtBoot;public (bool on,Vector2 screen,Rect safe) SafeArea;
            public string MetricsOverride,Metrics;
        }
        private Saved saved; // null: nothing kept (before the first boot, or already restored)
        private void SaveState()
        {
            if(saved!=null)return;
            saved=new Saved
            {
                Prefs=Array.ConvertAll(TouchedPrefs,key=>PlayerPrefs.HasKey(key)?PlayerPrefs.GetInt(key):(int?)null),
                FrameRate=Application.targetFrameRate,Volume=AudioListener.volume,OpenAtBoot=FirstRunFlow.OpenAtBootOverride,
                SafeArea=SafeAreaLayout.Simulation,MetricsOverride=AppBootstrap.MetricsDirectoryOverride,
                Metrics=Path.Combine(Path.GetTempPath(),"squashclash-capture-metrics-"+Guid.NewGuid().ToString("N"))
            };
            Directory.CreateDirectory(saved.Metrics);AppBootstrap.MetricsDirectoryOverride=saved.Metrics;
        }
        private void RestoreState()
        {
            if(saved==null)return;
            var s=saved;saved=null;
            try
            {
                for(int i=0;i<TouchedPrefs.Length;i++)
                    if(s.Prefs[i].HasValue)PlayerPrefs.SetInt(TouchedPrefs[i],s.Prefs[i].Value);else PlayerPrefs.DeleteKey(TouchedPrefs[i]);
                PlayerPrefs.Save();
            }
            finally
            {
                Application.targetFrameRate=s.FrameRate;AudioListener.volume=s.Volume;FirstRunFlow.OpenAtBootOverride=s.OpenAtBoot;
                SafeAreaLayout.Simulation=s.SafeArea;AppBootstrap.MetricsDirectoryOverride=s.MetricsOverride;
                if(Directory.Exists(s.Metrics))Directory.Delete(s.Metrics,true);
            }
        }

        private IEnumerator Boot()
        {
            SaveState();FirstRunFlow.OpenAtBoot=false;
            if(AppBootstrap.Instance!=null){UnityEngine.Object.Destroy(AppBootstrap.Instance.gameObject);yield return null;}
            SafeAreaLayout.Simulate(new Vector2(phone.Width,phone.Height),new Rect(0,phone.Bottom,phone.Width,phone.Height-phone.Top-phone.Bottom));
            yield return SceneManager.LoadSceneAsync("Main");yield return null;yield return null;
            app=AppBootstrap.Instance;app.GetComponent<ResumeOverlay>().Continue();app.Clock.Paused=false;app.DevTools=false;
            app.SetCourtTheme(CourtThemeId.Show);
            app.Tuning.LoadPreset(PresetCodec.FromSet(app.Tuning.Defaults,"stylized player capture",app.Build.Label),new List<string>());
            app.Tuning.Set("launcher.repeatSeconds",0);app.LaunchCurrent();
            controller=app.GetComponent<ShotController>();swing=app.GetComponent<SwingView>();fx=app.GetComponent<StrokeFx>();rally=app.Rally;
            human=app.Players.Human.Find("Figure").GetComponent<CharacterView>();rival=app.Players.Rival.Find("Figure").GetComponent<CharacterView>();
            // The default pair of the app: the reference player in its home kit against the Definidor's finisher in the away kit.
            human.SetProfile(PlayerCatalog.ReferenceId);rival.SetProfile(PlayerCatalog.FinisherId);
            yield return null;yield return null;
            Assert.That(app.ActiveCourtTheme,Is.EqualTo(CourtThemeId.Show));
            app.enabled=app.Host.enabled=controller.enabled=swing.enabled=fx.enabled=rally.enabled=human.enabled=rival.enabled=false;
            camera=UnityEngine.Camera.main;target=new RenderTexture(phone.Width,phone.Height,24);target.Create();
            camera.targetTexture=target;camera.aspect=phone.Width/(float)phone.Height;
            closeTarget=new RenderTexture(phone.Width,phone.Height,24);closeTarget.Create();
            close=new GameObject("SP-97 close-up camera").AddComponent<UnityEngine.Camera>();close.CopyFrom(camera);
            close.targetTexture=closeTarget;close.aspect=phone.Width/(float)phone.Height;close.fieldOfView=26;close.enabled=false;
            var document=app.GetComponent<UIDocument>();panel=document.panelSettings;panel.targetTexture=target;
            var root=document.rootVisualElement;root.Q("dev-bar")?.RemoveFromHierarchy();
            foreach(var id in new[]{"dev-toggle","dev-panel","shot-overlay"}){var e=root.Q(id);if(e!=null)e.style.display=DisplayStyle.None;}
            rally.Autopilot=true;rally.AutopilotTimingSigmaMs=0;rally.Level=AiLevel.Medium;rally.Seed=5;
            Assert.That(rally.StartMode(),Is.True);
            yield return null;yield return null;
        }
        private IEnumerator Shutdown()
        {
            try
            {
                if(panel!=null)panel.targetTexture=null;if(camera!=null)camera.targetTexture=null;
                foreach(var p in portraits)if(p!=null)UnityEngine.Object.Destroy(p);portraits.Clear();
                if(close!=null){UnityEngine.Object.Destroy(close.gameObject);close=null;}
                foreach(var rt in new[]{target,closeTarget})if(rt!=null){rt.Release();UnityEngine.Object.Destroy(rt);}
                target=closeTarget=null;
                if(app!=null){UnityEngine.Object.Destroy(app.gameObject);app=null;}
                yield return null;
            }
            finally{RestoreState();}
        }
        [UnityTearDown] public IEnumerator Cleanup(){yield return Shutdown();}

        private static Texture2D Read(RenderTexture source,RectInt r)
        {
            var previous=RenderTexture.active;RenderTexture.active=source;
            var texture=new Texture2D(r.width,r.height,TextureFormat.RGB24,false);
            texture.ReadPixels(new Rect(r.x,r.y,r.width,r.height),0,0);texture.Apply();RenderTexture.active=previous;return texture;
        }
        private void Save(Texture2D texture,string name)
        {
            File.WriteAllBytes(Path.Combine(directory,phone.Name+"-"+name+".png"),texture.EncodeToPNG());UnityEngine.Object.Destroy(texture);
        }
        // The whole phone frame through the match camera and the HUD.
        private IEnumerator Full(string name,string note)
        {
            app.GetComponent<RallyHud>().Refresh();yield return null;
            Save(Read(target,new RectInt(0,0,phone.Width,phone.Height)),name);
            log.Add(phone.Name+" "+name+": "+note);
        }
        // A crop of the match frame around a player, the same share of the screen on both phones.
        private void Crop(Transform player,string name)
        {
            int w=(int)(phone.Width*.46f),h=(int)(phone.Width*.62f);
            var centre=camera.WorldToViewportPoint(new Vector3(player.position.x,.95f,player.position.z));
            Save(Read(target,new RectInt(Mathf.Clamp((int)(centre.x*phone.Width)-w/2,0,phone.Width-w),Mathf.Clamp((int)(centre.y*phone.Height)-h/2,0,phone.Height-h),w,h)),name);
        }
        // The capture's own camera: from `offset` (metres from the point looked at) toward `look`.
        private IEnumerator Close(Vector3 look,Vector3 offset,float fov,string name,string note)
        {
            close.transform.position=look+offset;close.transform.rotation=Quaternion.LookRotation(-offset,Vector3.up);close.fieldOfView=fov;
            close.enabled=true;yield return null;yield return null;
            Save(Read(closeTarget,new RectInt(0,0,phone.Width,phone.Height)),name);close.enabled=false;
            log.Add(phone.Name+" "+name+": "+note);
        }
        private Texture2D LoadBack(string name)
        {
            var texture=new Texture2D(2,2,TextureFormat.RGB24,false);
            texture.LoadImage(File.ReadAllBytes(Path.Combine(directory,phone.Name+"-"+name+".png")));return texture;
        }
        private void SheetOf(Texture2D[] tiles,string name)
        {
            int w=tiles[0].width,h=tiles[0].height,gap=8;
            var sheet=new Texture2D(w*tiles.Length+gap*(tiles.Length-1),h,TextureFormat.RGB24,false);
            var pixels=new Color32[sheet.width*sheet.height];for(int i=0;i<pixels.Length;i++)pixels[i]=new Color32(255,255,255,255);sheet.SetPixels32(pixels);
            for(int i=0;i<tiles.Length;i++){sheet.SetPixels(i*(w+gap),0,w,h,tiles[i].GetPixels());UnityEngine.Object.Destroy(tiles[i]);}
            sheet.Apply();Save(sheet,name);
        }
        private bool Apart()
        {
            var a=camera.WorldToViewportPoint(app.Players.Human.position);var b=camera.WorldToViewportPoint(app.Players.Rival.position);
            return Mathf.Abs(a.x-b.x)>.16f;
        }
        // Three quarters from the front wall side (the face and the kit), a little above the head.
        private static Vector3 FrontThreeQuarter(Transform player)=>new Vector3(player.position.x<3.2f?1.5f:-1.5f,.7f,-3.1f);

        [UnityTest] public IEnumerator CaptureBothPlayersOnTheShowCourtOnBothPhones()
        {
            string set=Environment.GetEnvironmentVariable("SQUASH_CAPTURE_SET")??"sp97";
            string root=Environment.GetEnvironmentVariable("SQUASH_CAPTURE_DIR")??Path.Combine(Directory.GetParent(Application.dataPath).FullName,"Logs","capture");
            directory=Path.Combine(root,set);Directory.CreateDirectory(directory);log.Clear();
            // What the process had before the capture, to check after it that Shutdown gave all of it back.
            int rate=Application.targetFrameRate;float volume=AudioListener.volume;bool? boot=FirstRunFlow.OpenAtBootOverride;
            var safeArea=SafeAreaLayout.Simulation;string metricsOverride=AppBootstrap.MetricsDirectoryOverride;
            var prefs=Array.ConvertAll(TouchedPrefs,key=>PlayerPrefs.HasKey(key)?PlayerPrefs.GetInt(key):(int?)null);
            foreach(var p in Phones)
            {
                phone=p;yield return Boot();
                bool match=false,run=false,lunge=false;float t=0;
                int limit=(int)(240/StepReal);
                for(int i=0;i<limit&&!(match&&run&&lunge);i++)
                {
                    app.Host.Advance(StepReal);controller.ProcessPending();rally.Tick();
                    if(i%4!=0)continue;
                    const float frame=1f/60;t+=frame;
                    swing.Tick(frame);fx.Tick(frame);human.Animate(frame);rival.Animate(frame);
                    if(!match&&t>4&&Apart()&&!human.Swinging&&!rival.Swinging&&rally.Rival.Phase!=BodyPhase.Waiting)
                    {
                        match=true;
                        yield return Full("1-partido","vista de partido, humano y rival separados en pantalla");
                        yield return Close(human.transform.position+Vector3.up*.95f,FrontThreeQuarter(human.transform),34,"4-primer-plano-humano","humano (all-round, local), tres cuartos desde el frontis");
                        yield return Close(rival.transform.position+Vector3.up*.95f,FrontThreeQuarter(rival.transform),34,"5-primer-plano-rival","rival (finisher, visita), tres cuartos desde el frontis");
                        var head=human.transform.TransformPoint(human.RacketLocalPosition);
                        yield return Close(head,new Vector3(.45f,.6f,1.3f),28,"6-raqueta-humano","raqueta del humano desde el lado de la cámara de partido");
                        continue;
                    }
                    for(int f=0;f<2&&match;f++)
                    {
                        var figure=f==0?human:rival;var body=f==0?rally.Human:rally.Rival;string who=f==0?"humano":"rival";
                        if(!run&&figure.Move>.9f&&body.Speed>2f&&!figure.Swinging&&Apart())
                        {
                            run=true;yield return Full("2-carrera",who+" corre a "+body.Speed.ToString("0.0")+" m/s");Crop(figure.transform.parent,"2b-carrera-detalle");break;
                        }
                        if(!lunge&&figure.Lunge>=.97f)
                        {
                            lunge=true;yield return Full("3-estocada",who+" en estocada a "+body.Position.y.ToString("0.0")+" m del frontis");
                            Crop(figure.transform.parent,"3b-estocada-detalle");
                            yield return Close(figure.transform.position+Vector3.up*.7f,new Vector3(figure.transform.position.x<3.2f?2.5f:-2.5f,.6f,1.5f),34,"3c-estocada-primer-plano",who+" en estocada, de lado y desde atrás (el frontis está a 1-2 m)");
                            break;
                        }
                    }
                    if(i%480==0)yield return null;
                }
                Assert.That(match,Is.True,phone.Name+": the match view");Assert.That(run,Is.True,phone.Name+": a run");Assert.That(lunge,Is.True,phone.Name+": a lunge");
                // The four selector portraits in their home kits, each alone far from the court, then side by side on one sheet.
                var shots=new Texture2D[Profiles.Length];
                for(int k=0;k<Profiles.Length;k++)
                {
                    // CharacterView puts its own transform 0.9 m below its parent (the gameplay centre), so the stand is the parent.
                    var stand=new GameObject("SP-97 portrait "+Profiles[k]);portraits.Add(stand);
                    stand.transform.SetPositionAndRotation(new Vector3(100+6*k,.9f,100),Quaternion.Euler(0,180,0));
                    var actor=new GameObject("Figure");actor.transform.SetParent(stand.transform,false);
                    actor.AddComponent<CharacterView>().InitializePortrait(Profiles[k]);
                }
                yield return null;yield return null;
                for(int k=0;k<Profiles.Length;k++)
                {
                    yield return Close(new Vector3(100+6*k,.88f,100),new Vector3(.9f,.35f,4.2f),30,"7-perfil-"+Profiles[k],"perfil "+Profiles[k]+" del selector, equipación local");
                    shots[k]=LoadBack("7-perfil-"+Profiles[k]);
                }
                SheetOf(shots,"7-perfiles-selector");
                yield return Shutdown();
            }
            Assert.That(Application.targetFrameRate,Is.EqualTo(rate),"targetFrameRate restored");
            Assert.That(AudioListener.volume,Is.EqualTo(volume),"AudioListener.volume restored");
            Assert.That(FirstRunFlow.OpenAtBootOverride,Is.EqualTo(boot),"OpenAtBoot override restored");
            Assert.That(SafeAreaLayout.Simulation,Is.EqualTo(safeArea),"simulated safe area restored");
            Assert.That(AppBootstrap.MetricsDirectoryOverride,Is.EqualTo(metricsOverride),"metrics folder override restored");
            for(int i=0;i<TouchedPrefs.Length;i++)
                Assert.That(PlayerPrefs.HasKey(TouchedPrefs[i])?PlayerPrefs.GetInt(TouchedPrefs[i]):(int?)null,Is.EqualTo(prefs[i]),TouchedPrefs[i]+" restored");
            log.Add("estado restaurado tras ambos teléfonos: targetFrameRate "+rate+", volumen "+volume+", OpenAtBoot "+(boot?.ToString()??"sin override")+
                ", área segura simulada "+safeArea.on+", métricas en carpeta temporal borrada");
            File.WriteAllLines(Path.Combine(directory,"capturas.txt"),log);
            Debug.Log("[SquashClash] SP-97 stylized player capture: "+directory+"\n"+string.Join("\n",log));
        }
    }
}
#endif

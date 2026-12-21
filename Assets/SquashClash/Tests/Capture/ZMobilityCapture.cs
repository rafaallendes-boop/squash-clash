using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using SquashClash.Core.Config;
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
    // SP-94 evidence: the four mobility states (split step, early preparation, lunge, recovery to the T) in a real seeded
    // rally, through the unchanged match camera and HUD, at iPhone SE (375x667 pt) and iPhone Pro (402x874 pt) with the
    // safe area of each simulated. Writes the whole phone frame per state and one sheet of the four close-ups per phone.
    // Run with scripts/capture.sh <set> <dir> ZMobilityCapture. Separate capture assembly: no regression counts.
    // PlayerPrefs: the Demo rally writes none (records are applied only at the end of a match), but loading Main initialises
    // FirstRunFlow even with OpenAtBoot off: SelectLevel writes and saves sc.firstRun.level, and GuidedRallyProgress creates
    // sc.firstRun.guidedRally when it is missing. Boot keeps the value or the absence of both before loading Main and
    // Shutdown puts them back. The static boot flag and the simulated safe area are reset in Shutdown too.
    public sealed class ZMobilityCapture
    {
        private readonly struct Phone
        {
            public readonly string Name;public readonly int Width,Height,Top,Bottom;
            public Phone(string name,int width,int height,int top,int bottom){Name=name;Width=width;Height=height;Top=top;Bottom=bottom;}
        }
        private static readonly Phone[] Phones={new Phone("se-375x667",750,1334,0,0),new Phone("pro-402x874",1206,2622,186,102)};
        private static readonly string[] States={"1-split-step","2-preparacion-al-correr","3-estocada","4-recuperacion-a-la-t"};
        private Phone phone;private AppBootstrap app;private ShotController controller;private SwingView swing;private StrokeFx fx;private RallyDirector rally;
        private CharacterView human,rival;private UnityEngine.Camera camera;private RenderTexture target;private PanelSettings panel;
        private string directory;private double StepReal=>1d/app.Config.Physics.StepHz/app.Config.Tempo;
        private readonly Texture2D[] tiles=new Texture2D[4];private readonly string[] notes=new string[4];
        private static readonly string[] TouchedPrefs={FirstRunFlow.LevelKey,"sc.firstRun.guidedRally"};
        private int?[] savedPrefs; // null: nothing saved yet; an entry is null when that key did not exist
        private void SavePrefs()
        {
            if(savedPrefs!=null)return;
            savedPrefs=Array.ConvertAll(TouchedPrefs,key=>PlayerPrefs.HasKey(key)?PlayerPrefs.GetInt(key):(int?)null);
        }
        private void RestorePrefs()
        {
            if(savedPrefs==null)return;
            for(int i=0;i<TouchedPrefs.Length;i++)
                if(savedPrefs[i].HasValue)PlayerPrefs.SetInt(TouchedPrefs[i],savedPrefs[i].Value);else PlayerPrefs.DeleteKey(TouchedPrefs[i]);
            PlayerPrefs.Save();savedPrefs=null;
        }

        private IEnumerator Boot()
        {
            FirstRunFlow.OpenAtBoot=false;SavePrefs();
            if(AppBootstrap.Instance!=null){UnityEngine.Object.Destroy(AppBootstrap.Instance.gameObject);yield return null;}
            SafeAreaLayout.Simulate(new Vector2(phone.Width,phone.Height),new Rect(0,phone.Bottom,phone.Width,phone.Height-phone.Top-phone.Bottom));
            yield return SceneManager.LoadSceneAsync("Main");yield return null;yield return null;
            app=AppBootstrap.Instance;app.GetComponent<ResumeOverlay>().Continue();app.Clock.Paused=false;app.DevTools=false;
            app.Tuning.LoadPreset(PresetCodec.FromSet(app.Tuning.Defaults,"mobility capture",app.Build.Label),new List<string>());
            app.Tuning.Set("launcher.repeatSeconds",0);app.LaunchCurrent();
            controller=app.GetComponent<ShotController>();swing=app.GetComponent<SwingView>();fx=app.GetComponent<StrokeFx>();rally=app.Rally;
            human=app.Players.Human.Find("Figure").GetComponent<CharacterView>();rival=app.Players.Rival.Find("Figure").GetComponent<CharacterView>();
            yield return null;yield return null;
            app.enabled=app.Host.enabled=controller.enabled=swing.enabled=fx.enabled=rally.enabled=human.enabled=rival.enabled=false;
            camera=UnityEngine.Camera.main;target=new RenderTexture(phone.Width,phone.Height,24);target.Create();
            camera.targetTexture=target;camera.aspect=phone.Width/(float)phone.Height;
            var document=app.GetComponent<UIDocument>();panel=document.panelSettings;panel.targetTexture=target;
            var root=document.rootVisualElement;root.Q("dev-bar")?.RemoveFromHierarchy();
            foreach(var id in new[]{"dev-toggle","dev-panel","shot-overlay"}){var e=root.Q(id);if(e!=null)e.style.display=DisplayStyle.None;}
            rally.Autopilot=true;rally.AutopilotTimingSigmaMs=0;rally.Level=AiLevel.Medium;rally.Seed=5;
            Assert.That(rally.StartMode(),Is.True);
            yield return null;yield return null;
        }
        private IEnumerator Shutdown()
        {
            if(panel!=null)panel.targetTexture=null;if(camera!=null)camera.targetTexture=null;
            if(target!=null){target.Release();UnityEngine.Object.Destroy(target);target=null;}
            for(int i=0;i<tiles.Length;i++){if(tiles[i]!=null)UnityEngine.Object.Destroy(tiles[i]);tiles[i]=null;notes[i]=null;}
            var metrics=app!=null?app.Metrics?.CurrentFilePath:null;
            if(app!=null)UnityEngine.Object.Destroy(app.gameObject);yield return null;
            if(metrics!=null&&File.Exists(metrics))File.Delete(metrics);
            SafeAreaLayout.StopSimulating();FirstRunFlow.ResetOpenAtBoot();RestorePrefs();
        }
        [UnityTearDown] public IEnumerator Cleanup(){yield return Shutdown();}
        private Texture2D Read(RectInt r)
        {
            var previous=RenderTexture.active;RenderTexture.active=target;
            var texture=new Texture2D(r.width,r.height,TextureFormat.RGB24,false);
            texture.ReadPixels(new Rect(r.x,r.y,r.width,r.height),0,0);texture.Apply();RenderTexture.active=previous;return texture;
        }
        // A close-up around the drawn player, the same share of the screen on both phones.
        private Texture2D Tile(Transform player)
        {
            int w=(int)(phone.Width*.42f),h=(int)(phone.Width*.56f);
            var centre=camera.WorldToViewportPoint(new Vector3(player.position.x,.95f,player.position.z));
            return Read(new RectInt(Mathf.Clamp((int)(centre.x*phone.Width)-w/2,0,phone.Width-w),Mathf.Clamp((int)(centre.y*phone.Height)-h/2,0,phone.Height-h),w,h));
        }
        private IEnumerator Shoot(int state,CharacterView figure,string note)
        {
            app.GetComponent<RallyHud>().Refresh();yield return null;
            var full=Read(new RectInt(0,0,phone.Width,phone.Height));
            File.WriteAllBytes(Path.Combine(directory,phone.Name+"-"+States[state]+".png"),full.EncodeToPNG());UnityEngine.Object.Destroy(full);
            tiles[state]=Tile(figure.IsHuman?app.Players.Human:app.Players.Rival);notes[state]=note;
        }
        private void Sheet()
        {
            int w=tiles[0].width,h=tiles[0].height,gap=6;
            var sheet=new Texture2D(w*4+gap*3,h,TextureFormat.RGB24,false);
            var pixels=new Color32[sheet.width*sheet.height];for(int i=0;i<pixels.Length;i++)pixels[i]=new Color32(255,255,255,255);sheet.SetPixels32(pixels);
            for(int i=0;i<4;i++)sheet.SetPixels(i*(w+gap),0,w,h,tiles[i].GetPixels());
            sheet.Apply();File.WriteAllBytes(Path.Combine(directory,phone.Name+"-hoja-4-estados.png"),sheet.EncodeToPNG());UnityEngine.Object.Destroy(sheet);
        }
        private static bool RunningFar(PlayerBody body)=>body.Phase==BodyPhase.Approaching&&Vector2.Distance(body.Position,body.Target)>1.5f;
        // Both players apart on screen, so the one shown is not hidden behind the other.
        private bool Apart()
        {
            var a=camera.WorldToViewportPoint(app.Players.Human.position);var b=camera.WorldToViewportPoint(app.Players.Rival.position);
            return Mathf.Abs(a.x-b.x)>.12f;
        }

        [UnityTest] public IEnumerator CaptureTheFourMobilityStatesOnBothPhones()
        {
            string set=Environment.GetEnvironmentVariable("SQUASH_CAPTURE_SET")??"sp94";
            string root=Environment.GetEnvironmentVariable("SQUASH_CAPTURE_DIR")??Path.Combine(Directory.GetParent(Application.dataPath).FullName,"Logs","capture");
            directory=Path.Combine(root,set);Directory.CreateDirectory(directory);
            var log=new List<string>();
            foreach(var p in Phones)
            {
                phone=p;yield return Boot();
                var figures=new[]{human,rival};var lungeAge=new[]{99f,99f};float t=0;
                int limit=(int)(240/StepReal);
                for(int i=0;i<limit&&Array.IndexOf(tiles,null)>=0;i++)
                {
                    app.Host.Advance(StepReal);controller.ProcessPending();rally.Tick();
                    if(i%4!=0)continue;
                    const float frame=1f/60;t+=frame;
                    swing.Tick(frame);fx.Tick(frame);human.Animate(frame);rival.Animate(frame);
                    for(int f=0;f<2;f++)
                    {
                        var figure=figures[f];var body=f==0?rally.Human:rally.Rival;string who=f==0?"humano":"rival";
                        lungeAge[f]=figure.Lunge>=.9f?0:lungeAge[f]+frame;
                        if(tiles[0]==null&&figure.SplitOpen>=.97f&&figure.SplitStepping){yield return Shoot(0,figure,who+" split-step, apertura "+figure.SplitOpen.ToString("0.00"));break;}
                        if(tiles[1]==null&&figure.EarlyPrep>=.9f&&body.Phase==BodyPhase.Approaching&&Vector2.Distance(body.Position,body.Target)>1f&&body.Speed>1.5f&&!figure.IsHuman&&Apart()){yield return Shoot(1,figure,who+" prepara corriendo, "+Vector2.Distance(body.Position,body.Target).ToString("0.0")+" m del objetivo");break;}
                        if(tiles[2]==null&&figure.Lunge>=.97f){yield return Shoot(2,figure,who+" estocada a "+body.Position.y.ToString("0.0")+" m del frontis");break;}
                        // Mid-transition: on the way back to the T while the lunge is still being released (after 150 s, any return after a lunge).
                        bool releasing=figure.Lunge>=.15f&&figure.Lunge<=.6f&&lungeAge[f]>0&&lungeAge[f]<.5f;
                        if(tiles[3]==null&&figure.Recover>=.5f&&body.Speed>.8f&&(releasing||t>150&&lungeAge[f]>.30f&&lungeAge[f]<1.2f)){yield return Shoot(3,figure,who+" vuelve a la T soltando la estocada, lunge "+figure.Lunge.ToString("0.00")+", recover "+figure.Recover.ToString("0.00"));break;}
                    }
                    if(i%480==0)yield return null;
                }
                for(int s=0;s<4;s++)Assert.That(tiles[s],Is.Not.Null,phone.Name+": the seeded rally showed "+States[s]);
                for(int s=0;s<4;s++)log.Add(phone.Name+" "+States[s]+": "+notes[s]);
                Sheet();
                yield return Shutdown();
            }
            File.WriteAllLines(Path.Combine(directory,"estados.txt"),log);
            Debug.Log("[SquashClash] SP-94 mobility capture: "+directory+"\n"+string.Join("\n",log));
        }
    }
}

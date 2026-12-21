using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using SquashClash.Core.Config;
using SquashClash.Core.Shot;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Rally;
using SquashClash.Runtime.Shot;
using SquashClash.Runtime.Visual;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
namespace SquashClash.Runtime.Tests
{
    // The racket trail as a subtle cue of fast swings (spec 2026-12-21-show-court-trails-shadows, section 5). Same harness as ZCharacterFeelTests.
    public sealed class ZRacketTrailLookTests
    {
        private const float Frame=1f/60;
        private GameObject root;private PlaceholderPlayers players;
        private AppBootstrap app;private ShotController controller;private SwingView swing;private StrokeFx fx;
        private double StepReal=>1d/app.Config.Physics.StepHz/app.Config.Tempo;
        private static CharacterView Figure(Transform player)=>player.Find("Figure").GetComponent<CharacterView>();
        private static LineRenderer TrailOf(CharacterView figure)=>figure.transform.Find("Racket trail").GetComponent<LineRenderer>();
        private IEnumerator Main()
        {
            yield return PlayModeTestWorld.ClearApp();yield return SceneManager.LoadSceneAsync("Main");yield return null;yield return null;
            app=AppBootstrap.Instance;app.GetComponent<ResumeOverlay>().Continue();app.Clock.Paused=false;
            app.Tuning.LoadPreset(PresetCodec.FromSet(app.Tuning.Defaults,"Racket trail fixture",app.Build.Label),new List<string>());
            app.Tuning.Set("fatigue.enabled",0);app.Tuning.Set("launcher.repeatSeconds",0);app.LaunchCurrent();
            controller=app.GetComponent<ShotController>();swing=app.GetComponent<SwingView>();fx=app.GetComponent<StrokeFx>();
            yield return null;yield return null;
            app.Host.enabled=app.enabled=controller.enabled=swing.enabled=fx.enabled=app.Rally.enabled=false;
            Figure(app.Players.Human).enabled=Figure(app.Players.Rival).enabled=false;
        }
        [UnityTearDown] public IEnumerator Cleanup()
        {
            if(root!=null){UnityEngine.Object.Destroy(root);root=null;yield return null;}
            yield return PlayModeTestWorld.ClearApp();
        }
        private void Strike(double deltaMs,float power)
        {
            app.LaunchCurrent();
            var aim=new Vector2(app.Config.Court.Width*.5f,1.7f);double release=double.NaN;bool queued=false;
            for(int i=0;i<(int)(12/StepReal);i++)
            {
                app.Host.Advance(StepReal);controller.ProcessPending();
                if(double.IsNaN(release)&&controller.Plan.Exists&&controller.Plan.TStarStep>=0&&app.Host.ClockMap.TrySimToReal(controller.Plan.TStarStep,0,out double t))
                    release=Math.Max(app.Host.LaunchRealTime,t+deltaMs/1000+app.Host.ActiveConfig.Source.Get("timing.latencyCompMs")/1000);
                if(!double.IsNaN(release)&&!queued&&app.Host.ObservedRealTime>=release)
                {
                    queued=true;
                    controller.Enqueue(new ClosedGesture(app.Host.LaunchId,"trail-"+app.Host.LaunchId,0,Math.Max(app.Host.LaunchRealTime,release-.15),release,true,GestureOutcome.Swing,
                        aim,power,controller.Snapshot.Reception,"test",app.Host.ObservedRealTime));
                }
                if(queued&&controller.PresentationCount>0)return;
            }
            Assert.Fail("the scripted stroke was never delivered");
        }

        [UnityTest] public IEnumerator AHardStroke_LeavesASubtleTrail_ThatNeverGetsLoud()
        {
            yield return Main();
            var figure=Figure(app.Players.Human);var trail=TrailOf(figure);
            figure.Animate(Frame);
            Strike(0,1f);
            float loudest=0,widest=0;bool seen=false;
            for(int i=0;i<40;i++)
            {
                swing.Tick(Frame);fx.Tick(Frame);figure.Animate(Frame);
                if(!trail.enabled)continue;
                seen=true;loudest=Mathf.Max(loudest,trail.endColor.a);widest=Mathf.Max(widest,trail.widthMultiplier);
                Assert.That(trail.startColor.a,Is.EqualTo(0f),"a clear tail");
            }
            TestContext.WriteLine("RACKET-TRAIL loudest="+loudest.ToString("F3")+" widest="+widest.ToString("F3"));
            Assert.That(seen,Is.True,"the swing draws the trail");
            Assert.That(loudest,Is.GreaterThan(.12f),"a hard stroke is fast enough to show it");
            Assert.That(loudest,Is.LessThanOrEqualTo(RacketTrailLook.MaxAlpha+1e-4f),"subtle");
            Assert.That(widest,Is.LessThanOrEqualTo(RacketTrailLook.MaxWidth+1e-4f),"thin");
        }

        [UnityTest] public IEnumerator Running_WithTheRacket_DrawsNoTrail()
        {
            root=new GameObject("Racket trail run");players=root.AddComponent<PlaceholderPlayers>();
            players.Apply(PresetCodec.LoadDefault(Resources.Load<TextAsset>("DefaultPreset").text));yield return null;
            var figure=Figure(players.Rival);var player=players.Rival;var trail=TrailOf(figure);
            for(int i=0;i<60;i++){player.position+=new Vector3(4,0,0)*Frame;figure.Animate(Frame);
                Assert.That(!trail.enabled||trail.endColor.a<=1e-4f,Is.True,"no trail while running, frame "+i);}
        }
    }
}

using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Config;
using SquashClash.Core.Court;
using SquashClash.Core.Rally;
using SquashClash.Core.Shot;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Audio;
using SquashClash.Runtime.Ball;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Rally;
using SquashClash.Runtime.Shot;
using SquashClash.Runtime.Visual;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
namespace SquashClash.Runtime.Tests
{
    // SP-56 (spec 2026-12-08-rombo-repeticion): while the best-point replay plays, the live game's target marker (the frozen yellow diamond of AimReticleView
    // and its feasible-aim cross) is not shown, and when it ends or is cut the marker is as it was. The player is ticked by hand, as ZReplayPlayerTests does.
    public sealed class ZReplayReticleTests
    {
        private const float Frame=1f/60f;
        private AppBootstrap app;private ReplayPlayer player;private AimReticleView reticle;
        private static void ClearPrefs(){foreach(var key in new[]{"sc.firstRun.tutorialSeen","sc.firstRun.sound","sc.firstRun.level","sc.firstRun.rivalMatches"})PlayerPrefs.DeleteKey(key);foreach(var key in PersonalRecords.AllKeys())PlayerPrefs.DeleteKey(key);foreach(var key in FirstMatchHints.AllKeys())PlayerPrefs.DeleteKey(key);}
        private IEnumerator Boot()
        {
            ClearPrefs();ReplayRecorder.Reset();
            yield return PlayModeTestWorld.ClearApp();yield return SceneManager.LoadSceneAsync("Main");yield return null;yield return null;
            app=AppBootstrap.Instance;app.GetComponent<ResumeOverlay>().Continue();app.Clock.Paused=false;
            app.Tuning.LoadPreset(PresetCodec.FromSet(app.Tuning.Defaults,"Replay reticle fixture",app.Build.Label),new List<string>());
            app.Tuning.Set("fatigue.enabled",0);app.Tuning.Set("launcher.repeatSeconds",0);
            var controller=app.GetComponent<ShotController>();app.LaunchCurrent();
            var rec=app.GetComponent<ReplayRecorder>();player=app.GetComponent<ReplayPlayer>();Assert.That(player,Is.Not.Null,"the app has a ReplayPlayer");
            reticle=app.GetComponentInChildren<AimReticleView>(true);Assert.That(reticle,Is.Not.Null,"the app has the live target marker");
            app.Host.enabled=app.enabled=controller.enabled=app.Rally.enabled=rec.enabled=player.enabled=false;if(app.Scape!=null)app.Scape.enabled=false;
            var ritual=Object.FindFirstObjectByType<RivalServeRitualView>();if(ritual!=null)ritual.enabled=false;
        }
        [UnityTearDown] public IEnumerator Cleanup(){if(player!=null)player.Cut();ReplayRecorder.Reset();ClearPrefs();return PlayModeTestWorld.ClearApp();}
        private static ReplayBuffer MakeBuffer(int frames)
        {
            var b=new ReplayBuffer(frames+8,40f,64);
            for(int k=0;k<frames;k++)
            {
                b.Append(1f/60f,new Vector3(1+k*.01f,.5f,3+k*.02f),false);
                for(int f=0;f<ReplayBuffer.Figures;f++)
                {
                    b.SetRoot(f,new Vector3(f*2,.9f,2+f),Quaternion.identity);
                    for(int p=0;p<ReplayBuffer.Parts;p++)b.SetPart(f,p,Vector3.zero,Quaternion.identity,Vector3.one);
                    b.SetTrail(f,false,0f);
                    for(int t=0;t<ReplayBuffer.TrailPoints;t++)b.SetTrailPoint(f,t,Vector3.zero);
                }
            }
            return b;
        }
        // What the player sees of the marker: the object is on and at least one of its line renderers draws.
        private bool Shown()
        {
            if(!reticle.gameObject.activeInHierarchy)return false;
            return reticle.GetComponentsInChildren<LineRenderer>(false).Any(l=>l.enabled&&!l.forceRenderingOff);
        }
        // The marker as the game leaves it after the last stroke of a point: on, frozen on the target, with the feasible-aim cross.
        private void ShowFrozenDiamond()
        {
            reticle.gameObject.SetActive(true);
            reticle.SetAim(new Vector2(app.Config.Court.Width/2,2.2f),AimState.Frozen,app.Config.Court);
            reticle.ShowFeasible(new Vector2(app.Config.Court.Width/2,2.0f),true);
        }
        private void TickSeconds(float seconds){int n=Mathf.CeilToInt(seconds/Frame);for(int i=0;i<n&&player.Playing;i++)player.Tick(Frame);}

        [UnityTest] public IEnumerator Reticle_IsNotShownWhilePlaying_AndIsShownAgainWhenItEnds_OrIsCut()
        {
            yield return Boot();
            ShowFrozenDiamond();
            Assert.That(Shown(),Is.True,"precondition: the diamond is shown before the replay");
            Assert.That(reticle.State,Is.EqualTo(AimState.Frozen),"precondition: it is the frozen diamond");
            Assert.That(player.Play(MakeBuffer(60)),Is.True);player.Tick(Frame);
            Assert.That(Shown(),Is.False,"while the replay plays the live target marker is not shown");
            TickSeconds(.5f);
            Assert.That(Shown(),Is.False,"nor in the middle of it");
            TickSeconds(5f);Assert.That(player.Playing,Is.False,"it ended by itself");
            Assert.That(Shown(),Is.True,"when the replay ends the marker is as it was: shown");
            Assert.That(reticle.FeasibleVisible,Is.True,"and so is its feasible-aim cross");
            // The same when the replay is cut.
            Assert.That(player.Play(MakeBuffer(60)),Is.True);player.Tick(Frame);
            Assert.That(Shown(),Is.False,"a second replay hides it again");
            player.Cut();
            Assert.That(Shown(),Is.True,"when the replay is cut the marker is as it was: shown");
        }
        // Guard: the replay hides the marker without owning its on/off, so what the game decides is not undone by the way out.
        [UnityTest] public IEnumerator Reticle_TheGameSwitchedOff_IsNotBroughtBack_ByTheEndOfTheReplay()
        {
            yield return Boot();
            reticle.gameObject.SetActive(false);
            Assert.That(player.Play(MakeBuffer(60)),Is.True);player.Tick(Frame);
            Assert.That(Shown(),Is.False,"it was off and stays off while playing");
            player.Cut();
            Assert.That(Shown(),Is.False,"it was off before, so it is off after");
            // On when the replay starts, switched off by the game while it plays (a launch): it stays off when the replay goes.
            ShowFrozenDiamond();
            Assert.That(player.Play(MakeBuffer(60)),Is.True);player.Tick(Frame);
            reticle.gameObject.SetActive(false);
            player.Cut();
            Assert.That(Shown(),Is.False,"the game switched it off during the replay: the end of the replay does not bring it back");
        }
    }
}

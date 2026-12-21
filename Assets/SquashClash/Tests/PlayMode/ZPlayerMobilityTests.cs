using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using SquashClash.Core.Config;
using SquashClash.Core.Rally;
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
    // SP-94 player mobility on the real figure (spec 2026-12-21-player-mobility-animations, section 7, criteria 6-11):
    // split step, early preparation, lunge on short balls, smooth recovery to the T, both players, and zero mutation of
    // game state. Named to run with the other figure suites, after the rally director tests.
    public sealed class ZPlayerMobilityTests
    {
        private const float Frame=1f/60;
        private GameObject root;private PlaceholderPlayers players;
        private AppBootstrap app;private ShotController controller;private SwingView swing;private StrokeFx fx;private RallyDirector rally;
        private double StepReal=>1d/app.Config.Physics.StepHz/app.Config.Tempo;
        private static CharacterView Figure(Transform player)=>player.Find("Figure").GetComponent<CharacterView>();
        private void Standalone()
        {
            root=new GameObject("Figure mobility test");players=root.AddComponent<PlaceholderPlayers>();
            players.Apply(PresetCodec.LoadDefault(Resources.Load<TextAsset>("DefaultPreset").text));
        }
        private IEnumerator Main()
        {
            yield return PlayModeTestWorld.ClearApp();yield return SceneManager.LoadSceneAsync("Main");yield return null;yield return null;
            app=AppBootstrap.Instance;app.GetComponent<ResumeOverlay>().Continue();app.Clock.Paused=false;
            app.Tuning.LoadPreset(PresetCodec.FromSet(app.Tuning.Defaults,"Figure mobility fixture",app.Build.Label),new List<string>());
            app.Tuning.Set("fatigue.enabled",0);app.Tuning.Set("launcher.repeatSeconds",0);app.LaunchCurrent();
            controller=app.GetComponent<ShotController>();swing=app.GetComponent<SwingView>();fx=app.GetComponent<StrokeFx>();rally=app.Rally;
            yield return null;yield return null; // the figures find the app, the swing view and the stroke effects
            app.Host.enabled=app.enabled=controller.enabled=swing.enabled=fx.enabled=rally.enabled=false;
            Figure(app.Players.Human).enabled=Figure(app.Players.Rival).enabled=false;
        }
        [UnityTearDown] public IEnumerator Cleanup()
        {
            if(root!=null){UnityEngine.Object.Destroy(root);root=null;yield return null;}
            yield return PlayModeTestWorld.ClearApp();
        }
        private static void Hold(CharacterView figure,int frames){for(int i=0;i<frames;i++)figure.Animate(Frame);}
        private ShotRecord Strike(double deltaMs,float power)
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
                    controller.Enqueue(new ClosedGesture(app.Host.LaunchId,"mobility-"+app.Host.LaunchId,0,Math.Max(app.Host.LaunchRealTime,release-.15),release,true,GestureOutcome.Swing,
                        aim,power,controller.Snapshot.Reception,"test",app.Host.ObservedRealTime));
                }
                if(queued&&controller.PresentationCount>0)return controller.LastRecord;
            }
            Assert.Fail("the scripted stroke was never delivered");return null;
        }

        // ---- criterion 6: split step, both players ----
        [UnityTest] public IEnumerator SplitStep_BothPlayersLandLowAndWide_AndSettleBack()
        {
            Standalone();yield return null;
            foreach(var player in new[]{players.Human,players.Rival})
            {
                var figure=Figure(player);Hold(figure,60);
                float baseLow=float.MaxValue,baseHigh=float.MinValue,baseWidth=0;
                for(int i=0;i<60;i++){figure.Animate(Frame);baseLow=Mathf.Min(baseLow,figure.HipLocal.y);baseHigh=Mathf.Max(baseHigh,figure.HipLocal.y);baseWidth=Mathf.Max(baseWidth,figure.StanceWidth);}
                figure.TriggerSplitStep();
                float lowest=float.MaxValue,widest=0;
                for(int i=0;i<27;i++){figure.Animate(Frame);lowest=Mathf.Min(lowest,figure.HipLocal.y);widest=Mathf.Max(widest,figure.StanceWidth);}
                string who=figure.IsHuman?"human":"rival";
                Assert.That(lowest,Is.LessThanOrEqualTo(baseLow-.05f),who+": the split step lands with the hip at least 5 cm lower");
                Assert.That(widest,Is.GreaterThanOrEqualTo(baseWidth+.15f),who+": and the feet at least 15 cm wider apart");
                Assert.That(Mathf.Abs(figure.HipLocal.y-(baseLow+baseHigh)*.5f),Is.LessThan(.01f),who+": back within 1 cm of the neutral height by 0.45 s");
            }
        }

        // ---- criterion 7: the rival lunges at the front, not at the back ----
        private static void Lunge(CharacterView figure,Transform player,float z,out float drop,out float reach)
        {
            player.position=new Vector3(3.2f,.9f,z);Hold(figure,60);
            float hip=0,lead=0;
            for(int i=0;i<30;i++){figure.Animate(Frame);hip+=figure.HipLocal.y/30;lead+=figure.LeadFootLocal.z/30;}
            figure.ShowRivalSwing(StrokeSide.Drive,true,false,0);
            float lowest=float.MaxValue,forward=float.MaxValue;
            for(int i=0;i<24;i++){figure.Animate(Frame);lowest=Mathf.Min(lowest,figure.HipLocal.y);forward=Mathf.Min(forward,figure.LeadFootLocal.z);}
            drop=hip-lowest;reach=lead-forward;
            Hold(figure,60);
        }
        [UnityTest] public IEnumerator RivalLunge_IsDeepNearTheFrontWall_AndShallowAtTheBack()
        {
            Standalone();yield return null;
            var player=players.Rival;var figure=Figure(player);
            Lunge(figure,player,1.8f,out float frontDrop,out float frontReach);
            Lunge(figure,player,6f,out float backDrop,out _);
            Assert.That(frontDrop,Is.GreaterThanOrEqualTo(.15f),"a short ball: the hip goes down at least 15 cm");
            Assert.That(frontReach,Is.GreaterThanOrEqualTo(.35f),"and the racket-side foot steps at least 35 cm toward the front wall");
            Assert.That(backDrop,Is.LessThan(.08f),"a ball at the back keeps the ordinary stroke carry");
        }

        // ---- criterion 8: the human lunges on a real delivered stroke near the front wall ----
        [UnityTest] public IEnumerator HumanLunge_OnARealDeliveredStroke_OnlyNearTheFrontWall()
        {
            yield return Main();
            var human=app.Players.Human;var figure=Figure(human);
            float Stroke(bool front,out float weight)
            {
                Strike(0,.8f);var home=human.position;
                if(front)human.position=new Vector3(home.x,home.y,1.8f);
                float lowest=float.MaxValue;weight=0;
                for(int i=0;i<30;i++){swing.Tick(Frame);fx.Tick(Frame);figure.Animate(Frame);lowest=Mathf.Min(lowest,figure.HipLocal.y);weight=Mathf.Max(weight,figure.Lunge);}
                for(int i=0;i<60;i++){swing.Tick(Frame);fx.Tick(Frame);figure.Animate(Frame);}
                human.position=home;
                return lowest;
            }
            float back=Stroke(false,out float backWeight);
            float front=Stroke(true,out float frontWeight);
            Assert.That(frontWeight,Is.GreaterThanOrEqualTo(.8f),"the delivered stroke near the front wall is a lunge");
            Assert.That(backWeight,Is.LessThanOrEqualTo(.05f),"the same stroke from the T is not");
            Assert.That(front,Is.LessThanOrEqualTo(back-.12f),"the lunge takes the hip at least 12 cm lower than the stroke from the T");
        }

        // ---- criterion 9: from the lunge back to the T without a jump ----
        [UnityTest] public IEnumerator Recovery_FromTheLungeBackToTheT_HasNoJumpAndEndsNeutral()
        {
            Standalone();yield return null;
            var player=players.Rival;var figure=Figure(player);
            player.position=new Vector3(3.2f,.9f,1.8f);Hold(figure,60);
            float neutral=0;for(int i=0;i<30;i++){figure.Animate(Frame);neutral+=figure.HipLocal.y/30;}
            var torsoAt=new List<Vector3>();var shoes=new List<Vector3>[]{new List<Vector3>(),new List<Vector3>()};var rackets=new List<Vector3>();
            void Sample(){torsoAt.Add(figure.HipLocal);shoes[0].Add(figure.ShoeLocal(0));shoes[1].Add(figure.ShoeLocal(1));rackets.Add(figure.RacketLocalPosition);}
            Sample();
            figure.ShowRivalSwing(StrokeSide.Drive,true,false,0);
            float deepest=0,lowest=float.MaxValue;
            for(int i=0;i<24;i++){figure.Animate(Frame);Sample();deepest=Mathf.Max(deepest,figure.Lunge);lowest=Mathf.Min(lowest,figure.HipLocal.y);}
            Assert.That(deepest,Is.GreaterThanOrEqualTo(.9f),"precondition: a full lunge to recover from");
            Assert.That(neutral-lowest,Is.GreaterThanOrEqualTo(.15f),"precondition: the lunge is deep");
            for(int i=0;i<74;i++){player.position+=new Vector3(0,0,3)*Frame;figure.Animate(Frame);Sample();}
            for(int i=0;i<60;i++){figure.Animate(Frame);Sample();}
            float torsoJump=0,shoeJump=0,racketJump=0;
            for(int i=1;i<torsoAt.Count;i++)
            {
                torsoJump=Mathf.Max(torsoJump,Vector3.Distance(torsoAt[i],torsoAt[i-1]));
                shoeJump=Mathf.Max(shoeJump,Mathf.Max(Vector3.Distance(shoes[0][i],shoes[0][i-1]),Vector3.Distance(shoes[1][i],shoes[1][i-1])));
                if(i>36)racketJump=Mathf.Max(racketJump,Vector3.Distance(rackets[i],rackets[i-1])); // after the swing itself (0.6 s)
            }
            Assert.That(torsoJump,Is.LessThanOrEqualTo(.06f),"the hip never jumps more than 6 cm in a 60 fps frame");
            Assert.That(shoeJump,Is.LessThanOrEqualTo(.12f),"nor a shoe more than 12 cm");
            Assert.That(racketJump,Is.LessThanOrEqualTo(.12f),"nor the racket head, once the swing is over");
            Assert.That(figure.Lunge,Is.EqualTo(0).Within(1e-5f),"the lunge has been released");
            Assert.That(Mathf.Abs(figure.HipLocal.y-neutral),Is.LessThanOrEqualTo(.02f),"standing at the T at the neutral height");
        }

        // ---- criterion 10: early preparation in a real rally ----
        private IEnumerator StartRally(long seed)
        {
            yield return Main();
            rally.Autopilot=true;rally.AutopilotTimingSigmaMs=0;rally.Level=AiLevel.Medium;rally.Seed=seed;
            Assert.That(rally.StartMode(),Is.True);
        }
        private static bool RunningFar(PlayerBody body)=>body.Phase==BodyPhase.Approaching&&Vector2.Distance(body.Position,body.Target)>1.5f;
        [UnityTest] public IEnumerator InARally_BothPlayersPrepareWhileStillRunning_TheRivalRacketOnThePlannedSide()
        {
            yield return StartRally(5);
            var human=Figure(app.Players.Human);var rival=Figure(app.Players.Rival);
            float humanPrep=0,rivalPrep=0;int humanRuns=0,rivalRuns=0,armed=0,armedRight=0;
            for(int i=0;i<(int)(90/StepReal)&&!(humanPrep>=.8f&&rivalPrep>=.8f&&armed>=10);i++)
            {
                app.Host.Advance(StepReal);controller.ProcessPending();rally.Tick();
                if(i%4!=0)continue;
                swing.Tick(Frame);fx.Tick(Frame);human.Animate(Frame);rival.Animate(Frame);
                if(rally.Phase==RallyPhase.HumanReception&&RunningFar(rally.Human)){humanRuns++;humanPrep=Mathf.Max(humanPrep,human.EarlyPrep);}
                if(rally.Phase==RallyPhase.RivalReception&&RunningFar(rally.Rival))
                {
                    rivalRuns++;rivalPrep=Mathf.Max(rivalPrep,rival.EarlyPrep);
                    if(rival.EarlyPrep>=.95f&&rally.RivalPlan.Reachable)
                    {
                        armed++;var racket=rival.RacketLocalPosition;
                        float side=Mathf.Sign(rally.RivalPlan.Contact.PStar.x-rally.Rival.Position.x);
                        if(racket.z>=.15f&&Mathf.Sign(racket.x)==side)armedRight++;
                    }
                }
            }
            Assert.That(humanRuns,Is.GreaterThan(0),"the human ran to a ball");Assert.That(rivalRuns,Is.GreaterThan(0),"the rival ran to a ball");
            Assert.That(humanPrep,Is.GreaterThanOrEqualTo(.8f),"the human prepares while still more than 1.5 m away");
            Assert.That(rivalPrep,Is.GreaterThanOrEqualTo(.8f),"the rival prepares while still more than 1.5 m away");
            Assert.That(armed,Is.GreaterThan(0),"armed rival samples were evaluated");
            Assert.That(armedRight*5,Is.GreaterThanOrEqualTo(armed*4),"at least 80 % of the armed samples (integer check, no truncation): the rival's racket is already back, on the side of the planned contact ("+armedRight+"/"+armed+")");
        }

        // ---- fix 1 (PlayMode 4be1de4b, ZPointSummaryTests Mini-375x812 Fondista): the rest of a point played without
        // drawing a frame (a fast-forwarded test, a long hitch) must not replay its split step or lunge after the point ----
        [UnityTest] public IEnumerator WhenThePointEndsBetweenFrames_ASplitStepOrLungeNeverDrawn_DoesNotPlayAfterwards()
        {
            yield return StartRally(9);
            var figures=new[]{Figure(app.Players.Human),Figure(app.Players.Rival)};
            int triggers=0;
            rally.RivalSwing+=(_,contact)=>{if(contact)triggers++;};
            app.Host.ShotApplied+=result=>{if(result.Applied)triggers++;};
            bool live=false,ended=false;
            for(int i=0;i<(int)(900/StepReal)&&!ended;i++)
            {
                app.Host.Advance(StepReal);controller.ProcessPending();rally.Tick();
                live|=rally.Phase==RallyPhase.HumanReception||rally.Phase==RallyPhase.RivalReception;
                ended=live&&(rally.Phase==RallyPhase.PointOver||rally.Phase==RallyPhase.MatchOver);
            }
            Assert.That(ended,Is.True,"precondition: a point was played and ended");
            Assert.That(triggers,Is.GreaterThan(0),"precondition: strokes were played in it, none of them drawn");
            float split=0,lunge=0;
            for(int i=0;i<24;i++)
                foreach(var figure in figures){figure.Animate(Frame/2);split=Mathf.Max(split,figure.SplitOpen);lunge=Mathf.Max(lunge,figure.Lunge);}
            Assert.That(split,Is.EqualTo(0),"no split step starts after the point is over");
            Assert.That(lunge,Is.EqualTo(0),"no lunge starts after the point is over");
        }

        // ---- criterion 11: zero mutation of game state, with all four states in the same rally ----
        private readonly struct GameState
        {
            private readonly Vector2 hp,hv,ht,rp,rv,rt;private readonly BodyPhase hph,rph;private readonly RallyPhase phase;
            private readonly Vector3 ball,humanRoot,rivalRoot,humanFigure,rivalFigure;
            public GameState(AppBootstrap app,RallyDirector rally)
            {
                hp=rally.Human.Position;hv=rally.Human.Velocity;ht=rally.Human.Target;hph=rally.Human.Phase;
                rp=rally.Rival.Position;rv=rally.Rival.Velocity;rt=rally.Rival.Target;rph=rally.Rival.Phase;
                phase=rally.Phase;ball=app.Host.RenderPosition;humanRoot=app.Players.Human.position;rivalRoot=app.Players.Rival.position;
                humanFigure=app.Players.Human.Find("Figure").localPosition;rivalFigure=app.Players.Rival.Find("Figure").localPosition;
            }
            public bool Same(GameState o)=>hp==o.hp&&hv==o.hv&&ht==o.ht&&hph==o.hph&&rp==o.rp&&rv==o.rv&&rt==o.rt&&rph==o.rph&&
                phase==o.phase&&ball==o.ball&&humanRoot==o.humanRoot&&rivalRoot==o.rivalRoot&&humanFigure==o.humanFigure&&rivalFigure==o.rivalFigure;
        }
        [UnityTest] public IEnumerator InARally_AnimatingNeverChangesGameState_AndAllFourStatesShow()
        {
            yield return StartRally(5);
            var figures=new[]{Figure(app.Players.Human),Figure(app.Players.Rival)};
            bool split=false,prep=false,lunge=false,recover=false;int frames=0,mutated=0;
            for(int i=0;i<(int)(240/StepReal)&&!(split&&prep&&lunge&&recover&&frames>600);i++)
            {
                app.Host.Advance(StepReal);controller.ProcessPending();rally.Tick();
                if(i%4!=0)continue;
                swing.Tick(Frame);fx.Tick(Frame);
                var before=new GameState(app,rally);
                foreach(var figure in figures)figure.Animate(Frame);
                if(!new GameState(app,rally).Same(before))mutated++;
                frames++;
                foreach(var figure in figures)
                {
                    split|=figure.SplitOpen>=.8f;prep|=figure.EarlyPrep>=.8f;lunge|=figure.Lunge>=.5f;recover|=figure.Recover>=.8f;
                }
            }
            Assert.That(frames,Is.GreaterThan(600),"ten seconds or more of rally were drawn");
            Assert.That(mutated,Is.Zero,"drawing the figures never changes the bodies, the ball, the rally phase or the roots");
            Assert.That(split,Is.True,"a split step showed");Assert.That(prep,Is.True,"an early preparation showed");
            Assert.That(lunge,Is.True,"a lunge showed");Assert.That(recover,Is.True,"a recovery to the T showed");
        }
    }
}

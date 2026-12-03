using System;
using System.Collections;
using NUnit.Framework;
using SquashClash.Core.Rally;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Rally;
using SquashClash.Runtime.Shot;
using SquashClash.Runtime.Visual;
using UnityEngine;
using UnityEngine.TestTools;
namespace SquashClash.Runtime.Tests
{
    // The figures belong to the scene, not to the app object, so they can outlive AppBootstrap or RallyDirector while greeting.
    // The greeting must then switch off without reading the clock or the rally.
    public sealed class ZGreetingGuardTests : ZFirstRunFixture
    {
        private GreetingFigures figures;private float dt;

        [UnityTearDown] public IEnumerator Cleanup(){PointEndFreeze.Reset();RivalServeRitual.Reset();RacketGreetingPose.Enabled=true;return Shutdown();}

        // A one-point match, drawn by hand until both figures hold the racket up.
        private IEnumerator UntilRacketUp()
        {
            yield return Boot(false);
            app.Clock.Paused=false;PointEndFreeze.Reset();RivalServeRitual.Reset();RacketGreetingPose.Enabled=true;
            double fake=1000;PointEndFreeze.Now=()=>fake;
            yield return null;
            figures=new GreetingFigures(app);dt=(float)StepReal;
            var swingView=UnityEngine.Object.FindFirstObjectByType<SwingView>();Assert.That(swingView,Is.Not.Null);
            flow.ClosePractice();rally.Autopilot=true;rally.AutopilotTimingSigmaMs=0;rally.Level=AiLevel.Easy;rally.Seed=3;
            rally.SetParams(new RallyParams{MatchTarget=1,MatchMargin=1});Assert.That(rally.StartMatch(),Is.True);
            bool Up()=>figures.Greets[0].RacketWeight>=.999f&&figures.Greets[1].RacketWeight>=.999f;
            for(int i=0,n=(int)Math.Ceiling(620/StepReal);i<n&&!Up();i++)
            {
                app.Host.Advance(StepReal);controller.ProcessPending();rally.Tick();scape.Tick(dt);swingView.Tick(StepReal);fake+=StepReal;
                figures.Draw(dt);
            }
            Assert.That(Up(),Is.True,"premise: both figures hold the racket up");
        }
        private void AssertGreetingOff(string why)
        {
            Assert.DoesNotThrow(()=>figures.Draw(dt),why+": the next frame reads nothing that is gone");
            for(int f=0;f<2;f++)
            {
                Assert.That(figures.Greets[f].Greeting,Is.False,why+": figure "+f+" greets");
                Assert.That(figures.Greets[f].TurnWeight,Is.EqualTo(0f),why+": figure "+f+" turn weight");
                Assert.That(figures.Greets[f].RacketWeight,Is.EqualTo(0f),why+": figure "+f+" racket weight");
                foreach(var part in GreetingFigures.Parts)
                {
                    var drawn=figures.Drawn[f][part];var before=figures.Neutral[f][part];
                    // What CharacterView never writes goes back to rest; everything else stays as it drew it.
                    var position=part=="Contact shadow"?figures.ShadowRest[f]:before.P;
                    var rotation=GreetingFigures.KeepsItsRotation(part)?Quaternion.identity:before.Q;
                    Assert.That(Vector3.Distance(drawn.P,position),Is.LessThanOrEqualTo(1e-6f),why+": figure "+f+" "+part+" position");
                    Assert.That(Quaternion.Angle(drawn.Q,rotation),Is.LessThanOrEqualTo(.001f),why+": figure "+f+" "+part+" rotation");
                }
            }
            Assert.DoesNotThrow(()=>figures.Draw(dt),why+": nor does the frame after");
            figures.AssertUntouched(why+", second frame");
        }

        [UnityTest] public IEnumerator DestroyedApp_SwitchesTheGreetingOff()
        {
            yield return UntilRacketUp();
            var gone=app;
            yield return PlayModeTestWorld.ClearApp(); // the app object goes; the figures stay with the scene
            Assert.That(gone==null,Is.True,"premise: AppBootstrap is destroyed");
            for(int f=0;f<2;f++)Assert.That(figures.Views[f]!=null&&figures.Greets[f]!=null,Is.True,"premise: figure "+f+" outlives the app");
            AssertGreetingOff("app destroyed");
            // And on the production path: the components' own LateUpdate, where an exception fails the test.
            for(int f=0;f<2;f++){figures.Views[f].enabled=true;figures.Greets[f].enabled=true;}
            yield return null;yield return null;yield return null;
            for(int f=0;f<2;f++)Assert.That(figures.Greets[f].Greeting,Is.False,"app destroyed, real frames: figure "+f);
        }

        [UnityTest] public IEnumerator DestroyedRally_SwitchesTheGreetingOff()
        {
            yield return UntilRacketUp();
            UnityEngine.Object.DestroyImmediate(rally);
            Assert.That(rally==null&&app!=null,Is.True,"premise: only RallyDirector is destroyed");
            AssertGreetingOff("rally destroyed");
        }
    }
}

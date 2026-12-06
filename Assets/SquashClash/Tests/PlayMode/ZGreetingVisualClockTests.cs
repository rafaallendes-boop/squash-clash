using System;
using System.Collections;
using System.Linq;
using System.Threading;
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
    // The greeting clock on the production path (spec 2026-12-02-tarjeta-compacta-saludo, 4.3 a): real Unity frames, the components'
    // own LateUpdate and Time.unscaledDeltaTime. ZRacketGreetingTests drives Apply by hand and never goes through that path.
    public sealed class ZGreetingVisualClockTests : ZFirstRunFixture
    {
        private const int FrameMs=100; // 10 FPS

        [UnityTearDown] public IEnumerator Cleanup(){PointEndFreeze.Reset();RivalServeRitual.Reset();RacketGreetingPose.Enabled=true;return Shutdown();}

        [UnityTest] public IEnumerator LongFrames_FinishTheGreetingInRealTime()
        {
            yield return Boot(false);
            app.Clock.Paused=false;PointEndFreeze.Reset();RivalServeRitual.Reset();RacketGreetingPose.Enabled=false;
            double fake=1000;PointEndFreeze.Now=()=>fake;
            yield return null;
            var players=new[]{app.Players.Human,app.Players.Rival};
            var views=players.Select(p=>p.GetComponentInChildren<CharacterView>(true)).ToArray();
            var greets=players.Select(p=>p.GetComponentInChildren<RacketGreetingPose>(true)).ToArray();
            var swingView=UnityEngine.Object.FindFirstObjectByType<SwingView>();Assert.That(swingView,Is.Not.Null);

            flow.ClosePractice();rally.Autopilot=true;rally.AutopilotTimingSigmaMs=0;rally.Level=AiLevel.Easy;rally.Seed=3;
            rally.SetParams(new RallyParams{MatchTarget=1,MatchMargin=1});Assert.That(rally.StartMatch(),Is.True);
            bool Ready()=>rally.Phase==RallyPhase.MatchOver&&rally.Human.Phase==BodyPhase.Waiting&&rally.Rival.Phase==BodyPhase.Waiting&&
                !views[0].Swinging&&!views[1].Swinging&&!PointEndFreeze.Active;
            // The match is played to the end without rendering: the greeting is off until the frames below.
            for(int i=0,n=(int)Math.Ceiling(620/StepReal);i<n&&!Ready();i++)
            {
                app.Host.Advance(StepReal);controller.ProcessPending();rally.Tick();scape.Tick((float)StepReal);swingView.Tick(StepReal);fake+=StepReal;
                if(!PointEndFreeze.Active)foreach(var view in views)view.Animate((float)StepReal);
            }
            Assert.That(Ready(),Is.True,"premise: match over with both bodies waiting");
            yield return null;
            Assert.That(Ready(),Is.True,"premise: still waiting after a real frame");
            for(int f=0;f<2;f++)Assert.That(views[f].isActiveAndEnabled&&greets[f].isActiveAndEnabled,Is.True,"premise: figure "+f+" runs its own LateUpdate");

            RacketGreetingPose.Enabled=true;
            yield return null; // the first greeting frame: the clock starts at zero
            for(int f=0;f<2;f++)
            {
                Assert.That(greets[f].Greeting,Is.True,"premise: figure "+f+" greets");
                Assert.That(greets[f].RacketWeight,Is.EqualTo(0f),"premise: figure "+f+" starts at zero");
            }

            double real=0;int frames=0,longFrames=0;
            while(real<RacketGreetingPose.Seconds&&frames<200)
            {
                float delta=Time.unscaledDeltaTime; // what this frame's LateUpdate receives
                real+=delta;frames++;if(delta>=.09f)longFrames++;
                Thread.Sleep(FrameMs);
                yield return null;
                if(real>0&&real<RacketGreetingPose.HoldUntil)
                    for(int f=0;f<2;f++)Assert.That(greets[f].RacketWeight,Is.GreaterThan(0f),"figure "+f+": the clock does not run ahead of real time, at "+real+" s");
            }
            Assert.That(real,Is.GreaterThanOrEqualTo(RacketGreetingPose.Seconds),"premise: "+RacketGreetingPose.Seconds+" s of real presentation time went by");
            Assert.That(longFrames,Is.GreaterThanOrEqualTo(5),"premise: the frames really were long ("+longFrames+" of "+frames+")");
            for(int f=0;f<2;f++)
            {
                Assert.That(greets[f].RacketWeight,Is.EqualTo(0f),"figure "+f+": racket down after "+real+" s of real time in "+frames+" frames");
                Assert.That(greets[f].TurnWeight,Is.EqualTo(1f),"figure "+f+": settled turn after "+real+" s");
            }
        }
    }
}

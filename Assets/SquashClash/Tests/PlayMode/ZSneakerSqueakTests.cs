using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using SquashClash.Core.Court;
using SquashClash.Core.Rally;
using SquashClash.Core.Shot;
using SquashClash.Runtime.Audio;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
namespace SquashClash.Runtime.Tests
{
    // 1 dec: a body that reaches for the ball stretched (ReceptionPlan.Reason "stretched", slack 0) squeaks its sneakers, once per body
    // and per reception. View layer only: AudioScape reads HumanPlan / RivalPlan in Tick. Like the rest of the scape these check what
    // is asked for, not what comes out of the speaker.
    public sealed class ZSneakerSqueakTests : ZFirstRunFixture
    {
        [UnitySetUp] public IEnumerator Setup(){yield return Boot(true);app.Clock.Paused=false;AudioScape.SqueakOn=true;AudioScape.SoundOn=true;}
        [UnityTearDown] public IEnumerator Cleanup(){AudioScape.SqueakOn=true;AudioScape.SoundOn=true;return Shutdown();}
        private static ReceptionPlan PlanOf(int version,string reason,double slack,bool reachable=true)
        {
            var contact=new ContactPlan(reachable,default,default,0,default,default,version,default,default,CourtDimensions.Standard(),reason);
            return new ReceptionPlan(reachable,default,default,contact,0,slack,0,reason);
        }
        private IEnumerator StartMatch()
        {
            PlayerPrefs.SetInt("sc.firstRun.tutorialSeen",1);
            rally.Autopilot=true;rally.AutopilotTimingSigmaMs=30;rally.Seed=9;
            Click("menu-play");Refresh();yield return null;
            Assert.That(rally.Match,Is.Not.Null,"the match must start");
        }
        private void TickFor(float seconds){for(float t=0;t<seconds;t+=.02f)scape.Tick(.02f);}
        // (a) direct
        [UnityTest] public IEnumerator Stretched_AsksOneSqueakPerBody_AndRepeatingTheSameVersionAddsNothing()
        {
            yield return StartMatch();
            int before=scape.Requests(ScapeSound.Squeak);
            scape.ReceptionPlanned(PlayerId.Human,PlanOf(9001,"stretched",0));
            Assert.That(scape.SqueakRequests(PlayerId.Human),Is.EqualTo(1));
            Assert.That(scape.LastSound,Is.EqualTo(ScapeSound.Squeak));
            Assert.That(scape.LastVolume,Is.GreaterThan(0).And.LessThanOrEqualTo(AudioScape.TopVolume(ScapeSound.Squeak)));
            scape.ReceptionPlanned(PlayerId.Human,PlanOf(9001,"stretched",0));
            Assert.That(scape.SqueakRequests(PlayerId.Human),Is.EqualTo(1),"the same reception never asks twice");
            scape.ReceptionPlanned(PlayerId.Rival,PlanOf(9002,"stretched",0));
            Assert.That(scape.SqueakRequests(PlayerId.Rival),Is.EqualTo(1));
            Assert.That(scape.SqueakRequests(PlayerId.Human),Is.EqualTo(1));
            Assert.That(scape.Requests(ScapeSound.Squeak),Is.EqualTo(before+2));
        }
        // (a) and (b) in a match
        [UnityTest] public IEnumerator InAMatch_EveryStretchedReceptionSqueaksOnce_AndNoOtherDoes()
        {
            yield return StartMatch();
            var seen=new Dictionary<PlayerId,HashSet<int>>{{PlayerId.Human,new HashSet<int>()},{PlayerId.Rival,new HashSet<int>()}};
            int humanStretched=0,rivalStretched=0,withSlack=0;
            // Per reception and per body: the squeaks asked in the step where a plan version is first seen are 1 if it is stretched, else 0.
            bool Observe(PlayerId who,ReceptionPlan plan,int squeaksBefore)
            {
                if(plan.Reason==null||!seen[who].Add(plan.Contact.Version))return false;
                bool stretched=plan.Reachable&&plan.Reason=="stretched";
                int asked=scape.SqueakRequests(who)-squeaksBefore;
                Assert.That(asked,Is.EqualTo(stretched?1:0),$"{who} reception v{plan.Contact.Version} ({plan.Reason}, slack {plan.SlackS}): "+(stretched?"stretched asks exactly one squeak":"not stretched asks none"));
                if(stretched){if(who==PlayerId.Human)humanStretched++;else rivalStretched++;}
                else if(plan.SlackS>0)withSlack++;
                return true;
            }
            // The plans already there when the match starts are old ones: they do not count.
            seen[PlayerId.Human].Add(rally.HumanPlan.Contact.Version);seen[PlayerId.Rival].Add(rally.RivalPlan.Contact.Version);
            int limit=(int)(240/StepReal),steps=0;
            for(;steps<limit&&(humanStretched==0||rivalStretched==0);steps++)
            {
                app.Host.Advance(StepReal);controller.ProcessPending();rally.Tick();
                int humanBefore=scape.SqueakRequests(PlayerId.Human),rivalBefore=scape.SqueakRequests(PlayerId.Rival);
                scape.Tick((float)StepReal);Refresh();
                Observe(PlayerId.Human,rally.HumanPlan,humanBefore);Observe(PlayerId.Rival,rally.RivalPlan,rivalBefore);
            }
            Assert.That(humanStretched,Is.GreaterThan(0),"budget: a stretched human reception was seen");
            Assert.That(rivalStretched,Is.GreaterThan(0),"budget: a stretched rival reception was seen");
            Assert.That(scape.SqueakRequests(PlayerId.Human),Is.EqualTo(humanStretched));
            Assert.That(scape.SqueakRequests(PlayerId.Rival),Is.EqualTo(rivalStretched));
            Assert.That(scape.Requests(ScapeSound.Squeak),Is.EqualTo(humanStretched+rivalStretched),"receptions with slack (planned) never squeak");
            Assert.That(withSlack,Is.GreaterThan(0),"the match also had receptions with slack, and they stayed quiet");
        }
        // (b) direct
        [UnityTest] public IEnumerator PlannedOrUnreachable_NeverSqueaks()
        {
            yield return StartMatch();
            int before=scape.Requests(ScapeSound.Squeak);
            scape.ReceptionPlanned(PlayerId.Human,PlanOf(9101,"planned",.1));
            scape.ReceptionPlanned(PlayerId.Rival,PlanOf(9102,"planned",0));
            scape.ReceptionPlanned(PlayerId.Human,PlanOf(9103,"unreachable",0,false));
            Assert.That(scape.Requests(ScapeSound.Squeak),Is.EqualTo(before));
            yield return null;
        }
        // (c)
        [UnityTest] public IEnumerator SoundOff_AsksNothing_AndComesBackWithSoundOn()
        {
            yield return StartMatch();
            AudioScape.SoundOn=false;int total=scape.TotalRequests,before=scape.Requests(ScapeSound.Squeak);
            scape.ReceptionPlanned(PlayerId.Human,PlanOf(9201,"stretched",0));
            Assert.That(scape.Requests(ScapeSound.Squeak),Is.EqualTo(before),"the Sonido switch off: no squeak asked");
            Assert.That(scape.TotalRequests,Is.EqualTo(total));
            AudioScape.SoundOn=true;
            scape.ReceptionPlanned(PlayerId.Human,PlanOf(9202,"stretched",0));
            Assert.That(scape.Requests(ScapeSound.Squeak),Is.EqualTo(before+1));
        }
        // (d)
        [UnityTest] public IEnumerator DevSwitch_DefaultsOn_AndOffAsksNothing()
        {
            yield return StartMatch();
            Assert.That(AudioScape.SqueakOn,Is.True,"on by default");
            AudioScape.SqueakOn=false;int total=scape.TotalRequests;
            scape.ReceptionPlanned(PlayerId.Human,PlanOf(9301,"stretched",0));
            Assert.That(scape.TotalRequests,Is.EqualTo(total),"DEV off: no request at all");
        }
        [UnityTest] public IEnumerator DevPanel_Toggle_DefaultsOn_AndFlipsTheSwitch()
        {
            for(int i=0;i<4;i++){Refresh();yield return null;}
            var button=root.Q<Button>("audio-squeak-toggle");Assert.That(button,Is.Not.Null,"DEV panel has the squeak toggle");
            Assert.That(AudioScape.SqueakOn,Is.True);Assert.That(button.text,Does.Contain("Chirrido de zapatillas").And.Contain("sí"));
            Click("audio-squeak-toggle");Assert.That(AudioScape.SqueakOn,Is.False);Assert.That(button.text,Does.Contain("no"));
            Click("audio-squeak-toggle");Assert.That(AudioScape.SqueakOn,Is.True);Assert.That(button.text,Does.Contain("sí"));
        }
        // (f)
        [UnityTest] public IEnumerator Clip_IsLoaded_AndShortEnough()
        {
            var clip=scape.ClipOf(ScapeSound.Squeak);
            Assert.That(clip,Is.Not.Null,"scape-squeak is in Resources/Audio");
            Assert.That(clip.length,Is.LessThanOrEqualTo(.150f).And.GreaterThan(.050f),"longer than the rival step's 50 ms squeak, at most 150 ms");
            Assert.That(scape.ClipsLoaded,Is.True);
            yield return null;
        }
    }
}

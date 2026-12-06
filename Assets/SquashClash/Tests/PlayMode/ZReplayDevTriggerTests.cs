using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using SquashClash.Core.Rally;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Visual;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
namespace SquashClash.Runtime.Tests
{
    // Best-point replay, PR 4, criterion 7: the way to start a replay exists only in DEV. It lives in the DevPanel assembly, whose asmdef constraint
    // (SQUASH_DEV || UNITY_EDITOR) keeps it out of the production player; the prod export carries no SquashClash.DevPanel module, which check-release
    // verifies on every run (scripts/check-release.sh: «Unexpected product modules for prod»). The tests here can only run in the editor, so they pin
    // the three facts that make that proof hold: where the trigger lives, what keeps that assembly out of prod, and that nothing in the shipping assemblies is a trigger.
    public sealed class ZReplayDevTriggerTests : ZFirstRunFixture
    {
        private const string SectionType="SquashClash.DevPanel.ReplayDevSection, SquashClash.DevPanel";
        [UnitySetUp] public IEnumerator Setup()=>Boot(true);
        [UnityTearDown] public IEnumerator Cleanup(){var p=app!=null?app.GetComponent<ReplayPlayer>():null;if(p!=null)p.Cut();return Shutdown();}

        [UnityTest] public IEnumerator TheDevTrigger_LivesOnlyInTheDevAssembly_WhichProductionDoesNotCompile()
        {
            yield return null;
            var section=Type.GetType(SectionType);
            Assert.That(section,Is.Not.Null,"the DEV trigger is a DevPanel section: "+SectionType);
            Assert.That(section.Assembly.GetName().Name,Is.EqualTo("SquashClash.DevPanel"));
            var asmdef=File.ReadAllText(Path.Combine(Application.dataPath,"SquashClash/DevPanel/SquashClash.DevPanel.asmdef"));
            Assert.That(asmdef,Does.Contain("\"defineConstraints\""));Assert.That(asmdef,Does.Contain("\"SQUASH_DEV || UNITY_EDITOR\""),"that assembly is compiled only with SQUASH_DEV or in the editor");
            foreach(var shipping in new[]{typeof(AppBootstrap).Assembly,typeof(ReplayBuffer).Assembly})
            {
                var name=shipping.GetName().Name;
                Assert.That(name,Is.Not.EqualTo("SquashClash.DevPanel"));
                foreach(var path in new[]{"SquashClash/Runtime/SquashClash.Runtime.asmdef","SquashClash/Core/SquashClash.Core.asmdef"})
                    if(Path.GetFileNameWithoutExtension(path)==name)Assert.That(File.ReadAllText(Path.Combine(Application.dataPath,path)),Does.Not.Contain("SQUASH_DEV"),name+" has no DEV gate: it is what the player ships");
                foreach(var type in shipping.GetTypes())Assert.That(type.Name,Does.Not.Contain("ReplayDev"),"no DEV trigger type in "+name+": "+type.FullName);
            }
            var members=typeof(ReplayPlayer).GetMembers(BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static|BindingFlags.DeclaredOnly).Select(m=>m.Name);
            Assert.That(members.Where(n=>n.IndexOf("Dev",StringComparison.OrdinalIgnoreCase)>=0&&n!="Device"),Is.Empty,"ReplayPlayer carries no DEV entry point of its own: the trigger is the section");
        }
        [UnityTest] public IEnumerator DevPanel_HasTheReplayControls_AndTheyDriveThePlayer()
        {
            for(int i=0;i<4;i++){Refresh();yield return null;}
            var player=app.GetComponent<ReplayPlayer>();Assert.That(player,Is.Not.Null);player.enabled=false;
            var recorder=app.GetComponent<ReplayRecorder>();
            foreach(var name in new[]{"replay-dev-play","replay-dev-slow","replay-dev-cut"})Assert.That(root.Q<Button>(name),Is.Not.Null,"DEV panel has "+name);
            Click("replay-dev-play");Assert.That(player.Playing,Is.False,"there is no best point yet: nothing plays and nothing breaks");
            // A best point the recorder kept (set through its private setter: the recorder's own tests cover how one is made).
            var best=new ReplayBuffer(200,40f,16);for(int k=0;k<120;k++){best.Append(1f/60f,new Vector3(1,1,1+k*.01f),false);for(int f=0;f<2;f++)for(int p=0;p<ReplayBuffer.Parts;p++)best.SetPart(f,p,Vector3.zero,Quaternion.identity,Vector3.one);}
            typeof(ReplayRecorder).GetProperty("Best").SetValue(recorder,best);
            Click("replay-dev-play");Assert.That(player.Playing,Is.True,"the DEV button starts the replay");Assert.That(player.Speed,Is.EqualTo(ReplayPlayer.NormalSpeed));
            Click("replay-dev-slow");Assert.That(player.Playing,Is.True,"the slow button starts it at half speed");Assert.That(player.Speed,Is.EqualTo(ReplayPlayer.SlowSpeed));
            Click("replay-dev-cut");Assert.That(player.Playing,Is.False,"the cut button stops it");
        }
    }
}

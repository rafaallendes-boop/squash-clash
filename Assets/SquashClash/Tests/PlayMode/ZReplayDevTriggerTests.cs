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

        // Evidence for criterion 3 from the DEV trigger itself (the question of whether those two lines belong to the criterion stays open, see the report):
        // the metrics file keeps its whole prefix, each click adds exactly the two dev-control lines of the button, and playing to the end or cutting adds nothing.
        [Serializable] private sealed class MetricLine {public string kind,payload;}
        [Serializable] private sealed class ControlRecord {public string control,stage,reason;public bool accepted;}
        [UnityTest] public IEnumerator FromTheDevButtons_TheOnlyMetricsAreTheTwoDevControlLinesOfEachClick()
        {
            for(int i=0;i<4;i++){Refresh();yield return null;}
            var player=app.GetComponent<ReplayPlayer>();player.enabled=false;var recorder=app.GetComponent<ReplayRecorder>();app.Clock.Paused=false;
            var best=new ReplayBuffer(200,40f,16);for(int k=0;k<120;k++){best.Append(1f/60f,new Vector3(1,1,1+k*.01f),false);for(int f=0;f<2;f++)for(int p=0;p<ReplayBuffer.Parts;p++)best.SetPart(f,p,Vector3.zero,Quaternion.identity,Vector3.one);}
            typeof(ReplayRecorder).GetProperty("Best").SetValue(recorder,best);
            string[] Lines()=>File.ReadAllLines(app.Metrics.CurrentFilePath);
            void AssertExactly(string[] before,string control,bool accepted,string why)
            {
                var after=Lines();
                Assert.That(after.Take(before.Length),Is.EqualTo(before),why+": the whole prefix of the file is untouched");
                var added=after.Skip(before.Length).Select(JsonUtility.FromJson<MetricLine>).ToList();
                Assert.That(added.Select(l=>l.kind),Is.EqualTo(new[]{"dev-control","dev-control"}),why+": exactly two lines, both the button's");
                var records=added.Select(l=>JsonUtility.FromJson<ControlRecord>(l.payload)).ToList();
                Assert.That(records.Select(r=>r.control),Is.EqualTo(new[]{control,control}),why);
                Assert.That(records.Select(r=>r.stage),Is.EqualTo(new[]{"activation","result"}),why);
                Assert.That(records[1].accepted,Is.EqualTo(accepted),why+": accepted");
            }
            var start=Lines();Click("replay-dev-play");Assert.That(player.Playing,Is.True);AssertExactly(start,"replay-dev-play",true,"click 1x");
            var mid=Lines();int g=0;while(player.Playing&&g++<5000)player.Tick(1f/60f);
            Assert.That(player.Playing,Is.False,"played to the end");Assert.That(Lines(),Is.EqualTo(mid),"playing to the end writes no line");
            mid=Lines();Click("replay-dev-slow");Assert.That(player.Playing,Is.True);AssertExactly(mid,"replay-dev-slow",true,"click 0.5x");
            mid=Lines();for(int i=0;i<10;i++)player.Tick(1f/60f);Assert.That(Lines(),Is.EqualTo(mid),"playing writes no line");
            Click("replay-dev-cut");Assert.That(player.Playing,Is.False);AssertExactly(mid,"replay-dev-cut",true,"click cut");
            mid=Lines();Click("replay-dev-cut");AssertExactly(mid,"replay-dev-cut",true,"cutting with nothing playing");
        }
    }
}

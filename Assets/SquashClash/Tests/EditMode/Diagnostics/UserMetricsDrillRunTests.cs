using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Diagnostics;
using UnityEngine;
namespace SquashClash.Core.Tests
{
    // «Entrena tu golpe» PR 3, criterion (b): one additive drill-run line per drill run.
    public sealed class UserMetricsDrillRunTests
    {
        [Serializable] private sealed class DrillPayload {public string drill,reason;public int total,played,perfect,validEarly,validLate,early,late,noSwing,afterBounce,other;public double durationSeconds;}
        private readonly List<(string kind,string payload)> rows=new List<(string,string)>();
        private double now;
        private UserMetrics metrics;
        [SetUp] public void Setup(){rows.Clear();now=100;metrics=new UserMetrics((kind,payload)=>rows.Add((kind,payload)),()=>now);}
        private DrillPayload[] DrillRuns()=>rows.Where(r=>r.kind=="drill-run").Select(r=>JsonUtility.FromJson<DrillPayload>(r.payload)).ToArray();

        [Test] public void BeginThenEnd_WritesOneLineWithEveryField_AndTheClockDuration()
        {
            metrics.BeginDrill("drive",12);now=137.5;
            metrics.EndDrill("finished",12,3,2,1,2,1,2,0,1);
            var lines=DrillRuns();Assert.That(lines,Has.Length.EqualTo(1));
            var line=lines[0];
            Assert.That((line.drill,line.reason,line.total,line.played),Is.EqualTo(("drive","finished",12,12)));
            Assert.That((line.perfect,line.validEarly,line.validLate,line.early,line.late,line.noSwing,line.afterBounce,line.other),Is.EqualTo((3,2,1,2,1,2,0,1)));
            Assert.That(line.durationSeconds,Is.EqualTo(37.5).Within(1e-9));
        }
        [Test] public void ASecondEnd_AndAnEndWithoutBegin_WriteNothing()
        {
            metrics.EndDrill("finished",0,0,0,0,0,0,0,0,0);Assert.That(DrillRuns(),Is.Empty);
            metrics.BeginDrill("volley",8);metrics.EndDrill("stopped",2,1,0,0,0,0,1,0,0);
            metrics.EndDrill("stopped",2,1,0,0,0,0,1,0,0);
            Assert.That(DrillRuns(),Has.Length.EqualTo(1));
            Assert.That(DrillRuns()[0].drill,Is.EqualTo("volley"));
        }
        [Test] public void ACutRunWithNothingPlayed_StillWritesItsLine()
        {
            metrics.BeginDrill("drive",12);metrics.EndDrill("foreign-launch",0,0,0,0,0,0,0,0,0);
            Assert.That(DrillRuns(),Has.Length.EqualTo(1));var line=DrillRuns()[0];Assert.That((line.reason,line.played),Is.EqualTo(("foreign-launch",0)));
        }
        [Test] public void ANewBegin_StartsAFreshRun()
        {
            metrics.BeginDrill("drive",12);now=110;metrics.EndDrill("stopped",1,1,0,0,0,0,0,0,0);
            now=200;metrics.BeginDrill("volley",8);now=203;metrics.EndDrill("finished",8,8,0,0,0,0,0,0,0);
            var lines=DrillRuns();Assert.That(lines.Select(l=>l.drill),Is.EqualTo(new[]{"drive","volley"}));
            Assert.That(lines.Select(l=>l.durationSeconds),Is.EqualTo(new[]{10d,3d}));
        }
        [Test] public void EndSession_ClosesAnOpenRunAsQuit()
        {
            metrics.StartSession();metrics.BeginDrill("drive",12);now=105;metrics.EndSession();
            Assert.That(DrillRuns(),Has.Length.EqualTo(1));var line=DrillRuns()[0];Assert.That((line.drill,line.reason,line.total),Is.EqualTo(("drive","quit",12)));
            Assert.That(rows.Last().kind,Is.EqualTo("app-session"),"the drill line goes before the session end");
        }
        [Test] public void EndSession_QuitCarriesTheLastUpdatedTotals()
        {
            metrics.StartSession();metrics.BeginDrill("drive",12);
            metrics.UpdateDrill(1,1,0,0,0,0,0,0,0);metrics.UpdateDrill(3,1,1,0,0,0,1,0,0);now=105;metrics.EndSession();
            Assert.That(DrillRuns(),Has.Length.EqualTo(1));var line=DrillRuns()[0];
            Assert.That((line.reason,line.total,line.played),Is.EqualTo(("quit",12,3)));
            Assert.That((line.perfect,line.validEarly,line.validLate,line.early,line.late,line.noSwing,line.afterBounce,line.other),Is.EqualTo((1,1,0,0,0,1,0,0)));
        }
        [Test] public void UpdateDrill_WithoutAnOpenRun_IsForgotten_AndDoesNotLeakIntoTheNextRun()
        {
            metrics.UpdateDrill(5,5,0,0,0,0,0,0,0);metrics.BeginDrill("volley",8);metrics.EndSession();
            var line=DrillRuns()[0];Assert.That((line.played,line.perfect),Is.EqualTo((0,0)));
        }
        [Test] public void EndSession_WithoutARun_WritesNoDrillLine_AndNotTwice()
        {
            metrics.StartSession();metrics.EndSession();Assert.That(DrillRuns(),Is.Empty);
            metrics.BeginDrill("drive",12);metrics.EndDrill("finished",12,12,0,0,0,0,0,0,0);metrics.EndSession();
            Assert.That(DrillRuns(),Has.Length.EqualTo(1));
        }
        [Test] public void OtherLines_DoNotChange_WhenADrillRunIsInTheMiddle()
        {
            List<string> Sequence(bool withDrill)
            {
                var written=new List<(string kind,string payload)>();var m=new UserMetrics((k,p)=>written.Add((k,p)),()=>10);
                m.StartSession();m.Menu("menu","menu-play");if(withDrill){m.BeginDrill("drive",12);m.EndDrill("finished",12,12,0,0,0,0,0,0,0);}
                m.BeginTutorialStep(1);m.EndTutorialStep(true,false);m.Pause("player");m.EndSession();
                return written.Where(r=>r.kind!="drill-run").Select(r=>r.kind+"|"+r.payload).ToList();
            }
            Assert.That(Sequence(true),Is.EqualTo(Sequence(false)));Assert.That(Sequence(false),Has.Count.GreaterThan(4));
        }
    }
}

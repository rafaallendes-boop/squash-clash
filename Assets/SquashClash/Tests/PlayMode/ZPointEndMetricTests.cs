using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Rally;
using SquashClash.Runtime.Visual;
using UnityEngine;
using UnityEngine.TestTools;
namespace SquashClash.Runtime.Tests
{
    // Point-end metric, criterion (a): one line per closed point inside a match, none for a half-played point.
    public sealed class ZPointEndMetricTests : ZFirstRunFixture
    {
        [Serializable] private sealed class Line {public string kind,payload;}
        [Serializable] private sealed class Payload {public string matchId,winner,cause,striker,bounce,reception;public int point;}
        private bool originalHand;
        [UnitySetUp] public IEnumerator Setup(){originalHand=Handedness.Left;yield return Boot(true);}
        [UnityTearDown] public IEnumerator Cleanup(){Handedness.Left=originalHand;yield return Shutdown();}
        private Line[] Lines()=>File.ReadAllLines(app.Metrics.CurrentFilePath).Select(JsonUtility.FromJson<Line>).ToArray();
        private Payload[] Events(string kind)=>Lines().Where(r=>r.kind==kind).Select(r=>JsonUtility.FromJson<Payload>(r.payload)).ToArray();
        [UnityTest] public IEnumerator FullMatch_WritesOnePointEndPerClosedPoint_BeforeMatchEnd()
        {
            Click("menu-settings");Click("settings-difficulty");Click("difficulty-level-hard");Click("difficulty-back");Click("settings-back");Handedness.Left=true;rally.Autopilot=true;rally.AutopilotTimingSigmaMs=30;rally.Seed=9;
            Click("menu-play");
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.None));
            Refresh();yield return null;
            var start=Events("match-start").Last();
            Assert.That(Drive(()=>rally.Phase==RallyPhase.MatchOver,1500),Is.True);Refresh();
            var ends=Events("point-end");
            Assert.That(ends.Length,Is.EqualTo(rally.PointsPlayed));
            Assert.That(ends.Select(e=>e.point),Is.EqualTo(Enumerable.Range(1,rally.PointsPlayed)));
            Assert.That(ends.All(e=>e.matchId==start.matchId),Is.True);
            Assert.That(ends.All(e=>e.striker=="human"||e.striker=="rival"),Is.True);
            Assert.That(ends.All(e=>e.bounce=="long"||e.bounce=="short"||e.bounce=="none"),Is.True);
            var kinds=Lines().Select(l=>l.kind).ToList();
            Assert.That(kinds.LastIndexOf("point-end"),Is.LessThan(kinds.IndexOf("match-end")),"the last point-end goes before match-end");
            Assert.That(Events("match-end"),Has.Length.EqualTo(1));
        }
        [UnityTest] public IEnumerator AbandonedMatch_WritesNoPointEndForTheOpenPoint_NorAfterMatchEnd()
        {
            Click("menu-play");
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.None));
            rally.Autopilot=true;rally.AutopilotTimingSigmaMs=30;rally.Seed=9;Refresh();yield return null;
            Assert.That(Drive(()=>rally.PointsPlayed>=1&&(rally.Phase==RallyPhase.HumanReception||rally.Phase==RallyPhase.RivalReception),120),Is.True,"one point closed and a new one in play");
            int closed=rally.PointsPlayed;
            Click("rally-pause");Refresh();Click("pause-menu");Refresh();
            var ends=Events("point-end");
            Assert.That(ends.Length,Is.EqualTo(closed));
            Assert.That(ends.Select(e=>e.point),Is.EqualTo(Enumerable.Range(1,closed)));
            var kinds=Lines().Select(l=>l.kind).ToList();
            Assert.That(Events("match-end"),Has.Length.EqualTo(1));
            Assert.That(kinds.LastIndexOf("point-end"),Is.LessThan(kinds.IndexOf("match-end")),"no point-end after match-end");
        }
    }
}

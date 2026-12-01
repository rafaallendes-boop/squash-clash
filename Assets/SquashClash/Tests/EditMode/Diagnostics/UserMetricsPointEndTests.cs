using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using SquashClash.Core.Court;
using SquashClash.Core.Diagnostics;
using SquashClash.Core.Rally;
using SquashClash.Core.Simulation;
using UnityEngine;
namespace SquashClash.Core.Tests
{
    // Point-end metric (spec 2026-12-01-point-end-metric): criteria (b), the EditMode part of (a) and (c).
    public sealed class UserMetricsPointEndTests
    {
        [Serializable] private sealed class PointEndPayload {public string matchId,winner,cause,striker,bounce,reception;public int point;}
        private readonly List<(string kind,string payload)> rows=new List<(string,string)>();
        private UserMetrics metrics;
        [SetUp] public void Setup(){rows.Clear();metrics=new UserMetrics((kind,payload)=>rows.Add((kind,payload)),()=>10);}
        private PointEndPayload[] PointEnds()=>rows.Where(r=>r.kind=="point-end").Select(r=>JsonUtility.FromJson<PointEndPayload>(r.payload)).ToArray();
        private static ContactEvent Floor(float z,bool persistent=false)=>new ContactEvent(SurfaceId.Floor,new Vector3(3f,0f,z),Vector2.zero,CourtDimensions.InwardNormal(SurfaceId.Floor),1,0,ContactTiming.Exact,Vector3.zero,persistent);
        private static ContactEvent Front(float y)=>new ContactEvent(SurfaceId.FrontWall,new Vector3(3.2f,y,0),Vector2.zero,CourtDimensions.InwardNormal(SurfaceId.FrontWall),1,0,ContactTiming.Exact,Vector3.zero,false);
        private static PointRules Rally()
        {
            var rules=new PointRules(CourtDimensions.Standard(),.02f,true);rules.Begin(PlayerId.Rival,PlayerId.Human);return rules;
        }

        [Test] public void PointEnd_WritesOneLinePerCall_WithMatchIdAndRunningPointNumber()
        {
            metrics.BeginMatch("Medium","right");
            metrics.PointEnd("human","winner","human","long","NoSwing");metrics.PointEnd("rival","tin","human","none","");
            var lines=PointEnds();var start=JsonUtility.FromJson<PointEndPayload>(rows.First(r=>r.kind=="match-start").payload);
            Assert.That(lines.Select(l=>l.point),Is.EqualTo(new[]{1,2}));Assert.That(lines.All(l=>l.matchId==start.matchId&&!string.IsNullOrEmpty(l.matchId)),Is.True);
            Assert.That((lines[0].winner,lines[0].cause,lines[0].striker,lines[0].bounce,lines[0].reception),Is.EqualTo(("human","winner","human","long","NoSwing")));
            Assert.That((lines[1].winner,lines[1].cause,lines[1].striker,lines[1].bounce,lines[1].reception),Is.EqualTo(("rival","tin","human","none","")));
        }
        [Test] public void PointEnd_RestartsAtOneInANewMatch()
        {
            metrics.BeginMatch("Medium","right");metrics.PointEnd("human","winner","human","long","Air");metrics.PointEnd("human","winner","human","long","Air");
            metrics.BeginMatch("Medium","right");metrics.PointEnd("rival","error","human","short","");
            Assert.That(PointEnds().Select(l=>l.point),Is.EqualTo(new[]{1,2,1}));
            Assert.That(PointEnds().Select(l=>l.matchId).Distinct().Count(),Is.EqualTo(2));
        }
        [Test] public void PointEnd_WithoutAnOpenMatch_WritesNothing()
        {
            metrics.PointEnd("human","winner","human","long","");Assert.That(rows,Is.Empty);
            metrics.BeginMatch("Medium","right");metrics.PointEnd("human","winner","human","long","");metrics.EndMatch(false);
            int before=rows.Count;metrics.PointEnd("human","winner","human","long","");Assert.That(rows.Count,Is.EqualTo(before));Assert.That(PointEnds(),Has.Length.EqualTo(1));
        }
        [Test] public void PointEnd_GoesBeforeMatchEnd_WhenCalledFirst()
        {
            metrics.BeginMatch("Medium","right");metrics.PointEnd("human","winner","human","long","");metrics.EndMatch(false);
            Assert.That(rows.Select(r=>r.kind),Is.EqualTo(new[]{"match-start","point-end","match-end"}));
        }

        [Test] public void Cause_MapsEachCauseOfTheSpec()
        {
            Assert.That(PointEndFields.Cause(PointEndCause.DoubleBounce,false,ReceptionResult.NoSwing),Is.EqualTo("winner"));
            Assert.That(PointEndFields.Cause(PointEndCause.DoubleBounce,false,ReceptionResult.Air),Is.EqualTo("winner"));
            Assert.That(PointEndFields.Cause(PointEndCause.DoubleBounce,false,ReceptionResult.Late),Is.EqualTo("winner"));
            Assert.That(PointEndFields.Cause(PointEndCause.DoubleBounce,false,null),Is.EqualTo("winner"));
            Assert.That(PointEndFields.Cause(PointEndCause.DoubleBounce,false,ReceptionResult.Unreachable),Is.EqualTo("unreachable"));
            Assert.That(PointEndFields.Cause(PointEndCause.Tin,true,null),Is.EqualTo("tin"));
            Assert.That(PointEndFields.Cause(PointEndCause.ServiceFault,true,null),Is.EqualTo("tin"),"serve that hits the tin");
            Assert.That(PointEndFields.Cause(PointEndCause.ServiceFault,false,null),Is.EqualTo("error"));
            Assert.That(PointEndFields.Cause(PointEndCause.Out,false,null),Is.EqualTo("error"));
            Assert.That(PointEndFields.Cause(PointEndCause.NotUp,false,null),Is.EqualTo("error"));
            Assert.That(PointEndFields.Cause(PointEndCause.LaunchFault,false,null),Is.EqualTo("none"));
            Assert.That(PointEndFields.Cause(PointEndCause.None,false,null),Is.EqualTo("none"));
        }
        [Test] public void Reception_IsTheRawValueOnlyOnADoubleBounce()
        {
            foreach(var r in new[]{ReceptionResult.Air,ReceptionResult.Late,ReceptionResult.NoSwing,ReceptionResult.Unreachable,ReceptionResult.Contact,ReceptionResult.SystemFault,ReceptionResult.NotEvaluable})
                Assert.That(PointEndFields.Reception(PointEndCause.DoubleBounce,r),Is.EqualTo(r.ToString()));
            Assert.That(PointEndFields.Reception(PointEndCause.DoubleBounce,null),Is.EqualTo(""));
            Assert.That(PointEndFields.Reception(PointEndCause.Tin,ReceptionResult.Air),Is.EqualTo(""));
            Assert.That(PointEndFields.Reception(PointEndCause.Out,ReceptionResult.Air),Is.EqualTo(""));
            Assert.That(PointEndFields.Reception(PointEndCause.ServiceFault,null),Is.EqualTo(""));
        }
        [Test] public void Player_IsLowercaseOrNone()
        {
            Assert.That(PointEndFields.Player(PlayerId.Human),Is.EqualTo("human"));Assert.That(PointEndFields.Player(PlayerId.Rival),Is.EqualTo("rival"));Assert.That(PointEndFields.Player(null),Is.EqualTo("none"));
        }

        [Test] public void Bounce_BandsFollowTheShortLineBackEdge()
        {
            var court=CourtDimensions.Standard();float edge=court.Length-court.ShortLineNearBackEdgeFromBack;
            Assert.That(edge,Is.EqualTo(5.49f).Within(1e-4f));
            Assert.That(PointEndFields.Bounce(new Vector3(3,0,6.5f),court),Is.EqualTo("long"));
            Assert.That(PointEndFields.Bounce(new Vector3(3,0,edge+.01f),court),Is.EqualTo("long"));
            Assert.That(PointEndFields.Bounce(new Vector3(3,0,edge),court),Is.EqualTo("short"));
            Assert.That(PointEndFields.Bounce(new Vector3(3,0,3f),court),Is.EqualTo("short"));
            Assert.That(PointEndFields.Bounce(null,court),Is.EqualTo("none"));
        }
        [Test] public void ShotBounce_RecordsTheFirstFloorContactOfTheLastShot_LongBand()
        {
            var rules=Rally();rules.OnBallContact(Front(2.5f));rules.OnBallContact(Floor(7f));rules.OnBallContact(Floor(7.4f));
            Assert.That(rules.Closed&&rules.Cause==PointEndCause.DoubleBounce,Is.True);
            Assert.That(rules.ShotBounce.HasValue,Is.True);Assert.That(rules.ShotBounce.Value.z,Is.EqualTo(7f),"the first bounce, not the closing one");
            Assert.That(PointEndFields.Bounce(rules.ShotBounce,CourtDimensions.Standard()),Is.EqualTo("long"));
        }
        [Test] public void ShotBounce_ShortBand()
        {
            var rules=Rally();rules.OnBallContact(Front(2.5f));rules.OnBallContact(Floor(4f));rules.OnBallContact(Floor(4.5f));
            Assert.That(PointEndFields.Bounce(rules.ShotBounce,CourtDimensions.Standard()),Is.EqualTo("short"));
        }
        [Test] public void ShotBounce_IsNullWhenTheShotNeverBounced()
        {
            var rules=Rally();rules.OnBallContact(Front(.2f));
            Assert.That(rules.Cause,Is.EqualTo(PointEndCause.Tin));Assert.That(rules.ShotBounce.HasValue,Is.False);
            Assert.That(PointEndFields.Bounce(rules.ShotBounce,CourtDimensions.Standard()),Is.EqualTo("none"));
        }
        [Test] public void ShotBounce_ClearsOnBeginAndOnRacketContact_AndClonesAlong()
        {
            var rules=Rally();rules.OnBallContact(Front(2.5f));rules.OnBallContact(Floor(7f));
            Assert.That(rules.Clone().ShotBounce,Is.EqualTo(rules.ShotBounce));
            Assert.That(rules.RacketContact(PlayerId.Human),Is.True);Assert.That(rules.ShotBounce.HasValue,Is.False,"a new shot has no bounce yet");
            rules.OnBallContact(Front(2.5f));rules.OnBallContact(Floor(3f));Assert.That(rules.ShotBounce.Value.z,Is.EqualTo(3f));
            rules.Begin(PlayerId.Human,PlayerId.Rival);Assert.That(rules.ShotBounce.HasValue,Is.False);
        }
        [Test] public void ShotBounce_ServeBounceIsRecordedEvenWhenItIsAFault()
        {
            var rules=new PointRules(CourtDimensions.Standard(),.02f,true);rules.BeginServe(PlayerId.Rival,ServiceBox.Right);
            rules.OnBallContact(Floor(2f));
            Assert.That(rules.Cause,Is.EqualTo(PointEndCause.ServiceFault));Assert.That(rules.ShotBounce.Value.z,Is.EqualTo(2f));
        }
        [Test] public void ShotBounce_DoesNotChangeAnyDecision()
        {
            var rules=Rally();rules.OnBallContact(Front(2.5f));rules.OnBallContact(Floor(7f));
            Assert.That((rules.Closed,rules.FloorBounces,rules.CanHit(PlayerId.Human)),Is.EqualTo((false,1,true)));
            rules.OnBallContact(Floor(7.4f));
            Assert.That((rules.Closed,rules.Cause,rules.Winner,rules.Striker,rules.FloorBounces),Is.EqualTo((true,PointEndCause.DoubleBounce,(PlayerId?)PlayerId.Rival,(PlayerId?)PlayerId.Rival,2)));
        }

        // (c) Guard test: it passes before the change and must keep passing. The existing lines do not change byte for byte.
        private static void ExistingSequence(UserMetrics m,bool withPointEnds)
        {
            m.StartSession();m.Menu("menu","menu-play");m.BeginTutorialStep(1);m.EndTutorialStep(true,false);
            m.BeginMatch("Hard","left");if(withPointEnds)m.PointEnd("human","winner","human","long","NoSwing");
            m.Hint("h1","shown","front");if(withPointEnds)m.PointEnd("rival","tin","human","none","");
            m.ServeChoice(true,"lob",true);m.UpdateMatchScore(1,1);m.Pause("player");
            if(withPointEnds)m.PointEnd("human","error","rival","short","");
            m.UpdateMatchScore(2,1);m.EndMatch(false);
            m.PointEnd("human","winner","human","long","");
            m.BeginMatch("Easy","right");m.EndMatch(true);m.EndSession();
        }
        private static List<string> Normalised(bool withPointEnds)
        {
            var rows=new List<(string kind,string payload)>();var m=new UserMetrics((k,p)=>rows.Add((k,p)),()=>10);ExistingSequence(m,withPointEnds);
            return rows.Where(r=>r.kind!="point-end").Select(r=>r.kind+"|"+Regex.Replace(r.payload,"\"matchId\":\"[^\"]*\"","\"matchId\":\"M\"")).ToList();
        }
        [Test] public void ExistingLines_AreByteIdentical_WithOrWithoutPointEnds()
        {
            var without=Normalised(false);var with=Normalised(true);
            Assert.That(with,Is.EqualTo(without));Assert.That(without,Has.Count.GreaterThan(8));
        }
    }
}

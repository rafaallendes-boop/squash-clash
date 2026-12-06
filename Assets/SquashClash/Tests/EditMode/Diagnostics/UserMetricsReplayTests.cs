using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Diagnostics;
using UnityEngine;
namespace SquashClash.Core.Tests
{
    // «replay» metric (spec 2026-12-04-repeticion-mejor-punto 8.8, PR 5): one additive line per replay, opened, seen to the end or skipped, with or without slow motion.
    // The match is already closed when a replay is watched (MatchOver), so the line keeps the id of the match that just ended.
    public sealed class UserMetricsReplayTests
    {
        [Serializable] private sealed class ReplayPayload {public string matchId,kind;public int point,shots;public bool opened,skipped,slow;}
        private readonly List<(string kind,string payload)> rows=new List<(string,string)>();
        private UserMetrics metrics;
        [SetUp] public void Setup(){rows.Clear();metrics=new UserMetrics((kind,payload)=>rows.Add((kind,payload)),()=>10);}
        private ReplayPayload[] Replays()=>rows.Where(r=>r.kind=="replay").Select(r=>JsonUtility.FromJson<ReplayPayload>(r.payload)).ToArray();
        private void PlayAMatch(){metrics.BeginMatch("Medium","right");metrics.PointEnd("human","winner","human","long","Air");metrics.UpdateMatchScore(7,3);metrics.EndMatch(false);}

        [Test] public void Replay_WritesOneLine_WithTheMatchThatJustEnded_AndWhatTheCallerSays()
        {
            PlayAMatch();string matchId=JsonUtility.FromJson<ReplayPayload>(rows.First(r=>r.kind=="match-start").payload).matchId;
            metrics.Replay("best",4,9,false,true);
            var lines=Replays();
            Assert.That(lines.Length,Is.EqualTo(1),"one line per replay");
            var line=lines[0];
            Assert.That(line.matchId,Is.EqualTo(matchId),"the match that just ended");Assert.That(string.IsNullOrEmpty(line.matchId),Is.False);
            Assert.That((line.kind,line.point,line.shots),Is.EqualTo(("best",4,9)));
            Assert.That((line.opened,line.skipped,line.slow),Is.EqualTo((true,false,true)),"opened, seen to the end, slow motion used");
        }
        [Test] public void Replay_SkippedWithoutSlowMotion_AndTheLongestRallyKind()
        {
            PlayAMatch();metrics.Replay("longest",2,14,true,false);
            Assert.That(Replays().Length,Is.EqualTo(1),"one line per replay");
            var line=Replays()[0];
            Assert.That((line.kind,line.point,line.shots),Is.EqualTo(("longest",2,14)));Assert.That((line.opened,line.skipped,line.slow),Is.EqualTo((true,true,false)));
        }
        [Test] public void Replay_IsAdditive_TheOtherLinesAreTheSameWithOrWithoutIt()
        {
            PlayAMatch();var before=rows.ToList();
            metrics.Replay("best",1,5,true,false);metrics.Replay("best",1,5,false,true);
            Assert.That(rows.Count,Is.EqualTo(before.Count+2),"two replays, two lines, nothing else");
            Assert.That(rows.Take(before.Count).ToList(),Is.EqualTo(before),"no existing line changes, moves or is replaced");
            Assert.That(rows.Skip(before.Count).All(r=>r.kind=="replay"),Is.True);
            Assert.That(Replays().Select(l=>l.skipped),Is.EqualTo(new[]{true,false}),"one line per replay, in order");
        }
        [Test] public void Replay_BeforeAnyMatch_StillWritesItsLine_WithAnEmptyMatchId()
        {
            Assert.DoesNotThrow(()=>metrics.Replay("best",1,5,false,false));
            Assert.That(Replays().Length,Is.EqualTo(1),"the line is written; its matchId is simply empty");
            Assert.That(Replays()[0].matchId??"",Is.Empty);
        }
    }
}

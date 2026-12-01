using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Rally;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Rally;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace SquashClash.Runtime.Tests
{
    public sealed class ZPointStreakRulesTests
    {
        [SetUp] public void Clean() { PersonalRecords.Enabled = true; PersonalRecords.Clear(); }
        [TearDown] public void Restore() { PersonalRecords.Enabled = true; PersonalRecords.Clear(); }

        private static MatchSummary Win(int rival, int rally, float seconds, int pointStreak) =>
            new MatchSummary(true, AiLevel.Medium, 7, rival, rally, seconds, pointStreak: pointStreak);

        private static MatchSummary Loss(int rally, int pointStreak, int human = 3) =>
            new MatchSummary(false, AiLevel.Medium, human, 7, rally, 300, pointStreak: pointStreak);

        [Test]
        public void AStreakInALossIsStoredAndAnnouncedLast_AndTiesOrShorterStreaksDoNotBeatIt()
        {
            var broken = PersonalRecords.Apply(Loss(rally: 4, pointStreak: 4, human: 4));
            Assert.That(PersonalRecords.BestPointStreak, Is.EqualTo(4));
            Assert.That(PlayerPrefs.GetInt(PersonalRecords.BestPointStreakKey), Is.EqualTo(4));
            Assert.That(broken.Last(), Is.EqualTo("Racha de puntos: 4 seguidos"));

            foreach (int streak in new[] { 4, 3 })
            {
                Assert.That(PersonalRecords.Apply(Loss(rally: 4, pointStreak: streak)), Is.Empty);
                Assert.That(PersonalRecords.BestPointStreak, Is.EqualTo(4));
                Assert.That(PlayerPrefs.GetInt(PersonalRecords.BestPointStreakKey), Is.EqualTo(4));
            }
        }

        [Test]
        public void AStreakOfOneIsStoredWithoutAnAnnouncement()
        {
            Assert.That(PlayerPrefs.HasKey(PersonalRecords.BestPointStreakKey), Is.False);
            var broken = PersonalRecords.Apply(Loss(rally: 4, pointStreak: 1));
            Assert.That(PersonalRecords.BestPointStreak, Is.EqualTo(1));
            Assert.That(PlayerPrefs.GetInt(PersonalRecords.BestPointStreakKey), Is.EqualTo(1));
            Assert.That(broken.Any(IsPointStreakLine), Is.False);
        }

        [Test]
        public void AStreakOfZeroLeavesTheKeyAbsent()
        {
            PersonalRecords.Apply(Loss(rally: 4, pointStreak: 0));
            Assert.That(PlayerPrefs.HasKey(PersonalRecords.BestPointStreakKey), Is.False);
        }

        [Test]
        public void ExistingRecordKeyLiteralsArePreserved()
        {
            Assert.That(PersonalRecords.LongestRallyKey, Is.EqualTo("sc.records.longestRally"));
            Assert.That(PersonalRecords.BestStreakKey, Is.EqualTo("sc.records.bestStreak"));
            Assert.That(PersonalRecords.StreakKey, Is.EqualTo("sc.records.streak"));
            Assert.That(PersonalRecords.BestMarginKey, Is.EqualTo("sc.records.bestMargin"));
            Assert.That(PersonalRecords.FastestWinKey, Is.EqualTo("sc.records.fastestWin"));
            Assert.That(PersonalRecords.WinsKeyPrefix, Is.EqualTo("sc.records.wins."));
        }

        [Test]
        public void PointStreaksPreserveExistingRecordValuesAndAnnouncementsAfterEachMatch()
        {
            var keys = PersonalRecords.AllKeys().Where(key => key != PersonalRecords.BestPointStreakKey).ToArray();
            var baseline = ApplySequence(new int[5], keys);
            PersonalRecords.Clear();
            var withStreaks = ApplySequence(new[] { 3, 5, 2, 6, 1 }, keys);

            for (int match = 0; match < baseline.Length; match++)
            {
                Assert.That(withStreaks[match].lines, Is.EqualTo(baseline[match].lines), "match " + (match + 1));
                for (int key = 0; key < keys.Length; key++)
                    Assert.That(withStreaks[match].values[key], Is.EqualTo(baseline[match].values[key]),
                        $"match {match + 1}, {keys[key]}");
            }
        }

        private static (string[] lines, (bool present, int integer, float seconds)[] values)[] ApplySequence(int[] streaks, string[] keys)
        {
            var matches = new[]
            {
                Win(3, 4, 300, streaks[0]), Loss(9, streaks[1]), Win(1, 6, 250, streaks[2]),
                Win(5, 2, 400, streaks[3]), Loss(3, streaks[4])
            };
            return matches.Select(match =>
            {
                var lines = PersonalRecords.Apply(match).Where(line => !IsPointStreakLine(line)).ToArray();
                var values = keys.Select(key => key == PersonalRecords.FastestWinKey
                    ? (PlayerPrefs.HasKey(key), 0, PlayerPrefs.GetFloat(key))
                    : (PlayerPrefs.HasKey(key), PlayerPrefs.GetInt(key), 0f)).ToArray();
                return (lines, values);
            }).ToArray();
        }

        private static bool IsPointStreakLine(string line) => line.StartsWith("Racha de puntos", StringComparison.Ordinal);
    }

    public sealed class ZPointStreakFlowTests : ZFirstRunFixture
    {
        [UnitySetUp] public IEnumerator Setup() => Boot(true);
        [UnityTearDown] public IEnumerator Cleanup() { PersonalRecords.Enabled = true; return Shutdown(); }

        private IEnumerator StartMenuMatch()
        {
            PlayerPrefs.SetInt("sc.firstRun.tutorialSeen", 1);
            rally.Seed = 9;
            Click("menu-play");
            Refresh();
            yield return null;
            Assert.That(rally.Match, Is.Not.Null, "the match must start");
        }

        private IEnumerator FinishMenuMatch()
        {
            Assert.That(Drive(() => rally.Phase == RallyPhase.MatchOver, 1500), Is.True, "the match must finish");
            Refresh();
            hud.Tick(RallyHud.ResultInSeconds);
            yield return null;
        }

        [UnityTest]
        public IEnumerator LeavingAnUnfinishedMenuMatchDoesNotStoreAPointStreak()
        {
            yield return StartMenuMatch();
            Assert.That(Drive(() => rally.PointsPlayed >= 2, 300), Is.True);
            Assert.That(rally.Phase, Is.Not.EqualTo(RallyPhase.MatchOver), "still in the match");
            Assert.That(PlayerPrefs.HasKey(PersonalRecords.BestPointStreakKey), Is.False, "the match is still in progress");
            flow.OpenMenu();
            Refresh();
            yield return null;
            Assert.That(PlayerPrefs.HasKey(PersonalRecords.BestPointStreakKey), Is.False);
        }

        [UnityTest]
        public IEnumerator AutopilotFromTheStartCountsInMemoryAndDoesNotStoreAPointStreak()
        {
            rally.Autopilot = true;
            rally.AutopilotTimingSigmaMs = 30;
            yield return StartMenuMatch();
            yield return FinishMenuMatch();

            Assert.That(hud.PointStreak.Best, Is.GreaterThanOrEqualTo(1), "the demo must have won a human point");
            Assert.That(PlayerPrefs.HasKey(PersonalRecords.BestPointStreakKey), Is.False);
        }

        [UnityTest]
        public IEnumerator DemoUsedMidMatchPreventsStoringAndAnnouncingThePointStreak()
        {
            rally.AutopilotTimingSigmaMs = 30;
            yield return StartMenuMatch();
            Assert.That(Drive(() => rally.PointsPlayed >= 1, 300), Is.True);
            Assert.That(rally.HumanPoints, Is.Zero, "premise: the passive human must start with zero points (seed 9)");
            hud.ToggleDemo();
            Assert.That(rally.Autopilot, Is.True);
            Drive(() => rally.HumanPoints >= 1 || rally.Phase == RallyPhase.MatchOver, maxRealSeconds: 1500);
            Assert.That(rally.HumanPoints, Is.GreaterThanOrEqualTo(1),
                "premise: Demo did not win a human point before MatchOver (seed 9)");
            Assert.That(rally.Phase, Is.Not.EqualTo(RallyPhase.MatchOver));
            hud.ToggleDemo();
            Assert.That(rally.Autopilot, Is.False);
            yield return FinishMenuMatch();

            Assert.That(hud.PointStreak.Best, Is.GreaterThanOrEqualTo(1),
                "criterion (b2): the point streak must count the human point in memory");
            Assert.That(PlayerPrefs.HasKey(PersonalRecords.BestPointStreakKey), Is.False);
            Assert.That(Find<Label>("match-result-record").text, Does.Not.Contain("Racha de puntos"));
        }

        [UnityTest]
        public IEnumerator ACompletedMatchOutsideTheMenuDoesNotStoreAPointStreak()
        {
            rally.Seed = 9;
            Assert.That(rally.StartMatch(), Is.True);
            app.Clock.Paused = false;
            Assert.That(Drive(() => rally.Phase == RallyPhase.MatchOver, 1500), Is.True);
            Refresh();
            yield return null;
            Assert.That(PlayerPrefs.HasKey(PersonalRecords.BestPointStreakKey), Is.False);
        }

        [UnityTest]
        public IEnumerator DevClearRemovesThePointStreakAndTheRecordsScreenShowsAnEmptyValue()
        {
            for (int frame = 0; frame < 4; frame++) { Refresh(); yield return null; }

            Assert.That(PersonalRecords.AllKeys(), Does.Contain("sc.records.bestPointStreak"));
            PersonalRecords.Apply(new MatchSummary(true, AiLevel.Hard, 7, 2, 12, 200, pointStreak: 5));
            Assert.That(PlayerPrefs.HasKey(PersonalRecords.BestPointStreakKey), Is.True);
            Click("records-clear");
            Assert.That(PlayerPrefs.HasKey(PersonalRecords.BestPointStreakKey), Is.False);

            Click("menu-records");
            Refresh();
            yield return null;
            Assert.That(Find<Label>("records-point-streak-value").text, Is.EqualTo("—"));
        }

        [UnityTest]
        public IEnumerator RecordsShowAnEmptyValueBeforeARecordAndTheBestOnceStored()
        {
            Click("menu-records");
            Refresh();
            yield return null;
            Assert.That(Find<Label>("records-point-streak-value").text, Is.EqualTo("—"));

            Click("records-back");
            PlayerPrefs.SetInt(PersonalRecords.BestPointStreakKey, 4);
            Click("menu-records");
            Refresh();
            yield return null;
            Assert.That(Find<Label>("records-point-streak-value").text, Is.EqualTo("Mejor 4"));
        }

        [UnityTest]
        public IEnumerator G1_PassiveSeedNineMatchStaysBelowTheAnnouncementMinimum()
        {
            const int announcementMinimum = 2;
            int current = 0, best = 0, observed = 0;
            void CountPoint(PointResult point)
            {
                observed++;
                if (point.Winner == PlayerId.Human) best = Math.Max(best, ++current);
                else if (point.Winner == PlayerId.Rival) current = 0;
            }

            rally.PointEnded += CountPoint;
            try
            {
                yield return StartMenuMatch();
                yield return FinishMenuMatch();
            }
            finally
            {
                rally.PointEnded -= CountPoint;
            }

            Assert.That(observed, Is.GreaterThan(0), "G1 must observe completed points");
            Assert.That(best, Is.LessThan(announcementMinimum), "G1: best human streak in the passive menu match with seed 9");
        }
    }
}

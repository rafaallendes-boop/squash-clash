using System.Collections;
using NUnit.Framework;
using SquashClash.Core.Rally;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Rally;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace SquashClash.Runtime.Tests
{
    public sealed class ZWorldTourTests : ZFirstRunFixture
    {
        private static WorldTourProgress Saved => WorldTourStore.Load(WorldTourCatalog.Default);

        [SetUp] public void Backup() => ZCareerPrefs.SaveAndClear();
        [OneTimeTearDown] public void Restore() => ZCareerPrefs.Restore();

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            try { yield return Shutdown(); }
            finally { ZCareerPrefs.Restore(); }
        }

        private IEnumerator Open(int won = 0)
        {
            ZCareerPrefs.Seed(won);
            yield return Boot(true);
            app.DevTools = false;
            rally.SetNewServe(false);
            Click("menu-career");
            Refresh();
            yield return null;
            yield return null;
        }

        private IEnumerator Finish(bool won)
        {
            while (!rally.Match.Finished) rally.Match.PointWon(won ? PlayerId.Human : PlayerId.Rival);
            Assert.That(Drive(() => rally.Phase == RallyPhase.MatchOver, 600), Is.True);
            for (int i = 0; i < 20; i++) { hud.Tick(.1f); Refresh(); }
            yield return null;
        }

        [UnityTest]
        public IEnumerator ReopeningTheRouteReusesItsRowsAndLeavesTheSaveUntouched()
        {
            ZCareerPrefs.Seed(16);
            yield return Boot(true);
            app.DevTools = false;
            int count = WorldTourCatalog.Default.Stages.Count;
            var timer = new System.Diagnostics.Stopwatch();
            var elapsed = new double[11];
            var allocations = new long[11];
            VisualElement original = null;
            string first = null;
            for (int i = 0; i < elapsed.Length; i++)
            {
                long before = System.GC.GetAllocatedBytesForCurrentThread();
                timer.Restart();
                flow.OpenCareer();
                timer.Stop();
                allocations[i] = System.GC.GetAllocatedBytesForCurrentThread() - before;
                elapsed[i] = timer.Elapsed.TotalMilliseconds;
                yield return null;
                Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Career));
                var list = Find("world-route");
                string snapshot = PlayerPrefs.GetString(WorldTourStore.Key);
                if (i == 0) { original = list; first = snapshot; }
                Assert.That(list, Is.SameAs(original));
                Assert.That(list.Query<Button>(className: "wt-stage").ToList().Count, Is.EqualTo(count));
                Assert.That(snapshot, Is.Not.Empty.And.EqualTo(first));
                flow.CloseCareer();
                yield return null;
            }
            System.Array.Sort(elapsed, 1, 10);
            System.Array.Sort(allocations, 1, 10);
            TestContext.WriteLine($"WT_OPEN editor synchronous call, first {elapsed[0]:F3} ms {allocations[0]} B, " +
                $"10 reopens median {(elapsed[5] + elapsed[6]) / 2:F3} ms {(allocations[5] + allocations[6]) / 2} B, max {elapsed[10]:F3} ms");
        }

        [UnityTest]
        public IEnumerator FirstWinAndLossOnReplayKeepCupsAndShowTheirOrigin()
        {
            yield return Open();
            Assert.That(Find<Button>("menu-career").text, Is.EqualTo("World Tour"));
            Assert.That(Find<Label>("career-progress").text, Does.StartWith("0/"));
            Assert.That(Find<Label>("world-goals-1").text, Does.Contain("Perfecto"));
            Click("career-stage-1");
            Refresh();
            yield return null;
            hud.Strokes.OnStroke(true, true, false, false);
            yield return Finish(true);
            Assert.That(Find<Label>("rally-score-human").text, Is.EqualTo(rally.Match.Human.ToString()));
            Assert.That(Find<Label>("rally-score-rival").text, Is.EqualTo(rally.Match.Rival.ToString()));
            Assert.That(Saved.Cups(0) & 3, Is.EqualTo(3));
            Assert.That(Saved.IsOpen(1), Is.True);
            Assert.That(Find<Label>("world-result-cups").text, Does.Contain("+2"));
            Assert.That(Find<Label>("world-result-goals").text, Does.Contain("seguidos"));
            string after = PlayerPrefs.GetString(WorldTourStore.Key);
            Click("match-result-rematch");
            Refresh();
            yield return null;
            yield return Finish(false);
            Assert.That(PlayerPrefs.GetString(WorldTourStore.Key), Is.EqualTo(after));
            Assert.That(Find<Label>("world-result-cups").text, Does.Contain("2/3").And.Not.Contain("+2"));
            Click("match-result-menu");
            Refresh();
            Click("menu-career");
            Refresh();
            yield return null;
            Assert.That(Find<Label>("career-progress").text, Does.StartWith("2/"));
            Assert.That(Find<Label>("world-goals-1").text, Does.StartWith("Vuelve a ganar"));
            Assert.That(Find<Button>("career-stage-2").enabledSelf, Is.True);
        }

        [UnityTest]
        public IEnumerator ChampionWithInsufficientCupsCanReplayAnEarlierMatchToTravel()
        {
            yield return Open(3);
            Assert.That(Find<Label>("career-title").text, Is.EqualTo("World Tour"));
            Click("career-stage-4");
            ZCareerPrefs.SkipPoster(root);
            Refresh();
            yield return null;
            for (int i = 0; i < 5; i++) rally.Match.PointWon(PlayerId.Rival);
            yield return Finish(true);
            Assert.That(Saved.TotalCups, Is.EqualTo(4));
            Assert.That(Saved.TourOpen(1), Is.False);
            Assert.That(root.Q("match-result-next-stage"), Is.Null);
            Assert.That(Find<Label>("match-result-career").text, Does.Contain("Andes"));
            Click("match-result-menu");
            Refresh();
            Click("menu-career");
            Refresh();
            flow.PlayStage(4);
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Career));
            Click("career-stage-1");
            Refresh();
            yield return null;
            hud.Strokes.OnStroke(true, true, false, false);
            yield return Finish(true);
            Assert.That(Saved.TourOpen(1), Is.True);
            Assert.That(Saved.Cups(0), Is.EqualTo(3));
            Assert.That(Find<Label>("match-result-career").text, Does.Contain("Andes"));
            Click("match-result-next-stage");
            Assert.That(flow.CareerStagePlaying, Is.EqualTo(4));
        }

        [UnityTest]
        public IEnumerator ReturningChampionCanPlayBeyondLosAngelesAndShare()
        {
            yield return Open(16);
            Assert.That(Find<Button>("career-stage-17").enabledSelf, Is.True);
            Assert.That(Saved.TotalCups, Is.EqualTo(16));
            Click("career-stage-17");
            Refresh();
            yield return null;
            Assert.That(flow.CareerStagePlaying, Is.EqualTo(16));
            Assert.That(rally.Stage.Rival, Is.EqualTo(WorldTourCatalog.Default.Stages[16].Match.Rival));
            yield return Finish(true);
            Assert.That(Saved.Cups(16) & 1, Is.EqualTo(1));
            Assert.That(CareerProgress.Load().Won, Is.EqualTo(16));
            Click("match-result-share");
            Refresh();
            yield return null;
            Assert.That(Shown(Find("match-result-share-notice")), Is.True);
            Click("match-result-next-stage");
            Assert.That(rally.Match.Target, Is.EqualTo(11));
        }

        [UnityTest]
        public IEnumerator UnreadableSaveIsKeptAndExplained()
        {
            yield return Open();
            flow.CloseCareer();
            PlayerPrefs.SetString(WorldTourStore.Key, "{\"version\":9999}");
            flow.OpenCareer();
            Refresh();
            yield return null;
            Assert.That(Find<Label>("career-lead").text, Does.Contain("progreso"));
            Assert.That(Find<Button>("career-stage-1").enabledSelf, Is.False);
            Assert.That(PlayerPrefs.GetString(WorldTourStore.Key), Is.EqualTo("{\"version\":9999}"));
        }

        [UnityTest]
        public IEnumerator FrontierShowsWhichRowPlaysAndWhichIsLocked()
        {
            yield return Open();
            Assert.That(Find<Label>("career-stage-5-number").text, Is.EqualTo("05"));
            Assert.That(Find<Label>("world-action-1").text, Is.EqualTo("JUGAR"));
            Assert.That(Shown(Find("world-lock-1")), Is.False);
            Assert.That(Shown(Find("world-lock-2")), Is.True);
            Assert.That(Find<Label>("career-lead").text, Does.Contain("Los Andes").And.Contain("Santi Tongoy").And.Contain("0/8"));
            Assert.That(Find<Label>("career-chapter-2-status").text, Does.Contain("8 COPAS"));
            Assert.That(Find<Label>("career-chapter-3-status").text, Does.Contain("17 COPAS"));
            Assert.That(Find<Label>("career-chapter-4-status").text, Does.Contain("26 COPAS"));
            Assert.That(Find<Label>("career-chapter-5-status").text, Does.Contain("35 COPAS"));
        }

        [UnityTest]
        public IEnumerator HistoricalCupsRemainPartOfEarnableTotalWhenASideEventRetires()
        {
            yield return Open(16);
            flow.CloseCareer();
            var progress = Saved;
            Assert.That(progress.Record(16, new WorldFacts(true, conceded: 20)), Is.EqualTo(1));
            Assert.That(WorldTourStore.Save(progress), Is.True);
            string previous = WorldTourCatalog.Default.Stages[16].Id;
            string updated = PlayerPrefs.GetString(WorldTourStore.Key).Replace(previous, "retired-event");
            Assert.That(updated, Does.Contain("retired-event"));
            PlayerPrefs.SetString(WorldTourStore.Key, updated);
            flow.OpenCareer();
            Refresh();
            yield return null;
            Assert.That(Saved.TotalCups, Is.EqualTo(17));
            Assert.That(Saved.Cups(16), Is.Zero);
            Assert.That(Find<Label>("career-progress").text, Is.EqualTo("17/" + (WorldTourCatalog.Default.Stages.Count * 3 + 1)));
        }

        [UnityTest]
        public IEnumerator EgyptFinalCountsConcededPointsAcrossAllGamesAndAwardsOnlyMissingCups()
        {
            yield return Open(16);
            flow.CloseCareer();
            var progress = Saved;
            for (int i = 16; i < 19; i++)
                Assert.That(progress.Record(i, new WorldFacts(true, conceded: 20)), Is.EqualTo(1));
            Assert.That(WorldTourStore.Save(progress), Is.True);
            flow.OpenCareer();
            Click("career-stage-20");
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.CareerPoster));
            Assert.That(Find<Label>("career-boss-name").text, Is.EqualTo("Rami Nassar"));
            ZCareerPrefs.SkipPoster(root);
            Refresh();
            yield return null;
            Assert.That(rally.Match.BestOfThree, Is.True);
            Assert.That(rally.PersonaId, Is.EqualTo(RivalPersonaId.Reader));
            for (int i = 0; i < 7; i++) rally.Match.PointWon(PlayerId.Rival);
            for (int i = 0; i < 4; i++) rally.Match.PointWon(PlayerId.Rival);
            yield return Finish(true);
            Assert.That(Saved.Cups(19), Is.EqualTo(1), "the 7–0 closing game must not hide 11 conceded points");
            Assert.That(Find<Label>("career-kicker").text, Is.EqualTo("Copa del Nilo"));
            ZCareerPrefs.SkipPoster(root);
            Refresh();
            yield return null;
            Assert.That(Find<Label>("world-result-goals").text, Does.Contain("(11)"));
            Click("match-result-rematch");
            Refresh();
            yield return null;
            for (int i = 0; i < 14; i++) hud.Strokes.OnStroke(true, true, false, false);
            yield return Finish(true);
            Assert.That(Saved.Cups(19), Is.EqualTo(7));
            Assert.That(Saved.TotalCups, Is.EqualTo(22));
            Assert.That(Find<Label>("world-result-cups").text, Does.Contain("+2").And.Contain("3/3"));
            Assert.That(Find<Label>("world-result-goals").text, Is.EqualTo("Dominio total"));
            Assert.That(flow.CareerNextStageReady, Is.False);
        }

        [UnityTest]
        public IEnumerator ReplayNeverGrantsAnObjectiveWithoutAWinAndCanFinishTheFirstDestination()
        {
            yield return Open();
            for (int index = 0; index < 4; index++)
            {
                if (index == 0) Click("career-stage-1");
                else Click("match-result-next-stage");
                if (flow.Screen == FirstRunScreen.CareerPoster) ZCareerPrefs.SkipPoster(root);
                Refresh();
                yield return null;
                Assert.That(flow.CareerStagePlaying, Is.EqualTo(index));
                for (int i = 0; i < 4; i++) hud.Strokes.OnStroke(true, true, false, false);
                for (int i = 0; i < 5; i++) hud.PointStreak.OnPoint(PlayerId.Human);
                yield return Finish(true);
                Assert.That(Saved.Cups(index) & 1, Is.EqualTo(1));
                Assert.That(Saved.TourOpen(1), Is.EqualTo(index == 3));
            }
            Assert.That(Saved.TotalCups, Is.GreaterThanOrEqualTo(8));
            Assert.That(Find<Label>("match-result-career").text, Does.Contain("Los Andes"));
            Click("match-result-next-stage");
            Refresh();
            yield return null;
            Assert.That(flow.CareerStagePlaying, Is.EqualTo(4));
            for (int i = 0; i < 5; i++) hud.Strokes.OnStroke(true, true, true, false);
            yield return Finish(false);
            Assert.That(Saved.Cups(4), Is.Zero);
            Assert.That(Saved.TourOpen(1), Is.True);
        }
    }
}

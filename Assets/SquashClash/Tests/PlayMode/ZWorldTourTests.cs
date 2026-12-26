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
    }
}

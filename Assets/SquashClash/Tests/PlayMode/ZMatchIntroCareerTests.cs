using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Localization;
using SquashClash.Core.Rally;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Rally;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace SquashClash.Runtime.Tests
{
    // The match intro on World Tour (spec 2026-12-21-match-intro-vs-psa, §3, §6 and criterion 1), with P1 as decided by the PO
    // on 21 Dec: a sub-boss shows only the «VS», with its line; a boss shows its poster for 1.8 s and then the «VS»; one tap skips it all.
    public sealed class ZMatchIntroCareerTests : ZDeviceFixture
    {
        private const float Frame = 1f / 60f, Side = 16;
        private static readonly int[] MiniBosses = { 3, 7, 11, 15, 19 }, Bosses = { 4, 8, 12, 16, 20 };
        private static readonly int[] Plain = { 1, 2, 5, 6, 9, 10, 13, 14, 17, 18 };
        [System.Serializable] private sealed class Line { public string kind, payload; }
        [System.Serializable] private sealed class Payload { public string action, screen; }
        private bool wasOn, booted, languagePending;
        private Language previousLanguage, testLanguage;

        private void SelectLanguage(Scene scene, LoadSceneMode mode) { if (scene.name == "Main") Loc.Current = testLanguage; }

        [UnitySetUp]
        public IEnumerator Keep()
        {
            wasOn = MatchIntroView.On;
            booted = false;
            ZCareerPrefs.SaveAndClear();
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            MatchIntroView.On = wasOn;
            if (languagePending)
            {
                SceneManager.sceneLoaded -= SelectLanguage;
                Loc.Current = previousLanguage; languagePending = false;
            }
            if (booted) yield return Shutdown();
            ZCareerPrefs.Restore();
        }
        [OneTimeTearDown] public void Net() => ZCareerPrefs.Restore();

        // ---- harness ----
        private IEnumerator Begin(bool intro = true, PhoneScreen? screen = null, Language? language = null)
        {
            if (language.HasValue)
            {
                previousLanguage = Loc.Current; testLanguage = language.Value; languagePending = true;
                SceneManager.sceneLoaded += SelectLanguage;
            }
            booted = true;
            yield return Boot(screen ?? Phones[2], true);
            MatchIntroView.On = intro;
            app.DevTools = false;
            PlayerPrefs.SetInt(FirstRunFlow.TutorialSeenKey, 1);
            ZCareerPrefs.Seed(16);
            var progress = WorldTourStore.Load(WorldTourCatalog.Default);
            for (int i = 16; i < 19; i++)
                Assert.That(progress.Record(i, new WorldFacts(true)), Is.Positive);
            Assert.That(WorldTourStore.Save(progress), Is.True);
            Refresh();
            yield return null;
        }

        private IEnumerator Stage(int number)
        {
            flow.OpenMenu(); Refresh(); yield return null;
            Click("menu-career"); Refresh(); yield return null;
            Click("career-stage-" + number); Refresh(); yield return null;
        }

        private VisualElement Layer => root.Q("match-intro");
        private bool LayerUp => Layer != null && Layer.style.display.value != DisplayStyle.None;
        private void Tap(string name)
        {
            var target = Find(name);
            using (var tap = ClickEvent.GetPooled()) { tap.target = target; target.SendEvent(tap); }
            Refresh();
        }
        private void TickPoster(float seconds)
        {
            for (int i = 0; i < Mathf.RoundToInt(seconds / Frame); i++) flow.TickCareerPoster(Frame);
            Refresh();
        }
        private void TickIntro(float seconds)
        {
            for (int i = 0; i < Mathf.RoundToInt(seconds / Frame); i++) flow.TickMatchIntro(Frame);
            Refresh();
        }
        private string Text(string name) => Find<Label>(name).text;
        private IEnumerable<string> IntroLines() => File.ReadAllLines(app.Metrics.CurrentFilePath)
            .Select(JsonUtility.FromJson<Line>).Where(l => l.kind == "menu").Select(l => JsonUtility.FromJson<Payload>(l.payload))
            .Where(p => p.screen == "intro").Select(p => p.action);

        private void AssertOnCourt(int number)
        {
            var stage = WorldTourCatalog.Default.Stages[number - 1].Match;
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.None), "stage " + number + ": on court");
            Assert.That(flow.CareerStagePlaying, Is.EqualTo(number - 1));
            Assert.That(rally.Match, Is.Not.Null);
            Assert.That(rally.Style, Is.EqualTo(stage.Style));
            Assert.That(rally.Level, Is.EqualTo(stage.Level));
            Assert.That(rally.Match.BestOfThree, Is.EqualTo(stage.BestOfThree));
            Assert.That(rally.Match.Target, Is.EqualTo(stage.Format == MatchFormat.Eleven ? 11 : 7));
        }

        // What the «VS» says about a stage (§3.2 and §3.4).
        private void AssertCard(int number)
        {
            var stage = WorldTourCatalog.Default.Stages[number - 1].Match;
            var words = stage.Rival.Split(new[] { ' ' }, 2);
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.MatchIntro), "stage " + number + ": the «VS»");
            Assert.That(LayerUp, Is.True);
            Assert.That(app.Clock.Paused, Is.True);
            Assert.That(rally.Active && rally.Phase != RallyPhase.MatchOver, Is.False, "no new match yet");
            Assert.That(Text("match-intro-place"), Is.EqualTo(stage.Event));
            Assert.That(Text("match-intro-format"), Is.EqualTo(Loc.Get(stage.BestOfThree ? "matchSetup.bestOfThree" :
                stage.Format == MatchFormat.Eleven ? "matchSetup.eleven" : "matchSetup.seven")));
            Assert.That(Text("match-intro-rival-first"), Is.EqualTo(words[0]));
            Assert.That(Text("match-intro-rival-name"), Is.EqualTo(words[1]));
            Assert.That(Text("match-intro-rival-detail"),
                Is.EqualTo(RivalStyle.DisplayName(stage.Style) + ", " + CareerLadder.LevelName(stage.Level)));
            var quote = Find<Label>("match-intro-quote");
            if (stage.IsMiniBoss)
            {
                Assert.That(quote.text, Is.EqualTo(stage.Quote));
                Assert.That(quote.style.display.value, Is.Not.EqualTo(DisplayStyle.None));
            }
            else Assert.That(quote.style.display.value, Is.EqualTo(DisplayStyle.None), "a boss said it on its poster");
            var destination = WorldTourCatalog.Default.Tours[WorldTourCatalog.Default.Stages[number - 1].TourIndex];
            Assert.That(ColorUtility.TryParseHtmlString(destination.Accent, out var accent), Is.True);
            foreach (var line in new[] { "match-intro-service-home", "match-intro-service-away", "match-intro-middle-home", "match-intro-middle-away" })
                Assert.That(Find(line).resolvedStyle.backgroundColor, Is.EqualTo(accent), line + ": the chapter's accent");
        }

        // ---- criterion 1 ----
        [UnityTest]
        public IEnumerator ASubBoss_ShowsOnlyTheVs_WithItsLine()
        {
            yield return Begin();
            foreach (int number in MiniBosses)
            {
                yield return Stage(number);
                Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.MatchIntro), "stage " + number + ": no poster");
                yield return null;
                AssertCard(number);
                int shown = IntroLines().Count(a => a == "shown"), timeouts = IntroLines().Count(a => a == "timeout");
                TickIntro(1.95f);
                Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.MatchIntro), "still presenting at 1.95 s");
                TickIntro(.1f);
                AssertOnCourt(number);
                TickIntro(.3f);
                Assert.That(LayerUp, Is.False, "stage " + number + ": gone by 2.35 s");
                Assert.That(IntroLines().Count(a => a == "shown"), Is.EqualTo(shown));
                Assert.That(IntroLines().Count(a => a == "timeout"), Is.EqualTo(timeouts + 1));
            }
            Assert.That(IntroLines().Count(a => a == "shown"), Is.EqualTo(MiniBosses.Length));
        }

        [UnityTest]
        public IEnumerator ABoss_ShowsItsPosterFor1Point8_ThenTheVs()
        {
            yield return Begin();
            foreach (int number in Bosses)
            {
                yield return Stage(number);
                Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.CareerPoster), "stage " + number);
                Assert.That(Text("career-boss-name"), Is.EqualTo(WorldTourCatalog.Default.Stages[number - 1].Match.Rival));
                TickPoster(1.75f);
                Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.CareerPoster), "the poster at 1.75 s");
                TickPoster(.1f);
                Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.MatchIntro), "the «VS» after 1.8 s");
                yield return null;
                AssertCard(number);
                TickIntro(1.95f);
                Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.MatchIntro));
                TickIntro(.1f);
                AssertOnCourt(number);
            }
        }

        [UnityTest]
        public IEnumerator TheOtherStages_HaveNoVs()
        {
            yield return Begin();
            foreach (int number in Plain)
            {
                yield return Stage(number);
                AssertOnCourt(number);
                Assert.That(LayerUp, Is.False, "stage " + number);
            }
            Assert.That(IntroLines(), Is.Empty);
        }

        // ---- one tap skips it all (P1) ----
        [UnityTest]
        public IEnumerator ATapOnTheBossPoster_GoesStraightToTheCourt()
        {
            yield return Begin();
            yield return Stage(4);
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.CareerPoster));
            Tap("career-presentation");
            AssertOnCourt(4);
            Assert.That(LayerUp, Is.False, "no «VS» after a tap");
            Assert.That(IntroLines(), Is.Empty);
        }

        [UnityTest]
        public IEnumerator ATapOnTheVs_LaunchesAtOnce()
        {
            yield return Begin();
            yield return Stage(3);
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.MatchIntro));
            yield return null;
            TickIntro(.5f);
            Tap("match-intro");
            AssertOnCourt(3);
            TickIntro(.2f);
            Assert.That(LayerUp, Is.False);
            Assert.That(IntroLines(), Is.EqualTo(new[] { "shown", "tapped" }));
        }

        // ---- «Siguiente etapa» follows the stage it goes to; a rematch has no «VS» ----
        private void Win()
        {
            for (int i = 0; i < rally.Match.Target && !rally.Match.Finished; i++) rally.Match.PointWon(PlayerId.Human);
            Assert.That(Drive(() => rally.Phase == RallyPhase.MatchOver, 600), Is.True, "the match ends");
        }
        private IEnumerator Card()
        {
            for (int i = 0; i < 30; i++) { hud.Tick(.1f); Refresh(); if (i % 10 == 0) yield return null; }
        }

        [UnityTest]
        public IEnumerator NextStage_PresentsAsItsStageDoes_AndARematchDoesNot()
        {
            yield return Begin();
            yield return Stage(2);
            AssertOnCourt(2);
            Win(); yield return Card();
            Click("match-result-next-stage"); Refresh(); yield return null;
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.MatchIntro), "stage 3: the «VS»");
            yield return null;
            AssertCard(3);
            TickIntro(2.1f);
            AssertOnCourt(3);
            Win(); yield return Card();
            Click("match-result-next-stage"); Refresh(); yield return null;
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.CareerPoster), "stage 4: the poster");
            TickPoster(1.9f);
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.MatchIntro), "and then the «VS»");
            yield return null;
            TickIntro(2.1f);
            AssertOnCourt(4);
            TickIntro(.3f);
            Win(); yield return Card();
            int shown = IntroLines().Count(a => a == "shown");
            Click("match-result-rematch"); Refresh(); yield return null;
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.None), "rematch: straight to the court");
            Assert.That(LayerUp, Is.False);
            Assert.That(IntroLines().Count(a => a == "shown"), Is.EqualTo(shown));
        }

        // ---- §5 rule 4: what was open when the screen appeared may not be any more ----
        [UnityTest]
        public IEnumerator AStageThatClosedMeanwhile_GoesBackToTheMenu()
        {
            yield return Begin();
            yield return Stage(7);
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.MatchIntro));
            yield return null;
            ZCareerPrefs.Seed(0);
            CareerProgress.Save(new CareerLadder());
            TickIntro(2.1f);
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Menu));
            Assert.That(rally.Active && rally.Match != null, Is.False, "nothing started");
            Assert.That(IntroLines(), Is.EqualTo(new[] { "shown", "cancelled" }));
        }

        // With the switch off the posters are today's: 2 s for a sub-boss, 4 s for a boss.
        [UnityTest]
        public IEnumerator WithTheIntroOff_ThePostersKeepTheirTimes()
        {
            yield return Begin(false);
            foreach (var (number, seconds) in new[] { (3, 2f), (4, 4f) })
            {
                yield return Stage(number);
                TickPoster(seconds - .05f);
                Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.CareerPoster), "stage " + number);
                TickPoster(.1f);
                AssertOnCourt(number);
            }
        }

        // ---- criterion 10 on all featured stages ----
        [UnityTest]
        public IEnumerator EveryCareerVsFits([Values(0, 1, 2, 3, 4, 5)] int device, [Values(Language.Spanish, Language.English)] Language language)
        {
            yield return Begin(true, Phones[device], language);
            foreach (int number in MiniBosses.Concat(Bosses))
            {
                var stage = WorldTourCatalog.Default.Stages[number - 1].Match;
                yield return Stage(number);
                if (flow.Screen == FirstRunScreen.CareerPoster) TickPoster(1.9f);
                string context = Phones[device] + " " + language + " stage " + number;
                Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.MatchIntro), context);
                yield return null; Refresh();
                TickIntro(1.5f);
                yield return null; yield return null;

                var safe = Safe;
                AssertFits("match-intro", context);
                Assert.That(app.GetComponent<SafeAreaLayout>().Dropped, Is.Zero, context);
                var labels = Find("match-intro").Query<Label>().ToList().Where(l => Shown(l) && !string.IsNullOrEmpty(l.text)).ToList();
                for (int i = 0; i < labels.Count; i++)
                {
                    var a = labels[i].worldBound;
                    // The quote wraps: its height, not its width, is what must hold it.
                    bool wraps = labels[i].name == "match-intro-quote";
                    var need = labels[i].MeasureTextSize(labels[i].text, wraps ? labels[i].contentRect.width : 0,
                        wraps ? VisualElement.MeasureMode.Exactly : VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined);
                    if (wraps) Assert.That(need.y, Is.LessThanOrEqualTo(labels[i].contentRect.height + 1.5f), context + " cut: " + labels[i].text);
                    else Assert.That(need.x, Is.LessThanOrEqualTo(labels[i].contentRect.width + 1.5f), context + " cut: " + labels[i].text);
                    Assert.That(a.xMin, Is.GreaterThanOrEqualTo(safe.xMin + Side - .5f), context + " side margin: " + labels[i].text);
                    Assert.That(a.xMax, Is.LessThanOrEqualTo(safe.xMax - Side + .5f), context + " side margin: " + labels[i].text);
                    for (int j = i + 1; j < labels.Count; j++)
                    {
                        var b = labels[j].worldBound;
                        bool apart = a.xMax <= b.xMin + .5f || b.xMax <= a.xMin + .5f || a.yMax <= b.yMin + .5f || b.yMax <= a.yMin + .5f;
                        Assert.That(apart, Is.True, context + ": «" + labels[i].text + "» overlaps «" + labels[j].text + "»");
                    }
                }
                Rect you = Find("match-intro-player-name").worldBound, surname = Find("match-intro-rival-name").worldBound;
                Assert.That(you.yMax, Is.EqualTo(surname.yMax).Within(.6f), context + ": «TÚ» on the surname's line");
                Assert.That(Find("match-intro-scene").worldBound.height, Is.GreaterThanOrEqualTo(stage.IsMiniBoss ? 299.5f : 359.5f), context);
                Assert.That(Find("match-intro-skip").worldBound.yMax, Is.LessThanOrEqualTo(safe.yMax - 22.5f), context);
                Assert.That(flow.IntroStudio, Is.Not.Null, context + ": the figures are there");
            }
        }
    }
}

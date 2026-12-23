using System.Collections;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Localization;
using SquashClash.Core.Players;
using SquashClash.Core.Rally;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Players;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace SquashClash.Runtime.Tests
{
    // Match intro layout (spec 2026-12-21-match-intro-vs-psa, §3 and criteria 10 and 12) on the six phones in both languages.
    public sealed class ZMatchIntroLayoutTests : ZDeviceFixture
    {
        private const float Frame = 1f / 60f, Side = 16, Gutter = 10, LineHalf = 2;
        private bool wasOn, languagePending;
        private Language previousLanguage, testLanguage;

        private void SelectLanguage(Scene scene, LoadSceneMode mode) { if (scene.name == "Main") Loc.Current = testLanguage; }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            MatchIntroView.On = wasOn;
            if (languagePending)
            {
                SceneManager.sceneLoaded -= SelectLanguage;
                Loc.Current = previousLanguage; languagePending = false;
            }
            yield return Shutdown();
            ZCareerPrefs.Restore();
        }

        private IEnumerator Present(PhoneScreen screen, Language language, string profile, int counter)
        {
            wasOn = MatchIntroView.On;
            ZCareerPrefs.SaveAndClear();
            previousLanguage = Loc.Current; testLanguage = language; languagePending = true;
            SceneManager.sceneLoaded += SelectLanguage;
            yield return Boot(screen, true);
            MatchIntroView.On = true;
            app.DevTools = false;
            PlayerPrefs.SetInt(FirstRunFlow.TutorialSeenKey, 1);
            PlayerPrefs.SetInt(FirstRunFlow.RivalMatchesKey, counter);
            PlayerPrefs.SetString(PlayerSelection.PublicPreferenceKey, profile);
            Click("menu-play"); Refresh();
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.MatchIntro));
            yield return null;
            Refresh();
        }

        private IEnumerator Advance(float seconds)
        {
            for (int i = 0; i < Mathf.RoundToInt(seconds / Frame); i++) flow.TickMatchIntro(Frame);
            Refresh();
            yield return null;
            yield return null;
        }

        private Rect Box(string name) => Find(name).worldBound;

        [UnityTest]
        public IEnumerator EveryTextFitsAndNothingOverlaps([Values(0, 1, 2, 3, 4, 5)] int device, [Values(Language.Spanish, Language.English)] Language language)
        {
            yield return Present(Phones[device], language, PlayerCatalog.TacticianId, 2);
            yield return Advance(1.5f);
            string context = Phones[device] + " " + language;
            var all = root.worldBound; var safe = Safe;
            AssertFits("match-intro", context);
            Assert.That(app.GetComponent<SafeAreaLayout>().Dropped, Is.Zero, context);

            var labels = Find("match-intro").Query<Label>().ToList().Where(l => Shown(l) && !string.IsNullOrEmpty(l.text)).ToList();
            Assert.That(labels.Count, Is.GreaterThanOrEqualTo(11), context + ": band, names, styles, three bars, vs and skip");
            for (int i = 0; i < labels.Count; i++)
            {
                var a = labels[i].worldBound;
                var need = labels[i].MeasureTextSize(labels[i].text, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined);
                Assert.That(need.x, Is.LessThanOrEqualTo(labels[i].contentRect.width + 1.5f), context + " cut: " + labels[i].text);
                Assert.That(a.xMin, Is.GreaterThanOrEqualTo(safe.xMin + Side - .5f), context + " side margin: " + labels[i].text);
                Assert.That(a.xMax, Is.LessThanOrEqualTo(safe.xMax - Side + .5f), context + " side margin: " + labels[i].text);
                for (int j = i + 1; j < labels.Count; j++)
                {
                    var b = labels[j].worldBound;
                    bool apart = a.xMax <= b.xMin + .5f || b.xMax <= a.xMin + .5f || a.yMax <= b.yMin + .5f || b.yMax <= a.yMin + .5f;
                    Assert.That(apart, Is.True, context + ": «" + labels[i].text + "» overlaps «" + labels[j].text + "»");
                }
            }

            // §3.2: the halves reach the physical edges and meet in the middle.
            Rect home = Box("match-intro-home"), away = Box("match-intro-away");
            Assert.That(home.xMin, Is.EqualTo(all.xMin).Within(.6f), context);
            Assert.That(home.yMin, Is.EqualTo(all.yMin).Within(.6f), context);
            Assert.That(home.yMax, Is.EqualTo(all.yMax).Within(.6f), context);
            Assert.That(home.xMax, Is.EqualTo(all.center.x).Within(.6f), context);
            Assert.That(away.xMin, Is.EqualTo(all.center.x).Within(.6f), context);
            Assert.That(away.xMax, Is.EqualTo(all.xMax).Within(.6f), context);

            // §3.3: the band sits 10 u under the safe edge and the scene takes what is left.
            Assert.That(Box("match-intro-band").yMin, Is.InRange(safe.yMin + 9.5f, safe.yMin + 23), context);
            Assert.That(Box("match-intro-band").height, Is.EqualTo(36).Within(.6f), context);
            var scene = Box("match-intro-scene");
            Assert.That(scene.height, Is.GreaterThanOrEqualTo(359.5f), context);
            Assert.That(scene.width, Is.EqualTo(all.width).Within(.6f), context);
            Assert.That(Box("match-intro-skip").yMax, Is.LessThanOrEqualTo(safe.yMax - 22.5f), context);

            // The «vs» chip sits in the T: on the middle line and on the service line.
            var chip = Box("match-intro-vs");
            Assert.That(chip.center.x, Is.EqualTo(all.center.x).Within(.6f), context);
            Assert.That(chip.center.y, Is.EqualTo(scene.yMax).Within(2.5f), context);
            Assert.That(Box("match-intro-player-name").xMin, Is.EqualTo(all.xMin + Side).Within(1f), context);
            Assert.That(Box("match-intro-rival-name").xMax, Is.EqualTo(all.xMax - Side).Within(1f), context);
            Assert.That(flow.IntroStudio, Is.Not.Null, context + ": the figures are there");
        }

        // Criterion 12: the catalog's ratings, 100 filling a column, growing outward from the middle line.
        [UnityTest]
        public IEnumerator TheBarsMeasureWhatTheCatalogSays([Values(0, 2)] int device,
            [Values(PlayerCatalog.ReferenceId, PlayerCatalog.RetrieverId, PlayerCatalog.FinisherId, PlayerCatalog.TacticianId)] string profile)
        {
            yield return Present(Phones[device], Language.Spanish, profile, 2);
            var style = RivalStyle.FromSeed(RallyDirectorSeed(2));
            var mine = MatchPlayerMobility.Catalog.Resolve(profile);
            var theirs = MatchPlayerMobility.Catalog.Resolve(MatchIntroCard.RivalProfileId(style));
            PlayerAttribute[] attributes = { PlayerAttribute.Endurance, PlayerAttribute.Power, PlayerAttribute.Control };
            float column = root.worldBound.width / 2 - Side - Gutter, middle = root.worldBound.center.x;

            yield return Advance(.55f);
            var early = Box("match-intro-bar-0-player");
            Assert.That(early.width, Is.LessThan(mine.Rating(attributes[0]) / 100f * column - 1), "still growing");
            Assert.That(early.xMax, Is.EqualTo(middle - LineHalf).Within(1f), "from the line");

            yield return Advance(.6f);
            for (int i = 0; i < 3; i++)
            {
                Rect left = Box("match-intro-bar-" + i + "-player"), right = Box("match-intro-bar-" + i + "-rival");
                Assert.That(left.width, Is.EqualTo(mine.Rating(attributes[i]) / 100f * column).Within(1f), profile + " " + attributes[i]);
                Assert.That(right.width, Is.EqualTo(theirs.Rating(attributes[i]) / 100f * column).Within(1f), style + " " + attributes[i]);
                Assert.That(left.xMax, Is.EqualTo(middle - LineHalf).Within(1f));
                Assert.That(right.xMin, Is.EqualTo(middle + LineHalf).Within(1f));
                Assert.That(left.height, Is.EqualTo(8).Within(.6f));
                Assert.That(Find<Label>("match-intro-bar-" + i + "-label").text,
                    Is.EqualTo(Loc.Get("trait." + attributes[i].ToString().ToLowerInvariant())));
            }
            Assert.That(Find<Label>("match-intro-player-name").text, Is.EqualTo(Loc.Get("vs.you")));
            Assert.That(Find<Label>("match-intro-rival-name").text, Is.EqualTo(Loc.Get("vs.rival")));
            Assert.That(Find<Label>("match-intro-skip").text, Is.EqualTo(Loc.Get("career.skip")));
        }

        private long RallyDirectorSeed(int counter) => Rally.RallyDirector.SeedFor(rally.Seed, counter);
    }
}

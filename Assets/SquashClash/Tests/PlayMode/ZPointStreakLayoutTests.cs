using System.Collections;
using NUnit.Framework;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Rally;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace SquashClash.Runtime.Tests
{
    public sealed class ZPointStreakLayoutTests : ZDeviceFixture
    {
        private const string FiveRecords = "¡Nuevo récord! Rally más largo: 23 golpes · Mejor racha: 2 victorias · Mayor diferencia: 7 puntos · Victoria más rápida: 4:12 · Racha de puntos: 12 seguidos";
        private const string LossRecords = "¡Nuevo récord! Rally más largo: 23 golpes · Racha de puntos: 4 seguidos";
        private const string LongestHighlight = "Golpe del partido: 99 dos paredes ganadores";
        private static readonly string[] RecordLines = { FiveRecords, LossRecords };

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            ClearRecords();
            return Shutdown();
        }

        private static void ClearRecords()
        {
            PlayerPrefs.DeleteKey(PersonalRecords.BestPointStreakKey);
            PersonalRecords.Clear();
        }

        private IEnumerator Settle()
        {
            Refresh();
            yield return null;
            yield return null;
            Refresh();
            yield return null;
        }

        private void AssertPointStreakRow(string expectedValue)
        {
            var body = Find("records-body");
            var value = Find<Label>("records-point-streak-value");
            Assert.That(Shown(value), Is.True);
            Assert.That(value.text, Is.EqualTo(expectedValue));

            int streakIndex = body.IndexOf(Find<Label>("records-streak-value"));
            int pointStreakIndex = body.IndexOf(value);
            Assert.That(streakIndex, Is.GreaterThanOrEqualTo(0));
            Assert.That(pointStreakIndex, Is.EqualTo(streakIndex + 2));
            var caption = body[pointStreakIndex - 1] as Label;
            Assert.That(caption, Is.Not.Null);
            Assert.That(caption.text, Is.EqualTo("Racha de puntos"));
        }

        [UnityTest]
        public IEnumerator PopulatedRecordsWithAPointStreakFitTheSafeArea([ValueSource(nameof(Phones))] PhoneScreen screen)
        {
            yield return Boot(screen, true);
            ClearRecords();
            PlayerPrefs.SetInt(PersonalRecords.LongestRallyKey, 23);
            PlayerPrefs.SetInt(PersonalRecords.BestStreakKey, 5);
            PlayerPrefs.SetInt(PersonalRecords.StreakKey, 2);
            PlayerPrefs.SetInt(PersonalRecords.WinsKeyPrefix + "easy", 3);
            PlayerPrefs.SetInt(PersonalRecords.WinsKeyPrefix + "medium", 2);
            PlayerPrefs.SetInt(PersonalRecords.BestMarginKey, 6);
            PlayerPrefs.SetFloat(PersonalRecords.FastestWinKey, 252f);
            PlayerPrefs.SetInt(PersonalRecords.BestPointStreakKey, 12);
            app.DevTools = false;
            yield return Settle();
            Click("menu-records");
            yield return Settle();

            AssertPointStreakRow("Mejor 12");
            AssertFits("records-layer", phone + " populated records");
        }

        [UnityTest]
        public IEnumerator EmptyRecordsWithAPointStreakFitTheSafeArea([ValueSource(nameof(Phones))] PhoneScreen screen)
        {
            yield return Boot(screen, true);
            ClearRecords();
            app.DevTools = false;
            yield return Settle();
            Click("menu-records");
            yield return Settle();

            AssertPointStreakRow("—");
            foreach (string name in new[] { "records-rally", "records-streak", "records-wins", "records-margin", "records-fastest" })
                Assert.That(Find<Label>(name + "-value").text, Is.EqualTo("—"), name);
            AssertFits("records-layer", phone + " empty records");
        }

        private IEnumerator OpenDemoResult(PhoneScreen screen)
        {
            yield return Boot(screen, true);
            rally.SetNewServe(false);
            PlayerPrefs.SetInt("sc.firstRun.tutorialSeen", 1);
            rally.Autopilot = true;
            rally.AutopilotTimingSigmaMs = 30;
            rally.Seed = 9;
            Click("menu-play");
            yield return Settle();
            Assert.That(rally.Match, Is.Not.Null);
            Assert.That(Drive(() => rally.Phase == RallyPhase.MatchOver, 1500), Is.True, "the demo match must finish");
            hud.Tick(RallyHud.ResultInSeconds);
            yield return Settle();
        }

        [UnityTest]
        public IEnumerator RecordLineAloneFitsTheSafeArea([ValueSource(nameof(Phones))] PhoneScreen screen)
        {
            yield return OpenDemoResult(screen);
            Find<Label>("match-result-highlight").style.display = DisplayStyle.None;
            var record = Find<Label>("match-result-record");
            record.style.display = DisplayStyle.Flex;
            foreach (string text in RecordLines)
            {
                record.text = text;
                yield return Settle();
                Assert.That(Shown(record), Is.True);
                AssertFits("match-result", $"{phone} record line only ({text.Length} chars)");
            }
        }

        [UnityTest]
        public IEnumerator RecordLineFitsAlongsideTheLongestHighlight([ValueSource(nameof(Phones))] PhoneScreen screen)
        {
            yield return OpenDemoResult(screen);
            var card = Find("match-result-card");
            var highlight = Find<Label>("match-result-highlight");
            var record = Find<Label>("match-result-record");
            highlight.style.display = DisplayStyle.Flex;
            highlight.text = "Golpe del partido: 3 voleas";
            yield return Settle();
            float oneLine = highlight.worldBound.height;
            Assert.That(oneLine, Is.GreaterThan(0));

            highlight.text = LongestHighlight;
            record.style.display = DisplayStyle.Flex;
            foreach (string text in RecordLines)
            {
                record.text = text;
                yield return Settle();
                var bounds = highlight.worldBound;
                var cardBounds = card.worldBound;
                Assert.That(Shown(record), Is.True);
                Assert.That(Shown(highlight), Is.True);
                Assert.That(bounds.xMin, Is.GreaterThanOrEqualTo(cardBounds.xMin - .5f));
                Assert.That(bounds.xMax, Is.LessThanOrEqualTo(cardBounds.xMax + .5f));
                Assert.That(bounds.yMin, Is.GreaterThanOrEqualTo(cardBounds.yMin - .5f));
                Assert.That(bounds.yMax, Is.LessThanOrEqualTo(cardBounds.yMax + .5f), "highlight inside the result card");
                Assert.That(bounds.height, Is.LessThanOrEqualTo(2 * oneLine + 2), "highlight wraps to at most two lines");
                AssertFits("match-result", $"{phone} highlight with record line ({text.Length} chars)");
            }
        }
    }
}

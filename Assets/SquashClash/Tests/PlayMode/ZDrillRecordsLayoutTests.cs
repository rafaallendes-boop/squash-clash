using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Shot;
using SquashClash.Runtime.Menu;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace SquashClash.Runtime.Tests
{
    // «Entrena tu golpe» PR 4, criterion (e): the record row on «Tus récords» and the record line on the end card fit and
    // read on the four phones, dev and prod, with and without drill records.
    public sealed class ZDrillRecordsLayoutTests : ZDeviceFixture
    {
        private static readonly bool[] Profiles = { false, true };
        private static readonly string[] DrillIds = { "drive", "volley" };

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            Reset();
            yield return Shutdown();
            Reset();
        }

        private static void Reset()
        {
            PersonalRecords.Enabled = true;
            foreach (var drill in ShotDrills.All)
                PlayerPrefs.DeleteKey(PersonalRecords.DrillKey(drill.Id));
            PlayerPrefs.Save();
        }

        [UnityTest]
        public IEnumerator RecordsScreen_FitsWithAndWithoutDrillRecords([ValueSource(nameof(Phones))] PhoneScreen screen)
        {
            Reset();
            yield return Boot(screen, true);
            foreach (bool dev in Profiles)
            foreach (bool withRecords in Profiles)
            {
                app.DevTools = dev;
                Reset();
                if (withRecords)
                {
                    // The widest text: every ball a Perfect, and the other bests filled in too.
                    foreach (var drill in ShotDrills.All)
                        PlayerPrefs.SetInt(PersonalRecords.DrillKey(drill.Id), drill.Launches.Count);
                    PlayerPrefs.SetInt(PersonalRecords.LongestRallyKey, 23);
                    PlayerPrefs.SetInt(PersonalRecords.BestStreakKey, 5);
                    PlayerPrefs.SetInt(PersonalRecords.StreakKey, 2);
                    PlayerPrefs.SetInt(PersonalRecords.WinsKeyPrefix + "easy", 3);
                    PlayerPrefs.SetInt(PersonalRecords.WinsKeyPrefix + "medium", 2);
                    PlayerPrefs.SetInt(PersonalRecords.WinsKeyPrefix + "hard", 1);
                    PlayerPrefs.SetInt(PersonalRecords.BestMarginKey, 6);
                    PlayerPrefs.SetFloat(PersonalRecords.FastestWinKey, 252f);
                    PlayerPrefs.SetInt(PersonalRecords.BestPointStreakKey, 9);
                }
                yield return Settle();
                Click("menu-records");
                yield return Settle();
                string context = phone + (dev ? " dev" : " prod") + (withRecords ? " with drill records" : " without");
                var value = Find<Label>("records-drills-value");
                Assert.That(value.text, Is.EqualTo(withRecords ? "Drive 12 de 12 · Volea 8 de 8" : "—"), context);
                Assert.That(Shown(value), Is.True, context);
                Assert.That(value.worldBound.width, Is.GreaterThanOrEqualTo(value.MeasureTextSize(value.text, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined).x - .5f), context + " not cut");
                AssertFits("records-layer", context);
                AssertTouchTargets("records-layer", context);
                foreach (var element in Find("records-layer").Query<TextElement>().ToList().Where(Shown))
                    AssertReadable(element, context);
                Click("records-back");
                yield return Settle();
            }
        }

        [UnityTest]
        public IEnumerator EndCard_FitsWithTheRecordLine([ValueSource(nameof(Phones))] PhoneScreen screen)
        {
            Reset();
            yield return Boot(screen, true);
            foreach (bool dev in Profiles)
            foreach (string id in DrillIds)
            foreach (bool broken in Profiles)
            {
                app.DevTools = dev;
                Reset();
                yield return Settle();
                // «Tu récord: N Perfectos» needs a best that the run does not beat; «¡Nuevo récord! N Perfectos», a run that beats none.
                int total = ShotDrills.All.First(drill => drill.Id == id).Launches.Count;
                if (!broken)
                    PlayerPrefs.SetInt(PersonalRecords.DrillKey(id), total);
                Click("menu-drill");
                yield return Settle();
                Click("drills-item-" + id);
                Click("drills-start");
                var run = app.ShotDrill.Current;
                double repeat = app.Tuning.Applied.Get("practice.repeatSeconds");
                // Every ball is a Perfect by hand: the widest count the card can show. The mode ignores the late resolution.
                app.Practice.enabled = false;
                while (!run.Finished)
                    Assert.That(run.Record(broken ? ShotDrillVerdict.Perfect : ShotDrillVerdict.NoSwing), Is.True);
                Assert.That(Drive(() => !app.Host.IsRunning), Is.True, "the current flight stops");
                flow.TickDrillEnd(0);
                flow.TickDrillEnd(repeat + .1);
                yield return Settle();

                string context = phone + (dev ? " dev" : " prod") + " " + id + (broken ? " new record" : " kept record");
                Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.DrillEnd), context);
                var record = Find<Label>("drill-end-record");
                Assert.That(record.text, Is.EqualTo(broken ? $"¡Nuevo récord! {total} Perfectos" : $"Tu récord: {total} Perfectos"), context);
                Assert.That(Shown(record), Is.True, context);
                Assert.That(Shown(Find("drill-end-summary")), Is.True, context);
                Assert.That(record.worldBound.width, Is.GreaterThanOrEqualTo(record.MeasureTextSize(record.text, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined).x - .5f), context + " not cut");
                Assert.That(record.worldBound.yMax, Is.LessThanOrEqualTo(Find("drill-end-summary").worldBound.yMin + .5f), context + " record above the summary");
                AssertFits("drill-end-layer", context);
                AssertTouchTargets("drill-end-layer", context);
                foreach (var element in Find("drill-end-layer").Query<TextElement>().ToList().Where(Shown))
                    AssertReadable(element, context);
                Click("drill-end-menu");
                app.ShotDrill.Stop();
                app.Practice.enabled = true;
            }
        }

        private IEnumerator Settle()
        {
            Refresh();
            yield return null;
            yield return null;
            Refresh();
            yield return null;
        }

        private void AssertTouchTargets(string layer, string context)
        {
            foreach (var button in Find(layer).Query<Button>().ToList().Where(Shown))
            {
                Assert.That(button.worldBound.width, Is.GreaterThanOrEqualTo(44), context + " " + button.name + " width");
                Assert.That(button.worldBound.height, Is.GreaterThanOrEqualTo(44), context + " " + button.name + " height");
            }
        }

        // The same contrast rule and background compositing as ZUiLookTests.
        private static void AssertReadable(TextElement element, string context)
        {
            if (string.IsNullOrEmpty(element.text) || !element.enabledInHierarchy)
                return;

            var layers = new List<Color>();
            for (var parent = (VisualElement)element; parent != null; parent = parent.parent)
            {
                var color = parent.resolvedStyle.backgroundColor;
                if (color.a <= 0)
                    continue;
                layers.Add(color);
                if (color.a >= .85f)
                    break;
            }

            var back = Color.black;
            int bottom = layers.Count - 1;
            if (bottom >= 0 && layers[bottom].a >= .85f)
            {
                back = layers[bottom];
                bottom--;
            }
            for (int i = bottom; i >= 0; i--)
                back = Over(layers[i], back);

            float foreground = Luminance(Over(element.resolvedStyle.color, back));
            float background = Luminance(back);
            float ratio = (Mathf.Max(foreground, background) + .05f) / (Mathf.Min(foreground, background) + .05f);
            var font = element.resolvedStyle.unityFontDefinition;
            string fontName = font.font != null ? font.font.name : font.fontAsset != null ? font.fontAsset.name : "";
            bool regular = fontName.EndsWith("Regular") || fontName.EndsWith("Regular SDF");
            bool large = element.resolvedStyle.fontSize >= 24 || (element.resolvedStyle.fontSize >= 18.6f && !regular);
            Assert.That(ratio, Is.GreaterThanOrEqualTo(large ? 3f : 4.5f), context + " " + element.name);
        }

        private static Color Over(Color top, Color under) =>
            new Color(Mathf.Lerp(under.r, top.r, top.a), Mathf.Lerp(under.g, top.g, top.a), Mathf.Lerp(under.b, top.b, top.a), 1);

        private static float Luminance(Color color) =>
            .2126f * Channel(color.r) + .7152f * Channel(color.g) + .0722f * Channel(color.b);

        private static float Channel(float color) => color <= .04045f ? color / 12.92f : Mathf.Pow((color + .055f) / 1.055f, 2.4f);
    }
}

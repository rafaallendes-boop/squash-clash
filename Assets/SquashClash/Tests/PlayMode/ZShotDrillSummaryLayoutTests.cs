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
    // «Entrena tu golpe» PR 3, criterion (g): the counter and the summary fit and read on the four phones, dev and prod.
    public sealed class ZShotDrillSummaryLayoutTests : ZDeviceFixture
    {
        private static readonly bool[] Profiles = { false, true };
        private static readonly string[] DrillIds = { "drive", "volley" };

        [UnityTearDown] public IEnumerator Cleanup() => Shutdown();

        [UnityTest]
        public IEnumerator Header_FitsWithTheLongestCounter([ValueSource(nameof(Phones))] PhoneScreen screen)
        {
            yield return Boot(screen, true);
            foreach (bool dev in Profiles)
            {
                app.DevTools = dev;
                yield return Settle();
                Click("menu-drill");
                yield return Settle();
                Click("drills-item-drive");
                Click("drills-start");
                var run = app.ShotDrill.Current;
                Assert.That(run, Is.Not.Null);
                string context = phone + (dev ? " dev" : " prod");
                double repeat = app.Tuning.Applied.Get("practice.repeatSeconds");
                // The longest text is the last ball of the biggest drill: «Pelota 12 de 12».
                while (run.Played < run.Drill.Launches.Count - 1)
                {
                    Assert.That(Drive(() => !app.Host.IsRunning), Is.True);
                    app.Practice.Tick(0);
                    app.Practice.Tick(repeat + .1);
                }
                Assert.That(Drive(() => !app.Host.IsRunning), Is.True);
                app.Practice.Tick(0);
                Assert.That(run.Finished, Is.True);
                yield return Settle();

                var count = Find<Label>("drill-bar-count");
                Assert.That(count.text, Is.EqualTo("Pelota 12 de 12"), context);
                Assert.That(Shown(count), Is.True, context);
                AssertFits("boot-header", context);
                var name = Find<Label>("drill-bar-name");
                var exit = Find<Button>("drill-exit");
                Assert.That(name.text, Is.EqualTo("Drive"), context);
                Assert.That(Shown(name), Is.True, context);
                Assert.That(name.worldBound.width, Is.GreaterThanOrEqualTo(name.MeasureTextSize(name.text, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined).x - .5f), context + " name not cut");
                Assert.That(count.worldBound.width, Is.GreaterThanOrEqualTo(count.MeasureTextSize(count.text, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined).x - .5f), context + " count not cut");
                Assert.That(exit.worldBound.width, Is.GreaterThanOrEqualTo(44), context + " exit width");
                Assert.That(exit.worldBound.height, Is.GreaterThanOrEqualTo(44), context + " exit height");
                Assert.That(exit.worldBound.xMax, Is.LessThanOrEqualTo(Find("boot-header").worldBound.xMax + .5f), context);
                Assert.That(count.worldBound.xMax, Is.LessThanOrEqualTo(exit.worldBound.xMin + .5f), context + " count before exit");
                AssertReadable(count, context);
                AssertReadable(name, context);
                AssertReadable(exit, context);
                Click("drill-exit");
            }
        }

        [UnityTest]
        public IEnumerator EndCard_FitsWithTheSummary([ValueSource(nameof(Phones))] PhoneScreen screen)
        {
            yield return Boot(screen, true);
            foreach (bool dev in Profiles)
            foreach (string id in DrillIds)
            foreach (bool withOther in Profiles)
            {
                app.DevTools = dev;
                yield return Settle();
                Click("menu-drill");
                yield return Settle();
                Click("drills-item-" + id);
                Click("drills-start");
                var run = app.ShotDrill.Current;
                double repeat = app.Tuning.Applied.Get("practice.repeatSeconds");
                while (!run.Finished)
                {
                    Assert.That(Drive(() => !app.Host.IsRunning), Is.True, "the current flight stops");
                    if (withOther && run.Remaining == 1)
                    {
                        // No real stroke gives «Otros»: close the last ball by hand. The mode ignores the late resolution.
                        app.Practice.enabled = false;
                        Assert.That(run.Record(ShotDrillVerdict.Other), Is.True);
                        break;
                    }
                    app.Practice.Tick(0);
                    if (!run.Finished)
                        app.Practice.Tick(repeat + .1);
                }
                flow.TickDrillEnd(0);
                flow.TickDrillEnd(repeat + .1);
                yield return Settle();

                string context = phone + (dev ? " dev" : " prod") + " " + id + (withOther ? " +other" : "");
                Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.DrillEnd), context);
                Assert.That(Shown(Find("drill-end-summary")), Is.True, context);
                foreach (string row in new[] { "perfect", "valid", "early", "late", "noswing" })
                    Assert.That(Shown(Find("drill-end-row-" + row)), Is.True, context + " " + row);
                Assert.That(Shown(Find("drill-end-row-valid-split")), Is.True, context);
                Assert.That(root.Q("drill-end-row-other") != null, Is.EqualTo(withOther), context);
                if (withOther)
                    Assert.That(Shown(Find("drill-end-row-other")), Is.True, context);
                Assert.That(root.Q("drill-end-row-afterbounce") != null, Is.EqualTo(id == "volley"), context);
                AssertFits("drill-end-layer", context);
                AssertTouchTargets("drill-end-layer", context);
                foreach (var element in Find("drill-end-layer").Query<TextElement>().ToList().Where(Shown))
                    AssertReadable(element, context);
                Click("drill-end-menu");
                // The by-hand path above skips what the mode does when it finishes: put the state back for the next iteration.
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

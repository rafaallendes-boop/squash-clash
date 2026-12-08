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
    // SP-57 criterion (h): the chooser with three buttons, the serve end card and «Tus récords» with the three drills fit and read on the
    // four phones, dev and prod. If «Recepción» does not fit on the SE the spec stops and applies P5 (ii), «Saque».
    public sealed class ZServeDrillLayoutTests : ZDeviceFixture
    {
        private static readonly bool[] Profiles = { false, true };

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
            PersonalRecords.Clear();
        }

        private string Context(bool dev) => phone + (dev ? " dev" : " prod");

        [UnityTest]
        public IEnumerator Chooser_FitsThreeButtons_AndTheServeDetail([ValueSource(nameof(Phones))] PhoneScreen screen)
        {
            yield return Boot(screen, true);
            foreach (bool dev in Profiles)
            {
                app.DevTools = dev;
                yield return Settle();
                Click("menu-drill");
                yield return Settle();
                var items = Find("drills-layer").Query<Button>(className: "sc-level").ToList();
                Assert.That(items.Select(button => button.text), Is.EqualTo(new[] { "Drive", "Volea", "Recepción" }), Context(dev));
                foreach (var item in items)
                    Assert.That(Shown(item), Is.True, Context(dev) + " " + item.name);
                Click("drills-item-serve");
                yield return Settle();
                Assert.That(Find<Label>("drills-detail").text, Is.EqualTo("8 saques del rival, globo y rápido, desde los dos cuadros. Espera el bote."), Context(dev));
                AssertPlayerLayer("drills-layer", Context(dev) + " serve");
                Click("drills-back");
            }
        }

        [UnityTest]
        public IEnumerator EndCard_OfTheServeDrill_Fits([ValueSource(nameof(Phones))] PhoneScreen screen)
        {
            yield return Boot(screen, true);
            foreach (bool dev in Profiles)
            {
                app.DevTools = dev;
                Reset();
                yield return Settle();
                Click("menu-drill");
                yield return Settle();
                Click("drills-item-serve");
                Click("drills-start");
                var run = app.ShotDrill.Current;
                Assert.That(run, Is.Not.Null, Context(dev));
                double repeat = app.Tuning.Applied.Get("practice.repeatSeconds");
                app.Practice.enabled = false;
                while (!run.Finished)
                    Assert.That(run.Record(ShotDrillVerdict.Perfect), Is.True);
                Assert.That(Drive(() => !app.Host.IsRunning), Is.True, "the current flight stops");
                flow.TickDrillEnd(0);
                flow.TickDrillEnd(repeat + .1);
                yield return Settle();
                Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.DrillEnd), Context(dev));
                Assert.That(Find<Label>("drill-end-title").text, Is.EqualTo("Recepción"), Context(dev));
                Assert.That(Shown(Find("drill-end-summary")), Is.True, Context(dev));
                AssertPlayerLayer("drill-end-layer", Context(dev) + " serve end card");
                Click("drill-end-menu");
                app.ShotDrill.Stop();
                app.Practice.enabled = true;
            }
        }

        [UnityTest]
        public IEnumerator Records_FitWithTheThreeDrills([ValueSource(nameof(Phones))] PhoneScreen screen)
        {
            Reset();
            yield return Boot(screen, true);
            foreach (bool dev in Profiles)
            {
                app.DevTools = dev;
                Reset();
                foreach (var drill in ShotDrills.All)
                    PlayerPrefs.SetInt(PersonalRecords.DrillKey(drill.Id), drill.Launches.Count);
                yield return Settle();
                Click("menu-records");
                yield return Settle();
                var value = Find<Label>("records-drills-value");
                Assert.That(value.text, Is.EqualTo("Drive 12 de 12 · Volea 8 de 8 · Recepción 8 de 8"), Context(dev));
                AssertFits("records-layer", Context(dev));
                AssertTouchTargets("records-layer", Context(dev));
                foreach (var element in Find("records-layer").Query<TextElement>().ToList().Where(Shown))
                    AssertReadable(element, Context(dev));
                Click("records-back");
                yield return Settle();
            }
        }

        private void AssertPlayerLayer(string layer, string context)
        {
            AssertFits(layer, context);
            AssertTouchTargets(layer, context);
            foreach (var element in Find(layer).Query<TextElement>().ToList().Where(Shown))
                AssertReadable(element, context);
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

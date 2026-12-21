using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SquashClash.Runtime.Menu;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace SquashClash.Runtime.Tests
{
    public sealed class ZShotDrillMenuLayoutTests : ZDeviceFixture
    {
        private const string LaunchKey = "practice.launch";
        private static readonly bool[] Profiles = { false, true };
        private static readonly string[] DrillIds = { "drive", "volley" };

        [UnityTearDown] public IEnumerator Cleanup() => Shutdown();

        [UnityTest]
        public IEnumerator Menu_EntryFitsUnderJugar([ValueSource(nameof(Phones))] PhoneScreen screen)
        {
            yield return Boot(screen, true);
            foreach (bool dev in Profiles)
            {
                app.DevTools = dev;
                yield return Settle();
                string context = Context(dev);
                var entry = Find<Button>("menu-drill");
                AssertFits("menu-layer", context);
                AssertTouchTargets("menu-layer", context);
                AssertReadable(entry, context);
                var play = Find("menu-play").worldBound;
                var links = Find("menu-links").worldBound;
                // Start menu cleanup (spec 2026-12-20-start-menu-cleanup.md): «Entrena tu golpe» is the top right plate
                // of the modes grid under Jugar, next to «Camino a Los Ángeles» and over «Tu jugador».
                var career = Find("menu-career").worldBound;
                var below = Find("menu-player").worldBound;
                Assert.That(Find("menu-modes").Contains(entry), Is.True, context);
                Assert.That(entry.worldBound.xMax, Is.EqualTo(play.xMax).Within(.5f), context);
                // Unity snaps edges to physical pixels: the two plates of a row can differ by one pixel (0.57 u on the SE).
                Assert.That(entry.worldBound.width, Is.EqualTo(career.width).Within(root.worldBound.height / phone.Height + .01f), context);
                Assert.That(entry.worldBound.yMin, Is.EqualTo(career.yMin).Within(.5f), context);
                Assert.That(entry.worldBound.yMin, Is.GreaterThanOrEqualTo(play.yMax), context);
                Assert.That(entry.worldBound.yMax, Is.LessThanOrEqualTo(links.yMin), context);
                Assert.That(entry.worldBound.height, Is.EqualTo(48).Within(.5f), context);
                Assert.That(entry.resolvedStyle.fontSize, Is.EqualTo(15), context);
                // PO decision (4 Dec 2026): tolerance .Within(.5f). Unity snaps the margin to physical pixels
                // and divides by the panel scale, so the resolved gap is never exactly the 6px the style asks for.
                Assert.That(below.yMin - entry.worldBound.yMax, Is.EqualTo(6).Within(.5f), context);
            }
        }

        [UnityTest]
        public IEnumerator Chooser_DetailsAndErrorFit([ValueSource(nameof(Phones))] PhoneScreen screen)
        {
            yield return Boot(screen, true);
            foreach (bool dev in Profiles)
            {
                app.DevTools = dev;
                yield return Settle();
                Click("menu-drill");
                yield return Settle();
                foreach (string drill in DrillIds)
                {
                    Click("drills-item-" + drill);
                    yield return Settle();
                    Assert.That(Shown(Find("drills-error")), Is.False);
                    AssertPlayerLayer("drills-layer", Context(dev) + " " + drill);
                }
                app.Tuning.Set("practice.enabled", 0);
                foreach (string drill in DrillIds)
                {
                    Click("drills-item-" + drill);
                    Click("drills-start");
                    yield return Settle();
                    Assert.That(Shown(Find("drills-error")), Is.True);
                    AssertPlayerLayer("drills-layer", Context(dev) + " " + drill + " error");
                }
                app.Tuning.Set("practice.enabled", 1);
                Click("drills-back");
            }
        }

        [UnityTest]
        public IEnumerator DrillBar_FitsAboveTheFrontWall_InPlayAndWhenCut([ValueSource(nameof(Phones))] PhoneScreen screen)
        {
            yield return Boot(screen, true);
            foreach (bool dev in Profiles)
            {
                app.DevTools = dev;
                yield return Settle();
                Click("menu-drill");
                yield return Settle();
                Click("drills-start");
                yield return Settle();
                AssertHeader(Context(dev));

                app.Tuning.Set(LaunchKey, 1);
                app.LaunchCurrent();
                flow.TickDrillEnd(0);
                yield return Settle();
                Assert.That(Find<Label>("drill-bar-name").text, Is.EqualTo("Tanda cortada"));
                AssertHeader(Context(dev) + " cut");
                Click("drill-exit");
            }
        }

        [UnityTest]
        public IEnumerator End_CardFits([ValueSource(nameof(Phones))] PhoneScreen screen)
        {
            yield return Boot(screen, true);
            foreach (bool dev in Profiles)
            {
                app.DevTools = dev;
                yield return Settle();
                Click("menu-drill");
                yield return Settle();
                Click("drills-start");
                var run = app.ShotDrill.Current;
                Assert.That(run, Is.Not.Null);
                double repeat = app.Tuning.Applied.Get("practice.repeatSeconds");
                while (!run.Finished)
                {
                    Assert.That(Drive(() => !app.Host.IsRunning), Is.True, "the current flight stops");
                    int played = run.Played;
                    app.Practice.Tick(0);
                    Assert.That(run.Played, Is.EqualTo(played + 1));
                    if (!run.Finished)
                        app.Practice.Tick(repeat + .1);
                }
                flow.TickDrillEnd(0);
                flow.TickDrillEnd(repeat + .1);
                yield return Settle();

                Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.DrillEnd));
                Assert.That(Shown(Find("drill-end-card")), Is.True);
                AssertPlayerLayer("drill-end-layer", Context(dev));
                Click("drill-end-menu");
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

        private string Context(bool dev) => phone + (dev ? " dev" : " prod");

        private void AssertHeader(string context)
        {
            var header = Find("boot-header");
            var bar = Find("drill-bar");
            Assert.That(Shown(bar), Is.True, context);
            Assert.That(bar.parent, Is.SameAs(header), context);
            Assert.That(header.IndexOf(bar), Is.GreaterThan(header.IndexOf(Find("rally-hud"))), context);
            AssertFits("boot-header", context);
            AssertTouchTargets("drill-bar", context);
            AssertReadable(Find<Label>("drill-bar-name"), context);
            AssertReadable(Find<Button>("drill-exit"), context);

            var camera = UnityEngine.Camera.main;
            var court = app.Config.Court;
            float highest = Mathf.Max(
                camera.WorldToViewportPoint(new Vector3(0, court.FrontOutLower, 0)).y,
                camera.WorldToViewportPoint(new Vector3(court.Width, court.FrontOutLower, 0)).y);
            float frontTop = root.worldBound.yMin + (1 - highest) * root.worldBound.height;
            Assert.That(header.worldBound.yMax, Is.LessThanOrEqualTo(frontTop), context + " above the projected front wall");
        }

        private void AssertPlayerLayer(string layer, string context)
        {
            AssertFits(layer, context);
            AssertTouchTargets(layer, context);
            foreach (var element in Find(layer).Query<TextElement>().ToList().Where(Shown))
                AssertReadable(element, context);
        }

        private void AssertTouchTargets(string layer, string context)
        {
            foreach (var button in Find(layer).Query<Button>().ToList().Where(Shown))
            {
                string name = context + " " + button.name;
                Assert.That(button.worldBound.width, Is.GreaterThanOrEqualTo(44), name + " width");
                Assert.That(button.worldBound.height, Is.GreaterThanOrEqualTo(44), name + " height");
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

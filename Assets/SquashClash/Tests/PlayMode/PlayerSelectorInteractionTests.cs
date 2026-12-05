#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using SquashClash.Core.Config;
using SquashClash.Core.Players;
using SquashClash.Core.Rally;
using SquashClash.Core.Simulation;
using SquashClash.Runtime.Players;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace SquashClash.Runtime.Tests
{
    public class PlayerSelectorInteractionTests
    {
        private const string Folder = "Assets/SquashClash/Editor/PlayerSelection/";

        [UnityTest]
        public IEnumerator CompactPhone() => Exercise(375, 667, 0, 0);

        [UnityTest]
        public IEnumerator PhoneWithSafeInsets() => Exercise(402, 874, 62, 34);

        private static IEnumerator Exercise(int width, int height, int top, int bottom)
        {
            string key = "sc.test.selector." + Guid.NewGuid().ToString("N");
            var host = new GameObject("Isolated selector");
            host.SetActive(false);
            var panel = Object.Instantiate(AssetDatabase.LoadAssetAtPath<PanelSettings>(
                "Assets/SquashClash/Runtime/App/AppPanelSettings.asset"));
            var target = new RenderTexture(width, height, 24);
            try
            {
                target.Create();
                panel.targetTexture = target;
                panel.scaleMode = PanelScaleMode.ConstantPixelSize;
                panel.scale = 1;
                var document = host.AddComponent<UIDocument>();
                document.panelSettings = panel;
                host.SetActive(true);

                var catalog = PlayerCatalog.Parse(AssetDatabase.LoadAssetAtPath<TextAsset>(Folder + "Players.v1.json").text);
                var selection = new PlayerSelection(catalog, key);
                var defaults = PresetCodec.LoadDefault(Resources.Load<TextAsset>("DefaultPreset").text);
                var context = new RallyContext(EffectiveConfig.From(defaults), new RallyParams(),
                    new AnalyticBallSimulationFactory(UnityEngine.Physics.bounceThreshold));
                var view = new PlayerSelectorView(catalog, selection, context.Move,
                    AssetDatabase.LoadAssetAtPath<StyleSheet>(Folder + "PlayerSelector.uss"));
                view.style.width = width;
                view.style.height = height;
                view.style.paddingTop = top;
                view.style.paddingBottom = bottom;
                document.rootVisualElement.Add(view);
                yield return null;
                yield return null;

                var confirm = view.Q<Button>("confirm");
                Assert.That(confirm.enabledSelf, Is.False);
                var pick = view.Q<Button>("pick-tactician");
                Assert.That(pick.worldBound.yMin, Is.GreaterThanOrEqualTo(top));
                Tap(pick);
                yield return null;
                Assert.That(selection.Preview.Id, Is.EqualTo("tactician"));
                Assert.That(selection.Saved.Id, Is.EqualTo("all-round"));
                Assert.That(PlayerPrefs.HasKey(key), Is.False);
                Assert.That(confirm.text, Is.EqualTo("Elegir a Estratega"));
                Assert.That(confirm.worldBound.yMax, Is.LessThanOrEqualTo(height - bottom));
                var savedCaption = view.Q<Label>("saved-player");
                Assert.That(savedCaption, Is.Not.Null, "The confirmed profile stays visible while browsing.");
                Assert.That(savedCaption.text, Does.Contain("Completo"));
                CaptureIfRequested(target, "selector-" + width + ".png");

                var scroll = view.Q<ScrollView>("player-scroll");
                var technique = view.Q<Button>("pillar-1");
                scroll.ScrollTo(technique);
                yield return null;
                Tap(technique);
                yield return null;
                var last = view.Q("stat-Deception");
                Assert.That(last, Is.Not.Null);
                scroll.ScrollTo(last);
                yield return null;
                Assert.That(scroll.scrollOffset.y, Is.GreaterThan(0));
                Assert.That(last.worldBound.yMax, Is.LessThanOrEqualTo(scroll.contentViewport.worldBound.yMax + 1));
                Assert.That(last.worldBound.yMin, Is.GreaterThanOrEqualTo(scroll.contentViewport.worldBound.yMin - 1));
                Assert.That(last.worldBound.yMax, Is.LessThan(confirm.worldBound.yMin));
                Tap(confirm);
                yield return null;
                Assert.That(new PlayerSelection(catalog, key).Saved.Id, Is.EqualTo("tactician"));
                Assert.That(confirm.enabledSelf, Is.False);
                Assert.That(savedCaption.text, Does.Contain("Estratega"));
            }
            finally
            {
                PlayerPrefs.DeleteKey(key);
                host.SetActive(false);
                panel.targetTexture = null;
                Object.Destroy(host);
                Object.Destroy(panel);
                target.Release();
                Object.Destroy(target);
            }
        }

        private static void Tap(Button button)
        {
            var center = button.worldBound.center;
            Assert.That(button.worldBound.height, Is.GreaterThanOrEqualTo(44), button.name);
            Assert.That(button.worldBound.width, Is.GreaterThanOrEqualTo(44), button.name);
            Assert.That(button.panel.Pick(center), Is.SameAs(button), button.name);
            var touch = new Touch { fingerId = 0, position = center, phase = TouchPhase.Began, tapCount = 1 };
            using (var down = PointerDownEvent.GetPooled(touch, EventModifiers.None))
            {
                down.target = button;
                button.SendEvent(down);
            }
            touch.phase = TouchPhase.Ended;
            using (var up = PointerUpEvent.GetPooled(touch, EventModifiers.None))
            {
                up.target = button;
                button.SendEvent(up);
            }
        }

        private static void CaptureIfRequested(RenderTexture target, string filename)
        {
            string directory = Environment.GetEnvironmentVariable("SC_PLAYER_SELECTOR_CAPTURE_DIR");
            if (string.IsNullOrEmpty(directory)) return;
            var previous = RenderTexture.active;
            var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            try
            {
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                image.Apply();
                Directory.CreateDirectory(directory);
                File.WriteAllBytes(Path.Combine(directory, filename), image.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active = previous;
                Object.Destroy(image);
            }
        }
    }
}
#endif

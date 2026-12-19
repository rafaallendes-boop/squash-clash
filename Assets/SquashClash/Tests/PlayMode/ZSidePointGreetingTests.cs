using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Localization;
using SquashClash.Core.Rally;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Rally;
using SquashClash.Runtime.Shot;
using SquashClash.Runtime.Visual;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace SquashClash.Runtime.Tests
{
    // «Puntos por lado», CA-10(e): the racket greeting with the row shown.
    public sealed class ZSidePointGreetingTests : ZSidePointFixture
    {
        private double t;
        private GreetingFigures figures;
        private SwingView swingView;
        private string beforeResultSettle, afterResultSettle;

        protected override void BeforeShutdown()
        {
            PointEndFreeze.Reset();
            RacketGreetingPose.Enabled = true;
        }

        private void StepFigures()
        {
            app.Host.Advance(StepReal);
            controller.ProcessPending();
            rally.Tick();
            scape.Tick((float)StepReal);
            swingView.Tick(StepReal);
            t += StepReal;
            figures.Draw((float)StepReal);
        }

        private bool Until(Func<bool> done, double seconds)
        {
            for (int i = 0, n = (int)(seconds / StepReal); i < n; i++)
            {
                if (done()) return true;
                StepFigures();
            }
            return done();
        }

        private void RunFor(double seconds)
        {
            for (int i = 0, n = (int)Math.Ceiling(seconds / StepReal); i < n; i++) StepFigures();
        }

        private bool Waiting => rally.Human != null && rally.Rival != null && rally.Human.Phase == BodyPhase.Waiting && rally.Rival.Phase == BodyPhase.Waiting;

        private IEnumerator OpenResult(PhoneScreen screen, RivalStyleId style)
        {
            yield return StartDemo(screen, style, () =>
            {
                figures = new GreetingFigures(app);
                swingView = UnityEngine.Object.FindFirstObjectByType<SwingView>();
                Assert.That(swingView, Is.Not.Null);
                PointEndFreeze.Reset();
                t = 1000;
                PointEndFreeze.Now = () => t;
            });
            Assert.That(Drive(() => rally.Phase == RallyPhase.MatchOver, 1500), Is.True, "the Demo match finishes");
            hud.Tick(RallyHud.ResultInSeconds);
            app.DevTools = false;
            Find("dev-toggle").style.display = DisplayStyle.None;
            beforeResultSettle = GreetingState();
            yield return Settle();
            afterResultSettle = GreetingState();
        }

        private string GreetingState() =>
            $"frame={Time.frameCount}, paused={app.Clock.Paused}, focused={app.DevHasInputFocus}, " +
            $"resume={app.GetComponent<ResumeOverlay>().IsVisible}, enabled={RacketGreetingPose.Enabled}, " +
            $"freeze={PointEndFreeze.Active}, bodies={rally.Human?.Phase}/{rally.Rival?.Phase}, " +
            $"swing={swingView.Phase} ({figures.Views[0].Swinging}/{figures.Views[1].Swinging}), " +
            $"greeting={figures.Greets[0].Greeting}/{figures.Greets[1].Greeting}, " +
            $"turn={figures.Greets[0].TurnWeight:R}/{figures.Greets[1].TurnWeight:R}";

        private string Card()
        {
            var layer = Find("match-result");
            var texts = string.Join("|", layer.Query<TextElement>().ToList().Select(e => e.name + "=" + e.text + " " + e.resolvedStyle.display));
            return texts + " row " + Find(RowName).resolvedStyle.display + " #" + root.Query<VisualElement>().ToList().Count;
        }

        private Rect[] Boxes() => new[] { "match-result-card", "match-result-rematch", "match-result-menu", RowName }.Select(name => Find(name).worldBound).ToArray();

        [UnityTest]
        public IEnumerator CA10e_TheCardAndTheRowAreTheSameWithTheGreeting([ValueSource(nameof(Phones))] PhoneScreen screen)
        {
            RacketGreetingPose.Enabled = false;
            yield return OpenResult(screen, RivalStyleId.Fondista);
            Assert.That(Until(() => Waiting, 30), Is.True, "both bodies end up waiting");
            RunFor(1.5);
            var row = Find(RowName);
            ForceRow(Language.Spanish);
            yield return Settle();
            Assert.That(Shown(row), Is.True, "the row is shown");
            var text = Card();
            var boxes = Boxes();
            RacketGreetingPose.Enabled = true;
            foreach (double more in new[] { .6, 1.0 })
            {
                RunFor(more);
                yield return Settle();
                Assert.That(Find(RowName), Is.SameAs(row), phone + ": the row stays in the tree");
                Assert.That(Card(), Is.EqualTo(text), phone + ": same texts, same display, same number of elements");
                var after = Boxes();
                for (int i = 0; i < boxes.Length; i++)
                {
                    Assert.That(after[i].x, Is.EqualTo(boxes[i].x).Within(.5f), phone + " box " + i + " x");
                    Assert.That(after[i].y, Is.EqualTo(boxes[i].y).Within(.5f), phone + " box " + i + " y");
                    Assert.That(after[i].width, Is.EqualTo(boxes[i].width).Within(.5f), phone + " box " + i + " width");
                    Assert.That(after[i].height, Is.EqualTo(boxes[i].height).Within(.5f), phone + " box " + i + " height");
                }
            }
        }

        private Vector2 ToPanel(Vector3 world)
        {
            var camera = UnityEngine.Camera.main;
            var viewport = camera.rect;
            var panel = root.worldBound;
            var p = camera.WorldToViewportPoint(world);
            return new Vector2(panel.xMin + (viewport.x + p.x * viewport.width) * panel.width, panel.yMin + (1 - viewport.y - p.y * viewport.height) * panel.height);
        }

        // A whole body, as in ZRacketGreetingDeviceTests: every mesh piece of the figure except the contact shadow.
        private Rect BodyBox(int figure)
        {
            float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
            foreach (var part in figures.Views[figure].GetComponentsInChildren<MeshRenderer>().Where(m => m.name != "Contact shadow"))
            {
                var b = part.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var c = ToPanel(b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1)));
                    x0 = Mathf.Min(x0, c.x);
                    x1 = Mathf.Max(x1, c.x);
                    y0 = Mathf.Min(y0, c.y);
                    y1 = Mathf.Max(y1, c.y);
                }
            }
            return Rect.MinMaxRect(x0, y0, x1, y1);
        }

        private IEnumerator ClearWithEveryContent(string where, string highlight, string record)
        {
            var contents = new[] { ("(b1) the match", highlight, record), ("(b2) longest + one record line", LongestStroke, OneRecord), ("(b3) longest + four records", LongestStroke, FourRecords) };
            foreach (var (name, h, r) in contents)
            {
                var hl = Find<Label>("match-result-highlight");
                hl.text = h;
                hl.style.display = h.Length > 0 ? DisplayStyle.Flex : DisplayStyle.None;
                var rl = Find<Label>("match-result-record");
                rl.text = r;
                rl.style.display = r.Length > 0 ? DisplayStyle.Flex : DisplayStyle.None;
                ForceRow(Language.Spanish);
                yield return Settle();
                var row = Find(RowName);
                Assert.That(Shown(row), Is.True, where + " " + name + ": the row is shown");
                for (int i = 0; i < 2; i++)
                {
                    var body = BodyBox(i);
                    Assert.That(row.worldBound.Overlaps(body), Is.False, where + " " + name + ": the row " + row.worldBound + " crosses the " + (i == 0 ? "human" : "rival") + " body " + body);
                }
            }
        }

        [UnityTest]
        public IEnumerator CA10e_TheRowIsClearOfBothBodiesDuringTheGreeting([ValueSource(nameof(Phones))] PhoneScreen screen, [ValueSource(nameof(Styles))] RivalStyleId style)
        {
            yield return OpenResult(screen, style);
            var highlightLabel = Find<Label>("match-result-highlight");
            var recordLabel = Find<Label>("match-result-record");
            string highlight = highlightLabel.resolvedStyle.display == DisplayStyle.None ? "" : highlightLabel.text;
            string record = recordLabel.resolvedStyle.display == DisplayStyle.None ? "" : recordLabel.text;
            float humanPeak = 0, rivalPeak = 0;
            bool RacketsUp()
            {
                var human = figures.Greets[0].RacketWeight;
                var rival = figures.Greets[1].RacketWeight;
                humanPeak = Mathf.Max(humanPeak, human);
                rivalPeak = Mathf.Max(rivalPeak, rival);
                return human >= .999f && rival >= .999f;
            }
            Assert.That(Until(RacketsUp, 30), Is.True,
                $"scenario: racket weight is 1, peak racket={humanPeak:R}/{rivalPeak:R}\n" +
                $"before result layout: {beforeResultSettle}\nafter result layout: {afterResultSettle}\n" +
                $"end of greeting wait: {GreetingState()}");
            yield return ClearWithEveryContent(phone + " " + style + " racket up", highlight, record);
            RunFor(RacketGreetingPose.Seconds);
            for (int i = 0; i < 2; i++)
            {
                Assert.That(figures.Greets[i].TurnWeight, Is.EqualTo(1f), "settled turn");
                Assert.That(figures.Greets[i].RacketWeight, Is.EqualTo(0f), "settled racket");
            }
            yield return ClearWithEveryContent(phone + " " + style + " settled", highlight, record);
        }
    }
}

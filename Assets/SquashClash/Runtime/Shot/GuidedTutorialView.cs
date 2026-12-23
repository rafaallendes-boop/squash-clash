using System;
using SquashClash.Core.Court;
using SquashClash.Core.Localization;
using SquashClash.Core.Shot;
using SquashClash.Core.Simulation;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Ball;
using UnityEngine;
using UnityEngine.UIElements;

namespace SquashClash.Runtime.Shot
{
    internal sealed class GuidedTutorialView : IDisposable
    {
        private readonly VisualElement root, layer, actions, summary, header, devToggle, devBar;
        private readonly Label instruction, count, total, title;
        private readonly VisualElement pullCue, aimCue;
        private VisualElement rhythm;
        private readonly VisualElement[] rhythmDots = new VisualElement[3];
        private readonly Button skip, toMenu, retry, resume, again, match, back;
        private readonly SafeAreaLayout safe;
        private readonly BallView liveBall, presentationBall;
        private readonly GameObject stage;
        private readonly AimReticleView aim;
        private double ringOrigin, ringTarget;
        private M24Model gesture;

        internal TimingRingView Ring { get; }
        internal Vector3 Ball => presentationBall.transform.position;

        internal GuidedTutorialView(AppBootstrap app, Action onSkip, Action onMenu, Action onRetry,
            Action onResume, Action onAgain, Action onMatch, Action onBack)
        {
            liveBall = app.LiveBall;
            root = app.GetComponent<UIDocument>().rootVisualElement;
            safe = app.GetComponent<SafeAreaLayout>();
            header = root.Q("boot-header");
            devToggle = root.Q("dev-toggle");
            devBar = root.Q("dev-bar");
            layer = new VisualElement { name = "guided-rally-layer", pickingMode = PickingMode.Ignore };
            layer.AddToClassList("sc-guided-layer");
            root.Add(layer);
            instruction = Text(layer, "guided-rally-instruction", "sc-guided-instruction");
            count = Text(layer, "guided-rally-count", "sc-guided-instruction");
            aimCue = new VisualElement { pickingMode = PickingMode.Ignore };
            aimCue.AddToClassList("sc-guided-aim-cue");
            layer.Add(aimCue);
            pullCue = new VisualElement { pickingMode = PickingMode.Ignore };
            pullCue.AddToClassList("sc-guided-pull");
            pullCue.generateVisualContent += DrawPull;
            layer.Add(pullCue);
            actions = new VisualElement { pickingMode = PickingMode.Ignore };
            actions.AddToClassList("sc-guided-actions");
            layer.Add(actions);
            resume = Button(actions, "continue", onResume);
            retry = Button(actions, "retry", onRetry);
            toMenu = Button(actions, "to-menu", onMenu);
            skip = Button(actions, "skip", onSkip);
            summary = new VisualElement { name = "guided-rally-summary", pickingMode = PickingMode.Ignore };
            summary.AddToClassList("sc-guided-summary");
            layer.Add(summary);
            title = Text(summary, "guided-rally-summary-title", "sc-guided-title");
            total = Text(summary, "guided-rally-summary-perfect", "sc-guided-total");
            again = Button(summary, "again", onAgain);
            match = Button(summary, "go-to-match", onMatch);
            back = Button(summary, "back", onBack);

            stage = new GameObject("Guided tutorial presentation");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(stage, app.gameObject.scene);
            presentationBall = Child("Presentation ball").AddComponent<BallView>();
            aim = Child("Guided aim").AddComponent<AimReticleView>();
            Ring = Child("Guided timing cue").AddComponent<TimingRingView>();
            stage.SetActive(false);
        }

        private GameObject Child(string name)
        {
            var child = new GameObject(name);
            child.transform.SetParent(stage.transform, false);
            return child;
        }

        private static Label Text(VisualElement parent, string name, string style)
        {
            var label = new Label { name = name, pickingMode = PickingMode.Ignore };
            label.AddToClassList(style);
            parent.Add(label);
            return label;
        }

        private static Button Button(VisualElement parent, string suffix, Action clicked)
        {
            var button = new Button(clicked) { name = "guided-rally-" + suffix };
            button.AddToClassList("sc-button");
            button.AddToClassList("sc-guided-button");
            parent.Add(button);
            return TouchTarget.Extend(button, true);
        }

        internal void SetOpen(bool open)
        {
            SetVisible(layer, open);
            layer.SetEnabled(open);
            // A closed tutorial keeps no piece of the guide in the tree, whatever the switch says later (C2 of #262).
            if (!open) rhythm?.RemoveFromHierarchy();
        }

        internal void SetPresentation(bool visible, float radius = 0)
        {
            if (liveBall != null) liveBall.SetHidden(BallHideReason.GuidedTutorial, visible);
            if (visible)
            {
                presentationBall.Initialize(null, radius);
                aim.gameObject.SetActive(false);
                Ring.BeginReception(0);
            }
            stage.SetActive(visible);
        }

        internal void MoveBall(Trajectory flight, double steps)
        {
            int i = Math.Min((int)steps, flight.States.Count - 1);
            var from = flight.States[i].Position;
            var to = flight.States[Math.Min(i + 1, flight.States.Count - 1)].Position;
            presentationBall.transform.position = Vector3.Lerp(from, to, (float)(steps - i));
        }

        internal void StartRing(ContactPlan plan, TimingSettings timing, double contact, double elapsed)
        {
            ringOrigin = Time.realtimeSinceStartupAsDouble;
            ringTarget = contact;
            Ring.Show(plan, ringOrigin + contact, true, timing);
            TickRing(elapsed);
        }

        internal void TickRing(double elapsed) => Ring.Tick(ringOrigin + Math.Min(elapsed, ringTarget));

        internal void HideRing() => Ring.BeginReception(0);

        internal Rect GestureArea(Rect? overrideArea)
        {
            if (overrideArea.HasValue) return overrideArea.Value;

            // Match the front-wall gesture's lower admission margin, including the developer bar.
            var area = Screen.safeArea;
            if (devBar != null && root.layout.height > 0 && !float.IsNaN(devBar.worldBound.yMin))
            {
                float fromBottom = Screen.height * (1 - (devBar.worldBound.yMin - root.worldBound.yMin) / root.layout.height);
                area.yMin = Mathf.Min(area.yMax, Mathf.Max(area.yMin, fromBottom + 30 * Screen.height / root.layout.height));
            }
            else area.yMin = Mathf.Min(area.yMax, area.yMin + 30);
            return area;
        }

        internal bool OverControl(Vector2 position)
        {
            if (root.panel == null) return false;
            for (var element = root.panel.Pick(ToPanel(position)); element != null; element = element.parent)
                if (element is Button || element.name == "dev-bar" || element.name == "dev-panel") return true;
            return false;
        }

        internal bool AllowsAim(Vector2 position, float pullPx)
        {
            if (root.panel == null || OverControl(position)) return false;
            var start = ToPanel(position);
            var end = ToPanel(position - Vector2.up * pullPx);
            var path = Rect.MinMaxRect(start.x - 10, start.y - 10, end.x + 10, end.y + 10);
            return !instruction.worldBound.Overlaps(path) && !actions.worldBound.Overlaps(path);
        }

        private Vector2 ToPanel(Vector2 screen) =>
            RuntimePanelUtils.ScreenToPanel(root.panel, new Vector2(screen.x, Screen.height - screen.y));

        internal void Refresh(GuidedStep step, string key, int reception, int perfects, bool error, bool suspended,
            bool foreground, Vector2 target, M24Model model, CourtDimensions court)
        {
            gesture = model;
            bool finished = step == GuidedStep.Summary;
            bool lesson = !error && !suspended;
            SetVisible(summary, finished);
            SetVisible(actions, !finished);
            bool showCount = lesson && step == GuidedStep.Live && reception > 2;
            SetVisible(instruction, key != null && (!suspended || error));
            SetVisible(count, showCount);
            SetVisible(retry, error && !suspended);
            SetVisible(resume, suspended);
            resume.SetEnabled(foreground);
            bool showAim = lesson && step == GuidedStep.Aim && target != Vector2.zero && root.panel != null;
            bool showPull = lesson && model != null && root.panel != null;

            SetText(instruction, key != null ? Loc.Get(key) : "");
            if (showCount)
                SetText(count, Loc.Format("guidedRally.normalAttempt", reception - 2, GuidedReceptionSequence.NormalAttempts));
            SetText(skip, Loc.Get("tutorial.skip"));
            SetText(toMenu, Loc.Get("drills.toMenu"));
            SetText(retry, Loc.Get("guidedRally.retry"));
            SetText(resume, Loc.Get("pause.continue"));
            SetText(title, Loc.Get("guidedRally.done"));
            SetText(total, Loc.Format("guidedRally.summaryPerfect", perfects, GuidedReceptionSequence.NormalAttempts));
            SetText(again, Loc.Get("guidedRally.again"));
            SetText(match, Loc.Get("guidedRally.goToMatch"));
            SetText(back, Loc.Get("guidedRally.back"));
            if (safe != null)
            {
                layer.style.left = Mathf.Ceil(safe.Left);
                layer.style.right = Mathf.Ceil(safe.Right);
                float top = safe.TopEdge + 8;
                if (header != null && header.worldBound.height > 0)
                    top = Mathf.Max(top, header.worldBound.yMax - root.worldBound.yMin + 4);
                layer.style.top = top;
                layer.style.bottom = Mathf.Max(Mathf.Ceil(safe.Bottom) + 8,
                    Mathf.Max(ControlClearance(devToggle), ControlClearance(devBar)));
            }
            if (showAim) Place(aimCue, target, 11, 11);
            SetVisible(aimCue, showAim);
            if (showPull)
            {
                Place(pullCue, gesture.Anchor, -14, 0);
                pullCue.MarkDirtyRepaint();
                aim.SetAim(gesture.Aim, AimState.Frozen, court);
            }
            aim.gameObject.SetActive(showPull);
            SetVisible(pullCue, showPull);
            ShowRhythm(step, lesson && key != null);
        }

        // «Golpe asistido» on (spec 2026-12-21-assisted-shot-default-pause-tutorial.md §3.4): the guide's three dots lead the instruction,
        // dots only, since the instruction already says the word: aim ● ○ ○, pull and wait for the ring ● ● ○, release ● ● ●. They sit in
        // the instruction's own left padding, so they cover neither its words nor the front wall nor the gesture. Presentation only: the
        // tutorial's timing is untouched. With the assist off they are never built and the instruction keeps its look.
        private void ShowRhythm(GuidedStep step, bool lesson)
        {
            int lit = !lesson ? 0 : step switch
            {
                GuidedStep.Flight or GuidedStep.Aim => 1,
                GuidedStep.Pull or GuidedStep.Approach => 2,
                GuidedStep.Release => 3,
                _ => 0
            };
            bool on = lit > 0 && AssistedShot.Enabled;
            instruction.EnableInClassList("sc-guided-instruction--rhythm", on);
            instruction.EnableInClassList("sc-guided-instruction--charge", on && lit == 2);
            instruction.EnableInClassList("sc-guided-instruction--release", on && lit == 3);
            if (!AssistedShot.Enabled)
            {
                rhythm?.RemoveFromHierarchy();
                return;
            }
            if (rhythm == null)
            {
                rhythm = new VisualElement { name = "guided-rally-rhythm", pickingMode = PickingMode.Ignore };
                rhythm.AddToClassList("sc-rhythm-dots");
                rhythm.AddToClassList("sc-guided-rhythm");
                for (int i = 0; i < rhythmDots.Length; i++)
                {
                    rhythmDots[i] = new VisualElement { pickingMode = PickingMode.Ignore };
                    rhythmDots[i].AddToClassList("sc-rhythm-dot");
                    rhythmDots[i].AddToClassList("sc-rhythm-dot--" + (i + 1));
                    rhythm.Add(rhythmDots[i]);
                }
            }
            if (rhythm.parent != layer) layer.Add(rhythm);
            for (int i = 0; i < rhythmDots.Length; i++) rhythmDots[i].EnableInClassList("sc-rhythm-dot--on", i < lit);
            SetVisible(rhythm, on);
            // Placed from the instruction's last layout, inside its left padding and centred on it.
            var box = instruction.layout;
            if (on && !float.IsNaN(box.width) && box.width > 0)
            {
                float height = float.IsNaN(rhythm.layout.height) || rhythm.layout.height <= 0 ? 7 : rhythm.layout.height;
                rhythm.style.left = box.xMin + 12;
                rhythm.style.top = box.center.y - height / 2;
            }
        }

        private float ControlClearance(VisualElement control)
        {
            if (control == null || control.resolvedStyle.display == DisplayStyle.None ||
                control.resolvedStyle.visibility == Visibility.Hidden || control.worldBound.yMin < root.worldBound.center.y)
                return 0;
            return root.worldBound.yMax - control.worldBound.yMin + 4;
        }

        private void Place(VisualElement marker, Vector2 screen, float dx, float dy)
        {
            var point = layer.WorldToLocal(ToPanel(screen));
            marker.style.left = point.x - dx;
            marker.style.top = point.y - dy;
        }

        private void DrawPull(MeshGenerationContext context)
        {
            var pen = context.painter2D;
            pen.lineWidth = 2;
            pen.strokeColor = Color.white;
            pen.BeginPath();
            pen.MoveTo(new Vector2(8, 0));
            pen.LineTo(new Vector2(8, 36));
            pen.MoveTo(new Vector2(2, 30));
            pen.LineTo(new Vector2(8, 36));
            pen.LineTo(new Vector2(14, 30));
            pen.Stroke();
            if (gesture == null || gesture.P <= 0) return;
            pen.strokeColor = new Color32(230, 255, 55, 255);
            pen.lineWidth = 4;
            pen.BeginPath();
            pen.MoveTo(new Vector2(8, 0));
            pen.LineTo(new Vector2(8, 36 * gesture.P));
            pen.Stroke();
        }

        private static void SetVisible(VisualElement element, bool visible)
        {
            var display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            if (element.style.display.value != display) element.style.display = display;
        }

        private static void SetText(TextElement element, string text)
        {
            if (element.text != text) element.text = text;
        }

        public void Dispose()
        {
            if (liveBall != null) liveBall.SetHidden(BallHideReason.GuidedTutorial, false);
            layer.RemoveFromHierarchy();
            if (stage != null)
            {
                stage.SetActive(false);
                UnityEngine.Object.Destroy(stage);
            }
        }
    }
}

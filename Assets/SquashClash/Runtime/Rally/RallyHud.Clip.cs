using SquashClash.Core.Localization;
using SquashClash.Core.Rally;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Visual;
using UnityEngine;
using UnityEngine.UIElements;

namespace SquashClash.Runtime.Rally
{
    // RAL-212 (spec 2026-12-21-best-point-vertical-share, section 5): «Compartir video» in the replay pill, the export layer in the card's place and the
    // notices. VIEW ONLY: it asks ClipExporter to draw and share, and listens to its Changed; it knows neither the encoder nor files.
    public sealed partial class RallyHud
    {
        private const float ClipCopiedSeconds = 2.5f;
        private ClipExporter clipExporter;
        private Button clipButton, clipCancel, clipShare, clipCopy, clipBack;
        private Label clipNotice, clipTitle, clipPercent, clipCaption, clipShareNotice;
        private VisualElement clipRow, clipLayer, clipStage, clipCreating, clipReady, clipFill;
        private Image clipPreview;
        private bool clipOpen, clipShareFailed;
        private int clipSleepBefore, clipPercentShown = -1;
        private float clipCopiedFor;
        private string clipNoticeKey;

        // Where «Copiar texto» writes (tests replace it, so a test run does not touch the clipboard).
        public System.Action<string> ClipCopy { get; set; } = text => GUIUtility.systemCopyBuffer = text;

        // In the pill: the button beside «Ver repetición» and the notice under both.
        private void BuildClipButton(VisualElement row, VisualElement buttons)
        {
            clipRow = row;
            clipButton = PlainButton(buttons, "match-result-clip", Loc.Get("clip.share"), OpenClip);
            clipButton.AddToClassList("sc-clip-button");
            TouchTarget.Extend(clipButton, true);
            clipButton.style.display = DisplayStyle.None;
            clipNotice = Text("", "sc-clip-notice"); clipNotice.name = "match-clip-notice"; clipNotice.style.display = DisplayStyle.None;
            row.Add(clipNotice);
        }

        private void BuildClipLayer(VisualElement top)
        {
            clipLayer = new VisualElement { name = "match-clip", pickingMode = PickingMode.Position };
            clipLayer.AddToClassList("sc-clip-layer"); clipLayer.style.display = DisplayStyle.None; top.Add(clipLayer);
            app.GetComponent<SafeAreaLayout>()?.Fit(clipLayer, float.NaN, 8);
            // The preview takes the height that is left, 9:16.
            clipStage = ClipBox(clipLayer, "match-clip-stage", "sc-clip-stage");
            clipPreview = new Image { name = "match-clip-preview", pickingMode = PickingMode.Ignore, scaleMode = ScaleMode.ScaleToFit };
            clipPreview.AddToClassList("sc-clip-preview"); clipStage.Add(clipPreview);
            clipStage.RegisterCallback<GeometryChangedEvent>(_ => SizeClipPreview());

            clipCreating = ClipBox(clipLayer, "match-clip-creating", "sc-clip-panel");
            var heading = ClipBox(clipCreating, "match-clip-heading", "sc-clip-heading");
            clipTitle = ClipLabel(heading, "match-clip-title", "sc-clip-heading-title");
            clipPercent = ClipLabel(heading, "match-clip-percent", "sc-clip-percent");
            var bar = ClipBox(clipCreating, "match-clip-bar", "sc-clip-bar");
            clipFill = ClipBox(bar, "match-clip-bar-fill", "sc-clip-bar-fill");
            clipCancel = TouchTarget.Extend(PlainButton(clipCreating, "match-clip-cancel", "", CancelClip));

            clipReady = ClipBox(clipLayer, "match-clip-ready", "sc-clip-panel");
            clipCaption = ClipLabel(clipReady, "match-clip-caption", "sc-clip-caption");
            clipShareNotice = ClipLabel(clipReady, "match-clip-share-notice", "sc-clip-share-notice");
            clipShare = PlainButton(clipReady, "match-clip-share", "", ShareClip);
            clipShare.AddToClassList("sc-clip-share"); clipShare.AddToClassList("sc-button--primary");
            var actions = ClipBox(clipReady, "match-clip-actions", "sc-clip-actions");
            clipCopy = TouchTarget.Extend(PlainButton(actions, "match-clip-copy", "", CopyClipText));
            clipBack = PlainButton(actions, "match-clip-back", "", CloseClipLayer);
            clipBack.AddToClassList("sc-clip-back");
            TouchTarget.Extend(clipBack);
        }

        private static VisualElement ClipBox(VisualElement parent, string name, string style)
        {
            var box = new VisualElement { name = name, pickingMode = PickingMode.Ignore };
            box.AddToClassList(style); parent.Add(box);
            return box;
        }

        private Label ClipLabel(VisualElement parent, string name, string style)
        {
            var label = Text("", style); label.name = name; parent.Add(label);
            return label;
        }

        private void ResolveClip()
        {
            if (clipExporter != null) return;
            clipExporter = app.GetComponent<ClipExporter>();
            if (clipExporter != null) clipExporter.Changed += OnClipChanged;
        }
        private void UnhookClip() { if (clipExporter != null) clipExporter.Changed -= OnClipChanged; }

        // Called by RefreshReplay: the button shows and works like «Ver repetición», and only with an encoder.
        private void RefreshClip(bool eligible, bool ready)
        {
            ResolveClip();
            // The Demo switched on over an open layer: there is no clip of the autopilot.
            if (clipOpen && (rally.Autopilot || autopilotSeen)) LeaveClip();
            bool offered = eligible && clipExporter != null && clipExporter.Available;
            SetDisplay(clipButton, offered);
            clipRow.EnableInClassList("sc-replay-row--clip", offered);
            if (offered)
            {
                clipButton.SetEnabled(ready);
                SetText(clipButton, Loc.Get("clip.share"));
                SetText(replayButton, ReplayOpenText);
            }
            SetText(clipNotice, clipNoticeKey != null ? Loc.Get(clipNoticeKey) : "");
            SetDisplay(clipNotice, offered && clipNoticeKey != null);
            if (clipOpen) ShowClipState();
        }

        private static void SetDisplay(VisualElement element, bool shown)
        {
            var display = shown ? DisplayStyle.Flex : DisplayStyle.None;
            if (element.style.display.keyword == StyleKeyword.Null || element.style.display.value != display) element.style.display = display;
        }
        private static void SetText(TextElement element, string text) { if (element.text != text) element.text = text; }

        private void OpenClip()
        {
            ReplayState(out _, out bool ready);
            if (!ready || clipExporter == null || !clipExporter.Available) return;
            clipNoticeKey = null; clipShareFailed = false; clipCopiedFor = 0;
            var tally = replayRecorder.Tally;
            // The screen stays awake while the layer is open. Set before the export, which keeps what it finds and puts it back when drawing ends.
            clipSleepBefore = Screen.sleepTimeout; Screen.sleepTimeout = SleepTimeout.NeverSleep;
            bool reopen = clipExporter.State == ClipState.Ready && clipExporter.Point == tally.PointNumber;
            if (!reopen)
            {
                string kind = tally.Kind == BestPointKind.LongestRally ? "longest" : "best"; int point = tally.PointNumber, shots = tally.Shots;
                if (!clipExporter.Export()) { Screen.sleepTimeout = clipSleepBefore; clipNoticeKey = "clip.error.general"; return; }
                app.UserEvents?.BeginClip(kind, point, shots);
            }
            clipOpen = true;
            // Like the replay's layer: under the header, whose buttons stay usable.
            var head = clipLayer.parent.Q("boot-header");
            if (head != null && !float.IsNaN(head.worldBound.yMax)) clipLayer.style.top = head.worldBound.yMax - clipLayer.parent.worldBound.yMin + 8;
            result.style.display = DisplayStyle.None; clipLayer.style.display = DisplayStyle.Flex;
            clipPreview.image = clipExporter.Preview;
            clipPercentShown = -1;
            ShowClipState();
            replayKey = -1;
        }

        private void ShowClipState()
        {
            var state = clipExporter.State;
            bool ready = state == ClipState.Ready || state == ClipState.Sharing;
            SetDisplay(clipCreating, !ready);
            SetDisplay(clipReady, ready);
            if (ready)
            {
                SetText(clipCaption, ClipText.Caption(clipExporter.Kind, clipExporter.Shots));
                SetText(clipShare, Loc.Get("clip.share"));
                SetText(clipCopy, Loc.Get(clipCopiedFor > 0 ? "clip.copied" : "clip.copy"));
                SetText(clipBack, Loc.Get("clip.back"));
                SetText(clipShareNotice, clipShareFailed ? Loc.Get("result.shareUnavailable") : "");
                SetDisplay(clipShareNotice, clipShareFailed);
                clipShare.SetEnabled(state == ClipState.Ready);
                return;
            }
            SetText(clipTitle, Loc.Get("clip.creating"));
            SetText(clipCancel, Loc.Get("clip.cancel"));
            // Frames the encoder took: 100 % is «Listo», when the file is closed.
            int percent = Mathf.Clamp(Mathf.FloorToInt(clipExporter.Progress * 100f), 0, 99);
            if (percent == clipPercentShown) return;
            clipPercentShown = percent;
            clipPercent.text = Loc.Current == Language.English ? percent + "%" : percent + " %";
            clipFill.style.width = Length.Percent(percent);
        }

        private void SizeClipPreview()
        {
            var room = clipStage.contentRect;
            if (float.IsNaN(room.width) || room.width <= 0 || room.height <= 0) return;
            float height = Mathf.Min(room.height, room.width * 16f / 9f);
            var size = new Vector2(Mathf.Floor(height * 9f / 16f), Mathf.Floor(height));
            if (Mathf.Approximately(clipPreview.style.width.value.value, size.x) && Mathf.Approximately(clipPreview.style.height.value.value, size.y)) return;
            clipPreview.style.width = size.x; clipPreview.style.height = size.y;
        }

        private void OnClipChanged()
        {
            var state = clipExporter.State;
            var metrics = app.UserEvents;
            if (state == ClipState.Ready)
            {
                metrics?.ClipResult("ready", clipExporter.ExportMs);
                if (clipExporter.Shared) metrics?.ClipShared();
            }
            else if (state == ClipState.Cancelled) { metrics?.ClipResult("cancelled", clipExporter.ExportMs); metrics?.EndClip(); }
            else if (state == ClipState.Failed)
            {
                var error = clipExporter.Error;
                metrics?.ClipResult(error == ClipError.DiskFull ? "disk" : error == ClipError.Interrupted ? "interrupted" : "other", clipExporter.ExportMs);
                metrics?.EndClip();
                clipNoticeKey = error == ClipError.DiskFull ? "clip.error.disk" : error == ClipError.Interrupted ? "clip.error.interrupted" : "clip.error.general";
            }
            // Discarded: the result was left, a finished clip's line can be written.
            else if (state == ClipState.Idle) metrics?.EndClip();

            if (!clipOpen) return;
            if (state == ClipState.Cancelled || state == ClipState.Failed || state == ClipState.Idle) CloseClipLayer();
            else ShowClipState();
        }

        private void CancelClip() { if (clipOpen) clipExporter.Cancel(); }

        private void ShareClip()
        {
            if (!clipOpen || clipExporter.State != ClipState.Ready) return;
            clipShareFailed = false;
            if (!clipExporter.Share()) clipShareFailed = true;
            ShowClipState();
        }

        private void CopyClipText()
        {
            if (!clipOpen) return;
            ClipCopy(ClipText.Caption(clipExporter.Kind, clipExporter.Shots));
            clipCopiedFor = ClipCopiedSeconds;
            ShowClipState();
        }

        private void TickClip(float dt)
        {
            if (clipCopiedFor <= 0) return;
            clipCopiedFor -= dt;
            if (clipCopiedFor <= 0 && clipOpen) ShowClipState();
        }

        // «Volver», a cancel or a failure: the card comes back as it was. A finished clip stays for the pill's button.
        private void CloseClipLayer()
        {
            if (!clipOpen) return;
            clipOpen = false;
            Screen.sleepTimeout = clipSleepBefore;
            clipPreview.image = null;
            clipLayer.style.display = DisplayStyle.None;
            result.style.display = resultShown > 0 && rally.Active && rally.Phase == RallyPhase.MatchOver ? DisplayStyle.Flex : DisplayStyle.None;
            replayKey = -1;
        }

        // The result screen is left (or the Demo takes it): no notice, no layer and no file.
        private void LeaveClip()
        {
            clipNoticeKey = null;
            // Discard first: the exporter puts back the sleep value it found (the HUD's NeverSleep), then the layer puts back the original one.
            clipExporter?.Discard();
            CloseClipLayer();
        }
    }
}

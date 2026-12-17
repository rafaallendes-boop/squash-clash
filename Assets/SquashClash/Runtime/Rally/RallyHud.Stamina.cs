using SquashClash.Core.Localization;
using SquashClash.Core.Rally;
using SquashClash.Runtime.App;
using UnityEngine;
using UnityEngine.UIElements;

namespace SquashClash.Runtime.Rally
{
    public sealed partial class RallyHud
    {
        private Label staminaNote;
        private MatchScore staminaMatch;
        private StaminaHint staminaHint = new StaminaHint();
        private SafeAreaLayout staminaSafeArea;
        private ResumeOverlay staminaResume;

        internal void BeginStaminaMatch(MatchScore match)
        {
            staminaMatch = match;
            staminaHint = new StaminaHint();
        }

        private void BuildStaminaNote(VisualElement root)
        {
            staminaSafeArea = app.GetComponent<SafeAreaLayout>();
            staminaResume = app.GetComponent<ResumeOverlay>();
            staminaNote = Text(Loc.Get("hint.stamina"), "sc-stamina-hint");
            staminaNote.name = "rally-stamina-hint";
            staminaNote.pickingMode = PickingMode.Ignore;
            staminaNote.style.display = DisplayStyle.None;
            root.Add(staminaNote);
        }

        private void RefreshStaminaNote(bool serveGuide, bool paused)
        {
            var match = rally.Match;
            bool eligibleMatch = match != null && rally.Active && ReferenceEquals(match, staminaMatch) &&
                !rally.Autopilot;
            if (!eligibleMatch) staminaMatch = null;
            bool clear = eligibleMatch && energyOn && !serveGuide && Hints.Shown == null &&
                !VsPlateVisible && !replayOpen && resultShown == 0;
            if (clear && rally.Phase == RallyPhase.PointOver && rally.LastPoint.HasValue)
            {
                string text = Loc.Get("hint.stamina");
                if (staminaNote.text != text) staminaNote.text = text;
                clear = PlaceStaminaNote();
            }
            bool foreground = app.DevHasInputFocus;
            staminaHint.Observe(match, rally.FatigueSettings, rally.HumanEnergy, rally.Phase, eligibleMatch,
                rally.LastPoint.HasValue, clear, foreground, paused || PausedByPlayer, !foreground || staminaResume?.IsVisible == true);
            var display = staminaHint.Visible ? DisplayStyle.Flex : DisplayStyle.None;
            if (staminaNote.style.display.value != display) staminaNote.style.display = display;
        }

        private bool PlaceStaminaNote()
        {
            var root = staminaNote.parent;
            var bounds = root.worldBound;
            var track = humanBar.Track.worldBound;
            if (!(bounds.width > 0 && bounds.height > 0 && track.width > 0 && track.height > 0)) return false;
            float left = bounds.xMin + staminaSafeArea.Left + 8;
            float right = bounds.xMax - staminaSafeArea.Right - 8;
            float width = Mathf.Min(290, right - left);
            if (width <= 20) return false;
            float x = Mathf.Clamp(track.xMin, left, right - width);
            float y = Mathf.Max(track.yMax, header.worldBound.yMax) + 5;
            const float padding = 10;
            float height = staminaNote.MeasureTextSize(staminaNote.text, width - 2 * padding, VisualElement.MeasureMode.Exactly,
                0, VisualElement.MeasureMode.Undefined).y + 2 * padding;
            if (!(height > 2 * padding)) return false;
            if (new Rect(x, y, width, height).Overlaps(bannerCard.worldBound)) y = bannerCard.worldBound.yMax + 5;
            if (y + height > bounds.yMax - staminaSafeArea.Bottom - 8) return false;
            staminaNote.style.left = x - bounds.xMin;
            staminaNote.style.top = y - bounds.yMin;
            staminaNote.style.width = width;
            return true;
        }
    }
}

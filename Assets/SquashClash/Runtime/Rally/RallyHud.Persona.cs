using SquashClash.Core.Localization;
using SquashClash.Core.Rally;
using UnityEngine;
using UnityEngine.UIElements;

namespace SquashClash.Runtime.Rally
{
    // Boss notices (spec 2026-12-22-jefes-personalidad, §4.3): one line in the pause between points, and one on the result card. View only.
    public sealed partial class RallyHud
    {
        private const float PersonaNoteWidth = 320, PersonaNoteGap = 5, PersonaNotePadX = 12, PersonaNotePadY = 8, PersonaNoteBorder = 3;
        private Label personaNote, resultPersona;
        private readonly PersonaTally personaTally = new PersonaTally();
        // Decided when the point ends; shown only during that point's pause.
        private string personaKey = "";
        private int personaPoint;
        private bool personaCounted;
        private VisualElement[] personaObstacles;

        private void BuildPersonaNote(VisualElement root)
        {
            personaNote = Text("", "sc-persona-note");
            personaNote.name = "rally-persona-note";
            personaNote.pickingMode = PickingMode.Ignore;
            personaNote.style.display = DisplayStyle.None;
            root.Add(personaNote);
        }

        private void ResetPersona()
        {
            personaTally.Reset();
            personaKey = "";
        }

        private void OnPersonaPointEnded(PlayerId? winner, string cause, string bounce)
        {
            personaKey = "";
            var id = rally.PersonaId;
            if (id == RivalPersonaId.None) return;
            bool weak = PersonaNotice.IsWeakSpot(id, rally.PersonaMode, winner, cause, bounce);
            personaTally.OnPoint(weak);
            if (!rally.TryNextPersona(out var next, out int game)) return;
            personaKey = PersonaNotice.Key(id, rally.PersonaMode, rally.PersonaGame, next, game, weak, personaTally.NoticesShown);
            personaPoint = rally.PointsPlayed;
            personaCounted = false;
        }

        // Called after the stamina note, which wins: one note at a time.
        private void RefreshPersonaNote(bool paused)
        {
            bool show = personaKey.Length > 0 && rally.Active && rally.PersonaRivalName != null && rally.Phase == RallyPhase.PointOver &&
                rally.PointsPlayed == personaPoint && !rally.Autopilot && !paused && !PausedByPlayer && staminaResume?.IsVisible != true &&
                !VsPlateVisible && !replayOpen && !clipOpen && resultShown <= 0 && !staminaHint.Visible;
            if (show)
            {
                string text = PersonaNotice.Text(personaKey, rally.PersonaRivalName);
                if (personaNote.text != text) personaNote.text = text;
                show = PlacePersonaNote();
            }
            var display = show ? DisplayStyle.Flex : DisplayStyle.None;
            if (personaNote.style.display.value != display) personaNote.style.display = display;
            if (show && !personaCounted) { personaCounted = true; personaTally.OnShown(personaKey); }
        }

        // The first gap under the header that is clear of the score card, the point card, the serve guide and «Seguir».
        private bool PlacePersonaNote()
        {
            var root = personaNote.parent;
            var bounds = root.worldBound;
            var safe = serveGuideSafeArea;
            if (!(bounds.width > 0 && bounds.height > 0 && header.worldBound.height > 0)) return false;
            // A card that is up but not laid out yet would be read as free space: wait for it.
            if (banner.style.display.value == DisplayStyle.Flex && !(bannerCard.worldBound.height > 0)) return false;
            if (rally.HumanServePause && !(serveGuideDrive.worldBound.height > 0)) return false;
            if (RefereeShown.Length > 0 && !(referee.ElementAt(0).worldBound.height > 0)) return false;
            float left = bounds.xMin + safe.Left + 8, right = bounds.xMax - safe.Right - 8;
            float width = Mathf.Min(PersonaNoteWidth, right - left);
            float inner = width - 2 * PersonaNotePadX - PersonaNoteBorder;
            if (inner <= 0) return false;
            float height = personaNote.MeasureTextSize(personaNote.text, inner, VisualElement.MeasureMode.Exactly,
                0, VisualElement.MeasureMode.Undefined).y + 2 * PersonaNotePadY;
            if (!(height > 2 * PersonaNotePadY)) return false;
            var at = new Rect(left + (right - left - width) / 2, header.worldBound.yMax + PersonaNoteGap, width, height);
            if (personaObstacles == null)
                personaObstacles = new[] { referee.ElementAt(0), bannerCard, serveGuideLine, serveGuideLob, serveGuideDrive, guideHint, next };
            for (bool moved = true; moved;)
            {
                moved = false;
                foreach (var obstacle in personaObstacles)
                {
                    if (!OnScreen(obstacle) || !at.Overlaps(obstacle.worldBound)) continue;
                    at.y = obstacle.worldBound.yMax + PersonaNoteGap;
                    moved = true;
                }
            }
            if (at.yMax > bounds.yMax - safe.Bottom - 8) return false;
            personaNote.style.left = at.x - bounds.xMin;
            personaNote.style.top = at.y - bounds.yMin;
            personaNote.style.width = width;
            return true;
        }

        // Inline display first: it is true this frame, while the layout of a box just hidden is still the old one.
        private static bool OnScreen(VisualElement element)
        {
            for (var e = element; e != null; e = e.parent)
                if (e.style.display.value == DisplayStyle.None) return false;
            return element.worldBound.width > 0 && element.worldBound.height > 0;
        }

        // The result card's line, in the card only while it says something (as the career line).
        private void ShowPersonaLine(bool humanWon)
        {
            string scout = rally.PersonaScout;
            string key = scout == null || autopilotSeen || rally.Autopilot ? "" : personaTally.ResultKey(rally.PersonaId, humanWon);
            if (key.Length == 0) { resultPersona?.RemoveFromHierarchy(); return; }
            if (resultPersona == null) { resultPersona = Text("", "sc-result-record"); resultPersona.name = "match-result-persona"; }
            // In the circuit «la revancha» is the week's one, which may be gone.
            resultPersona.text = humanWon ? Loc.Format(key, personaTally.WeakPoints) :
                Loc.Format(app.FirstRun?.CircuitPlaying >= 0 ? "circuit.advice" : key, scout);
            if (resultPersona.parent == null) resultRecord.parent.Insert(resultRecord.parent.IndexOf(resultRecord) + 1, resultPersona);
        }
    }
}

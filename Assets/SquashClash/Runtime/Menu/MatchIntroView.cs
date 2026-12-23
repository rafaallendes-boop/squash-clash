using System;
using System.Collections.Generic;
using SquashClash.Core.Rally;
using UnityEngine;
using UnityEngine.UIElements;

namespace SquashClash.Runtime.Menu
{
    // The «VS» screen before a match (spec 2026-12-21-match-intro-vs-psa §3): two halves, the band, the T, the names and the bars,
    // drawn at the moment of the intro's timeline. The layer takes the touch while it presents and lets it through while the halves
    // part. It holds no state of the match.
    public sealed class MatchIntroView
    {
        // Off, a match starts as it did before the intro. Not saved.
        public static bool On { get; set; } = true;

        private const float Side = 16, Gutter = 10;

        internal VisualElement View { get; }
        // What the safe area pads: everything a player reads.
        internal VisualElement Content { get; }
        // Where the figures are drawn.
        internal VisualElement Scene { get; }

        // What leaves with each half when they part, and what fades because it sits on the seam.
        private readonly List<VisualElement> home = new List<VisualElement>(), away = new List<VisualElement>(), seam = new List<VisualElement>();
        private readonly Label place, format, playerName, playerDetail, rivalFirst, rivalName, rivalDetail, quote, versus, skip;
        private readonly Image[] pictures = new Image[2];
        private readonly VisualElement[] service = new VisualElement[2], middle = new VisualElement[2], sides = new VisualElement[2];
        private readonly Label[] barLabels = new Label[3];
        private readonly VisualElement[,] bars = new VisualElement[3, 2];
        private readonly VisualElement names;
        private MatchIntroCard card;

        internal MatchIntroView(Action tapped)
        {
            View = new VisualElement { name = "match-intro" };
            View.styleSheets.Add(Resources.Load<StyleSheet>("Visual/MatchIntro"));
            View.AddToClassList("sc-intro");
            View.style.display = DisplayStyle.None;
            // A click comes on release, so the tap that skips never reaches the court.
            View.RegisterCallback<ClickEvent>(evt => { evt.StopPropagation(); tapped(); });

            home.Add(Box(View, "match-intro-home", "sc-intro-half", "sc-intro-half--home"));
            away.Add(Box(View, "match-intro-away", "sc-intro-half", "sc-intro-half--away"));
            Content = Box(View, "match-intro-content", "sc-intro-content");

            var band = Box(Content, "match-intro-band", "sc-intro-band");
            place = Text(band, "match-intro-place", "sc-intro-band-label");
            format = Text(band, "match-intro-format", "sc-intro-band-label");
            home.Add(place); away.Add(format);

            Scene = Box(Content, "match-intro-scene", "sc-intro-scene");
            for (int i = 0; i < 2; i++)
            {
                string half = i == 0 ? "home" : "away";
                var list = i == 0 ? home : away;
                var window = Box(Scene, "match-intro-window-" + half, "sc-intro-window", "sc-intro-window--" + half);
                pictures[i] = new Image { name = "match-intro-picture-" + half, scaleMode = ScaleMode.StretchToFill, pickingMode = PickingMode.Ignore };
                pictures[i].AddToClassList("sc-intro-picture");
                window.Add(pictures[i]);
                service[i] = Box(Scene, "match-intro-service-" + half, "sc-intro-service", "sc-intro-service--" + half);
                list.Add(window); list.Add(service[i]);
            }

            var lower = Box(Content, "match-intro-lower", "sc-intro-lower");
            for (int i = 0; i < 2; i++)
            {
                string half = i == 0 ? "home" : "away";
                middle[i] = Box(lower, "match-intro-middle-" + half, "sc-intro-middle", "sc-intro-middle--" + half);
                (i == 0 ? home : away).Add(middle[i]);
            }
            names = Box(lower, "match-intro-names", "sc-intro-names");
            sides[0] = Box(names, "match-intro-player", "sc-intro-side", "sc-intro-side--home");
            playerName = Text(sides[0], "match-intro-player-name", "sc-intro-name");
            playerDetail = Text(sides[0], "match-intro-player-detail", "sc-intro-detail");
            sides[1] = Box(names, "match-intro-rival", "sc-intro-side", "sc-intro-side--away");
            rivalFirst = Text(sides[1], "match-intro-rival-first", "sc-intro-first");
            rivalName = Text(sides[1], "match-intro-rival-name", "sc-intro-name");
            rivalDetail = Text(sides[1], "match-intro-rival-detail", "sc-intro-detail");
            home.Add(sides[0]); away.Add(sides[1]);
            quote = Text(lower, "match-intro-quote", "sc-intro-quote");
            seam.Add(quote);

            for (int i = 0; i < 3; i++)
            {
                var row = Box(lower, "match-intro-bar-" + i, "sc-intro-bar-row");
                barLabels[i] = Text(row, "match-intro-bar-" + i + "-label", "sc-intro-bar-label");
                seam.Add(barLabels[i]);
                for (int s = 0; s < 2; s++)
                {
                    bars[i, s] = Box(row, "match-intro-bar-" + i + (s == 0 ? "-player" : "-rival"), "sc-intro-bar",
                        s == 0 ? "sc-intro-bar--home" : "sc-intro-bar--away");
                    (s == 0 ? home : away).Add(bars[i, s]);
                }
            }

            var cross = Box(lower, "match-intro-cross", "sc-intro-cross");
            versus = Text(cross, "match-intro-vs", "sc-intro-vs");
            seam.Add(versus);
            skip = Text(Content, "match-intro-skip", "sc-intro-skip");
            seam.Add(skip);
        }

        private static VisualElement Box(VisualElement parent, string name, params string[] classes)
        {
            var box = new VisualElement { name = name, pickingMode = PickingMode.Ignore };
            foreach (var cls in classes) box.AddToClassList(cls);
            parent.Add(box);
            return box;
        }

        private static Label Text(VisualElement parent, string name, string cls)
        {
            var label = new Label { name = name, pickingMode = PickingMode.Ignore };
            label.AddToClassList(cls);
            parent.Add(label);
            return label;
        }

        // accent: the colour of the T's lines, a career chapter's; the classic copper without it.
        internal void Show(MatchIntroCard shown, Color? accent = null)
        {
            card = shown;
            place.text = card.Place;
            format.text = card.Format;
            playerName.text = card.Player.Name;
            playerDetail.text = card.Player.Detail;
            Optional(rivalFirst, card.Rival.FirstName);
            rivalName.text = card.Rival.Name;
            rivalDetail.text = card.Rival.Detail;
            Optional(quote, card.Quote);
            versus.text = card.Versus;
            skip.text = card.Skip;
            for (int i = 0; i < barLabels.Length; i++) barLabels[i].text = card.Bars[i].Label;
            // A career rival has a given name over the surname, and a sub-boss a line under both (§3.3).
            names.EnableInClassList("sc-intro-names--own", !string.IsNullOrEmpty(card.Rival.FirstName));
            Scene.EnableInClassList("sc-intro-scene--quoted", !string.IsNullOrEmpty(card.Quote));
            var line = accent.HasValue ? new StyleColor(accent.Value) : new StyleColor(StyleKeyword.Null);
            for (int i = 0; i < 2; i++) service[i].style.backgroundColor = middle[i].style.backgroundColor = line;
            playerName.style.fontSize = StyleKeyword.Null;
            SetScene(null);
            Move(0);
            View.pickingMode = PickingMode.Position;
            View.style.display = DisplayStyle.Flex;
            if (View.parent != null) View.BringToFront();
        }

        private static void Optional(Label label, string text)
        {
            label.text = text;
            label.style.display = string.IsNullOrEmpty(text) ? DisplayStyle.None : DisplayStyle.Flex;
        }

        internal void SetScene(Texture texture)
        {
            foreach (var picture in pictures)
            {
                picture.image = texture;
                picture.style.visibility = texture == null ? Visibility.Hidden : Visibility.Visible;
            }
        }

        // The picture of the timeline's moment (§3.5).
        internal void Paint(MatchIntroTimeline timeline)
        {
            if (card == null) return;
            TextFit.Line(playerName, playerName.text);
            bool presenting = timeline.State == MatchIntroState.Presenting;
            View.pickingMode = presenting ? PickingMode.Position : PickingMode.Ignore;
            for (int i = 0; i < 2; i++)
            {
                service[i].style.width = Length.Percent(50 * timeline.ServiceLine);
                middle[i].style.height = Length.Percent(100 * timeline.HalfCourtLine);
                sides[i].style.opacity = timeline.Names;
            }
            float width = View.layout.width, column = width > 0 ? width / 2 - Side - Gutter : 0;
            for (int i = 0; i < barLabels.Length; i++)
            {
                float grown = timeline.Bar(i);
                bars[i, 0].style.width = column * card.Bars[i].Player / 100f * grown;
                bars[i, 1].style.width = column * card.Bars[i].Rival / 100f * grown;
                barLabels[i].style.opacity = grown;
            }
            Move(timeline.Doors);
            float seen = 1 - Mathf.Clamp01(timeline.Doors * 3);
            foreach (var element in seam)
                if (element == versus)
                {
                    versus.style.opacity = timeline.VsDrop * seen;
                    float scale = timeline.VsScale;
                    versus.style.scale = new Scale(new Vector3(scale, scale, 1));
                }
                // A bar's name comes in with its bar and leaves with the seam.
                else if (!presenting) element.style.opacity = seen;
                else if (!(element is Label label) || Array.IndexOf(barLabels, label) < 0) element.style.opacity = 1;
        }

        // 0 closed, 1 each half gone past its edge.
        private void Move(float doors)
        {
            float width = View.layout.width, far = width > 0 ? doors * width / 2 : 0;
            foreach (var element in home) element.style.translate = new Translate(-far, 0);
            foreach (var element in away) element.style.translate = new Translate(far, 0);
        }

        internal void Hide()
        {
            card = null;
            SetScene(null);
            View.style.display = DisplayStyle.None;
        }
    }
}

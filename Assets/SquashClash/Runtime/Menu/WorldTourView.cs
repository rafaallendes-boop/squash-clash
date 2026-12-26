using SquashClash.Runtime.App;
using System;
using SquashClash.Core.Court;
using SquashClash.Core.Localization;
using SquashClash.Core.Rally;
using UnityEngine;
using UnityEngine.UIElements;
using static SquashClash.Runtime.Menu.WorldTourText;

namespace SquashClash.Runtime.Menu
{
    // A single scrolling itinerary. The current chapter, upcoming rival and travel condition
    // are selected from saved IDs each time the menu opens, including after a content update.
    internal sealed class WorldTourView
    {
        private sealed class Destination
        {
            internal VisualElement Hero;
            internal Label Name, Status, Tagline, Count;
        }

        private sealed class Stage
        {
            internal VisualElement Mark, Cups, Lock;
            internal Button Play;
            internal Label Rival, Event, Details, Goals, Scout, Action;
            internal int Mask;
        }

        private readonly WorldTourCatalog catalog;
        private readonly Action<int> play;
        private readonly Destination[] destinations;
        private readonly Stage[] stages;
        private readonly ScrollView scroll;
        private readonly Label total, lead, prompt;
        private readonly Button back, pending, replay, cancel;
        private int focus, suggestion;
        private bool pressed, dragged, focusPending, writable;
        private Vector2 pressAt;
        internal static string SaveError => Local("No se pudo guardar. Tu progreso está protegido.", "Unable to save. Your progress is protected.");

        internal WorldTourView(VisualElement page, WorldTourCatalog catalog,
            Func<VisualElement, string, string, Action, Button> add, Action close, Action<int> play)
        {
            this.catalog = catalog;
            this.play = play;
            destinations = new Destination[catalog.Tours.Count];
            stages = new Stage[catalog.Stages.Count];
            page.styleSheets.Add(Resources.Load<StyleSheet>("Visual/WorldTour"));
            var header = Box(page, "world-heading", "wt-header");
            Caption(header, "career-title", "wt-title").text = Title;
            var trophy = Box(header, "world-trophy", "wt-trophy");
            trophy.generateVisualContent += ctx => WorldTourArt.Cups(ctx, 1, 0, 1);
            total = Caption(header, "career-progress", "wt-total");
            var meter = Box(page, "career-meter", "wt-meter");
            lead = Caption(page, "career-lead", "wt-lead");
            scroll = new ScrollView(ScrollViewMode.Vertical) { name = "career-scroll",
                horizontalScrollerVisibility = ScrollerVisibility.Hidden, verticalScrollerVisibility = ScrollerVisibility.Hidden,
                scrollDecelerationRate = 0f, touchScrollBehavior = ScrollView.TouchScrollBehavior.Clamped };
            page.Add(scroll);
            scroll.RegisterCallback<GeometryChangedEvent>(_ => ScrollToFocus());
            scroll.contentContainer.RegisterCallback<GeometryChangedEvent>(_ => ScrollToFocus());
            scroll.RegisterCallback<PointerDownEvent>(e =>
            {
                focusPending = false;
                pressAt = e.position;
                pressed = true;
                dragged = false;
            }, TrickleDown.TrickleDown);
            scroll.RegisterCallback<PointerUpEvent>(_ => pressed = false, TrickleDown.TrickleDown);
            scroll.RegisterCallback<PointerCancelEvent>(_ => pressed = dragged = false, TrickleDown.TrickleDown);
            scroll.RegisterCallback<WheelEvent>(_ => focusPending = false, TrickleDown.TrickleDown);
            var route = Box(scroll, "world-route", "wt-route");
            for (int t = 0; t < destinations.Length; t++)
            {
                var tour = catalog.Tours[t];
                var accent = WorldTourArt.Accent(tour);
                var segment = Box(meter, "career-marks-" + (t + 1), "wt-segment");
                var dest = destinations[t] = new Destination();
                string id = "career-chapter-" + (t + 1);
                var hero = dest.Hero = Box(route, id, "wt-hero");
                hero.generateVisualContent += ctx => WorldTourArt.Horizon(ctx, tour);
                dest.Status = Caption(hero, id + "-status", "wt-kicker");
                dest.Status.style.color = accent;
                dest.Name = Caption(hero, id + "-name", "wt-name");
                dest.Count = Caption(hero, id + "-count", "wt-count");
                dest.Tagline = Caption(hero, id + "-story", "wt-story");
                for (int j = 0; j < tour.Count; j++)
                {
                    int index = tour.FirstIndex + j;
                    var stage = stages[index] = new Stage();
                    var match = catalog.Stages[index].Match;
                    string number = (index + 1).ToString();
                    stage.Mark = Box(segment, "career-mark-" + number, "sc-career-mark");
                    string key = "career-stage-" + number;
                    var button = stage.Play = add(route, key, "", () => { if (!dragged) play(index); });
                    button.AddToClassList("wt-stage");
                    button.EnableInClassList("wt-boss", match.IsBoss);
                    button.RegisterCallback<PointerMoveEvent>(e =>
                    {
                        const float slop = FirstRunFlow.CareerDragSlop;
                        if (pressed && ((Vector2)e.position - pressAt).sqrMagnitude > slop * slop) dragged = true;
                    });
                    button.RegisterCallback<PointerUpEvent>(_ => pressed = dragged = false);
                    var row = Box(button, key + "-row", "wt-row");
                    var position = Caption(row, key + "-number", "wt-number");
                    position.text = (index + 1).ToString("00");
                    position.style.color = accent;
                    stage.Rival = Caption(row, key + "-rival", "wt-rival");
                    stage.Action = Caption(row, "world-action-" + number, "wt-play");
                    stage.Lock = Box(row, "world-lock-" + number, "wt-lock");
                    stage.Lock.generateVisualContent += WorldTourArt.Lock;
                    stage.Cups = Box(row, key + "-cups", "wt-cups");
                    stage.Cups.generateVisualContent += ctx => WorldTourArt.Cups(ctx, stage.Mask);
                    stage.Event = Caption(button, key + "-event", "wt-event");
                    stage.Details = Caption(button, key + "-details", "wt-details");
                    stage.Goals = Caption(button, "world-goals-" + number, "wt-goals");
                    stage.Scout = Caption(button, key + "-scout", "wt-scout");
                    stage.Play.style.borderLeftColor = accent;
                }
            }
            prompt = Caption(page, "career-restart-confirm", "wt-prompt");
            var foot = Box(page, "career-foot", "wt-foot");
            back = add(foot, "career-back", "", close);
            // Retain the legacy action identifiers for the replay shortcut and its confirmation.
            pending = add(foot, "career-restart", "", () => ShowReplay(true));
            replay = add(foot, "career-restart-yes", "", () => this.play(suggestion));
            cancel = add(foot, "career-restart-no", "", () => ShowReplay(false));
            replay.AddToClassList("wt-primary");
            pending.AddToClassList("wt-primary");
            foreach (var button in new[] { back, pending, replay, cancel }) TouchTarget.Extend(button);
        }

        private static VisualElement Box(VisualElement parent, string name, string style)
        {
            var box = new VisualElement { name = name, pickingMode = PickingMode.Ignore };
            box.AddToClassList(style);
            parent.Add(box);
            return box;
        }

        private static Label Caption(VisualElement parent, string name, string style)
        {
            var label = new Label { name = name, pickingMode = PickingMode.Ignore };
            label.AddToClassList(style);
            parent.Add(label);
            return label;
        }

        private static void Visible(VisualElement item, bool show) => item.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;

        internal void Show(WorldTourProgress progress, bool saved)
        {
            pressed = dragged = false;
            writable = saved;
            int availableCups = 0;
            int gate = FirstRunFlow.FirstLockedTour(progress);
            lead.text = !saved ? SaveError : gate >= 0 ? Gate(catalog, progress, gate) :
                Local("Todos los destinos abiertos", "All destinations unlocked");
            focus = suggestion = -1;
            for (int i = 0; i < stages.Length; i++)
            {
                var stage = stages[i];
                stage.Mask = progress.Cups(i);
                availableCups += 3 - Count(stage.Mask);
                if (!progress.IsOpen(i)) continue;
                if (stage.Mask == 0 && focus < 0) focus = i;
                if (stage.Mask > 0 && stage.Mask != 7 && suggestion < 0) suggestion = i;
            }
            // Retired awards remain in both the total and the attainable maximum.
            total.text = progress.TotalCups + "/" + (progress.TotalCups + availableCups);
            if (focus < 0) focus = suggestion >= 0 ? suggestion : 0;
            for (int t = 0; t < destinations.Length; t++)
            {
                var tour = catalog.Tours[t];
                var dest = destinations[t];
                bool open = progress.TourOpen(t);
                var accent = WorldTourArt.Accent(tour);
                int wins = 0, cups = 0;
                for (int i = tour.FirstIndex; i < tour.FirstIndex + tour.Count; i++)
                {
                    var stage = stages[i];
                    var data = catalog.Stages[i];
                    var match = data.Match;
                    bool won = (stage.Mask & 1) != 0;
                    bool available = progress.IsOpen(i);
                    bool target = saved && i == focus;
                    if (won) wins++;
                    cups += Count(stage.Mask);
                    stage.Play.SetEnabled(saved && available);
                    stage.Action.text = Local("JUGAR", "PLAY");
                    Visible(stage.Action, target);
                    Visible(stage.Lock, !saved || !available);
                    stage.Play.EnableInClassList("wt-focus", target);
                    stage.Play.EnableInClassList("wt-earned", won);
                    stage.Mark.EnableInClassList("sc-career-mark--won", won);
                    stage.Mark.EnableInClassList("sc-career-mark--next", target);
                    stage.Mark.style.backgroundColor = won ? (StyleColor)accent : new StyleColor(StyleKeyword.Null);
                    stage.Cups.MarkDirtyRepaint();
                    stage.Rival.text = match.Rival;
                    stage.Event.text = match.Event + "  ·  " + match.City;
                    stage.Details.text = RivalStyle.DisplayName(match.Style) + "  ·  " + CareerLadder.LevelName(match.Level)
                        + "  ·  " + Format(data.Format) + "  ·  " + CourtThemes.DisplayName(match.Venue);
                    string condition = !won || stage.Mask == 7 ? "" : stage.Mask == 1 ?
                        Local("Gana  ·  ", "Win  ·  ") : Local("Vuelve a ganar  ·  ", "Win again  ·  ");
                    stage.Goals.text = condition + Goals(data, stage.Mask);
                    stage.Scout.text = match.Scout;
                    Visible(stage.Details, target);
                    Visible(stage.Goals, available);
                    if (match.IsBoss) stage.Event.text = "FINAL   /   " + stage.Event.text;
                }
                dest.Name.text = tour.Name;
                dest.Count.text = wins + "/" + tour.Count;
                dest.Status.text = "TOUR " + (t + 1).ToString("00") + "    /    " + (!open ?
                    progress.RequiredCups(t) + Local(" COPAS", " CUPS") :
                    cups == tour.Count * 3 ? Local("DOMINADO", "MASTERED") :
                    wins == tour.Count ? Local("GANADO", "WON") : cups + "/" + (tour.Count * 3) + Local(" COPAS", " CUPS"));
                dest.Tagline.text = wins == tour.Count ? tour.Reward : tour.Tagline;
            }
            back.text = Loc.Get("common.back");
            pending.text = Local("Copas pendientes", "Missing cups");
            replay.text = Local("Repetir etapa", "Replay stage");
            cancel.text = Loc.Get("career.restart.no");
            ShowReplay(false);
        }

        private void ShowReplay(bool asking)
        {
            if (asking && suggestion < 0) return;
            Visible(prompt, asking);
            Visible(replay, asking);
            Visible(cancel, asking);
            Visible(pending, !asking && writable && suggestion >= 0);
            Visible(back, !asking);
            if (asking)
            {
                var stage = catalog.Stages[suggestion];
                prompt.text = stage.Match.Rival + "   /   " + Goals(stage, stages[suggestion].Mask);
            }
            for (int i = 0; i < stages.Length; i++)
                Visible(stages[i].Scout, writable && !asking && i == focus);
            focusPending = true;
            ScrollToFocus();
            scroll.schedule.Execute(ScrollToFocus);
        }

        private void ScrollToFocus()
        {
            if (!focusPending) return;
            var list = scroll.contentContainer;
            float window = scroll.contentViewport.layout.height;
            if (!(window > 0 && list.layout.height > 0)) return;
            int index = replay.style.display.value == DisplayStyle.Flex ? suggestion : focus;
            var hero = destinations[catalog.Stages[index].TourIndex].Hero;
            float top = hero.ChangeCoordinatesTo(list, Vector2.zero).y;
            var row = stages[index].Play;
            float bottom = row.ChangeCoordinatesTo(list, new Vector2(0, row.layout.height)).y;
            scroll.scrollOffset = new Vector2(0, Mathf.Clamp(Mathf.Max(top, bottom - window), 0, Mathf.Max(0, list.layout.height - window)));
        }
    }
}

using System;
using SquashClash.Core.Localization;
using SquashClash.Core.Rally;
using UnityEngine;
using UnityEngine.UIElements;

namespace SquashClash.Runtime.Menu
{
    // The whole poster catches the tap. Releasing before launching keeps this touch out of the serve.
    internal sealed class CareerPresentation
    {
        private float duration;
        internal VisualElement View { get; } = new VisualElement { name = "career-presentation" };
        private readonly Label kicker, title, info, quote, format, skip;
        private readonly VisualElement art, time;
        private Action finish;
        private float elapsed;
        // The last poster was left by a tap, not by its time running out.
        internal bool Tapped { get; private set; }

        internal CareerPresentation()
        {
            View.AddToClassList("sc-menu-layer");
            View.style.display = DisplayStyle.None;
            View.RegisterCallback<ClickEvent>(evt => { evt.StopPropagation(); Tapped = finish != null; Skip(); });
            kicker = Caption("career-kicker");
            art = new VisualElement { pickingMode = PickingMode.Ignore };
            art.AddToClassList("sc-career-art");
            View.Add(art);
            title = Caption("career-boss-name");
            info = Caption("career-boss-info");
            quote = Caption("career-quote");
            format = Caption("career-format");
            skip = Caption("career-skip");
            time = new VisualElement { name = "career-time", pickingMode = PickingMode.Ignore };
            View.Add(time);
        }

        private Label Caption(string id)
        {
            var label = new Label { name = id, pickingMode = PickingMode.Ignore };
            label.AddToClassList("sc-career-caption");
            View.Add(label);
            return label;
        }

        // seconds: how long it stays, when the caller shares that time with the match intro.
        internal void Show(CareerStage stage, bool award, Action done, float? seconds = null, WorldDestination tour = null, int cups = 0)
        {
            duration = seconds ?? (!award && stage.IsMiniBoss ? 2f : 4f);
            elapsed = 0;
            Tapped = false;
            finish = done;
            kicker.text = award ? Loc.Get("career.cup") : stage.ChapterName + "   /   " + Loc.Get(stage.IsMiniBoss ? "career.miniBoss" : "career.boss");
            kicker.style.color = time.style.backgroundColor = CareerArt.Accent(stage.Chapter);
            title.text = award ? CareerLadder.ChampionText : stage.Rival;
            title.EnableInClassList("sc-career-champion", award);
            info.text = award ? Loc.Format("career.stars", stage.Number, CareerLadder.Stages.Count)
                : stage.City + " · " + RivalStyle.DisplayName(stage.Style) + " · " + CareerLadder.LevelName(stage.Level);
            quote.text = award ? Loc.Get("career.final") : stage.Quote;
            format.text = stage.BestOfThree ? Loc.Get("career.final") : stage.Event;
            if (tour != null)
            {
                kicker.style.color = time.style.backgroundColor = WorldTourArt.Accent(tour);
                kicker.text = award ? tour.Reward : tour.Name + "   /   " +
                    (stage.IsBoss ? "FINAL" : Loc.Get("career.miniBoss"));
                if (award)
                {
                    title.text = WorldTourText.Local("¡Campeón en ", "Champion in ") + tour.Name + WorldTourText.Local("!", "");
                    info.text = "World Tour  ·  " + cups + WorldTourText.Local(" copas", " cups");
                    quote.text = stage.Event;
                }
                else format.text = stage.Event + "  ·  " + WorldTourText.Format(stage.Format);
            }
            format.style.display = award ? DisplayStyle.None : DisplayStyle.Flex;
            skip.text = Loc.Get("career.skip");
            art.Clear();
            var illustration = new VisualElement
            {
                name = award ? "career-trophy" : "career-portrait", pickingMode = PickingMode.Ignore
            };
            illustration.style.flexGrow = 1;
            illustration.generateVisualContent += ctx => CareerArt.Draw(ctx, stage.Chapter, award, stage.IsMiniBoss);
            art.Add(illustration);
            View.style.display = DisplayStyle.Flex;
            if (View.parent != null) View.BringToFront();
            Tick(0);
        }

        internal void Tick(float dt)
        {
            if (finish == null) return;
            elapsed += dt;
            if (elapsed >= duration) { Skip(); return; }
            float entrance = Mathf.SmoothStep(0, 1, elapsed / .38f);
            art.style.translate = new Translate(0, 30 * (1 - entrance));
            float zoom = .91f + .09f * entrance + .035f * elapsed / duration;
            art.style.scale = new Scale(new Vector3(zoom, zoom, 1));
            title.style.translate = new Translate(-35 * (1 - entrance), 0);
            quote.style.opacity = Mathf.SmoothStep(0, 1, (elapsed - .15f) / .3f);
            time.style.width = Length.Percent(100 * (1 - elapsed / duration));
        }

        internal void Skip()
        {
            var done = finish;
            Cancel();
            done?.Invoke();
        }

        internal void Cancel()
        {
            finish = null;
            View.style.display = DisplayStyle.None;
        }
    }
}

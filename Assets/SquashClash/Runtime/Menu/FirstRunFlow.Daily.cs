using System;
using SquashClash.Core.Localization;
using SquashClash.Core.Rally;
using UnityEngine.UIElements;

namespace SquashClash.Runtime.Menu
{
    public sealed partial class FirstRunFlow
    {
        private Button menuDaily;
        private VisualElement dailyLayer;
        private Label dailyDate, dailyRival;
        private DailyChallenge dailyPreview;
        internal DailyChallenge? DailyPlaying { get; private set; }

        private void BuildDaily()
        {
            dailyLayer = new VisualElement { name = "daily-layer" };
            dailyLayer.AddToClassList("sc-menu-layer");
            dailyLayer.AddToClassList("sc-credits");
            dailyLayer.AddToClassList("sc-wall");
            dailyLayer.style.display = DisplayStyle.None;
            root.Add(dailyLayer);

            dailyLayer.Add(Decor("daily-outline", "sc-menu-outline"));
            Named(dailyLayer, "daily-title", Loc.Get("daily.title"), "sc-credits-title");
            dailyLayer.Add(Decor("daily-rule", "sc-menu-rule"));
            var body = Row(dailyLayer, "daily-body", "sc-credits-body");
            dailyDate = Text("", "sc-credits-section");
            dailyDate.name = "daily-date";
            body.Add(dailyDate);
            dailyRival = Text("", "sc-credits-lead");
            dailyRival.name = "daily-rival";
            body.Add(dailyRival);
            Named(body, "daily-rules", Loc.Get("daily.rules"), "sc-credits-text");
            var playDaily = Add(dailyLayer, "daily-play", Loc.Get("daily.play"), PlayDaily);
            playDaily.AddToClassList("sc-button--primary");
            playDaily.AddToClassList("sc-drills-action");
            Add(dailyLayer, "daily-back", Loc.Get("common.back"), OpenMenu).AddToClassList("sc-drills-action");
            dailyLayer.Add(Decor("daily-tin", "sc-menu-tin"));
        }

        private void OpenDaily()
        {
            if (Screen != FirstRunScreen.Menu || !rally.CanStart) return;
            RefreshDaily(force: true);
            Screen = FirstRunScreen.Daily;
            Refresh();
        }

        private void RefreshDaily(bool force = false)
        {
            var today = DateTime.Today;
            if (!force && dailyPreview.Date == today) return;
            dailyPreview = DailyChallenge.ForDate(today);
            dailyDate.text = dailyPreview.DateLabel;
            dailyRival.text = Loc.Format("daily.rival", RivalStyle.DisplayName(dailyPreview.Style), CareerLadder.LevelName(dailyPreview.Level));
        }

        private void PlayDaily()
        {
            if (Screen != FirstRunScreen.Daily || !rally.CanStart) return;
            RefreshDaily();
            if (TryOpenGuided(GuidedDestination.Daily, daily: dailyPreview)) return;
            StartMatch(false, daily: dailyPreview);
        }
    }
}

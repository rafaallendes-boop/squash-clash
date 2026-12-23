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
        internal Func<DateTime> DailyLocalDate { get; set; } = () => DateTime.Today;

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
            var back = Add(dailyLayer, "daily-back", Loc.Get("common.back"), OpenMenu);
            back.AddToClassList("sc-drills-action");
            AddCircuitEntry(dailyLayer, back);
            dailyLayer.Add(Decor("daily-tin", "sc-menu-tin"));
        }

        private void OpenDaily()
        {
            if (Screen != FirstRunScreen.Menu || !rally.CanStart) return;
            ShowDaily(ReadDailyDate());
        }

        private void ShowDaily(DateTime today)
        {
            RefreshDaily(today, force: true);
            Screen = FirstRunScreen.Daily;
            Refresh();
        }

        private void RefreshDaily(DateTime today, bool force = false)
        {
            if (!force && dailyPreview.Date == today) return;
            dailyPreview = DailyChallenge.ForDate(today);
            dailyDate.text = dailyPreview.DateLabel;
            dailyRival.text = Loc.Format("daily.rival", RivalStyle.DisplayName(dailyPreview.Style), CareerLadder.LevelName(dailyPreview.Level));
        }

        private DateTime ReadDailyDate()
        {
            // A system time-zone change can move the calendar date while the game is open.
            // Refresh the zone at navigation and launch boundaries, not on every UI frame.
            TimeZoneInfo.ClearCachedData();
            return DailyLocalDate();
        }

        private bool ReturnToCurrentDaily(DailyChallenge daily)
        {
            var today = ReadDailyDate();
            if (daily.Date == today) return false;
            ShowDaily(today);
            return true;
        }

        private void PlayDaily()
        {
            if (Screen != FirstRunScreen.Daily || !rally.CanStart || ReturnToCurrentDaily(dailyPreview)) return;
            if (TryOpenGuided(GuidedDestination.Daily, daily: dailyPreview)) return;
            StartMatch(false, daily: dailyPreview);
        }
    }
}

using System;
using System.Globalization;
using SquashClash.Core.Localization;

namespace SquashClash.Core.Rally
{
    public readonly struct DailyChallenge
    {
        public DateTime Date { get; }

        // Use the calendar date on the phone, independent of time of day and the match counter.
        private int Day => (int)(Date.Ticks / TimeSpan.TicksPerDay);
        public long Seed => Day;
        public AiLevel Level => (AiLevel)(Day % 3);
        public RivalStyleId Style => (RivalStyleId)((Day / 3 + Day) % 3);

        private DailyChallenge(DateTime date) => Date = date.Date;
        public static DailyChallenge ForDate(DateTime date) => new DailyChallenge(date);

        public string DateLabel => Date.ToString(
            Loc.Current == Language.English ? "MMM d, yyyy" : "d MMM yyyy",
            CultureInfo.GetCultureInfo(Loc.Current == Language.English ? "en" : "es"));
    }
}

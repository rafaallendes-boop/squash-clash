using System;

namespace SquashClash.Core.Circuit
{
    // The circuit's week: Monday to Sunday on the phone's calendar. 1 Jan of year 1 was a Monday, so the number of whole weeks since
    // then starts every week on a Monday. The time of day does not count.
    public static class CircuitWeek
    {
        public static int FromDate(DateTime localDate) => (int)(localDate.Date.Ticks / TimeSpan.TicksPerDay / 7);

        public static DateTime Monday(int week) => new DateTime(week * 7L * TimeSpan.TicksPerDay);
    }
}

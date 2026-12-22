using SquashClash.Core.Circuit;
using UnityEngine;

namespace SquashClash.Runtime.Menu
{
    // The season circuit's save on the phone (spec docs/superpowers/specs/2026-12-22-circuito-temporada.md). Nothing leaves the device.
    // Load closes every week the phone did not open and returns what that did to the human's place (null when nothing closed).
    public static class CircuitProgress
    {
        public const string Key = "sc.circuit.temporada";

        public static CircuitSeason Load(int week, out CircuitWeekReport report)
        {
            report = null;
            var season = CircuitSeason.Parse(PlayerPrefs.GetString(Key, ""));
            if (season == null) return CircuitSeason.Start(week);
            report = season.Advance(week);
            if (report != null) Save(season);
            return season;
        }

        public static void Save(CircuitSeason season) { PlayerPrefs.SetString(Key, season.Serialize()); PlayerPrefs.Save(); }

        public static void Clear() { PlayerPrefs.DeleteKey(Key); PlayerPrefs.Save(); }
    }
}

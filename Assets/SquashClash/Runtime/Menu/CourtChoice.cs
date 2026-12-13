using SquashClash.Core.Court;
using UnityEngine;
namespace SquashClash.Runtime.Menu
{
    // «Cancha» (spec 2026-12-13-canchas): the court the player picked in Settings, for Jugar, Entrena tu golpe and challenges. Only
    // PlayerPrefs remembers it (sc.court.theme, a key such as "noche"). A value that is unknown, empty or not unlocked reads as Cobre, so a
    // corrupt preference, a future version's value or starting the road over never leaves the player on a court they have not reached.
    public static class CourtChoice
    {
        public const string Key="sc.court.theme";
        public static CourtThemeId Current=>CourtThemes.Selected(PlayerPrefs.GetString(Key,""),CareerProgress.Load());
        public static void Set(CourtThemeId id){PlayerPrefs.SetString(Key,CourtThemes.Key(id));PlayerPrefs.Save();}
    }
}

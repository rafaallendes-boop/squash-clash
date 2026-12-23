using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Circuit;
using SquashClash.Core.Localization;
using SquashClash.Core.Rally;
using SquashClash.Core.Titan;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Rally;
using SquashClash.Runtime.Titan;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using PlayerId = SquashClash.Core.Rally.PlayerId;
namespace SquashClash.Capture
{
    // «Circuito semanal» (spec 2026-12-22-circuito-temporada, §7): the way in from the daily screen, the circuit's screen on a Monday, with the
    // rematch available and out of the week, and the result card with the Titan's coins after a lost semi-final and a won final, at 375x667
    // and 402x874 in both languages. Run: scripts/capture.sh <set> <dir> ZDeviceCapture.CircuitShots
    public sealed partial class ZDeviceCapture
    {
#if UNITY_EDITOR
        private static readonly DateTime CircuitMonday = new DateTime(2026, 12, 21);

        [UnityTest]
        public IEnumerator CircuitShots()
        {
            Application.targetFrameRate = 60;
            PersonaDirectory();
            written.Clear();
            var restore = PersonaPreferences();
            var keys = new[] { CircuitProgress.Key, TitanProfile.Key, TitanProfile.BrokenKey };
            var kept = keys.Select(k => PlayerPrefs.HasKey(k) ? PlayerPrefs.GetString(k) : null).ToArray();
            int week = CircuitWeek.FromDate(CircuitMonday);
            SceneManager.sceneLoaded += SelectCareerLanguage;
            try
            {
                foreach (var each in PersonaPhones)
                foreach (var language in new[] { Language.Spanish, Language.English })
                {
                    phone = each; careerLanguage = language; index = 0;
                    string tag = language == Language.English ? "en-" : "es-";
                    PlayerPrefs.SetString(TitanProfile.Key, new TitanSave { Name = "Nico", Active = true }.Serialize());

                    yield return CircuitOpen(CircuitPlayed(week - 1, true, true, true), tag + "diario");
                    yield return Shoot(tag + "lunes");
                    yield return Shutdown();
                    yield return CircuitOpen(CircuitPlayed(week, true, false), null);
                    yield return Shoot(tag + "revancha");
                    yield return Shutdown();
                    yield return CircuitOpen(CircuitPlayed(week, true, false, false), null);
                    yield return Shoot(tag + "fuera");
                    yield return Shutdown();

                    yield return CircuitOpen(CircuitPlayed(week, true), null);
                    yield return CircuitMatch(PlayerId.Rival);
                    yield return Shoot(tag + "tarjeta-semifinal-perdida");
                    yield return Shutdown();
                    yield return CircuitOpen(CircuitPlayed(week, true, true), null);
                    yield return CircuitMatch(PlayerId.Human);
                    yield return Shoot(tag + "tarjeta-campeon");
                    yield return Shutdown();
                }
            }
            finally
            {
                SceneManager.sceneLoaded -= SelectCareerLanguage;
                for (int i = 0; i < keys.Length; i++) if (kept[i] == null) PlayerPrefs.DeleteKey(keys[i]); else PlayerPrefs.SetString(keys[i], kept[i]);
                restore();
            }
            Assert.That(written.Count, Is.EqualTo(PersonaPhones.Length * 2 * 6));
            foreach (var path in written) Assert.That(new FileInfo(path).Length, Is.GreaterThan(2000), path);
        }

        private static CircuitSeason CircuitPlayed(int week, params bool[] results)
        {
            var season = CircuitSeason.Start(week);
            foreach (bool won in results) season.RecordHumanMatch(won);
            return season;
        }

        private IEnumerator CircuitOpen(CircuitSeason season, string dailyShot)
        {
            CircuitProgress.Save(season);
            yield return Boot();
            app.DevTools = false; // With the DEV panel on, the Titan earns nothing.
            flow.DailyLocalDate = () => CircuitMonday.AddDays(2);
            Click("menu-daily");
            yield return Frames(4);
            if (dailyShot != null) yield return Shoot(dailyShot);
            Click("daily-circuit");
            yield return Frames(8);
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Circuit));
        }

        private IEnumerator CircuitMatch(PlayerId winner)
        {
            Click("circuit-play");
            yield return Frames(8);
            Assert.That(flow.CircuitPlaying, Is.GreaterThanOrEqualTo(0), "the round started");
            for (int point = 0; point < 40 && rally.Phase != RallyPhase.MatchOver; point++)
            {
                yield return PersonaPoint(winner, false, 0);
                if (rally.Phase != RallyPhase.MatchOver) PersonaResume();
            }
            Assert.That(rally.Phase, Is.EqualTo(RallyPhase.MatchOver));
            hud.Refresh();
            hud.Tick(RallyHud.ResultInSeconds);
            yield return Frames(24);
            Assert.That(root.Q<Label>("match-result-titan").text, Does.Contain(Loc.Current == Language.Spanish ? "del circuito" : "from the circuit"));
        }
#endif
    }
}

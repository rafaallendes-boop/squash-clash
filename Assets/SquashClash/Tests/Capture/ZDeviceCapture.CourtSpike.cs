using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using SquashClash.Core.Players;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Court;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Players;
using UnityEngine;
using UnityEngine.TestTools;

namespace SquashClash.Capture
{
    // SPIKE (throwaway): the three court looks from the gameplay camera.
    public sealed partial class ZDeviceCapture
    {
        [UnityTest]
        public IEnumerator CourtSpike()
        {
            directory = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Logs", "art", "court-spike");
            Directory.CreateDirectory(directory);
            var keys = new List<string>(FirstMatchHints.AllKeys()) {
                FirstRunFlow.TutorialSeenKey, FirstRunFlow.LevelKey, FirstRunFlow.RivalMatchesKey, FirstRunFlow.ReceivingPracticeSeenKey
            };
            var previous = keys.ConvertAll(key => PlayerPrefs.HasKey(key) ? (int?)PlayerPrefs.GetInt(key) : null);
            string selection = PlayerPrefs.HasKey(PlayerSelection.PublicPreferenceKey) ? PlayerPrefs.GetString(PlayerSelection.PublicPreferenceKey) : null;
            float previousCaptureDelta = Time.captureDeltaTime;
            var timings = new List<string>();
            try
            {
                Time.captureDeltaTime = 1f / 60f;
                foreach (var theme in new[] { SpikeCourt.Cobre, SpikeCourt.Barrio, SpikeCourt.Noche })
                {
                    CourtThemeSpike.Current = theme;
                    string tag = theme.ToString().ToLowerInvariant();
                    foreach (var screen in new[] { new Phone("402x874", 1206, 2622, 186, 102, 1, true), new Phone("375x667", 1125, 2001, 0, 0, 1, false) })
                    {
                        phone = screen;
                        index = 0;
                        foreach (string key in keys) PlayerPrefs.DeleteKey(key);
                        PlayerPrefs.SetInt(FirstRunFlow.TutorialSeenKey, 1);
                        PlayerPrefs.SetString(PlayerSelection.PublicPreferenceKey, PlayerCatalog.ReferenceId);
                        yield return Boot();
                        rally.Autopilot = true;
                        rally.AutopilotTimingSigmaMs = 30;
                        rally.Seed = 9;
                        Click("menu-play");
                        hud.CloseVsPlateByTouch(root.worldBound.center);
                        yield return Frames(6);
                        yield return Shoot(tag + "-serve");
                        yield return Frames(30);
                        yield return Shoot(tag + "-rally");
                        float t0 = Time.realtimeSinceStartup;
                        yield return Frames(120);
                        timings.Add(tag + " " + phone.Name + " avg frame ms (editor, 120 frames): " + ((Time.realtimeSinceStartup - t0) * 1000f / 120f).ToString("F2"));
                        if (screen.Name == "402x874")
                        {
                            camera.fieldOfView *= 1.45f;
                            yield return Frames(4);
                            yield return Shoot(tag + "-wide");
                        }
                        yield return Shutdown();
                    }
                }
            }
            finally
            {
                File.WriteAllLines(Path.Combine(directory, "timings.txt"), timings);
                CourtThemeSpike.Current = SpikeCourt.Cobre;
                Time.captureDeltaTime = previousCaptureDelta;
                FirstRunFlow.ResetOpenAtBoot();
                SafeAreaLayout.StopSimulating();
                for (int i = 0; i < keys.Count; i++)
                {
                    if (previous[i].HasValue) PlayerPrefs.SetInt(keys[i], previous[i].Value);
                    else PlayerPrefs.DeleteKey(keys[i]);
                }
                if (selection == null) PlayerPrefs.DeleteKey(PlayerSelection.PublicPreferenceKey);
                else PlayerPrefs.SetString(PlayerSelection.PublicPreferenceKey, selection);
                PlayerPrefs.Save();
            }
        }
    }
}

using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using SquashClash.Core.Players;
using SquashClash.Core.Rally;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Players;
using SquashClash.Runtime.Rally;
using UnityEngine;
using UnityEngine.TestTools;

namespace SquashClash.Capture
{
    public sealed partial class ZDeviceCapture
    {
        [UnityTest]
        public IEnumerator Crowd()
        {
            var set = Environment.GetEnvironmentVariable("SQUASH_CAPTURE_SET") ?? "live-crowd";
            var path = Environment.GetEnvironmentVariable("SQUASH_CAPTURE_DIR") ?? "Logs/art";
            directory = Path.Combine(path, set);
            Directory.CreateDirectory(directory);

            var keys = new List<string>(FirstMatchHints.AllKeys()) {
                FirstRunFlow.TutorialSeenKey, FirstRunFlow.LevelKey, FirstRunFlow.RivalMatchesKey, FirstRunFlow.ReceivingPracticeSeenKey
            };
            var previous = keys.ConvertAll(key => PlayerPrefs.HasKey(key) ? (int?)PlayerPrefs.GetInt(key) : null);
            string selection = PlayerPrefs.HasKey(PlayerSelection.PublicPreferenceKey) ? PlayerPrefs.GetString(PlayerSelection.PublicPreferenceKey) : null;
            float previousCaptureDelta = Time.captureDeltaTime;
            try
            {
                Time.captureDeltaTime = 1f / 60f;
                foreach (var screen in new[] { Phones[0], new Phone("pro-402x874", 1206, 2622, 186, 102, 2, true) })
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
                    yield return Frames(32);
                    Assert.That(rally.Phase, Is.EqualTo(RallyPhase.HumanReception).Or.EqualTo(RallyPhase.RivalReception));
                    yield return Shoot("in-play");

                    bool LongPointOver() => rally.Phase == RallyPhase.PointOver && rally.LastPoint is PointResult point &&
                        point.Winner.HasValue && point.Shots >= LongRally.ApplauseShots;
                    int limit = (int)(1500 / StepReal);
                    for (int i = 0; i < limit && !LongPointOver() && rally.Phase != RallyPhase.MatchOver; i++) Step(1);
                    Assert.That(LongPointOver(), Is.True, phone.Name + " must close a non-final long point");
                    yield return Frames(36);
                    yield return Shoot("long-point");

                    for (int i = 0; i < limit && rally.Phase != RallyPhase.MatchOver; i++) Step(1);
                    Assert.That(rally.Phase, Is.EqualTo(RallyPhase.MatchOver), phone.Name);
#if UNITY_EDITOR
                    if (phone.Name == Phones[0].Name) yield return RecordRally("crowd-ovation.mp4", 4);
#endif
                    yield return Frames(54);
                    yield return Shoot("result");
                    yield return Shutdown();
                }
                Assert.That(written.Count, Is.EqualTo(6));
                foreach (string file in written) Assert.That(new FileInfo(file).Length, Is.GreaterThan(2000), file);
#if UNITY_EDITOR
                Assert.That(new FileInfo(Path.Combine(directory, "crowd-ovation.mp4")).Length, Is.GreaterThan(2000));
#endif
            }
            finally
            {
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

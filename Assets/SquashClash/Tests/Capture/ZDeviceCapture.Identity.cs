using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using SquashClash.Core.Localization;
using SquashClash.Core.Players;
using SquashClash.Core.Rally;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Players;
using SquashClash.Runtime.Rally;
using SquashClash.Runtime.Shot;
using SquashClash.Runtime.Visual;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
#if UNITY_EDITOR
using UnityEditor.Media;
#endif

namespace SquashClash.Capture
{
    // Same fixture on both revisions. The old production menu had no player picker.
    // scripts/capture.sh after Logs/art ZDeviceCapture.Identity
    public sealed partial class ZDeviceCapture
    {
        [UnityTest]
        public IEnumerator Identity()
        {
            var set = Environment.GetEnvironmentVariable("SQUASH_CAPTURE_SET") ?? "identity";
            var path = Environment.GetEnvironmentVariable("SQUASH_CAPTURE_DIR") ?? "Logs/art";
            directory = Path.Combine(path, set);
            Directory.CreateDirectory(directory);
            var keys = new List<string>(FirstMatchHints.AllKeys()) {
                FirstRunFlow.TutorialSeenKey, FirstRunFlow.LevelKey, FirstRunFlow.RivalMatchesKey,
                FirstRunFlow.ReceivingPracticeSeenKey, Handedness.Key
            };
            var previous = keys.ConvertAll(key => PlayerPrefs.HasKey(key) ? (int?)PlayerPrefs.GetInt(key) : null);
            string selection = PlayerPrefs.GetString(PlayerSelection.PublicPreferenceKey, "");
            string reviews = PlayerPrefs.GetString("sc.review.progress", "");
            bool records = PersonalRecords.Enabled;
            var oldLanguage = Loc.Current;
            var oldVs = VsPlate.Now;
            var oldRate = Application.targetFrameRate;
            void PlayerView(Scene scene, LoadSceneMode mode)
            {
                if (scene.name != "Main") return;
                Loc.Current = phone.Name.StartsWith("en-") ? Language.English : Language.Spanish;
                AppBootstrap.Instance.DevTools = false;
            }

            PersonalRecords.Enabled = false;
            SceneManager.sceneLoaded += PlayerView;
            try
            {
                foreach (string prefix in new[] { "es-", "en-" })
                foreach (var screen in new[] { Phones[0], new Phone("pro-402x874",1206,2622,186,102,2,true) })
                {
                    phone = screen;
                    phone.Name = prefix + phone.Name;
                    index = 0;
                    foreach (string key in keys) PlayerPrefs.DeleteKey(key);
                    PlayerPrefs.SetInt(FirstRunFlow.TutorialSeenKey, 1);
                    PlayerPrefs.SetString(PlayerSelection.PublicPreferenceKey, PlayerCatalog.ReferenceId);
                    double vs = 0;
                    VsPlate.Now = () => vs;
                    yield return Boot();
                    yield return Shoot("menu");
                    if (root.Q<Button>("menu-player") != null)
                    {
                        Click("menu-player");
                        foreach (var id in new[]{"all-round","retriever","finisher","tactician"})
                        {
                            yield return Shoot("player-" + id);
                            Click("picker-next");
                        }
                        Click("picker-confirm");
                        yield return null;
                    }

                    rally.Seed = 9;
                    rally.StyleOverride = RivalStyleId.Completo;
                    Click("menu-play");
                    vs += RallyText.VsInSeconds + .01;
                    yield return Shoot("vs");
                    hud.CloseVsPlateByTouch(root.worldBound.center);
                    yield return Frames(16);
                    yield return Shoot("serve");
                    Click("rally-pause");
                    yield return Shoot("pause");
                    Click("pause-continue");

                    // Play the whole match without Demo so the score and replay are the production HUD's.
                    for (int i=0; i<4800 && rally.Phase!=RallyPhase.MatchOver; ++i)
                    {
                        Step(6);
                        yield return null;
                    }
                    Assert.That(rally.Phase, Is.EqualTo(RallyPhase.MatchOver));
                    // The host and director are stepped by hand. The bodies must actually walk back to
                    // their waiting positions before the racket greeting (and then the replay) can start.
                    var greeting = app.Players.Human.GetComponentInChildren<RacketGreetingPose>(true);
                    for (int i=0; i<600 && greeting.RacketWeight < .9f; ++i)
                    {
                        Step(3);
                        yield return null;
                    }
                    yield return Shoot("result");
                    var button = root.Q<Button>("match-result-replay");
                    for (int i=0; i<600 && !button.enabledInHierarchy; ++i)
                    {
                        Step(2);
                        yield return null;
                    }
                    Assert.That(button.enabledInHierarchy, Is.True, "replay unlocks after the greeting");
                    Click("match-result-replay");
                    Assert.That(hud.ReplayOpen, Is.True);
                    var replay = app.GetComponent<ReplayPlayer>();
                    for (int i=0; i<200 && replay.Head < replay.Duration * .32f; ++i) yield return null;
                    yield return Shoot("replay");
                    if (hud.ReplayOpen) Click("match-replay-skip");
                    yield return null;
                    Click("match-result-menu");
                    yield return null;

                    // Demo for a deterministic real return. ReachSeconds is the end of the racket's contact key.
                    rally.Autopilot = true;
                    rally.AutopilotTimingSigmaMs = 0;
                    rally.StyleOverride = RivalStyleId.Fondista;
                    Click("menu-play");
                    vs += RallyText.VsInSeconds + 1;
                    hud.CloseVsPlateByTouch(root.worldBound.center);
                    var swing = app.GetComponent<SwingView>();
                    swing.enabled = false;
                    bool hit = false, play = false;
                    controller.PresentationDelivered += p => { if (p.HasContact) hit = true; };
                    for (int i=0; i<12000 && !hit; ++i)
                    {
                        Step(1);
                        if (hit) break;
                        swing.Tick(StepReal);
                        if (i%3 == 0) yield return null;
                        if (!play && rally.Phase == RallyPhase.HumanReception && controller.Plan.Exists)
                        {
                            yield return Shoot("rally");
                            play = true;
                        }
                    }
                    Assert.That(hit && play, Is.True, phone.Name);
                    swing.Tick(SwingView.ReachSeconds);
                    yield return Shoot("contact");
#if UNITY_EDITOR
                    if (phone.Name == "es-se-375x667" && Environment.GetEnvironmentVariable("SQUASH_MOVIE") == "1")
                    {
                        swing.enabled = true;
                        yield return RecordRally();
                    }
#endif
                    yield return Shutdown();
                }
                foreach (string file in written) Assert.That(new FileInfo(file).Length, Is.GreaterThan(2000), file);
            }
            finally
            {
                SceneManager.sceneLoaded -= PlayerView;
                FirstRunFlow.ResetOpenAtBoot();
                SafeAreaLayout.StopSimulating();
                Loc.Current = oldLanguage;
                VsPlate.Now = oldVs;
                PersonalRecords.Enabled = records;
                Application.targetFrameRate = oldRate;
                for (int i=0;i<keys.Count;i++)
                {
                    if (previous[i].HasValue) PlayerPrefs.SetInt(keys[i],previous[i].Value);
                    else PlayerPrefs.DeleteKey(keys[i]);
                }
                void Restore(string key, string value)
                {
                    if (string.IsNullOrEmpty(value)) PlayerPrefs.DeleteKey(key);
                    else PlayerPrefs.SetString(key,value);
                }
                Restore("sc.review.progress", reviews);
                Restore(PlayerSelection.PublicPreferenceKey, selection);
                PlayerPrefs.Save();
            }
        }

#if UNITY_EDITOR
        // Optional video of the same seeded game. No packages, player code or iOS build required.
        private IEnumerator RecordRally(string fileName = "rally.mp4", int seconds = 10)
        {
            const int width=720, height=1280, fps=30;
            var video = new VideoTrackAttributes
            {
                width=width, height=height, frameRate=new MediaRational(fps), includeAlpha=false
            };
            using var writer = new MediaEncoder(Path.Combine(directory, fileName), video);
            var pixels = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var small = RenderTexture.GetTemporary(width, height);
            float previous = Time.captureDeltaTime;
            try
            {
                Time.captureDeltaTime = 1f/fps;
                double elapsed = 0;
                for (int i=0; i<fps*seconds; i++)
                {
                    elapsed += 1d/fps;
                    while (elapsed >= StepReal)
                    {
                        Step(1);
                        elapsed -= StepReal;
                    }
                    yield return null;
                    var original = RenderTexture.active;
                    Graphics.Blit(target, small);
                    RenderTexture.active = small;
                    pixels.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                    RenderTexture.active = original;
                    Assert.That(writer.AddFrame(pixels), Is.True, "frame " + i);
                }
            }
            finally
            {
                Time.captureDeltaTime = previous;
                RenderTexture.ReleaseTemporary(small);
                UnityEngine.Object.Destroy(pixels);
            }
        }
#endif
    }
}

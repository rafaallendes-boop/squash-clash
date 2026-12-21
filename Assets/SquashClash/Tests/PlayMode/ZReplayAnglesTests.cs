using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using SquashClash.Core.Court;
using SquashClash.Core.Localization;
using SquashClash.Core.Rally;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Rally;
using SquashClash.Runtime.Shot;
using SquashClash.Runtime.Visual;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Lens = UnityEngine.Camera;

namespace SquashClash.Runtime.Tests
{
    // RAL-210 (spec 2026-12-21-psa-replay-angles, section 7, criteria 11 and 12): the player cuts between the director's angles while the replay plays,
    // and the replay's tag names the camera in the air. The synthetic rally lasts 12 s: front-wall contacts at 1, 3, 5... (and back-wall ones at 2, 4...),
    // human strokes at 2, 6 and 9.5 (so the finale is the one that starts at 9.0), the point ends at 10.4. Its plan: BackGlass [0,3), GlassCorner [3,5),
    // BackGlass [5,7), GlassCorner [7,9), CourtLevel [9,12].
    public sealed class ZReplayAnglesTests : ZDeviceFixture
    {
        private const float Frame = 1f / 60f;
        private ReplayRecorder rec;private ReplayPlayer player;private RacketGreetingPose[] poses;private CharacterView[] views;private SwingView swingView;
        private double now;private float acc;

        [UnityTearDown] public IEnumerator Cleanup()
        {
            if (player != null) player.Cut();
            ReplayRecorder.Reset();PointEndFreeze.Reset();RacketGreetingPose.Enabled = true;
            return Shutdown();
        }

        private static void Fill(ReplayBuffer clip)
        {
            const float seconds = 12f, period = 2f;
            for (int k = 0; k <= (int)(seconds * 60); k++)
            {
                float t = k / 60f;
                clip.Append(k == 0 ? 0f : Frame, new Vector3(3.2f + 2.4f * Mathf.Sin(1.3f * t), 1f + .6f * Mathf.Sin(Mathf.PI * (t - 1f)),
                    4.125f - 3.875f * Mathf.Cos(2f * Mathf.PI * (t - 1f) / period)), false);
                clip.SetRoot(0, new Vector3(3.2f + 1.4f * Mathf.Sin(.7f * t), 0, 5f + 1.2f * Mathf.Cos(.5f * t)), Quaternion.identity);
                clip.SetRoot(1, new Vector3(3.2f - 1.4f * Mathf.Sin(.9f * t + 1f), 0, 4.2f + Mathf.Sin(.6f * t)), Quaternion.identity);
                for (int f = 0; f < ReplayBuffer.Figures; f++)
                {
                    for (int p = 0; p < ReplayBuffer.Parts; p++) clip.SetPart(f, p, Vector3.zero, Quaternion.identity, Vector3.one);
                    clip.SetTrail(f, false, 0f);
                }
                if (k % 120 == 60) clip.AddContact((int)SurfaceId.FrontWall, 12f);
                if (k % 120 == 0 && k > 0) clip.AddContact((int)SurfaceId.BackWall, 8f);
                if (k == 120 || k == 360 || k == 570) clip.AddHumanStroke(false, false, false);
                if (k == 240 || k == 480) clip.AddRivalSwing();
                if (k == 624) clip.AddPointEnd();
            }
        }
        private static string Expected(Language language, ReplayAngle angle)
        {
            bool english = language == Language.English;
            switch (angle)
            {
                case ReplayAngle.BackGlass: return english ? "Back glass" : "Vidrio trasero";
                case ReplayAngle.GlassCorner: return english ? "Glass corner" : "Esquina de vidrio";
                default: return english ? "Court level" : "A ras de cancha";
            }
        }
        private static void AssertLens(Lens view, ReplayCameraPose pose, string why)
        {
            Assert.That(Vector3.Distance(view.transform.position, pose.Position), Is.LessThan(1e-4f), why + ": position");
            Assert.That(Quaternion.Angle(view.transform.rotation, pose.Rotation), Is.LessThan(.01f), why + ": rotation");
            Assert.That(view.fieldOfView, Is.EqualTo(pose.FieldOfView).Within(1e-3f), why + ": field of view");
        }

        // ---- (11) the player cuts between angles and the lens follows the director ----
        [UnityTest] public IEnumerator ThePlayer_OpensOnBackGlass_CutsToTheCornerAtTheFirstCut_AndTheLensFollowsThePose()
        {
            yield return Boot(Phones[2], false);
            player = app.GetComponent<ReplayPlayer>();player.enabled = false;
            var input = Lens.main;
            var projection = input.projectionMatrix;var world = input.worldToCameraMatrix;int mask = input.cullingMask;
            var position = input.transform.position;var rotation = input.transform.rotation;
            var clip = new ReplayBuffer(800, 40, 128);Fill(clip);
            Assert.That(player.Play(clip), Is.True);
            Assert.That(player.Director, Is.Not.Null, "the player has a director while it plays");
            var plan = player.Director.Plan;
            Assert.That(plan.Count, Is.EqualTo(5), "not vacuous: the rally is cut into five shots");
            Assert.That(player.Angle, Is.EqualTo(ReplayAngle.BackGlass), "it opens on the general shot");
            var view = GameObject.Find("Replay camera").GetComponent<Lens>();
            AssertLens(view, player.Director.Pose(0f), "at the start");
            Assert.That(input.cullingMask, Is.Zero, "the game camera draws nothing while the replay plays");
            float cut = plan.Shot(1).From;
            Assert.That(cut, Is.EqualTo(3f).Within(.02f), "the first cut is at the first usable front-wall contact");
            int ticks = 0;
            while (player.Angle == ReplayAngle.BackGlass && ticks++ < 1200)
            {
                player.Tick(Frame);
                AssertLens(view, player.Director.Pose(player.Head), "before the cut, head " + player.Head);
            }
            Assert.That(player.Angle, Is.EqualTo(ReplayAngle.GlassCorner), "the first cut goes to the glass corner");
            Assert.That(player.Head, Is.InRange(cut, cut + .02f), "right at the cut");
            AssertLens(view, player.Director.Pose(player.Head), "at the cut");
            Assert.That(view.transform.position.x, Is.Not.EqualTo(player.Director.Pose(cut - .5f).Position.x).Within(.5f), "not vacuous: the lens moved to the corner");
            var seen = new List<ReplayAngle> { player.Angle };
            for (int i = 0; i < 1200 && player.Playing; i++)
            {
                player.Tick(Frame);
                if (!player.Playing) break;
                AssertLens(view, player.Director.Pose(player.Head), "head " + player.Head);
                if (seen[seen.Count - 1] != player.Angle) seen.Add(player.Angle);
                Assert.That(Lens.main, Is.SameAs(input), "the game camera stays the main one");
                Assert.That(input.projectionMatrix, Is.EqualTo(projection));Assert.That(input.worldToCameraMatrix, Is.EqualTo(world));
                Assert.That(input.transform.position, Is.EqualTo(position));Assert.That(input.transform.rotation, Is.EqualTo(rotation));
                Assert.That(input.cullingMask, Is.Zero);
            }
            Assert.That(seen, Is.EqualTo(new[] { ReplayAngle.GlassCorner, ReplayAngle.BackGlass, ReplayAngle.GlassCorner, ReplayAngle.CourtLevel }), "the rest of the cuts, in order");
            player.Cut();
            Assert.That(input.cullingMask, Is.EqualTo(mask), "the game camera draws again when the replay ends");
            Assert.That(input.projectionMatrix, Is.EqualTo(projection));Assert.That(input.worldToCameraMatrix, Is.EqualTo(world));
            yield return null;
            Assert.That(view == null, Is.True, "the replay camera is gone");
        }


        // Codex r1: cutting in the middle of the replay (Playing, on the glass corner) gives the game camera back and removes Replay camera.
        [UnityTest] public IEnumerator CuttingInTheMiddle_GivesTheGameCameraBack_AndRemovesTheReplayCamera()
        {
            yield return Boot(Phones[2], false);
            player = app.GetComponent<ReplayPlayer>();player.enabled = false;
            var input = Lens.main;
            var projection = input.projectionMatrix;var world = input.worldToCameraMatrix;int mask = input.cullingMask;
            var position = input.transform.position;var rotation = input.transform.rotation;
            var clip = new ReplayBuffer(800, 40, 128);Fill(clip);
            Assert.That(player.Play(clip), Is.True);
            var view = GameObject.Find("Replay camera").GetComponent<Lens>();
            for (int i = 0; i < 1200 && player.Angle != ReplayAngle.GlassCorner; i++) player.Tick(Frame);
            Assert.That(player.Angle, Is.EqualTo(ReplayAngle.GlassCorner), "not vacuous: on the glass corner");
            Assert.That(player.Playing, Is.True, "not vacuous: still playing");
            Assert.That(input.cullingMask, Is.Zero, "not vacuous: the game camera draws nothing meanwhile");
            player.Cut();
            Assert.That(player.Playing, Is.False);
            Assert.That(input.cullingMask, Is.EqualTo(mask), "the game camera draws again");
            Assert.That(input.projectionMatrix, Is.EqualTo(projection));Assert.That(input.worldToCameraMatrix, Is.EqualTo(world));
            Assert.That(input.transform.position, Is.EqualTo(position));Assert.That(input.transform.rotation, Is.EqualTo(rotation));
            Assert.That(Lens.main, Is.SameAs(input));
            yield return null;
            Assert.That(view == null, Is.True, "the replay camera is gone on the next frame");
            Assert.That(GameObject.Find("Replay camera"), Is.Null);
        }

        // Codex r1: the whole camera row (bar and name) fades in, not just the label.
        [UnityTest] public IEnumerator TheWholeCameraRow_FadesIn_OverTheFirstEighteenHundredthsOfASecond()
        {
            yield return OpenResult(Phones[2]);
            rec.Best.Clear();Fill(rec.Best);
            yield return OpenTheReplay();
            var row = Find("match-replay-camera");
            Assert.That(row.resolvedStyle.opacity, Is.LessThan(1f), "right after opening the row is not fully shown");
            hud.Tick(.09f);
            Assert.That(row.style.opacity.value, Is.InRange(.3f, .7f), "half way");
            hud.Tick(.2f);
            Assert.That(row.style.opacity.value, Is.EqualTo(1f), "faded in after 0.18 s");
            Assert.That(Find("match-replay-camera-name").resolvedStyle.opacity, Is.EqualTo(1f), "the label itself is not faded on its own");
        }

        // ---- (12) the tag names the camera ----
        private void StepMatch()
        {
            app.Host.Advance(StepReal);controller.ProcessPending();rally.Tick();scape.Tick((float)StepReal);swingView.Tick(StepReal);now += StepReal;
            if (!PointEndFreeze.Active) foreach (var view in views) view.Animate((float)StepReal);
            Refresh();
            acc += (float)StepReal;if (acc >= Frame) { rec.Capture(acc);acc = 0; }
        }
        private bool Until(Func<bool> done, double maxSeconds = 1500)
        {
            int limit = (int)(maxSeconds / StepReal);
            for (int i = 0; i < limit; i++) { if (done()) return true;StepMatch(); }
            return done();
        }
        private IEnumerator Settle() { Refresh();yield return null;yield return null;Refresh();yield return null; }
        // A match to MatchOver with a recorded best point and the racket greeting over (the harness of ZReplayButtonTests, which stays as it is).
        private IEnumerator OpenResult(PhoneScreen screen)
        {
            ReplayRecorder.Reset();ReplayRecorder.Enabled = true;
            yield return Boot(screen, true);rally.SetNewServe(false);
            PlayerPrefs.SetInt("sc.firstRun.tutorialSeen", 1);
            rec = app.GetComponent<ReplayRecorder>();player = app.GetComponent<ReplayPlayer>();
            rec.enabled = false;player.enabled = false;now = 1000;acc = 0;ReplayRecorder.Now = () => now;PointEndFreeze.Reset();PointEndFreeze.Now = () => now;
            poses = new[] { app.Players.Human.GetComponentInChildren<RacketGreetingPose>(true), app.Players.Rival.GetComponentInChildren<RacketGreetingPose>(true) };
            foreach (var pose in poses) pose.enabled = false;
            views = new[] { app.Players.Human.GetComponentInChildren<CharacterView>(true), app.Players.Rival.GetComponentInChildren<CharacterView>(true) };
            foreach (var view in views) view.enabled = false;
            swingView = UnityEngine.Object.FindFirstObjectByType<SwingView>();Assert.That(swingView, Is.Not.Null);
            rally.Autopilot = false;rally.AutopilotTimingSigmaMs = 30;rally.Seed = 9;rally.StyleOverride = null;
            Click("menu-play");yield return Settle();
            Assert.That(rally.Match, Is.Not.Null, "the match must start");
            Assert.That(Until(() => rally.Phase == RallyPhase.MatchOver), Is.True, "the match must finish");
            Assert.That(Until(() => rally.Human.Phase == BodyPhase.Waiting && rally.Rival.Phase == BodyPhase.Waiting, 30), Is.True, "both bodies end up waiting");
            Assert.That(Until(() => !rec.Recording, 5), Is.True, "the last point's tail is closed");
            hud.Tick(RallyHud.ResultInSeconds);
            app.DevTools = false;Find("dev-toggle").style.display = DisplayStyle.None;
            yield return Settle();
            Greet(0f);Greet((float)RacketGreetingPose.Seconds + .1f);
            Refresh();yield return Settle();
        }
        // The racket greeting, by hand (as ZReplayButtonTests does): each reading starts from a fresh drawing of the pose.
        private void Greet(float seconds) { foreach (var view in views) view.Animate(0f);foreach (var pose in poses) pose.Apply(seconds);Refresh(); }
        private IEnumerator OpenTheReplay()
        {
            Assert.That(Find<Button>("match-result-replay").enabledSelf, Is.True, "the button is ready");
            Click("match-result-replay");yield return Settle();
            Assert.That(player.Playing, Is.True, "the replay plays");
        }

        [Test] public void TheCameraNames_AreInTheTable_InBothLanguages()
        {
            var previous = Loc.Current;
            try
            {
                foreach (var language in new[] { Language.Spanish, Language.English })
                {
                    Loc.Current = language;
                    foreach (var angle in new[] { ReplayAngle.BackGlass, ReplayAngle.GlassCorner, ReplayAngle.CourtLevel })
                        Assert.That(RallyHud.ReplayCameraText(angle), Is.EqualTo(Expected(language, angle)), language + " " + angle);
                }
            }
            finally { Loc.Current = previous; }
        }

        [UnityTest] public IEnumerator TheTag_NamesTheCameraInTheAir_InBothLanguages_FitsAndStaysClearOfTheButtons([ValueSource(nameof(Phones))] PhoneScreen screen)
        {
            yield return OpenResult(screen);
            // The best point of this test is the synthetic rally, so the replay opened from the card goes through every angle.
            rec.Best.Clear();Fill(rec.Best);
            Assert.That(rec.Best.Count, Is.GreaterThan(700), "not vacuous: the kept point is the synthetic rally");
            var previous = Loc.Current;
            try
            {
                foreach (var language in new[] { Language.Spanish, Language.English })
                {
                    Loc.Current = language;
                    yield return OpenTheReplay();
                    string where = phone + " " + language;
                    var name = Find<Label>("match-replay-camera-name");var camera = Find("match-replay-camera");
                    var plan = player.Director.Plan;
                    Assert.That(plan.Count, Is.EqualTo(5), where + ": not vacuous: the replay is cut");
                    var expected = new List<ReplayAngle>();
                    for (int i = 0; i < plan.Count; i++) if (expected.Count == 0 || expected[expected.Count - 1] != plan.Shot(i).Angle) expected.Add(plan.Shot(i).Angle);
                    var seen = new List<ReplayAngle>();
                    ReplayAngle? last = null;
                    for (int i = 0; i < 6000 && player.Playing; i++)
                    {
                        if (last != player.Angle)
                        {
                            last = player.Angle;seen.Add(last.Value);
                            string ctx = where + " " + last;
                            Refresh();
                            Assert.That(name.text, Is.EqualTo(Expected(language, last.Value)), ctx + ": the name of the camera in the air");
                            Assert.That(camera.style.opacity.value, Is.EqualTo(0f), ctx + ": the new name starts transparent");
                            hud.Tick(.09f);
                            Assert.That(camera.style.opacity.value, Is.EqualTo(.5f).Within(.01f), ctx + ": half way through its 0.18 s fade");
                            hud.Tick(.2f);
                            Assert.That(camera.style.opacity.value, Is.EqualTo(1f), ctx + ": faded in");
                            Assert.That(Shown(name), Is.True, ctx + ": the name shows");
                            yield return null;yield return null; // the layout reads the new text on the next frames
                            AssertFits("match-replay", ctx);
                            var row = Find("match-replay-camera").worldBound;
                            Assert.That(row.Overlaps(Find("match-replay-slow").worldBound), Is.False, ctx + ": clear of «Cámara lenta»");
                            Assert.That(row.Overlaps(Find("match-replay-skip").worldBound), Is.False, ctx + ": clear of «Saltar»");
                            Assert.That(Find("match-replay-tag").worldBound.Contains(row.center), Is.True, ctx + ": the line is inside the tag");
                            var tally = Find("match-replay-tally").worldBound;
                            Assert.That(tally.width, Is.GreaterThan(0f), ctx + ": the tally bar shows");Assert.That(tally.height, Is.GreaterThan(tally.width), ctx + ": and it is a tall bar");
                        }
                        player.Tick(Frame);Refresh();
                    }
                    Assert.That(player.Playing, Is.False, where + ": the replay ended");
                    Assert.That(seen, Is.EqualTo(expected), where + ": the tag followed every cut, once each");
                    yield return Settle();
                }
            }
            finally { Loc.Current = previous; }
        }
    }
}

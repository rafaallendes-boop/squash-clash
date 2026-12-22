using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Rally;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Rally;
using SquashClash.Runtime.Shot;
using SquashClash.Runtime.Visual;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace SquashClash.Runtime.Tests
{
    // Match celebration (spec 2026-12-21-match-intro-vs-psa, §9 and criteria 15 to 19). The figures, the greeting and the celebration are driven
    // by hand, as ZRacketGreetingTests does, so each reading belongs to one frame.
    public sealed class ZMatchCelebrationTests : ZFirstRunFixture
    {
        private double now;
        private GreetingFigures figures;
        private MatchCelebrationPose celebration;
        private ReplayRecorder recorder;
        private ReplayPlayer player;
        private SwingView swingView;
        private bool was, wasLeft;
        // The pose of the last step as the greeting left it, before the celebration.
        private readonly System.Collections.Generic.Dictionary<string, GreetingFigures.Part>[] greeted =
            new System.Collections.Generic.Dictionary<string, GreetingFigures.Part>[2];

        [UnitySetUp] public IEnumerator Setup()
        {
            ZCareerPrefs.SaveAndClear();
            was = MatchCelebrationPose.On; wasLeft = Handedness.Left;
            MatchCelebrationPose.On = true;
            yield return Boot(false);
            app.Clock.Paused = false; app.DevTools = false;
            PointEndFreeze.Reset(); RivalServeRitual.Reset(); RacketGreetingPose.Enabled = true; ReplayRecorder.Reset();
            now = 1000; PointEndFreeze.Now = () => now; ReplayRecorder.Now = () => now;
            yield return null;
            figures = new GreetingFigures(app);
            swingView = UnityEngine.Object.FindFirstObjectByType<SwingView>(); Assert.That(swingView, Is.Not.Null);
            celebration = app.GetComponent<MatchCelebrationPose>(); Assert.That(celebration, Is.Not.Null, "the flow's object carries it");
            celebration.enabled = false;
            recorder = app.GetComponent<ReplayRecorder>(); recorder.enabled = false;
            player = app.GetComponent<ReplayPlayer>(); player.enabled = false;
        }

        [UnityTearDown] public IEnumerator Cleanup()
        {
            if (player != null) player.Cut();
            PointEndFreeze.Reset(); RivalServeRitual.Reset(); ReplayRecorder.Reset();
            MatchCelebrationPose.On = was; Handedness.Left = wasLeft;
            yield return Shutdown();
            ZCareerPrefs.Restore();
        }
        [OneTimeTearDown] public void Net() => ZCareerPrefs.Restore();

        // ---- harness ----
        private void Step()
        {
            app.Host.Advance(StepReal); controller.ProcessPending(); rally.Tick(); scape.Tick((float)StepReal);
            swingView.Tick(StepReal); now += StepReal;
            float dt = app.Clock.Paused ? 0 : (float)StepReal;
            figures.Draw(dt);
            for (int i = 0; i < 2; i++) greeted[i] = figures.Drawn[i];
            celebration.Apply(dt);
            Refresh();
        }
        private bool Until(Func<bool> done, double seconds)
        {
            for (int i = 0, n = (int)(seconds / StepReal); i < n && !done(); i++) Step();
            return done();
        }
        private void Run(double seconds) { for (int i = 0, n = (int)Math.Ceiling(seconds / StepReal); i < n; i++) Step(); }
        private void StartMatch(int target)
        {
            flow.ClosePractice(); rally.Autopilot = false; rally.Level = AiLevel.Easy; rally.Seed = 3;
            rally.SetParams(new RallyParams { MatchTarget = target, MatchMargin = 1 });
            Assert.That(rally.StartMatch(), Is.True);
        }
        private void Finish(PlayerId winner)
        {
            for (int i = 0; i < rally.Match.Target; i++) rally.Match.PointWon(winner);
            Assert.That(Until(() => rally.Phase == RallyPhase.MatchOver, 600), Is.True, "the match ends");
            Assert.That(rally.Match.Winner, Is.EqualTo(winner));
        }
        private bool BothGreeted => figures.Greets[0].Finished && figures.Greets[1].Finished;
        private void UntilCelebrating()
        {
            Assert.That(Until(() => BothGreeted, 30), Is.True, "premise: both greetings end");
            Assert.That(Until(() => celebration.Active, .1), Is.True, "the celebration starts after the greeting");
        }
        private void UntilElapsed(double t) => Assert.That(Until(() => celebration.Elapsed >= t, t + 1), Is.True, "reaches " + t);

        private static int Index(PlayerId id) => id == PlayerId.Human ? 0 : 1;
        private Transform Part(int figure, string name) => figures.Of(figure, name);
        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0, v.z);
        // The camera is behind the back glass, toward +z from the players.
        private float OffGallery(int i) => Vector3.Angle(Flat(-Part(i, "Torso").forward), Vector3.forward);
        private int RacketArm(int i) => figures.Views[i].RacketHand < 0 ? 1 : 0;
        private static string Side(int arm) => arm == 0 ? "L" : "R";
        private Vector3 Shoulder(int i, int arm) => Part(i, "UpperArm" + Side(arm)).localPosition;
        private Vector3 Wrist(int i, int arm)
        {
            var forearm = Part(i, "Forearm" + Side(arm));
            return forearm.localPosition + forearm.localRotation * Vector3.up * forearm.localScale.y;
        }
        private Vector3 RacketHead(int i) => Part(i, "Racket").localPosition;

        private void AssertAsGreeted(string why)
        {
            for (int i = 0; i < 2; i++)
                foreach (var name in GreetingFigures.Parts)
                {
                    var t = Part(i, name);
                    Assert.That(t.localPosition.Equals(greeted[i][name].P), Is.True, why + ": figure " + i + " " + name + " position");
                    Assert.That(t.localRotation.Equals(greeted[i][name].Q), Is.True, why + ": figure " + i + " " + name + " rotation");
                }
        }

        [Test] public void IsOnUnlessASuiteSwitchesItOff() => Assert.That(MatchIntroSuitePin.CelebrationWasOn, Is.True);

        // ---- criterion 15 and §9's table, for a win and a loss ----
        [Test] public void ItWaitsForTheGreeting_ThenTheWinnerRaisesAndTheLoserPats(
            [Values(PlayerId.Human, PlayerId.Rival)] PlayerId winner, [Values(false, true)] bool leftHanded)
        {
            Handedness.Left = leftHanded;
            StartMatch(1); Finish(winner);
            while (!BothGreeted)
            {
                Assert.That(celebration.Active, Is.False, "nothing before the greeting ends");
                AssertAsGreeted("before the greeting ends");
                Step();
                Assert.That(now, Is.LessThan(1000 + 700), "premise: the greeting ends");
            }
            UntilCelebrating();
            Assert.That(celebration.Winner, Is.EqualTo(winner));
            int w = Index(winner), l = 1 - w;
            var camera = UnityEngine.Camera.main.transform.position;
            Assert.That(camera.z, Is.GreaterThan(figures.Body(w).position.z), "premise: the gallery is behind the winner");

            // The pats, counted frame by frame while the winner is still turning and raising.
            int free = 1 - RacketArm(l), pats = 0;
            bool touching = false;
            while (celebration.Elapsed < .62)
            {
                Step();
                bool touch = Vector3.Distance(Wrist(l, free), RacketHead(l)) < .09f;
                if (touch && !touching) pats++;
                touching = touch;
            }
            Assert.That(pats, Is.EqualTo(3), "the free hand pats the strings three times");

            UntilElapsed(1.0);
            Assert.That(OffGallery(w), Is.LessThanOrEqualTo(5f), "the winner faces the gallery");
            Assert.That(figures.RacketOverHead(w), Is.GreaterThan(.1f), "the racket is up");
            int fist = 1 - RacketArm(w);
            Assert.That(Wrist(w, fist).y, Is.GreaterThan(Shoulder(w, fist).y + .2f), "the free fist is up");
            Assert.That(figures.TorsoOff(l), Is.LessThanOrEqualTo(5f), "the loser keeps looking at the winner");
            Assert.That(figures.RacketOverHead(l), Is.LessThan(0f), "the loser's racket is not up");

            UntilElapsed(2.0);
            Assert.That(OffGallery(w), Is.LessThanOrEqualTo(5f), "still facing the gallery");
            Assert.That(figures.RacketOverHead(w), Is.LessThan(0f), "the racket came down");
            Assert.That(Wrist(w, fist).y, Is.LessThan(Shoulder(w, fist).y), "the fist came down");
            Assert.That(RacketHead(l).y, Is.LessThan(Shoulder(l, RacketArm(l)).y - .35f), "the loser's racket hangs");
            var rest = RacketHead(l);
            Run(3);
            Assert.That(celebration.Active, Is.True);
            Assert.That(celebration.Elapsed, Is.EqualTo(MatchCelebration.Seconds), "it happens once and stays");
            Assert.That(OffGallery(w), Is.LessThanOrEqualTo(5f));
            Assert.That(Vector3.Distance(RacketHead(l), rest), Is.LessThan(.03f), "the loser stays still, but for breathing");
            for (int i = 0; i < 2; i++)
            {
                figures.AssertFigureTransform(i, "after the celebration");
                Assert.That(figures.Views[i].transform.childCount, Is.EqualTo(ReplayBuffer.Parts), "no new pieces on the live figure");
            }
        }

        [Test] public void Nothing_InPointOver_OrOutsideAMatch()
        {
            StartMatch(3);
            rally.Match.PointWon(PlayerId.Human);
            for (int i = 0, n = (int)(6 / StepReal); i < n; i++)
            {
                Step();
                Assert.That(celebration.Active, Is.False, "phase " + rally.Phase);
                AssertAsGreeted("in phase " + rally.Phase);
            }
            flow.ClosePractice();
            for (int i = 0, n = (int)(3 / StepReal); i < n; i++)
            {
                Step();
                Assert.That(celebration.Active, Is.False, "practice");
                AssertAsGreeted("practice");
            }
        }

        // ---- §9 rule 4 ----
        [Test] public void ItStopsWithThePausedClock_AndGoesOnFromThere()
        {
            StartMatch(1); Finish(PlayerId.Human); UntilCelebrating(); UntilElapsed(.45);
            app.Clock.Paused = true;
            Step();
            double held = celebration.Elapsed;
            var pose = RacketHead(0);
            Run(1);
            Assert.That(celebration.Elapsed, Is.EqualTo(held), "the clock is paused");
            Assert.That(Vector3.Distance(RacketHead(0), pose), Is.LessThan(1e-3f), "the pose holds");
            app.Clock.Paused = false;
            Run(.2);
            Assert.That(celebration.Elapsed, Is.InRange(held + .1, held + .3), "it goes on from where it was");
        }

        [UnityTest] public IEnumerator ItStopsWhileTheReplayIsOpen()
        {
            // The game never offers a replay for an autopilot match: this one is played with nobody touching the screen.
            flow.ClosePractice(); rally.Autopilot = false; rally.Level = AiLevel.Easy; rally.Seed = 9;
            rally.SetParams(new RallyParams { MatchTarget = 2, MatchMargin = 1 });
            Assert.That(rally.StartMatch(), Is.True);
            Assert.That(Until(() => { recorder.Capture((float)StepReal); return rally.Phase == RallyPhase.MatchOver; }, 600), Is.True, "the match ends");
            Assert.That(Until(() => { recorder.Capture((float)StepReal); return celebration.Active; }, 30), Is.True, "it starts");
            UntilElapsed(.3);
            hud.Tick(RallyHud.ResultInSeconds); Refresh(); yield return null; Refresh();
            var open = Find<Button>("match-result-replay");
            Assert.That(open.enabledSelf, Is.True, "premise: there is a replay to open");
            Click("match-result-replay"); Refresh(); yield return null; Refresh();
            Assert.That(hud.ReplayOpen, Is.True, "premise: the replay is open");
            Step();
            double held = celebration.Elapsed;
            Run(.5);
            Assert.That(celebration.Elapsed, Is.EqualTo(held), "held while the replay plays");
            player.Cut(); Refresh(); yield return null; Refresh();
            Assert.That(hud.ReplayOpen, Is.False, "premise: the replay is closed");
            Run(.5);
            Assert.That(celebration.Elapsed, Is.GreaterThan(held + .3), "it goes on");
        }

        // GreetingFigures.AssertUntouched, whole but for one thing (PO, 22 Dec 2026 12:20, docs/reviews/2026-11-18-po-approvals.md):
        // the left shoe's rotation, on the first frame of the rematch.
        private void AssertUntouchedButTheLeftShoeRotation(string why)
        {
            for (int i = 0; i < 2; i++)
            {
                Assert.That(figures.Greets[i].Greeting, Is.False, why + ": figure " + i + " greets");
                Assert.That(figures.Greets[i].TurnWeight, Is.EqualTo(0f), why + ": figure " + i + " turn weight");
                Assert.That(figures.Greets[i].RacketWeight, Is.EqualTo(0f), why + ": figure " + i + " racket weight");
                foreach (var part in GreetingFigures.Parts)
                {
                    Assert.That(figures.Drawn[i][part].P.Equals(figures.Neutral[i][part].P), Is.True, why + ": figure " + i + " " + part + " position");
                    if (part == "ShoeL") continue;
                    Assert.That(figures.Drawn[i][part].Q.Equals(figures.Neutral[i][part].Q), Is.True, why + ": figure " + i + " " + part + " rotation");
                }
                figures.AssertFigureTransform(i, why);
            }
        }

        // ---- criteria 16 and 18 ----
        [UnityTest] public IEnumerator Rematch_CutsItAtOnce_AndItHappensAgain()
        {
            StartMatch(1); Finish(PlayerId.Human);
            hud.Tick(RallyHud.ResultInSeconds); Refresh(); yield return null; Refresh();
            Assert.That(Find<Button>("match-result-rematch").enabledInHierarchy, Is.True, "Revancha works from the first frames");
            Assert.That(Find<Button>("match-result-menu").enabledInHierarchy, Is.True);
            UntilCelebrating(); UntilElapsed(.8);
            var first = rally.Match;
            Click("match-result-rematch"); Refresh();
            Step();
            Assert.That(rally.Match, Is.Not.SameAs(first), "premise: a new match");
            Assert.That(celebration.Active, Is.False);
            AssertAsGreeted("first frame of the rematch");
            AssertUntouchedButTheLeftShoeRotation("first frame of the rematch");
            for (int i = 0; i < 2; i++)
            {
                Assert.That(Part(i, "ShoeL").localRotation, Is.EqualTo(Quaternion.identity), "shoe");
                Assert.That(Part(i, "Contact shadow").localPosition, Is.EqualTo(figures.ShadowRest[i]), "shadow");
            }
            Finish(PlayerId.Rival); UntilCelebrating();
            Assert.That(celebration.Winner, Is.EqualTo(PlayerId.Rival), "it happens again, for the new match");
        }

        // Criterion 18 again, with the greeting over and every shoe and shadow at rest. Nothing here is compared with the figure before
        // the greeting put the shoes back, which CharacterView never writes (lote4-notas.md).
        [UnityTest] public IEnumerator Rematch_LeavesTheFiguresAsCharacterViewDrawsThem_AndItHappensAgain()
        {
            StartMatch(1); Finish(PlayerId.Human);
            UntilCelebrating(); UntilElapsed(.8);
            hud.Tick(RallyHud.ResultInSeconds); Refresh(); yield return null; Refresh();
            Click("match-result-rematch"); Refresh();
            Step();
            Assert.That(celebration.Active, Is.False);
            AssertAsGreeted("first frame of the rematch");
            for (int i = 0; i < 2; i++)
            {
                Assert.That(figures.Greets[i].Greeting, Is.False, "greeting over");
                foreach (var shoe in new[] { "ShoeL", "ShoeR" }) Assert.That(Part(i, shoe).localRotation, Is.EqualTo(Quaternion.identity), shoe);
                Assert.That(Part(i, "Contact shadow").localPosition, Is.EqualTo(figures.ShadowRest[i]), "shadow position");
                Assert.That(Part(i, "Contact shadow").localRotation, Is.EqualTo(Quaternion.identity), "shadow rotation");
            }
            Finish(PlayerId.Rival); UntilCelebrating();
            Assert.That(celebration.Winner, Is.EqualTo(PlayerId.Rival), "it happens again, for the new match");
        }

        [UnityTest] public IEnumerator LeavingToTheMenu_CutsItAtOnce()
        {
            StartMatch(1); Finish(PlayerId.Human); UntilCelebrating(); UntilElapsed(.8);
            hud.Tick(RallyHud.ResultInSeconds); Refresh(); yield return null; Refresh();
            Click("match-result-menu"); Refresh();
            Step();
            AssertAsGreeted("first frame in the menu");
        }

        // ---- criterion 19 ----
        [Test] public void TheRecorderNeverSeesIt()
        {
            ReplayRecorder.IncludeAutopilot = true;
            flow.ClosePractice(); rally.Autopilot = true; rally.Level = AiLevel.Easy; rally.Seed = 3;
            rally.SetParams(new RallyParams { MatchTarget = 1, MatchMargin = 1 });
            Assert.That(rally.StartMatch(), Is.True);
            bool recorded = false;
            int celebrating = 0;
            for (int i = 0, n = (int)(600 / StepReal); i < n && celebrating < (int)(2.5 / StepReal); i++)
            {
                Step();
                recorder.Capture((float)StepReal);
                recorded |= recorder.Recording;
                if (!celebration.Active) continue;
                celebrating++;
                Assert.That(recorder.Recording, Is.False, "the tail is closed before the celebration starts");
            }
            Assert.That(recorded, Is.True, "premise: the point was recorded");
            Assert.That(celebrating, Is.GreaterThan(0), "it starts");
        }

        // ---- §9 rule 6 (P4) ----
        [UnityTest] public IEnumerator InTheFinal_ItWaitsForTheCupToClose()
        {
            ZCareerPrefs.Seed(15);
            flow.OpenMenu(); Refresh(); yield return null;
            Click("menu-career"); Refresh(); yield return null;
            Click("career-stage-16"); Refresh(); yield return null;
            ZCareerPrefs.SkipPoster(root); Refresh(); yield return null;
            Assert.That(flow.CareerStagePlaying, Is.EqualTo(15), "premise: the final is on court");
            for (int i = 0; i < rally.Match.Target; i++) rally.Match.PointWon(PlayerId.Human);
            Finish(PlayerId.Human);
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.CareerPoster), "premise: the cup is up");
            Assert.That(Until(() => BothGreeted, 30), Is.True, "premise: greeted under the cup");
            Run(1);
            Assert.That(celebration.Active, Is.False, "not while the cup covers the court");
            ZCareerPrefs.SkipPoster(root); Refresh(); yield return null; Refresh();
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.None), "premise: the cup is closed");
            Assert.That(Until(() => celebration.Active, .1), Is.True, "it starts when the cup closes");
        }
    }

    // Criterion 17: with the racket up the winner is not covered by the result card or by the score.
    public sealed class ZMatchCelebrationLayoutTests : ZDeviceFixture
    {
        private bool was;

        [UnityTearDown] public IEnumerator Cleanup()
        {
            PointEndFreeze.Reset();
            MatchCelebrationPose.On = was;
            yield return Shutdown();
        }

        public static PhoneScreen[] SeAndSixteenPro => new[] { Phones[0], Phones[2] };

        [UnityTest] public IEnumerator TheRaisedRacketIsNotCovered(
            [ValueSource(nameof(SeAndSixteenPro))] PhoneScreen screen, [Values(PlayerId.Human, PlayerId.Rival)] PlayerId winner)
        {
            was = MatchCelebrationPose.On; MatchCelebrationPose.On = true;
            yield return Boot(screen, false);
            app.Clock.Paused = false; app.DevTools = false;
            double now = 1000;
            PointEndFreeze.Reset(); PointEndFreeze.Now = () => now;
            var figures = new GreetingFigures(app);
            var celebration = app.GetComponent<MatchCelebrationPose>(); celebration.enabled = false;
            flow.ClosePractice(); rally.Level = AiLevel.Easy; rally.Seed = 3;
            rally.SetParams(new RallyParams { MatchTarget = 1, MatchMargin = 1 });
            Assert.That(rally.StartMatch(), Is.True);
            rally.Match.PointWon(winner);
            void Step()
            {
                app.Host.Advance(StepReal); controller.ProcessPending(); rally.Tick(); now += StepReal;
                figures.Draw((float)StepReal); celebration.Apply((float)StepReal); Refresh();
            }
            for (int i = 0; i < (int)(600 / StepReal) && celebration.Elapsed < 1.0; i++) Step();
            Assert.That(celebration.Elapsed, Is.GreaterThanOrEqualTo(1.0), "premise: the racket is up");
            hud.Tick(RallyHud.ResultInSeconds);
            for (int i = 0; i < 4; i++) { Refresh(); yield return null; Step(); }

            int w = winner == PlayerId.Human ? 0 : 1;
            var camera = UnityEngine.Camera.main;
            var card = Find("match-result-card").worldBound;
            var score = Find("rally-score").worldBound;
            Assert.That(card.height, Is.GreaterThan(0), "premise: the card is up");
            foreach (var part in new[] { "Racket", "Head" })
            {
                var world = figures.Of(w, part).position;
                var at = RuntimePanelUtils.CameraTransformWorldToPanel(root.panel, world, camera);
                Assert.That(card.Contains(at), Is.False, screen + ": the card covers the " + part + " at " + at + ", card " + card);
                Assert.That(score.Contains(at), Is.False, screen + ": the score covers the " + part + " at " + at + ", score " + score);
                Assert.That(root.worldBound.Contains(at), Is.True, screen + ": the " + part + " is on screen, at " + at);
            }
        }
    }
}

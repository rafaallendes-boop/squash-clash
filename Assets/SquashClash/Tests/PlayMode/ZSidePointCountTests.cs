using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Court;
using SquashClash.Core.Localization;
using SquashClash.Core.Players;
using SquashClash.Core.Rally;
using SquashClash.Core.Shot;
using SquashClash.Core.Simulation;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Players;
using SquashClash.Runtime.Rally;
using SquashClash.Runtime.Shot;
using SquashClash.Runtime.Visual;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace SquashClash.Runtime.Tests
{
    // «Puntos por lado» in real matches: CA-3(b), CA-6 on the row, CA-7, CA-8 and CA-9 (spec 2026-12-15-puntos-por-lado).
    public sealed class ZSidePointCountTests : ZSidePointFixture
    {
        private const int HoldCap = 3000;
        private readonly List<string> mismatches = new List<string>();

        [SetUp]
        public void ClearMismatches() => mismatches.Clear();

        private SidePointTally Tally => rally.SidePoints;

        private void CompareMatch(string what)
        {
            if (oracle.Sided + oracle.NoSide != rally.Match.Human)
                oracle.Failures.Add(what + ": forehand " + oracle.Forehand + " + backhand " + oracle.Backhand + " + without side " + oracle.NoSide + " != Match.Human " + rally.Match.Human);
            var expected = (oracle.Forehand, oracle.Backhand, oracle.NoSide, oracle.SumK, oracle.Rejections);
            var actual = (Tally.Forehand, Tally.Backhand, Tally.NoSide, Tally.Accepted, Tally.Rejected);
            if (!expected.Equals(actual))
                mismatches.Add(what + ": (forehand, backhand, without side, accepted, rejected) recount " + expected + ", feature " + actual);
        }

        private void AssertNoMismatch()
            => Assert.That(mismatches, Is.Empty, "the feature does not match the independent recount:\n" + string.Join("\n", mismatches) + "\n" + oracle.Report());

        // ---- CA-3(b) ----
        [UnityTest]
        public IEnumerator CA03b_EveryAcceptedStrokeUsesTheSideOfTheRealContact([Values(false, true)] bool leftHanded)
        {
            var received = new List<(StrokeSide side, bool accepted)>();
            yield return StartDemo(Phones[2], RivalStyleId.Fondista, () =>
            {
                Handedness.Left = leftHanded;
                rally.SidePoints.CandidateReceived += (side, accepted) => received.Add((side, accepted));
            });
            yield return FinishDemo();
            AssertOracleClean();
            Assert.That(oracle.Accepted, Is.Not.Empty, "scenario: the Demo has accepted human strokes");
            Assert.That(oracle.Accepted.All(c => c.Left == leftHanded), Is.True, "scenario: the hand was read inside each callback");
            TestContext.WriteLine("accepted human strokes " + oracle.Accepted.Count + ", plan/contact side crossings " + oracle.Crossings);
            var accepted = received.Where(r => r.accepted).Select(r => r.side).ToArray();
            Assert.That(accepted, Is.EqualTo(oracle.Accepted.Select(c => c.Drawn).ToArray()),
                "one delivered side per accepted stroke, equal to BodyAt(ContactStep).SideFor(contact) passed through the hand; plan/contact crossings: " + oracle.Crossings);
        }

        // ---- CA-6 on the real row ----
        [UnityTest]
        public IEnumerator CA06_OnlyTheStrongSideOfTheProfileIsMarked(
            [Values(PlayerCatalog.FinisherId, PlayerCatalog.TacticianId, PlayerCatalog.ReferenceId, PlayerCatalog.RetrieverId)] string profile,
            [Values(false, true)] bool leftHanded)
        {
            yield return StartDemo(Phones[2], RivalStyleId.Fondista, () =>
            {
                app.DevTools = false;
                PlayerPrefs.SetString(PlayerSelection.PublicPreferenceKey, profile);
                Handedness.Left = leftHanded;
            });
            Assert.That(rally.MatchProfileId, Is.EqualTo(profile), "scenario: the match plays with the profile under test");
            yield return FinishDemo();
            // A profile can lose the seeded match without one point with a side (the finisher, right-handed, does). Only then, the same profile
            // and hand play rematches with other autopilot seeds against a noisier rival; the premise below is asserted on the match that is shown.
            for (int seed = 10; seed < 22 && oracle.Sided == 0; seed++)
            {
                AssertOracleClean();
                NoisyRival();
                rally.Seed = seed;
                Click("match-result-rematch");
                yield return Settle();
                yield return FinishDemo();
            }
            Assert.That(rally.MatchProfileId, Is.EqualTo(profile), "scenario: the rematches keep the profile under test");
            AssertOracleClean();
            Assert.That(oracle.Sided, Is.Positive, "scenario: the player wins at least one point with a side");
            var row = Find(RowName);
            Assert.That(Shown(row), Is.True, "the row is shown");
            string strong = profile == PlayerCatalog.FinisherId ? ForehandName : profile == PlayerCatalog.TacticianId ? BackhandName : null;
            var marked = row.Query<VisualElement>().Where(e => e.ClassListContains(StrongClass)).ToList().Select(e => e.name).ToArray();
            Assert.That(marked, Is.EqualTo(strong == null ? new string[0] : new[] { strong }), profile + (leftHanded ? ", left-handed" : ", right-handed"));
            foreach (string side in new[] { ForehandName, BackhandName })
                Assert.That(Shown(Find(side)), Is.True, side + " is shown");
        }

        // ---- CA-7 ----
        private void PlayToEnd(string origin, Action frame)
        {
            oracle.Origin = origin;
            int limit = (int)(1500 / StepReal);
            for (int i = 0; i < limit && rally.Phase != RallyPhase.MatchOver; i++) frame();
            Assert.That(rally.Phase, Is.EqualTo(RallyPhase.MatchOver), origin + ": the match finishes\n" + oracle.Report());
        }

        // A real long frame: ONE Host.Advance of at most 8 steps between two Ticks, then ProcessPending and Tick.
        private void LongFrame()
        {
            long before = app.Host.Current.Step;
            app.Host.Advance(StepReal * 8);
            oracle.Advances++;
            oracle.HeldSteps = (int)(app.Host.Current.Step - before);
            controller.ProcessPending();
            oracle.Tick();
        }

        // Held Tick: once the human's Applied record is seen, keep advancing without Tick until the host stops running (cap: HoldCap advances).
        private void HeldFrame()
        {
            long before = app.Host.Current.Step;
            app.Host.Advance(StepReal);
            oracle.Advances++;
            controller.ProcessPending();
            if (oracle.AppliedSinceTick)
            {
                before = app.Host.Current.Step;
                int held = 0;
                while (app.Host.IsRunning && held < HoldCap)
                {
                    app.Host.Advance(StepReal);
                    oracle.Advances++;
                    controller.ProcessPending();
                    held++;
                }
                Assert.That(held, Is.LessThan(HoldCap), "held Tick: the host stops within the declared cap");
                oracle.HeldSteps = (int)(app.Host.Current.Step - before);
            }
            oracle.Tick();
        }

        [UnityTest]
        public IEnumerator CA07_TheCountMatchesAnIndependentRecount()
        {
            yield return StartDemo(Phones[2]);
            PlayToEnd("drive", Step);
            CompareMatch("seed 9, Drive frames");
            if (oracle.TotalSameTick == 0)
            {
                rally.Rematch();
                PlayToEnd("long-frame", LongFrame);
                CompareMatch("seed 9, real long frames");
            }
            if (oracle.TotalSameTick == 0)
            {
                rally.Rematch();
                PlayToEnd("held-tick", HeldFrame);
                CompareMatch("seed 9, held Tick");
            }
            // Spec CA-7: if the seed has no rival error after a human stroke, a scenario that produces one is added. Drive frames, noisier rival.
            for (int seed = 10; seed < 22 && oracle.TotalRivalErrors == 0; seed++)
            {
                NoisyRival();
                rally.Seed = seed;
                rally.Rematch();
                PlayToEnd("drive, noisy rival", Step);
                CompareMatch("seed " + seed + ", noisy rival");
            }
            TestContext.WriteLine(oracle.Report());
            AssertOracleClean();
            Assert.That(oracle.TotalSameTick, Is.Positive, "at least one point closes inside the Tick that accepted the last human stroke\n" + oracle.Report());
            Assert.That(oracle.TotalRivalErrors, Is.Positive, "scenario: a rival error after a human stroke appears\n" + oracle.Report());
            AssertNoMismatch();
        }

        // A human serve the rival cannot reach: the point is won without any human racket contact.
        [UnityTest]
        public IEnumerator CA07_APointWonOnTheServeHasNoSide()
        {
            // The receiver starts beside the serve's landing, so it needs no run to return it. It misses on timing instead: a huge release
            // noise, without the margin that keeps the rival's release inside its contact window.
            yield return StartDemo(Phones[2], RivalStyleId.Fondista, () =>
            {
                var p = rally.Params.Clone();
                p.MediumTimingSigmaMs = 1e7;
                p.FondoReleaseMarginSigma = 0;
                rally.SetParams(p);
            });
            Assert.That(Run(() => oracle.Points >= 1, 120), Is.True, "scenario: the first point ends");
            AssertOracleClean();
            Assert.That(oracle.LastResult.Value.Winner, Is.EqualTo((PlayerId?)PlayerId.Human), "scenario: the human wins on the serve");
            Assert.That(oracle.LastResult.Value.Shots, Is.Zero, "scenario: nobody touched the ball with the racket");
            Assert.That(oracle.NoSide, Is.EqualTo(1));
            CompareMatch("serve winner");
            AssertNoMismatch();
            TestContext.WriteLine(oracle.Report());
        }

        // The stroke limit leaves an Applied record unevaluated: neither accepted nor rejected.
        [UnityTest]
        public IEnumerator CA07_TheStrokeLimitLeavesTheCandidateUnevaluated()
        {
            yield return StartDemo(Phones[2], RivalStyleId.Fondista, () =>
            {
                FatigueOff();
                var p = rally.Params.Clone();
                p.MaxShots = 1;
                rally.SetParams(p);
            });
            Assert.That(Run(() => rally.Phase == RallyPhase.HumanReception && rally.Rules.Shots == 1, 300), Is.True, "scenario: the rival's contact reaches the limit");
            int pointsBefore = oracle.Points, faultsBefore = rally.SystemFaults;
            var before = (Tally.Accepted, Tally.Rejected);
            Assert.That(controller.Plan.Exists, Is.True, "scenario: the human can strike this ball");
            long launch = app.Host.LaunchId;
            double star = RealAt(controller.Plan.TStarStep);
            AdvanceWithoutTick(star);
            Enqueue(star, new Vector2(3.2f, 2.2f), .5f);
            int held = 0;
            while (!oracle.AppliedSinceTick && held < HoldCap)
            {
                app.Host.Advance(StepReal);
                controller.ProcessPending();
                held++;
            }
            Assert.That(oracle.AppliedSinceTick, Is.True, "scenario: the Applied record of the new launch is observed within the declared cap");
            Assert.That(app.Host.LaunchId, Is.EqualTo(launch));
            Assert.That(oracle.Points, Is.EqualTo(pointsBefore), "scenario: the point is still open before the Tick");
            oracle.Tick();
            Assert.That(oracle.Points, Is.EqualTo(pointsBefore + 1), "the Tick cuts the point");
            AssertOracleClean();
            Assert.That(oracle.LastResult.Value.Winner, Is.Null, "no winner");
            Assert.That(oracle.LastDeltaFaults, Is.Zero, "no system fault");
            Assert.That(rally.SystemFaults, Is.EqualTo(faultsBefore));
            Assert.That(oracle.LastClass, Is.EqualTo("unevaluated"));
            Assert.That((Tally.Accepted, Tally.Rejected), Is.EqualTo(before), "an unevaluated record is delivered neither as accepted nor as rejected");

            // Lift the limit and finish: the unevaluated record stays out of both sums.
            var lifted = rally.Params.Clone();
            lifted.MaxShots = 200;
            rally.SetParams(lifted);
            PlayToEnd("drive", Step);
            AssertOracleClean();
            CompareMatch("after a cut point");
            TestContext.WriteLine(oracle.Report());
            AssertNoMismatch();
        }

        // ---- CA-8 ----
        private double RealAt(double steps)
        {
            var t = SimTime.FromSteps(steps);
            Assert.That(app.Host.ClockMap.TrySimToReal(t.Step, t.Fraction, out var real), Is.True, "the step maps to real time");
            return real;
        }

        private void AdvanceWithoutTick(double target)
        {
            for (int i = 0; i < 6000 && app.Host.ObservedRealTime + StepReal < target - 1e-10; i++)
            {
                app.Host.Advance(StepReal);
                controller.ProcessPending();
            }
            double left = target - app.Host.ObservedRealTime;
            if (left > 0) app.Host.Advance(left);
            controller.ProcessPending();
        }

        private void AdvanceTo(double target)
        {
            for (int i = 0; i < 6000 && app.Host.ObservedRealTime + StepReal < target - 1e-10; i++) Step();
            double left = target - app.Host.ObservedRealTime;
            if (left > 0) app.Host.Advance(left);
            controller.ProcessPending();
            oracle.Tick();
        }

        private void Enqueue(double release, Vector2 aim, float power, double? began = null)
        {
            controller.Enqueue(new ClosedGesture(app.Host.LaunchId, Guid.NewGuid().ToString("N"), 1, began ?? app.Host.LaunchRealTime + .01, release, true,
                GestureOutcome.Swing, aim, power, app.Host.ActiveConfig.Source, "fixture", release));
            controller.ProcessPending();
        }

        // Runs the Demo and offers each new human reception to the test (with the autopilot off for that reception) until the recount holds the wanted stroke.
        private bool FindStroke(Func<bool> play, Func<SideCandidate, bool> wanted, int maxReceptions)
        {
            long seen = -1;
            int receptions = 0, limit = (int)(9000 / StepReal);
            for (int i = 0; i < limit && receptions < maxReceptions; i++)
            {
                if (oracle.Accepted.Any(wanted)) return true;
                if (rally.Phase == RallyPhase.MatchOver) { rally.Rematch(); continue; }
                if (rally.Phase == RallyPhase.HumanReception && app.Host.LaunchId != seen)
                {
                    seen = app.Host.LaunchId;
                    receptions++;
                    rally.Autopilot = false;
                    bool took = play();
                    // The next reception decides its autopilot shot at its launch, so the autopilot must be on again before that.
                    rally.Autopilot = true;
                    if (took) Assert.That(Run(() => app.Host.LaunchId != seen || rally.Phase != RallyPhase.HumanReception, 30), Is.True, "the taken reception moves on");
                    continue;
                }
                Step();
            }
            return oracle.Accepted.Any(wanted);
        }

        [UnityTest]
        public IEnumerator CA08a_AVolleyChosenByTouchIsDeliveredWithTheSideOfItsRealContact()
        {
            var received = new List<(StrokeSide side, bool accepted)>();
            yield return StartDemo(Phones[2], RivalStyleId.Fondista, () =>
            {
                FatigueOff();
                rally.SidePoints.CandidateReceived += (side, ok) => received.Add((side, ok));
            });
            SideCandidate found = null;
            int index = -1;
            var snapshot = new List<(StrokeSide side, bool accepted)>();
            rally.PointEnded += _ =>
            {
                if (found != null) return;
                found = oracle.Accepted.FirstOrDefault(c => c.Opportunity == Opportunity.Volley && c.VolleyReference);
                if (found != null) { index = oracle.TotalAccepted - oracle.Accepted.Count + oracle.Accepted.IndexOf(found); snapshot = received.Where(r => r.accepted).ToList(); }
            };
            bool ok2 = FindStroke(() =>
            {
                if (!controller.TryVolleyWindow(out double from, out double until)) return false;
                double touch = Math.Min(until, from + .05);
                if (touch < app.Host.ObservedRealTime) return false;
                AdvanceTo(touch);
                if (rally.Phase != RallyPhase.HumanReception) return false;
                controller.GestureBegan(touch);
                if (!controller.VolleyCommitted) return false;
                double star = RealAt(controller.Volley.Plan.TStarStep);
                AdvanceWithoutTick(star);
                Enqueue(star, new Vector2(3.2f, 2.2f), .5f, touch);
                return true;
            }, c => c.Opportunity == Opportunity.Volley && c.VolleyReference, 400);
            AssertOracleClean();
            Assert.That(ok2 && found != null, Is.True, "scenario: a volley chosen by touch is accepted by the rules\n" + oracle.Report());
            Assert.That(found.Drawn, Is.EqualTo(found.Reference.BodyAt(found.ContactStep).SideFor(found.Contact)), "scenario: right-handed, the drawn side is the geometric one");
            Assert.That(snapshot.Count, Is.GreaterThan(index), "the feature received the volley as an accepted candidate");
            Assert.That(snapshot[index].side, Is.EqualTo(found.Drawn), "the volley is delivered with the side of its real contact against the volley reference");
        }

        [UnityTest]
        public IEnumerator CA08b_ATwoWallShotIsDeliveredWithTheSideOfItsRealContact()
        {
            var received = new List<(StrokeSide side, bool accepted)>();
            yield return StartDemo(Phones[2], RivalStyleId.Fondista, () =>
            {
                FatigueOff();
                rally.SidePoints.CandidateReceived += (side, ok) => received.Add((side, ok));
            });
            SideCandidate found = null;
            int index = -1, attempt = 0;
            var snapshot = new List<(StrokeSide side, bool accepted)>();
            rally.PointEnded += _ =>
            {
                if (found != null) return;
                found = oracle.Accepted.FirstOrDefault(c => c.Boast);
                if (found != null) { index = oracle.TotalAccepted - oracle.Accepted.Count + oracle.Accepted.IndexOf(found); snapshot = received.Where(r => r.accepted).ToList(); }
            };
            float[] offsets = { -.8f, -.5f, -1.1f, -1.4f, -.3f, -1.7f };
            bool ok2 = FindStroke(() =>
            {
                if (!controller.Plan.Exists || controller.Plan.TStarStep < 0) return false;
                var t = SimTime.FromSteps(controller.Plan.TStarStep);
                if (!app.Host.ClockMap.TrySimToReal(t.Step, t.Fraction, out double star)) return false;
                var p = controller.Plan.PStar;
                var aim = new SideAim(SideAim.NearWall(p.x, app.Host.ActiveConfig.Court), Mathf.Max(.5f, p.z + offsets[attempt++ % offsets.Length]), 1.4f);
                AdvanceWithoutTick(star);
                controller.Enqueue(new ClosedGesture(app.Host.LaunchId, Guid.NewGuid().ToString("N"), 1, app.Host.LaunchRealTime + .01, star, true,
                    GestureOutcome.Swing, aim.UV, .8f, app.Host.ActiveConfig.Source, "fixture", star, side: aim));
                controller.ProcessPending();
                return true;
            }, c => c.Boast, 400);
            AssertOracleClean();
            Assert.That(ok2 && found != null, Is.True, "scenario: a two-wall shot is solved, applied and accepted by the rules\n" + oracle.Report());
            Assert.That(snapshot.Count, Is.GreaterThan(index), "the feature received the two-wall shot as an accepted candidate");
            Assert.That(snapshot[index].side, Is.EqualTo(found.Drawn), "the two-wall shot is delivered with the side of its real contact");
        }

        // CA-8(c). A rejection with what the code already exposes: the point's rules are created with a wide line footprint (RallyParams.FootprintRadius,
        // read once by NewRules), while the ball of that point is planned with the normal one. A rival ball close to the tin is then legal for the shot
        // contract (the human's stroke is Applied) and already lost for the rules (RacketContact refuses it). The Tick is held until the Applied record.
        [UnityTest]
        public IEnumerator CA08c_ARejectedStrokeDoesNotGiveASide()
        {
            const double Wide = .8, Normal = .02;
            yield return StartDemo(Phones[2], RivalStyleId.Fondista, () =>
            {
                FatigueOff();
                var p = rally.Params.Clone();
                p.FootprintRadius = Wide;
                rally.SetParams(p);
                app.Host.Launched += _ => rally.Params.FootprintRadius = Normal;
                rally.PointEnded += _ => rally.Params.FootprintRadius = Wide;
            });
            long seen = -1;
            int receptions = 0, limit = (int)(9000 / StepReal);
            for (int i = 0; i < limit && receptions < 600 && oracle.TotalRejections == 0; i++)
            {
                if (rally.Phase == RallyPhase.MatchOver) { CompareMatch("match " + oracle.Matches); rally.Rematch(); continue; }
                if (rally.Phase == RallyPhase.HumanReception && app.Host.LaunchId != seen)
                {
                    seen = app.Host.LaunchId;
                    receptions++;
                    if (controller.Plan.Exists && controller.Plan.TStarStep >= 0)
                    {
                        var t = SimTime.FromSteps(controller.Plan.TStarStep);
                        if (app.Host.ClockMap.TrySimToReal(t.Step, t.Fraction, out double star))
                        {
                            rally.Autopilot = false;
                            AdvanceWithoutTick(star);
                            Enqueue(star, new Vector2(3.2f, 2.2f), .5f);
                            for (int held = 0; held < 400 && !oracle.AppliedSinceTick; held++)
                            {
                                app.Host.Advance(StepReal);
                                controller.ProcessPending();
                            }
                            oracle.Tick();
                            rally.Autopilot = true;
                            continue;
                        }
                    }
                }
                Step();
            }
            TestContext.WriteLine("receptions " + receptions + "; " + oracle.Report());
            AssertOracleClean();
            Assert.That(oracle.TotalRejections, Is.Positive, "scenario: the rules refuse an Applied human stroke\n" + oracle.Report());
            Assert.That(oracle.Rejected.Count, Is.Positive);
            CompareMatch("match with a rejected stroke");
            AssertNoMismatch();
        }

        // ---- CA-9 ----
        [UnityTest]
        public IEnumerator CA09_RematchAndLeavingStartFromZero()
        {
            yield return StartDemo(Phones[2]);
            yield return FinishDemo();
            AssertOracleClean();
            Assert.That(oracle.Sided, Is.Positive, "scenario: the Demo yields points with a side");
            var row = Find(RowName);
            Assert.That(Shown(row), Is.True, "the row shows in the first result");
            Assert.That(VisibleText(row), Is.EqualTo(ExpectedLine(oracle.Forehand, oracle.Backhand, Language.Spanish)));

            Click("match-result-rematch");
            yield return Settle();
            Assert.That((Tally.Forehand, Tally.Backhand, Tally.NoSide, Tally.Accepted, Tally.Rejected), Is.EqualTo((0, 0, 0, 0, 0)), "a rematch starts from zero");
            Assert.That(Shown(row), Is.False, "no row during the rematch");
            yield return FinishDemo();
            AssertOracleClean();
            CompareMatch("rematch");
            AssertNoMismatch();

            Click("match-result-menu");
            yield return Settle();
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Menu));
            Assert.That((Tally.Forehand, Tally.Backhand, Tally.NoSide, Tally.Accepted, Tally.Rejected), Is.EqualTo((0, 0, 0, 0, 0)), "leaving the match starts from zero");
            Assert.That(Shown(row), Is.False, "no row in the menu");
            Click("menu-play");
            yield return Settle();
            yield return FinishDemo();
            AssertOracleClean();
            CompareMatch("match after leaving");
            AssertNoMismatch();
        }

        [UnityTest]
        public IEnumerator CA09_TheExtendedCardSwitchHidesTheRow()
        {
            yield return StartDemo(Phones[2], RivalStyleId.Fondista, () => RallyHud.ExtendedCardOn = false);
            yield return FinishDemo();
            AssertOracleClean();
            Assert.That(oracle.Sided, Is.Positive, "scenario: the Demo yields points with a side");
            CompareMatch("extended card off");
            AssertNoMismatch();
            Assert.That(Shown(Find("match-result")), Is.True);
            Assert.That(Shown(Find(RowName)), Is.False, "the basic card has no row even with points by side");
            // Control: the same match with the switch on does show it.
            RallyHud.ExtendedCardOn = true;
            Click("match-result-rematch");
            yield return Settle();
            yield return FinishDemo();
            Assert.That(Shown(Find(RowName)), Is.True, "control: with the switch on the row is shown");
        }

        [UnityTest]
        public IEnumerator CA09_TheRowShowsInAQuickMatch()
        {
            yield return StartDemo(Phones[2]);
            yield return FinishDemo();
            AssertRowOfFinishedMatch();
        }

        [UnityTest]
        public IEnumerator CA09_TheRowShowsInAChallenge()
        {
            yield return OpenMenu(Phones[2], Language.Spanish);
            Assert.That(ChallengeCode.TryCreate(AiLevel.Medium, RivalStyleId.Fondista, 7, 4, 12, out var friend), Is.True);
            rally.Autopilot = true;
            rally.AutopilotTimingSigmaMs = 30;
            rally.Seed = 9;
            Click("menu-challenge");
            yield return Settle();
            Find<TextField>("challenge-input").value = friend.ShareText;
            Click("challenge-play");
            yield return Settle();
            Assert.That(rally.Match, Is.Not.Null, "scenario: the challenge match starts");
            Assert.That(flow.ChallengePlaying, Is.EqualTo(friend));
            yield return FinishDemo();
            AssertRowOfFinishedMatch();
        }

        [UnityTest]
        public IEnumerator CA09_TheRowShowsInACareerStage()
        {
            yield return OpenMenu(Phones[2], Language.Spanish);
            rally.Autopilot = true;
            rally.AutopilotTimingSigmaMs = 30;
            rally.Seed = 9;
            Click("menu-career");
            yield return Settle();
            Click("career-stage-1");
            yield return Settle();
            Assert.That(flow.CareerStagePlaying, Is.EqualTo(0), "scenario: the stage match starts");
            yield return FinishDemo();
            AssertRowOfFinishedMatch();
        }

        private void AssertRowOfFinishedMatch()
        {
            AssertOracleClean();
            Assert.That(oracle.Sided, Is.Positive, "scenario: the player wins at least one point with a side\n" + oracle.Report());
            var row = Find(RowName);
            Assert.That(Shown(row), Is.True, "the row is shown\n" + oracle.Report());
            Assert.That(VisibleText(row), Is.EqualTo(ExpectedLine(oracle.Forehand, oracle.Backhand, Language.Spanish)));
            var layer = Find("match-result");
            Assert.That(row.parent, Is.SameAs(layer), "the row lives in the result layer, outside the card");
            Assert.That(layer.IndexOf(row), Is.EqualTo(layer.IndexOf(Find("match-result-card")) - 1), "right before the card");
        }
    }
}

using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using SquashClash.Core.Rally;
using SquashClash.Core.Shot;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Rally;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace SquashClash.Runtime.Tests
{
    public sealed class ZVolleyPracticeTests : ZDeviceFixture
    {
        private const string VolleyButton = "match-result-practice-volley";
        private const string ReceptionButton = "match-result-practice-reception";
        private const string RematchButton = "match-result-rematch";
        private const string ShareButton = "match-result-share";
        private const string MenuButton = "match-result-menu";
        private const string LeaveButton = "match-result-leave";
        private const string PlayAgainButton = "drill-end-play";
        private const BindingFlags PrivateInstance = BindingFlags.NonPublic | BindingFlags.Instance;

        private static readonly string[] MatchKeys = PersonalRecords.AllKeys().Concat(FirstMatchHints.AllKeys())
            .Concat(new[] { FirstRunFlow.ReceivingPracticeSeenKey, FirstRunFlow.RivalMatchesKey, "sc.firstRun.level", "sc.firstRun.tutorialSeen" })
            .Distinct().ToArray();
        private (bool Exists, float Value)[] before;

        [UnitySetUp]
        public IEnumerator Setup()
        {
            before = ReadPrefs();
            yield return Boot(Phones[0], true);
            PrepareApp();
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            yield return Shutdown();
            WritePrefs(before);
        }

        private void PrepareApp()
        {
            app.DevTools = false;
            app.Tuning.Set("fatigue.enabled", 0);
            flow.SelectLevel(AiLevel.Medium);
            PlayerPrefs.SetInt("sc.firstRun.tutorialSeen", 1);
            PlayerPrefs.SetInt(FirstRunFlow.ReceivingPracticeSeenKey, 1);
            rally.StyleOverride = RivalStyleId.Fondista;
        }

        private static (bool Exists, float Value)[] ReadPrefs() => MatchKeys.Select(key =>
            (PlayerPrefs.HasKey(key), key == PersonalRecords.FastestWinKey ? PlayerPrefs.GetFloat(key) : PlayerPrefs.GetInt(key))).ToArray();

        private static void WritePrefs((bool Exists, float Value)[] values)
        {
            for (int i = 0; i < MatchKeys.Length; i++)
            {
                string key = MatchKeys[i];
                if (!values[i].Exists)
                    PlayerPrefs.DeleteKey(key);
                else if (key == PersonalRecords.FastestWinKey)
                    PlayerPrefs.SetFloat(key, values[i].Value);
                else
                    PlayerPrefs.SetInt(key, (int)values[i].Value);
            }
            PlayerPrefs.Save();
        }

        [UnityTest]
        public IEnumerator QualifyingMatch_OffersVolleyOnOneSeRow_AndStartsTheLinkedDrill()
        {
            Start();
            var previousMatch = rally.Match;
            yield return FinishQualifyingMatch();
            var practice = Find<Button>(VolleyButton);
            var rematch = Find<Button>(RematchButton);
            var share = Find<Button>(ShareButton);
            var menu = Find<Button>(MenuButton);
            Assert.That(new[] { rematch.text, practice.text, share.text, menu.text }, Is.EqualTo(new[] { "Revancha", "Practicar volea", "Compartir", "Inicio" }));
            var layer = Find("match-result").worldBound;
            // One physical pixel at this panel scale, to allow for snapped edges.
            float onePixel = root.worldBound.height / phone.Height;
            foreach (var button in new[] { rematch, practice, share, menu })
            {
                Assert.That(Shown(button), Is.True, button.name);
                Assert.That(button.parent, Is.SameAs(rematch.parent), button.name);
                var bounds = button.worldBound;
                Assert.That(bounds.y, Is.EqualTo(rematch.worldBound.y).Within(onePixel), button.name);
                Assert.That(bounds.width, Is.GreaterThanOrEqualTo(44), button.name);
                Assert.That(bounds.height, Is.GreaterThanOrEqualTo(44), button.name);
                Assert.That(layer.Contains(bounds.min) && layer.Contains(bounds.max), Is.True, button.name);
            }
            AssertFits("match-result", phone.ToString());

            Click(VolleyButton);
            Refresh();
            Assert.That(rally.Active, Is.False);
            Assert.That(app.ShotDrill.Active, Is.True);
            Assert.That(app.ShotDrill.Current.Drill.Id, Is.EqualTo("volley"));
            var rows = File.ReadAllLines(app.Metrics.CurrentFilePath).Select(JsonUtility.FromJson<MetricRow>).ToArray();
            var click = rows.Single(row => row.payload.Contains(VolleyButton));
            Assert.That(click.kind, Is.EqualTo("menu"));
            Assert.That(JsonUtility.FromJson<MenuMetric>(click.payload).screen, Is.EqualTo("result"));
            Assert.That(JsonUtility.FromJson<MenuMetric>(click.payload).action, Is.EqualTo(VolleyButton));

            yield return FinishDrill();
            var play = Find<Button>(PlayAgainButton);
            var repeat = Find<Button>("drill-end-repeat");
            Assert.That(play.text, Is.EqualTo("Volver a jugar"));
            Assert.That(repeat.parent, Is.SameAs(play.parent));
            Assert.That(repeat.worldBound.y, Is.EqualTo(play.worldBound.y).Within(onePixel));
            Assert.That(Shown(Find("drill-end-choose")), Is.True);
            Assert.That(Shown(Find("drill-end-menu")), Is.True);

            Click(PlayAgainButton);
            Refresh();
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.None));
            Assert.That(rally.Active, Is.True);
            Assert.That(rally.Match, Is.Not.SameAs(previousMatch));
            Assert.That(rally.Level, Is.EqualTo(AiLevel.Medium));
            Assert.That(app.ShotDrill.Current, Is.Null);
            yield return FinishQualifyingMatch();
            Assert.That(root.Q(VolleyButton), Is.Null, "there is one offer per session");
        }

        [Serializable] private sealed class MetricRow
        {
            public string kind = null;
            public string payload = null;
        }

        [Serializable] private sealed class MenuMetric
        {
            public string screen = null;
            public string action = null;
        }

        [UnityTest]
        public IEnumerator SessionControl_SameLossWritesIdenticalPrefs_AndNewFlowCanOfferAgain()
        {
            PersonalRecords.Clear();
            FirstMatchHints.Clear();
            PlayerPrefs.SetInt(FirstRunFlow.ReceivingPracticeSeenKey, 1);
            PlayerPrefs.DeleteKey(FirstRunFlow.RivalMatchesKey);
            var start = ReadPrefs();

            Start();
            yield return FinishQualifyingMatch();
            Assert.That(Shown(root.Q(VolleyButton)), Is.True);
            var offered = ReadPrefs();
            var firstFlow = flow;
            Click(MenuButton);
            WritePrefs(start);
            Start();
            yield return FinishQualifyingMatch();
            Assert.That(root.Q(VolleyButton), Is.Null);
            Assert.That(ReadPrefs(), Is.EqualTo(offered), "the same eligible loss writes the same match preferences");

            yield return Shutdown();
            WritePrefs(start);
            yield return Boot(Phones[0], true);
            PrepareApp();
            WritePrefs(start);
            Assert.That(flow, Is.Not.SameAs(firstFlow));
            Start();
            yield return FinishQualifyingMatch();
            Assert.That(Shown(root.Q(VolleyButton)), Is.True, "a new flow starts with an unused session offer");
        }

        [UnityTest]
        public IEnumerator ReceptionWinsWhenBothQualify_AndTheSameSessionCanStillOfferVolley()
        {
            PersonalRecords.Clear();
            PlayerPrefs.DeleteKey(FirstRunFlow.ReceivingPracticeSeenKey);
            Start();
            yield return FinishQualifyingMatch();
            Assert.That(PlayerPrefs.GetInt(FirstRunFlow.ReceivingPracticeSeenKey), Is.EqualTo(1));
            Assert.That(Shown(root.Q(ReceptionButton)), Is.True);
            Assert.That(root.Q(VolleyButton), Is.Null);
            Click(RematchButton);
            yield return FinishQualifyingMatch();
            Assert.That(root.Q(ReceptionButton), Is.Null);
            Assert.That(Shown(root.Q(VolleyButton)), Is.True);
        }

        [UnityTest]
        public IEnumerator AbandoningAMatch_DoesNotShowOrConsumeItsOffer()
        {
            Start();
            LoseThreeVolleys();
            flow.OpenMenu();
            Refresh();
            Assert.That(root.Q(VolleyButton), Is.Null);
            Start();
            yield return FinishQualifyingMatch();
            Assert.That(Shown(root.Q(VolleyButton)), Is.True);
        }

        [UnityTest]
        public IEnumerator DemoOrAnyPointWithoutV2_ExcludesTheMatch()
        {
            Start();
            LoseThreeVolleys();
            NextPoint();
            int completedPoints = rally.PointsPlayed;
            long startStep = app.Host.Current.Step;
            hud.ToggleDemo();
            Assert.That(rally.Autopilot, Is.True);
            Assert.That(Drive(() => app.Host.Current.Step > startStep), Is.True);
            Assert.That(rally.PointsPlayed, Is.EqualTo(completedPoints));
            hud.ToggleDemo();
            Assert.That(rally.Autopilot, Is.False);
            yield return FinishLoss();
            Assert.That(root.Q(VolleyButton), Is.Null, "Demo earlier in the match");

            Click(MenuButton);
            Start();
            LoseThreeVolleys();
            rally.SetVolley(false);
            NextPoint();
            Assert.That(rally.Params.VolleyEnabled, Is.Zero);
            yield return FinishLoss();
            Assert.That(root.Q(VolleyButton), Is.Null, "volley disabled after the third lost volley");

            Click(MenuButton);
            rally.SetVolley(true);
            Start();
            LoseThreeVolleys();
            rally.SetVolleyV2(false);
            NextPoint();
            Assert.That(rally.Params.HumanVolleyMode, Is.EqualTo(1));
            yield return FinishLoss();
            Assert.That(root.Q(VolleyButton), Is.Null, "v1 after the third lost volley");

            Click(MenuButton);
            Start();
            Assert.That(rally.Params.HumanVolleyMode, Is.EqualTo(1));
            Assert.That(Drive(() => rally.Phase == RallyPhase.PointOver), Is.True);
            rally.SetVolleyV2(true);
            PlayerWinsOnScoreboard();
            NextPoint();
            yield return FinishQualifyingMatch();
            Assert.That(root.Q(VolleyButton), Is.Null, "v2 after starting in v1");

            Click(MenuButton);
            Start();
            yield return FinishQualifyingMatch();
            Assert.That(Shown(root.Q(VolleyButton)), Is.True, "the exclusions did not spend the session offer");
        }

        [UnityTest]
        public IEnumerator RematchStartsAtZero_AndOrdinaryCardsKeepTheirActions()
        {
            Start();
            LoseThreeVolleys();
            rally.Rematch();
            yield return FinishLoss();
            Assert.That(Find(RematchButton).parent.Children().Select(e => e.name), Is.EqualTo(new[] { RematchButton, ShareButton, MenuButton, LeaveButton }));
            Assert.That(Shown(Find(LeaveButton)), Is.False, "Práctica stays hidden with DEV off");
            Assert.That(Find<Button>(MenuButton).text, Is.EqualTo("Volver al inicio"));
            Click(MenuButton);
            foreach (var drill in ShotDrills.All)
            {
                Click("menu-drill");
                Click("drills-item-" + drill.Id);
                Click("drills-start");
                yield return FinishDrill();
                Assert.That(root.Q(PlayAgainButton), Is.Null);
                Assert.That(Find("drill-end-card").Children().OfType<Button>().Select(e => e.name),
                    Is.EqualTo(new[] { "drill-end-repeat", "drill-end-choose", "drill-end-menu" }));
                Click("drill-end-menu");
            }
        }

        [UnityTest]
        public IEnumerator ReceptionStillOffersAfterExactlyTwoUnreturnedServes_IncludingNotEvaluable()
        {
            PersonalRecords.Clear();
            PlayerPrefs.DeleteKey(FirstRunFlow.ReceivingPracticeSeenKey);
            Start();
            Assert.That(Drive(() => rally.Phase == RallyPhase.PointOver), Is.True);
            Assert.That(rally.Match.Server, Is.EqualTo(PlayerId.Rival));
            NextPoint();
            // Submit an otherwise legal release after its contact has aged out of the host's history.
            Assert.That(controller.Plan.Exists, Is.True);
            var host = app.Host;
            Assert.That(host.ClockMap.TrySimToReal(controller.Plan.TStarStep, 0, out double target), Is.True);
            double release = target + controller.Snapshot.Timing.LatencyCompMs / 1000;
            double age = host.ActiveConfig.Source.Get("rollback.historyMs") / 1000;
            while (host.ObservedRealTime < release + age + .05)
                host.Advance(StepReal);
            Release(host.LaunchRealTime, release);
            Assert.That(controller.LastRecord.Result, Is.EqualTo(nameof(ShotResult.NotEvaluable)));
            Assert.That(Drive(() => rally.Phase == RallyPhase.PointOver), Is.True);
            Assert.That(rally.LastPoint.Value.Reception, Is.EqualTo(ReceptionResult.NotEvaluable));
            while (rally.Match.Rival < rally.Match.Target - 1)
                Assert.That(rally.Match.PointWon(PlayerId.Rival), Is.True);
            yield return FinishLoss();
            Assert.That(Shown(root.Q(ReceptionButton)), Is.True);
        }

        private void Start()
        {
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Menu));
            if (!PlayerPrefs.HasKey(FirstRunFlow.ReceivingPracticeSeenKey))
                PlayerPrefs.DeleteKey(FirstRunFlow.RivalMatchesKey);
            Click("menu-play");
            Refresh();
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.None));
            Assert.That(rally.Match, Is.Not.Null);
        }

        private void PlayerWinsOnScoreboard() => Assert.That(rally.Match.PointWon(PlayerId.Human), Is.True);

        private void NextPoint()
        {
            Assert.That(rally.Phase, Is.EqualTo(RallyPhase.PointOver));
            rally.SkipWait();
            rally.Tick();
            Refresh();
            Assert.That(rally.Phase, Is.EqualTo(RallyPhase.HumanReception).Or.EqualTo(RallyPhase.RivalReception));
        }

        private void LoseThreeVolleys()
        {
            for (int i = 0; i < 3; i++)
            {
                if (i > 0)
                {
                    PlayerWinsOnScoreboard();
                    NextPoint();
                }
                Assert.That(rally.Match.Server, Is.EqualTo(PlayerId.Human));
                // Reuse the neutral return from the existing v2 fixture inside the actual menu match.
                // Every order and point close still goes through the controller and director.
                var type = typeof(RallyDirector);
                var context = (RallyContext)type.GetField("context", PrivateInstance).GetValue(rally);
                var rules = context.NewRules();
                rules.Begin(PlayerId.Rival, PlayerId.Human);
                type.GetField("committed", PrivateInstance).SetValue(rally, rules);
                rally.Human.Teleport(context.WaitPosition(PlayerId.Human));
                type.GetMethod("LaunchToHuman", PrivateInstance).Invoke(rally,
                    new object[] { context.NeutralLaunch(PlayerId.Human), null, false });

                Assert.That(controller.TryVolleyWindow(out double from, out _), Is.True, controller.Volley.Reason);
                controller.GestureBegan(from);
                Assert.That(controller.VolleyCommitted, Is.True, controller.VolleyChoice);
                var plan = controller.Volley.Plan;
                var host = app.Host;
                Assert.That(host.ClockMap.TrySimToReal(plan.KOut.Step, plan.KOut.Fraction, out double windowEnd), Is.True);
                double release = windowEnd + controller.Snapshot.Timing.LatencyCompMs / 1000 + StepReal;
                Assert.That(Drive(() => host.ObservedRealTime >= release && rally.Phase == RallyPhase.HumanReception), Is.True);
                Release(from, release);
                Assert.That(controller.LastOpportunity, Is.EqualTo(Opportunity.Volley));
                Assert.That(controller.LastRecord.Result, Is.EqualTo(nameof(ShotResult.Failed)));
                long expectedLaunch = controller.LastRecord.LaunchId;
                PointResult? ended = null;
                long observedLaunch = -1;
                void Observe(PointResult result)
                {
                    ended = result;
                    observedLaunch = host.LaunchId;
                }
                rally.PointEnded += Observe;
                try
                {
                    Assert.That(Drive(() => ended.HasValue), Is.True);
                    Assert.That(ended.Value.Winner, Is.EqualTo(PlayerId.Rival));
                    Assert.That(ended.Value.Cause, Is.EqualTo(PointEndCause.DoubleBounce));
                    Assert.That(observedLaunch, Is.EqualTo(expectedLaunch), "PointEnded sees the final flight");
                }
                finally
                {
                    rally.PointEnded -= Observe;
                }
            }
        }

        private void Release(double began, double release)
        {
            var host = app.Host;
            controller.Enqueue(new ClosedGesture(host.LaunchId, Guid.NewGuid().ToString("N"), 1, began, release, true,
                GestureOutcome.Swing, new Vector2(3.2f, 2.2f), .5f, host.ActiveConfig.Source, "fixture", host.ObservedRealTime));
            controller.ProcessPending();
        }

        private IEnumerator FinishQualifyingMatch()
        {
            LoseThreeVolleys();
            yield return FinishLoss();
        }

        private IEnumerator FinishLoss()
        {
            Assert.That(Drive(() => rally.Phase == RallyPhase.MatchOver, 180), Is.True);
            Assert.That(rally.Match.Winner, Is.EqualTo(PlayerId.Rival));
            Refresh();
            hud.Tick(RallyHud.ResultInSeconds);
            yield return null;
            yield return null;
            Assert.That(Shown(Find("match-result")), Is.True);
        }

        private IEnumerator FinishDrill()
        {
            var run = app.ShotDrill.Current;
            double repeat = app.Tuning.Applied.Get("practice.repeatSeconds");
            for (int ball = 1; ball <= run.Drill.Launches.Count; ball++)
            {
                Assert.That(Drive(() => !app.Host.IsRunning), Is.True);
                app.Practice.Tick(0);
                Assert.That(run.Played, Is.EqualTo(ball));
                if (!run.Finished)
                    app.Practice.Tick(repeat + .1);
            }
            flow.TickDrillEnd(0);
            flow.TickDrillEnd(repeat + .1);
            Refresh();
            yield return null;
            yield return null;
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.DrillEnd));
        }
    }
}

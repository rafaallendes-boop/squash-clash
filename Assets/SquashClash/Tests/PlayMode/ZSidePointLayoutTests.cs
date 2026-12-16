using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Localization;
using SquashClash.Core.Rally;
using SquashClash.Core.Shot;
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
    // «Puntos por lado», CA-10(a) to (d): the row in the result layer next to the card, the figures, the header, the replay pill and «Copiado».
    public sealed class ZSidePointLayoutTests : ZSidePointFixture
    {
        private const float Frame = 1f / 60f;
        private ReplayRecorder rec;
        private ReplayPlayer player;
        private RacketGreetingPose[] poses;
        private CharacterView[] views;
        private SwingView swingView;
        private double now;
        private float acc;

        protected override void BeforeShutdown()
        {
            if (player != null) player.Cut();
            rec = null;
            player = null;
            ReplayRecorder.Reset();
            PointEndFreeze.Reset();
            RacketGreetingPose.Enabled = true;
        }

        private static readonly Language[] Languages = { Language.Spanish, Language.English };

        // ---- (a) the matrix of #144 ----
        [UnityTest]
        public IEnumerator CA10a_TheRowFitsAboveTheLongestCard([ValueSource(nameof(Phones))] PhoneScreen screen, [ValueSource(nameof(Styles))] RivalStyleId style)
        {
            yield return StartDemo(screen, style);
            yield return FinishDemo();
            WaitForBodies();
            app.DevTools = false;
            Find("dev-toggle").style.display = DisplayStyle.None;
            yield return Settle();

            var summary = Find<Label>("match-result-summary");
            SetVisibleText("match-result-highlight", LongestStroke);
            SetVisibleText("match-result-record", FourRecords);
            summary.text = "Tus puntos: 1 largo";
            summary.style.display = DisplayStyle.Flex;
            yield return Settle();
            float oneLine = summary.worldBound.height;
            Assert.That(oneLine, Is.Positive);
            summary.text = LongestSummary;

            foreach (var (record, upperBodyOnly, label) in new[] { (FourRecords, false, "(b3)"), (FiveRecords, true, "(c)") })
                foreach (var language in Languages)
                {
                    string context = phone + " " + style + " " + label + " " + language;
                    SetVisibleText("match-result-record", record);
                    Find(RowName).style.display = DisplayStyle.None;
                    yield return Settle();
                    var without = Find("match-result-card").worldBound;
                    ForceRow(language);
                    yield return Settle();
                    var with = Find("match-result-card").worldBound;
                    Assert.That(with.xMin, Is.EqualTo(without.xMin).Within(.01f), context + ": the card keeps its x");
                    Assert.That(with.yMin, Is.EqualTo(without.yMin).Within(.01f), context + ": the card keeps its top");
                    Assert.That(with.width, Is.EqualTo(without.width).Within(.01f), context + ": the card keeps its width");
                    Assert.That(with.height, Is.EqualTo(without.height).Within(.01f), context + ": the card keeps its height");
                    AssertResultFits(summary, oneLine, context);
                    AssertFiguresClearOfCard(upperBodyOnly, context);
                    AssertRowIsOneLine(context);
                    AssertRowClearOfFigures(upperBodyOnly, context);
                    var row = Find(RowName).worldBound;
                    Assert.That(row.Overlaps(Find("boot-header").worldBound), Is.False, context + ": the row " + row + " covers the header");
                    Assert.That(row.yMax, Is.LessThanOrEqualTo(with.yMin + .5f), context + ": the row is above the card");
                }
        }

        private void AssertResultFits(Label summary, float oneLine, string context)
        {
            AssertFits("match-result", context);
            Assert.That(Shown(summary), Is.True, context);
            Assert.That(summary.worldBound.height, Is.LessThanOrEqualTo(2 * oneLine + 2), context + ": two lines at most");
            var measured = summary.MeasureTextSize(summary.text, summary.contentRect.width, VisualElement.MeasureMode.Exactly,
                0, VisualElement.MeasureMode.Undefined);
            Assert.That(measured.y, Is.LessThanOrEqualTo(summary.contentRect.height + 1.5f), context + ": the full summary fits");
            Assert.That(Find("match-result-card").worldBound.Contains(summary.worldBound.min), Is.True, context);
            Assert.That(Find("match-result-card").worldBound.Contains(summary.worldBound.max), Is.True, context);
            foreach (string part in new[] { "kicker", "title", "score", "last", "duration", "longest", "highlight", "record" })
                Assert.That(Shown(Find("match-result-" + part)), Is.True, context + ": " + part);
            foreach (string name in new[] { "match-result-rematch", "match-result-menu" })
            {
                var button = Find<Button>(name);
                Assert.That(Shown(button), Is.True, context + ": " + name);
                Assert.That(button.worldBound.height, Is.GreaterThanOrEqualTo(44f), context + ": " + name);
            }
            Assert.That(Shown(Find("dev-toggle")), Is.False, context + ": player view");
        }

        // ---- a match with a recorded point, as ZReplayButtonTests drives it ----
        private void PrepareRecording()
        {
            rec = app.GetComponent<ReplayRecorder>();
            player = app.GetComponent<ReplayPlayer>();
            rec.enabled = false;
            player.enabled = false;
            now = 1000;
            acc = 0;
            ReplayRecorder.Now = () => now;
            PointEndFreeze.Reset();
            PointEndFreeze.Now = () => now;
            poses = new[] { app.Players.Human.GetComponentInChildren<RacketGreetingPose>(true), app.Players.Rival.GetComponentInChildren<RacketGreetingPose>(true) };
            foreach (var pose in poses) pose.enabled = false;
            views = new[] { app.Players.Human.GetComponentInChildren<CharacterView>(true), app.Players.Rival.GetComponentInChildren<CharacterView>(true) };
            foreach (var view in views) view.enabled = false;
            swingView = UnityEngine.Object.FindFirstObjectByType<SwingView>();
            Assert.That(swingView, Is.Not.Null);
        }

        private void StepMatch()
        {
            app.Host.Advance(StepReal);
            oracle.Advances++;
            controller.ProcessPending();
            oracle.Tick();
            scape.Tick((float)StepReal);
            swingView.Tick(StepReal);
            now += StepReal;
            if (!PointEndFreeze.Active) foreach (var view in views) view.Animate((float)StepReal);
            Refresh();
            acc += (float)StepReal;
            if (acc >= Frame) { rec.Capture(acc); acc = 0; }
        }

        private bool Until(Func<bool> done, double maxSeconds, Action before = null)
        {
            int limit = (int)(maxSeconds / StepReal);
            for (int i = 0; i < limit; i++)
            {
                if (done()) return true;
                before?.Invoke();
                StepMatch();
            }
            return done();
        }

        private void Greet(float seconds)
        {
            foreach (var view in views) view.Animate(0f);
            foreach (var pose in poses) pose.Apply(seconds);
            Refresh();
        }

        private void FinishTheGreeting()
        {
            Greet(0f);
            Greet((float)RacketGreetingPose.Seconds + .1f);
        }

        private IEnumerator CloseTheMatch()
        {
            Assert.That(Until(() => rally.Phase == RallyPhase.MatchOver, 600), Is.True, "scenario: the match ends");
            Assert.That(Until(() => rally.Human.Phase == BodyPhase.Waiting && rally.Rival.Phase == BodyPhase.Waiting, 30), Is.True, "scenario: both bodies end up waiting");
            Assert.That(Until(() => !rec.Recording, 5), Is.True, "scenario: the last point's tail is closed");
            hud.Tick(RallyHud.ResultInSeconds);
            app.DevTools = false;
            Find("dev-toggle").style.display = DisplayStyle.None;
            yield return Settle();
            FinishTheGreeting();
            yield return Settle();
            Assert.That(Shown(Find("match-result-replay-row")), Is.True, "scenario: the replay pill is eligible and shown");
        }

        private void RecordARealPoint()
        {
            Assert.That(Until(() => rec.Tally.HasSelection && rec.Best != null && rec.Best.Count >= 2, 600), Is.True, "scenario: a real point is played and recorded");
        }

        private void LogDistances(string context, bool upperBodyOnly, bool withNotice)
        {
            var row = Find(RowName).worldBound;
            var header = Find("boot-header").worldBound;
            var pill = Find("match-result-replay-row").worldBound;
            string line = context + " | header-row " + (row.yMin - header.yMax).ToString("F1") + " | pill-row " + (row.yMin - pill.yMax).ToString("F1");
            if (withNotice) line += " | row-copied " + (Find("match-result-copied").worldBound.yMin - row.yMax).ToString("F1");
            foreach (var (name, box) in FigureBoxes(upperBodyOnly)) line += " | " + name + "-row " + (row.yMin - box.yMax).ToString("F1");
            TestContext.WriteLine(line);
        }

        // ---- (b) «Copiado» ----
        [UnityTest]
        public IEnumerator CA10b_TheRowLeavesTheCopyNoticeFree([ValueSource(nameof(Phones))] PhoneScreen screen, [Values(Language.Spanish, Language.English)] Language language)
        {
            ReplayRecorder.Reset();
            yield return OpenMenu(screen, language);
            app.DevTools = false;
            PrepareRecording();
            string where = phone + " " + language;
            Assert.That(ChallengeCode.TryCreate(AiLevel.Medium, RivalStyleId.Completo, 28, 30, 1, out var friend), Is.True);
            rally.Autopilot = false;
            Click("menu-challenge");
            yield return Settle();
            Find<TextField>("challenge-input").value = friend.ShareText;
            Click("challenge-play");
            yield return Settle();
            Assert.That(rally.Match, Is.Not.Null, "scenario: the challenge match starts");
            hud.ReceptionPracticeMatch = rally.Match;
            RecordARealPoint();
            // Fill the real MatchScore to 31-29 from whatever the real point left.
            while (rally.Match.Rival < 29)
                Assert.That(rally.Match.PointWon(rally.Match.Human <= rally.Match.Rival ? PlayerId.Human : PlayerId.Rival), Is.True);
            while (!rally.Match.Finished) Assert.That(rally.Match.PointWon(PlayerId.Human), Is.True);
            Assert.That((rally.Match.Human, rally.Match.Rival), Is.EqualTo((31, 29)));
            yield return CloseTheMatch();

            SetVisibleText("match-result-highlight", StrokeOfTheMatch.Line(0, 99, 0));
            SetVisibleText("match-result-record", Loc.Format("records.new", string.Join(" · ", new[]
            {
                Loc.Format("records.line.longestRally", Loc.Count("unit.strokes", 23)),
                Loc.Format("records.line.bestStreak", Loc.Count("unit.wins", 2)),
                Loc.Format("records.line.margin", Loc.Count("unit.points", 7)),
                Loc.Format("records.line.fastestWin", "4:12"),
                Loc.Format("records.line.pointStreak", Loc.Format("records.inARow", 12))
            })));
            ForceRow(language);
            yield return Settle();
            var notice = Find<Label>("match-result-copied");
            Assert.That(Shown(notice), Is.False, "scenario: the notice is not up yet");
            var before = Find(RowName).worldBound;

            Click("match-result-challenge");
            yield return Settle();
            Assert.That(Shown(notice), Is.True, "scenario: «Copiado» is shown");
            Assert.That(notice.text, Is.EqualTo(Loc.Get("challenge.copied")));
            Assert.That(Shown(Find("match-result-challenge-line")), Is.True);
            Assert.That(Shown(Find("match-result-practice-reception")), Is.True);
            Assert.That(Shown(Find("match-result-replay-row")), Is.True);
            var row = Find(RowName);
            var box = row.worldBound;
            Assert.That(box.yMax, Is.LessThanOrEqualTo(notice.worldBound.yMin + .5f), where + ": the row " + box + " is above «Copiado» " + notice.worldBound);
            AssertRowIsOneLine(where);
            var needed = notice.MeasureTextSize(notice.text, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined);
            Assert.That(needed.x, Is.LessThanOrEqualTo(notice.contentRect.width + 1.5f), where + ": the notice is read in full");
            Assert.That(box.xMin, Is.EqualTo(before.xMin).Within(.01f), where + ": same place with and without the notice (x)");
            Assert.That(box.yMin, Is.EqualTo(before.yMin).Within(.01f), where + ": same place with and without the notice (y)");
            Assert.That(box.width, Is.EqualTo(before.width).Within(.01f), where + ": same width with and without the notice");
            Assert.That(box.height, Is.EqualTo(before.height).Within(.01f), where + ": same height with and without the notice");
            AssertFits("match-result", where);
            float header = Find("boot-header").worldBound.yMax;
            Assert.That(Find("match-result-card").worldBound.yMin, Is.GreaterThanOrEqualTo(header), where + ": the card is under the header");
            Assert.That(box.yMin, Is.GreaterThanOrEqualTo(header), where + ": the row is under the header");
            var pill = Find("match-result-replay-row").worldBound;
            Assert.That(box.yMin, Is.GreaterThanOrEqualTo(pill.yMax - .5f), where + ": the row " + box + " is below the pill " + pill);
            LogDistances(where, true, true);
            AssertRowClearOfFigures(true, where);
        }

        // ---- (c) «Siguiente etapa» ----
        private static string FiveRecordText(Language language) => language == Language.Spanish
            ? "¡Nuevo récord! Rally más largo: 23 golpes · Mejor racha: 2 victorias · Mayor diferencia: 7 puntos · Victoria más rápida: 4:12 · Racha de puntos: 12 seguidos"
            : "New record! Longest rally: 23 shots · Best streak: 2 wins · Biggest margin: 7 points · Fastest win: 4:12 · Point streak: 12 in a row";

        [UnityTest]
        public IEnumerator CA10c_TheRowFitsWithTheNextStageButton([ValueSource(nameof(Phones))] PhoneScreen screen, [Values(Language.Spanish, Language.English)] Language language)
        {
            ReplayRecorder.Reset();
            PersonalRecords.Enabled = true;
            PlayerPrefs.SetString(CareerProgress.Key, CareerLadder.Version + ":6");
            yield return OpenMenu(screen, language);
            app.DevTools = false;
            PrepareRecording();
            rally.Autopilot = false;
            Click("menu-career");
            yield return Settle();
            Click("career-stage-7");
            yield return Settle();
            Assert.That(flow.CareerStagePlaying, Is.EqualTo(6), "scenario: the stage match started");
            RecordARealPoint();
            while (!rally.Match.Finished) Assert.That(rally.Match.PointWon(PlayerId.Human), Is.True);
            yield return CloseTheMatch();

            // (c1) the record this very match produced.
            ForceRow(language);
            yield return Settle();
            Assert.That(PersonalRecords.Enabled, Is.True, "scenario: records are still on");
            var record = Find<Label>("match-result-record");
            Assert.That(Shown(record), Is.True, "scenario: the match shows a record");
            Assert.That(record.text, Is.Not.Empty);
            Assert.That(record.text, Does.Contain(Loc.Format("records.line.margin", Loc.Count("unit.points", rally.Match.Human - rally.Match.Rival))), "scenario: the margin record of this score");
            int parts = record.text.Split(new[] { " · " }, StringSplitOptions.None).Length;
            MeasureCareer(language, parts >= 5, phone + " " + language + " (c1, " + parts + " parts)");

            // (c2) the five-part record, fixed per language.
            string five = Loc.Format("records.new", string.Join(" · ", new[]
            {
                Loc.Format("records.line.longestRally", Loc.Count("unit.strokes", 23)),
                Loc.Format("records.line.bestStreak", Loc.Count("unit.wins", 2)),
                Loc.Format("records.line.margin", Loc.Count("unit.points", 7)),
                Loc.Format("records.line.fastestWin", "4:12"),
                Loc.Format("records.line.pointStreak", Loc.Format("records.inARow", 12))
            }));
            SetVisibleText("match-result-record", five);
            ForceRow(language);
            yield return Settle();
            Assert.That(Shown(record), Is.True);
            Assert.That(record.text, Is.EqualTo(FiveRecordText(language)));
            MeasureCareer(language, true, phone + " " + language + " (c2)");
        }

        private void MeasureCareer(Language language, bool upperBodyOnly, string where)
        {
            var next = Find<Button>("match-result-next-stage");
            Assert.That(Shown(next), Is.True, where + ": «Siguiente etapa» is shown");
            Assert.That(next.text, Is.EqualTo(Loc.Get("career.next", language)), where + ": in the language under test");
            AssertRowIsOneLine(where);
            Assert.That(Shown(Find("match-result-replay-row")), Is.True, where + ": the pill is shown");
            AssertFits("match-result", where);
            var safe = Safe;
            foreach (var button in Find("match-result-card").Query<Button>().ToList().Where(Shown))
            {
                var r = button.worldBound;
                Assert.That(r.xMin >= safe.xMin - .5f && r.xMax <= safe.xMax + .5f && r.yMin >= safe.yMin - .5f && r.yMax <= safe.yMax + .5f, Is.True,
                    where + ": " + button.name + " " + r + " is inside the safe area " + safe);
            }
            float header = Find("boot-header").worldBound.yMax;
            var row = Find(RowName).worldBound;
            Assert.That(Find("match-result-card").worldBound.yMin, Is.GreaterThanOrEqualTo(header), where + ": the card is under the header");
            Assert.That(row.yMin, Is.GreaterThanOrEqualTo(header), where + ": the row is under the header");
            var pill = Find("match-result-replay-row").worldBound;
            Assert.That(row.yMin, Is.GreaterThanOrEqualTo(pill.yMax - .5f), where + ": the row " + row + " is below the pill " + pill);
            LogDistances(where + " | card height " + Find("match-result-card").worldBound.height.ToString("F1"), upperBodyOnly, false);
            AssertRowClearOfFigures(upperBodyOnly, where);
        }

        // ---- (d) restoration, with the row filled by the real count ----
        private List<string> Snapshot()
        {
            var all = new List<string> { "layer " + Find("match-result").resolvedStyle.display };
            foreach (var e in Find("match-result").Query<VisualElement>().ToList())
                all.Add(e.name + "|" + e.GetType().Name + "|" + string.Join(" ", e.GetClasses()) + "|" + ((e as TextElement)?.text ?? "") + "|" + e.resolvedStyle.display + "|" + e.enabledSelf + "|" + Math.Round(e.worldBound.x, 1) + "," + Math.Round(e.worldBound.y, 1) + "," + Math.Round(e.worldBound.width, 1) + "," + Math.Round(e.worldBound.height, 1));
            return all;
        }

        private IEnumerator OpenTheReplay()
        {
            Assert.That(Find<Button>("match-result-replay").enabledSelf, Is.True, "the replay button is ready");
            Click("match-result-replay");
            yield return Settle();
            Assert.That(player.Playing, Is.True, "the replay plays");
        }

        [UnityTest]
        public IEnumerator CA10d_TheCardComesBackWithTheSameRow()
        {
            ReplayRecorder.Reset();
            yield return OpenMenu(Phones[2], Language.Spanish);
            PrepareRecording();
            rally.Autopilot = false;
            rally.StyleOverride = RivalStyleId.Fondista;
            SetLevel("easy");

            // The human's strokes are injected at the planned contact of each reception (a release at T*, as ZVolleyV2Tests does), alternating two aims.
            // Seeds are tried in order until a match gives different percentages for the two sides.
            int[] seeds = { 9, 10, 11, 12, 13, 14, 15, 16 };
            long struck = -1;
            int strokes = 0;
            Action strike = () =>
            {
                if (rally.Phase != RallyPhase.HumanReception || app.Host.LaunchId == struck || !controller.Plan.Exists || controller.Plan.TStarStep < 0) return;
                if (!app.Host.ClockMap.TrySimToReal(controller.Plan.TStarStep, 0, out double star) || app.Host.ObservedRealTime < star) return;
                struck = app.Host.LaunchId;
                var aim = strokes++ % 2 == 0 ? new Vector2(1.2f, 1.5f) : new Vector2(5.2f, 1.5f);
                double release = Math.Max(star, app.Host.LaunchRealTime);
                controller.Enqueue(new ClosedGesture(app.Host.LaunchId, Guid.NewGuid().ToString("N"), 1, app.Host.LaunchRealTime, release, true,
                    GestureOutcome.Swing, aim, .7f, app.Host.ActiveConfig.Source, "fixture", release));
            };
            var tried = new List<string>();
            bool unequal = false;
            for (int i = 0; i < seeds.Length && !unequal; i++)
            {
                if (i > 0)
                {
                    Click("match-result-menu");
                    yield return Settle();
                }
                rally.Seed = seeds[i];
                Click("menu-play");
                yield return Settle();
                Assert.That(rally.Match, Is.Not.Null, "scenario: the match starts");
                Assert.That(Until(() => rally.Phase == RallyPhase.MatchOver, 1500, strike), Is.True, "scenario: the match ends\n" + oracle.Report());
                Assert.That(Until(() => rally.Human.Phase == BodyPhase.Waiting && rally.Rival.Phase == BodyPhase.Waiting, 30), Is.True, "scenario: both bodies end up waiting");
                Assert.That(Until(() => !rec.Recording, 5), Is.True, "scenario: the last point's tail is closed");
                hud.Tick(RallyHud.ResultInSeconds);
                yield return Settle();
                tried.Add("seed " + seeds[i] + ": forehand " + oracle.Forehand + ", backhand " + oracle.Backhand + ", without side " + oracle.NoSide);
                unequal = oracle.Sided > 0 && oracle.Forehand != oracle.Backhand;
            }
            TestContext.WriteLine(string.Join("; ", tried));
            AssertOracleClean();
            Assert.That(unequal, Is.True, "scenario: a match with points won by side and Drive % != Revés %: " + string.Join("; ", tried));

            FinishTheGreeting();
            yield return Settle();
            Assert.That(Shown(Find("match-result-replay-row")), Is.True, "scenario: the replay pill is eligible and shown");
            var row = Find(RowName);
            Assert.That(Shown(row), Is.True, "the row is shown from the real count: " + tried.Last());
            Assert.That(VisibleText(row), Is.EqualTo(ExpectedLine(oracle.Forehand, oracle.Backhand, Language.Spanish)), "both percentages, each next to the name of its side");
            var box = row.worldBound;
            Assert.That(Apart(box, Find("match-result-replay-row").worldBound), Is.True, "the row does not cross the pill");
            Assert.That(Apart(box, Find("boot-header").worldBound), Is.True, "the row does not cross the header");

            var before = Snapshot();
            Assert.That(before.Any(line => line.StartsWith(RowName + "|")), Is.True, "the row is in the photograph");
            yield return OpenTheReplay();
            Click("match-replay-skip");
            yield return Settle();
            Assert.That(player.Playing, Is.False, "skipped");
            Assert.That(Snapshot(), Is.EqualTo(before), "the same layer after «Saltar»");

            yield return OpenTheReplay();
            for (int i = 0; i < 6000 && player.Playing; i++)
            {
                player.Tick(Frame);
                scape.Tick(Frame);
                Refresh();
            }
            Assert.That(player.Playing, Is.False, "the replay ended");
            yield return Settle();
            Assert.That(Snapshot(), Is.EqualTo(before), "the same layer after watching the replay to the end");

            Click("rally-pause");
            yield return Settle();
            Assert.That(app.Clock.Paused, Is.True, "scenario: paused");
            Click("rally-pause");
            yield return Settle();
            Assert.That(app.Clock.Paused, Is.False);
            Assert.That(Snapshot(), Is.EqualTo(before), "the same layer after pause and resume");
        }
    }
}

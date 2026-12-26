using System;
using System.Collections;
using NUnit.Framework;
using SquashClash.Core.Localization;
using SquashClash.Core.Players;
using SquashClash.Core.Rally;
using SquashClash.Core.Shot;
using SquashClash.Core.Titan;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Players;
using SquashClash.Runtime.Rally;
using SquashClash.Runtime.Shot;
using SquashClash.Runtime.Titan;
using SquashClash.Runtime.Visual;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace SquashClash.Runtime.Tests
{
    // My Titan (spec 2026-12-22-my-titan, sections 5.3, 5.4 and criteria 6, 7 and 8): what a match and a drill pay, the line that says it,
    // and the Titan worn in a drill. Scores are set through MatchScore.PointWon, as in ZCareerNextStageTests.
    public sealed class ZTitanRewardTests : ZSidePointFixture
    {
        private const string Line = "match-result-titan", DrillLine = "drill-end-titan";
        private const string Wide = "WWWWWWWWWWWW";
        private const string Newer = "{\"version\":3,\"name\":\"Nico\",\"active\":true}";
        private static readonly string[] Parts = { "Head", "Torso", "ThighL", "ShinL", "ShoeL", "UpperArmL", "ForearmL" };
        private string publicPlayer;
        private bool introWasOn;
        private GameObject scratch;
        private ReplayRecorder rec;
        private ReplayPlayer player;
        private RacketGreetingPose[] poses;
        private CharacterView[] views;
        private SwingView swingView;
        private double now;
        private float accumulated;

        [SetUp]
        public void Keep()
        {
            publicPlayer = PlayerPrefs.HasKey(PlayerSelection.PublicPreferenceKey)
                ? PlayerPrefs.GetString(PlayerSelection.PublicPreferenceKey) : null;
            introWasOn = MatchIntroView.On;
            MatchIntroView.On = false;
            rec = null;
            player = null;
        }

        [TearDown]
        public void PutBack()
        {
            MatchIntroView.On = introWasOn;
            if (publicPlayer != null) PlayerPrefs.SetString(PlayerSelection.PublicPreferenceKey, publicPlayer);
            else PlayerPrefs.DeleteKey(PlayerSelection.PublicPreferenceKey);
            PlayerPrefs.Save();
        }

        protected override void BeforeShutdown()
        {
            if (player != null) player.Cut();
            if (scratch != null) Object.Destroy(scratch);
            ReplayRecorder.Reset();
            PointEndFreeze.Reset();
            RacketGreetingPose.Enabled = true;
        }

        private static TitanLook Dressed() => TitanLook.Default
            .With(TitanSlot.Skin, "deep").With(TitanSlot.Build, "strong").With(TitanSlot.Hair, "curls")
            .With(TitanSlot.HairColor, "blond").With(TitanSlot.Beard, "yes").With(TitanSlot.Cut, "runner")
            .With(TitanSlot.Shirt, "pink").With(TitanSlot.Shorts, "plum");

        private static void Store(int xp = 0, string name = "Nico", bool active = true) =>
            PlayerPrefs.SetString(TitanProfile.Key,
                new TitanSave { Name = name, Active = active, Look = Dressed(), Xp = xp }.Serialize());

        private static string Stored => PlayerPrefs.GetString(TitanProfile.Key, "");

        private static TitanSave Save
        {
            get
            {
                var save = TitanProfile.Load();
                Assert.That(save, Is.Not.Null, "a readable Titan");
                return save;
            }
        }

        private static (int matches, int wins, int drills, int xp, int coins) Totals()
        {
            var s = Save;
            return (s.Matches, s.Wins, s.Drills, s.Xp, s.CoinsEarned);
        }

        private IEnumerator Begin(int screen = 2, Language language = Language.Spanish, bool devTools = false)
        {
            yield return OpenMenu(Phones[screen], language);
            app.DevTools = devTools;
            if (!devTools) Find("dev-toggle").style.display = DisplayStyle.None;
            yield return Settle();
        }

        private IEnumerator StartMatch(string level = "medium")
        {
            SetLevel(level);
            Click("menu-play");
            yield return Settle();
            Assert.That(rally.Match, Is.Not.Null, "a match");
        }

        private IEnumerator StartStage(int number)
        {
            Click("menu-career");
            yield return Settle();
            Click("career-stage-" + number);
            yield return Settle();
            if (CareerLadder.Stages[number - 1].IsBoss)
            {
                ZCareerPrefs.SkipPoster(root);
                yield return Settle();
            }
            Assert.That(flow.CareerStagePlaying, Is.EqualTo(number - 1), "the stage match started");
        }

        private void Points(PlayerId winner, int count)
        {
            for (int i = 0; i < count; i++) Assert.That(rally.Match.PointWon(winner), Is.True);
        }

        private IEnumerator ShowCard()
        {
            Assert.That(Drive(() => rally.Phase == RallyPhase.MatchOver, 600), Is.True, "the match ends");
            yield return OpenCard();
        }

        // 7–5: twelve points, seven of them the player's.
        private IEnumerator WinSevenFive()
        {
            Points(PlayerId.Rival, 5);
            Points(PlayerId.Human, 7);
            yield return ShowCard();
        }

        private void AssertLine(string name, string expected)
        {
            var label = Find<Label>(name);
            Assert.That(Shown(label), Is.True, name + " is shown");
            Assert.That(label.text, Is.EqualTo(expected));
        }

        private void AssertNoLine(string name) => Assert.That(Shown(root.Q(name)), Is.False, name + " is not shown");

        // ---- The match ----

        [UnityTest]
        public IEnumerator ACountedWin_PaysOnce_AndSaysIt()
        {
            Store();
            yield return Begin();
            yield return StartMatch();
            yield return WinSevenFive();

            AssertLine(Line, "Nico: +84 XP, +35 monedas");
            Assert.That(Totals(), Is.EqualTo((1, 1, 0, 84, 35)));
            Assert.That(Save.Points(PlayerAttribute.Speed), Is.EqualTo(12), "points played");
            Assert.That(Save.Points(PlayerAttribute.Power), Is.EqualTo(7), "points won");
            Assert.That(Find("match-result-card").IndexOf(Find(Line)),
                Is.GreaterThan(Find("match-result-card").IndexOf(Find("match-result-record"))), "under the card's other lines");
            for (int i = 0; i < 20; i++)
            {
                hud.Tick(.1f);
                Refresh();
            }
            yield return null;
            Assert.That(Totals(), Is.EqualTo((1, 1, 0, 84, 35)), "the card pays once");
        }

        [UnityTest]
        public IEnumerator ALoss_PaysToo_AndALevelUpSaysSo([Values(Language.Spanish, Language.English)] Language language)
        {
            Store(90);
            yield return Begin(language: language);
            yield return StartMatch();
            Points(PlayerId.Human, 2);
            Points(PlayerId.Rival, 7);
            yield return ShowCard();

            AssertLine(Line, language == Language.Spanish
                ? "Nico: +38 XP, +60 monedas. Nivel 2" : "Nico: +38 XP, +60 coins. Level 2");
            Assert.That(Totals(), Is.EqualTo((1, 0, 0, 128, 60)));
        }

        [UnityTest]
        public IEnumerator ARematch_IsANewMatch_AndPaysAgain()
        {
            Store();
            yield return Begin();
            yield return StartMatch();
            yield return WinSevenFive();
            Click("match-result-rematch");
            yield return Settle();
            Assert.That(Totals(), Is.EqualTo((1, 1, 0, 84, 35)), "nothing yet");
            yield return WinSevenFive();

            Assert.That((Save.Matches, Save.Wins, Save.Xp), Is.EqualTo((2, 2, 168)));
        }

        [UnityTest]
        public IEnumerator TheNextStage_IsANewMatch_AndPaysAgain()
        {
            Store();
            yield return Begin();
            yield return StartStage(1);
            yield return WinSevenFive();
            Assert.That(Save.Matches, Is.EqualTo(1));
            Click("match-result-next-stage");
            yield return Settle();
            yield return WinSevenFive();

            Assert.That((Save.Matches, Save.Wins), Is.EqualTo((2, 2)));
        }

        [UnityTest]
        public IEnumerator BestOfThree_PaysThePointsAndSidesOfEveryGame()
        {
            Store();
            ZCareerPrefs.Seed(15);
            yield return Begin();
            yield return StartStage(16);
            Assert.That(rally.Match.IsSeries, Is.True, "scenario: the final is best of three");

            Point(StrokeSide.Drive);
            Point(StrokeSide.Drive);
            Points(PlayerId.Rival, 3);
            Points(PlayerId.Human, 7);
            Points(PlayerId.Human, 3);
            Points(PlayerId.Rival, 7);
            Points(PlayerId.Rival, 5);
            Point(StrokeSide.Backhand);
            Points(PlayerId.Human, 7);
            yield return ShowCard();

            var save = Save;
            Assert.That(save.Points(PlayerAttribute.Speed), Is.EqualTo(32), "10 + 10 + 12 points played");
            Assert.That(save.Points(PlayerAttribute.Power), Is.EqualTo(17), "7 + 3 + 7 points won");
            Assert.That(save.Points(PlayerAttribute.Forehand), Is.EqualTo(6), "two points of the first game");
            Assert.That(save.Points(PlayerAttribute.Backhand), Is.EqualTo(3), "one of the last");
            Assert.That(save.Xp, Is.EqualTo(20 + 64 + 30 + 20), "a win at Hard");
        }

        // A point the player won with that side, as the director tallies it.
        private void Point(StrokeSide side)
        {
            rally.SidePoints.OnCandidate(side, true);
            rally.SidePoints.EndPoint(PlayerId.Human);
        }

        [UnityTest]
        public IEnumerator WatchingTheReplay_DoesNotPayAgain()
        {
            ReplayRecorder.Reset();
            Store();
            yield return Begin();
            PrepareRecording();
            yield return StartMatch();
            RecordARealPoint();
            while (!rally.Match.Finished) Assert.That(rally.Match.PointWon(PlayerId.Human), Is.True);
            yield return CloseTheMatch();
            var paid = Totals();
            string line = Find<Label>(Line).text;
            Assert.That(paid.matches, Is.EqualTo(1));

            Click("match-result-replay");
            yield return Settle();
            Assert.That(player.Playing, Is.True, "scenario: the replay plays, the card hidden");
            Assert.That(Shown(Find("match-result-card")), Is.False);
            for (int i = 0; i < 6000 && player.Playing; i++)
            {
                player.Tick(1f / 60);
                Refresh();
            }
            yield return Settle();

            Assert.That(Shown(Find("match-result-card")), Is.True, "the card is back");
            Assert.That(Totals(), Is.EqualTo(paid));
            AssertLine(Line, line);
        }

        public enum Uncounted { Autopilot, Classic, DevTools, Abandoned, OutsideTheMenu, NewerSave, NoTitan }

        [UnityTest]
        public IEnumerator WhatDoesNotCount_PaysNothing([Values] Uncounted how)
        {
            if (how == Uncounted.NewerSave) PlayerPrefs.SetString(TitanProfile.Key, Newer);
            else if (how != Uncounted.NoTitan) Store(active: how != Uncounted.Classic);
            string before = Stored;
            yield return Begin(devTools: how == Uncounted.DevTools);
            if (how == Uncounted.Autopilot) rally.Autopilot = true;
            if (how == Uncounted.OutsideTheMenu)
            {
                Assert.That(rally.StartMatch(), Is.True);
                app.Clock.Paused = false;
            }
            else yield return StartMatch();

            if (how == Uncounted.Abandoned)
            {
                Points(PlayerId.Human, 5);
                flow.OpenMenu();
                yield return Settle();
            }
            else yield return WinSevenFive();

            Assert.That(Stored, Is.EqualTo(before));
            AssertNoLine(Line);
        }

        // ---- The drill ----

        private ShotDrillMode Mode => app.ShotDrill;
        private double Repeat => app.Tuning.Applied.Get("practice.repeatSeconds");

        private IEnumerator StartDrill(string id)
        {
            app.Tuning.Set("practice.launch", 2);
            app.LaunchCurrent();
            Click("menu-drill");
            Click("drills-item-" + id);
            Click("drills-start");
            Assert.That(Mode.Active, Is.True);
            yield return Settle();
        }

        [UnityTest]
        public IEnumerator ACompleteDrill_PaysOnce_AndSaysIt()
        {
            Store();
            yield return Begin();
            yield return StartDrill("drive");
            PlayRun(5);
            ShowEndCard();
            yield return Settle();
            int played = Mode.Current.Played, perfects = Mode.Current.Count(ShotDrillVerdict.Perfect);
            Assert.That(perfects, Is.GreaterThanOrEqualTo(4), "scenario: a plural number of coins");
            int xp = 2 * played + 2 * perfects, coins = perfects / 2;

            AssertLine(DrillLine, "Nico: +" + xp + " XP, +" + coins + " monedas");
            Assert.That(Totals(), Is.EqualTo((0, 0, 1, xp, coins)));
            Assert.That(Save.Points(PlayerAttribute.Power), Is.EqualTo(perfects), "drive drill");
            flow.TickDrillEnd(Repeat + .1);
            yield return Settle();
            Assert.That(Totals(), Is.EqualTo((0, 0, 1, xp, coins)), "once");

            Click("drill-end-repeat");
            PlayRun(0);
            ShowEndCard();
            yield return Settle();
            AssertLine(DrillLine, "Nico: +" + 2 * played + " XP");
            Assert.That(Totals(), Is.EqualTo((0, 0, 2, xp + 2 * played, coins)), "a repeat is a new drill, without coins here");
        }

        [UnityTest]
        public IEnumerator OneCoin_IsSingular([Values(Language.Spanish, Language.English)] Language language)
        {
            Store();
            yield return Begin(language: language);
            yield return StartDrill("drive");
            PlayRun(2);
            ShowEndCard();
            yield return Settle();
            int played = Mode.Current.Played, perfects = Mode.Current.Count(ShotDrillVerdict.Perfect);
            Assert.That(perfects, Is.InRange(2, 3), "scenario: one coin");

            AssertLine(DrillLine, "Nico: +" + (2 * played + 2 * perfects) + " XP, +1 " + (language == Language.Spanish ? "moneda" : "coin"));
        }

        [UnityTest]
        public IEnumerator ACutDrill_OrNoTitanInUse_PaysNothing([Values("cut", "classic", "dev")] string how)
        {
            Store(active: how != "classic");
            string before = Stored;
            yield return Begin(devTools: how == "dev");
            yield return StartDrill("drive");
            if (how == "cut")
            {
                PlayBall(true);
                CloseBall();
                Click("drill-exit");
                flow.TickDrillEnd(10);
            }
            else
            {
                PlayRun(5);
                ShowEndCard();
            }
            yield return Settle();

            Assert.That(Stored, Is.EqualTo(before));
            AssertNoLine(DrillLine);
        }

        // ---- The Titan in a drill ----

        private CharacterView Human => app.Players.Human.GetComponentInChildren<CharacterView>(true);

        private static string Drawing(CharacterView figure) => string.Join("|", Array.ConvertAll(Parts, part =>
        {
            var mesh = figure.transform.Find(part).GetComponent<MeshFilter>().sharedMesh;
            var points = string.Join(";", Array.ConvertAll(mesh.vertices, v => v.ToString("F4")));
            var colours = string.Join(";", Array.ConvertAll(mesh.colors32, c => c.r + "," + c.g + "," + c.b));
            return (points + "/" + colours).GetHashCode().ToString();
        }));

        private string Reference(TitanLook titan)
        {
            if (scratch == null) scratch = new GameObject("Titan reward reference");
            var figure = new GameObject("Reference").AddComponent<CharacterView>();
            figure.transform.SetParent(scratch.transform, false);
            figure.InitializePortrait(PlayerCatalog.ReferenceId, titan);
            return Drawing(figure);
        }

        [UnityTest]
        public IEnumerator ADrill_WearsTheTitanInUse()
        {
            Store();
            yield return Begin();
            yield return StartDrill("volley");
            Assert.That(Drawing(Human), Is.EqualTo(Reference(Dressed())));
        }

        [UnityTest]
        public IEnumerator WithoutATitanInUse_ADrillDrawsAsToday([Values("none", "classic", "dev")] string how)
        {
            if (how != "none") Store(active: how != "classic");
            yield return Begin(devTools: how == "dev");
            string today = Drawing(Human);
            yield return StartDrill("drive");
            Assert.That(Drawing(Human), Is.EqualTo(today));
        }

        [UnityTest]
        public IEnumerator ADrill_TakesOffATitanNoLongerInUse()
        {
            Store();
            yield return Begin();
            string today = Drawing(Human);
            yield return StartMatch();
            Assert.That(Drawing(Human), Is.EqualTo(Reference(Dressed())), "scenario: the match wore it");
            flow.OpenMenu();
            yield return Settle();
            TitanProfile.SetActive(false);
            yield return StartDrill("drive");
            Assert.That(Drawing(Human), Is.EqualTo(today));
        }

        // ---- Fit ----

        [UnityTest]
        public IEnumerator TheFullestResultCard_FitsOnTheSE([Values(Language.Spanish, Language.English)] Language language)
        {
            ReplayRecorder.Reset();
            PersonalRecords.Enabled = true;
            // World Tour needs ten cups to travel after this final. Bring one bonus from a replay.
            ZCareerPrefs.Seed(7);
            var tour = WorldTourStore.Load(WorldTourCatalog.Default);
            Assert.That(tour.Record(0, new WorldFacts(true, perfects: 1)), Is.EqualTo(2));
            Assert.That(WorldTourStore.Save(tour), Is.True);
            // 10 XP short of level 3, so the line carries the level too.
            Store(230, Wide);
            yield return Begin(0, language);
            PrepareRecording();
            yield return StartStage(8);
            RecordARealPoint();
            while (!rally.Match.Finished) Assert.That(rally.Match.PointWon(PlayerId.Human), Is.True);
            yield return CloseTheMatch();

            // The longest the other lines get, as ZSidePointLayoutTests forces them.
            SetVisibleText("match-result-highlight", language == Language.Spanish
                ? LongestStroke : "Stroke of the match: 99 two-wall winners");
            SetVisibleText("match-result-summary", language == Language.Spanish
                ? LongestSummary : "Your points: 10 deep · 10 short · 10 rival errors");
            SetVisibleText("match-result-record", Loc.Format("records.new", string.Join(" · ", new[]
            {
                Loc.Format("records.line.longestRally", Loc.Count("unit.strokes", 23)),
                Loc.Format("records.line.bestStreak", Loc.Count("unit.wins", 2)),
                Loc.Format("records.line.margin", Loc.Count("unit.points", 7)),
                Loc.Format("records.line.fastestWin", "4:12"),
                Loc.Format("records.line.pointStreak", Loc.Format("records.inARow", 12))
            })));
            var record = Find<Label>("match-result-record");
            if (root.Q("match-result-persona") == null)
            {
                var note = new Label(Loc.Format("persona.result.unread", 12)) { name = "match-result-persona" };
                note.AddToClassList("sc-result-record");
                record.parent.Insert(record.parent.IndexOf(record) + 1, note);
            }
            ForceRow(language);
            yield return Settle();
            yield return Settle();

            string where = phone + " " + language;
            foreach (var name in new[] { "match-result-career", "match-result-record", "match-result-persona", RowName, Line,
                "match-result-next-stage", "match-result-rematch", "match-result-menu", "match-result-share", "match-result-replay-row" })
                Assert.That(Shown(Find(name)), Is.True, where + ": " + name);
            var line = Find<Label>(Line);
            Assert.That(line.text, Does.StartWith(Wide + ": +"));
            Assert.That(line.text, Does.EndWith(". " + (language == Language.Spanish ? "Nivel 3" : "Level 3")));
            AssertReadInFull(line, where);
            AssertFits("match-result", where);
            var card = Find("match-result-card").worldBound;
            float header = Find("boot-header").worldBound.yMax;
            var row = Find(RowName).worldBound;
            var pill = Find("match-result-replay-row").worldBound;
            Assert.That(card.yMin, Is.GreaterThanOrEqualTo(header), where + ": the card is under the header");
            Assert.That(pill.yMax, Is.LessThanOrEqualTo(card.yMin + .5f), where + ": the pill " + pill + " is above the card " + card);
            Assert.That(row.yMax, Is.LessThanOrEqualTo(card.yMin + .5f), where + ": the row " + row + " is above the card " + card);
            TestContext.WriteLine(where + " | row-card " + (card.yMin - row.yMax).ToString("F1") + " | card height " + card.height.ToString("F1"));
        }

        // Measured with the cut tolerance of AssertFits: at exactly the label's own width a line as wide as the label measures as two.
        private static void AssertReadInFull(Label line, string where)
        {
            var needed = line.MeasureTextSize(line.text, line.contentRect.width + 1.5f, VisualElement.MeasureMode.Exactly, 0, VisualElement.MeasureMode.Undefined);
            Assert.That(needed.y, Is.LessThanOrEqualTo(line.contentRect.height + 1.5f), where + ": the line is read in full");
        }

        private void SetVisibleText(string name, string text)
        {
            var label = Find<Label>(name);
            label.text = text;
            label.style.display = DisplayStyle.Flex;
        }

        [UnityTest]
        public IEnumerator TheDrillEndCard_FitsOnTheSE([Values(Language.Spanish, Language.English)] Language language)
        {
            Store(230, Wide);
            yield return Begin(0, language);
            yield return StartDrill("drive");
            PlayRun(5);
            ShowEndCard();
            yield return Settle();

            string where = phone + " " + language;
            var line = Find<Label>(DrillLine);
            Assert.That(Shown(line), Is.True, where);
            Assert.That(line.text, Does.EndWith(language == Language.Spanish ? "Nivel 3" : "Level 3"));
            AssertReadInFull(line, where);
            AssertFits("drill-end-layer", where);
        }

        // Both features on one card: the stars, the counts and the advice of «Academia de golpes» with the Titan's line. Without strokes in
        // time the advice is the longest; a stored best keeps the record line on the card too.
        [UnityTest]
        public IEnumerator TheAcademyEndCard_FitsOnTheSE_WithTheTitan([Values(Language.Spanish, Language.English)] Language language, [Values(0, 5)] int perfects)
        {
            string key = PersonalRecords.AcademyKey("academy-straight");
            int? before = PlayerPrefs.HasKey(key) ? PlayerPrefs.GetInt(key) : (int?)null;
            try
            {
                PlayerPrefs.SetInt(key, perfects == 0 ? 2 : 0);
                Store(230, Wide);
                yield return Begin(0, language);
                Click("menu-drill");
                Click("drills-academy");
                Click("academy-item-academy-straight");
                Assert.That(Mode.Active, Is.True);
                PlayRun(perfects);
                ShowEndCard();
                yield return Settle();

                string where = phone + " " + language + " " + perfects;
                Assert.That(Shown(Find("drill-end-stars")), Is.True, where);
                Assert.That(Shown(Find<Label>("drill-end-record")), Is.True, where);
                Assert.That(Shown(Find<Label>("drill-end-tip")), Is.True, where);
                var line = Find<Label>(DrillLine);
                Assert.That(Shown(line), Is.True, where);
                AssertReadInFull(line, where);
                AssertFits("drill-end-layer", where);
                Assert.That(Save.Drills, Is.EqualTo(1), "an Academy run is a drill for the Titan");
            }
            finally
            {
                if (before.HasValue) PlayerPrefs.SetInt(key, before.Value); else PlayerPrefs.DeleteKey(key);
            }
        }

        // ---- The replay, driven by hand as in ZSidePointLayoutTests ----

        private void PrepareRecording()
        {
            rec = app.GetComponent<ReplayRecorder>();
            player = app.GetComponent<ReplayPlayer>();
            rec.enabled = false;
            player.enabled = false;
            now = 1000;
            accumulated = 0;
            ReplayRecorder.Now = () => now;
            PointEndFreeze.Reset();
            PointEndFreeze.Now = () => now;
            poses = new[] { app.Players.Human.GetComponentInChildren<RacketGreetingPose>(true), app.Players.Rival.GetComponentInChildren<RacketGreetingPose>(true) };
            foreach (var pose in poses) pose.enabled = false;
            views = new[] { app.Players.Human.GetComponentInChildren<CharacterView>(true), app.Players.Rival.GetComponentInChildren<CharacterView>(true) };
            foreach (var view in views) view.enabled = false;
            swingView = Object.FindFirstObjectByType<SwingView>();
            Assert.That(swingView, Is.Not.Null);
        }

        private bool Until(Func<bool> done, double maxSeconds)
        {
            int limit = (int)(maxSeconds / StepReal);
            for (int i = 0; i < limit; i++)
            {
                if (done()) return true;
                Step();
                scape.Tick((float)StepReal);
                swingView.Tick(StepReal);
                now += StepReal;
                if (!PointEndFreeze.Active) foreach (var view in views) view.Animate((float)StepReal);
                Refresh();
                accumulated += (float)StepReal;
                if (accumulated >= 1f / 60) { rec.Capture(accumulated); accumulated = 0; }
            }
            return done();
        }

        private void RecordARealPoint() => Assert.That(
            Until(() => rec.Tally.HasSelection && rec.Best != null && rec.Best.Count >= 2, 600), Is.True, "scenario: a point is recorded");

        private void Greet(float seconds)
        {
            foreach (var view in views) view.Animate(0f);
            foreach (var pose in poses) pose.Apply(seconds);
            Refresh();
        }

        private IEnumerator CloseTheMatch()
        {
            Assert.That(Until(() => rally.Phase == RallyPhase.MatchOver, 600), Is.True, "scenario: the match ends");
            Assert.That(Until(() => rally.Human.Phase == BodyPhase.Waiting && rally.Rival.Phase == BodyPhase.Waiting, 30), Is.True, "scenario: both bodies wait");
            Assert.That(Until(() => !rec.Recording, 5), Is.True, "scenario: the last point's tail is closed");
            hud.Tick(RallyHud.ResultInSeconds);
            yield return Settle();
            Greet(0f);
            Greet((float)RacketGreetingPose.Seconds + .1f);
            yield return Settle();
            Assert.That(Shown(Find("match-result-replay-row")), Is.True, "scenario: the replay pill is shown");
        }

        // ---- Drill driving, as in ZDrillRecordsTests ----

        private void PlayRun(int perfectBalls)
        {
            var run = Mode.Current;
            while (!run.Finished)
            {
                int index = run.Played;
                PlayBall(index < perfectBalls);
                CloseBall();
                Assert.That(run.Played, Is.EqualTo(index + 1));
                if (run.Finished) continue;
                long before = app.Host.LaunchId;
                app.Practice.Tick(Repeat + .1);
                Assert.That(app.Host.LaunchId, Is.EqualTo(before + 1));
            }
        }

        private void PlayBall(bool perfect)
        {
            if (!perfect) return;
            bool volley = Mode.Current.NextLaunch == PracticeLaunchDefinitions.VolleyIndex;
            var plan = volley && controller.Volley.Exists && Mode.Current.Played == 0 ? controller.Volley.Plan : controller.Plan;
            var time = SimTime.FromSteps(plan.TStarStep);
            Assert.That(app.Host.ClockMap.TrySimToReal(time.Step, time.Fraction, out double release), Is.True);
            for (int i = 0; i < 3000 && app.Host.ObservedRealTime + StepReal < release - 1e-10; i++)
            {
                app.Host.Advance(StepReal);
                controller.ProcessPending();
            }
            double left = release - app.Host.ObservedRealTime;
            if (left > 0) app.Host.Advance(left);
            controller.Enqueue(new ClosedGesture(app.Host.LaunchId, Guid.NewGuid().ToString("N"), 1, app.Host.LaunchRealTime + .01,
                release, true, GestureOutcome.Swing, new Vector2(3.2f, 2.2f), .5f, app.Host.ActiveConfig.Source,
                "titan-reward-test", release));
            controller.ProcessPending();
            for (int i = 0; i < 1200 && controller.WaitingForContact && app.Host.IsRunning; i++)
                app.Host.Advance(StepReal);
        }

        private void CloseBall()
        {
            Assert.That(Drive(() => !app.Host.IsRunning), Is.True, "the flight stops");
            app.Practice.Tick(0);
        }

        private void ShowEndCard()
        {
            Assert.That(Drive(() => !app.Host.IsRunning), Is.True);
            flow.TickDrillEnd(0);
            flow.TickDrillEnd(Repeat + .1);
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.DrillEnd));
        }
    }
}

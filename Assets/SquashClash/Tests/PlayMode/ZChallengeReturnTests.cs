using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SquashClash.Core.Localization;
using SquashClash.Core.Rally;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Players;
using SquashClash.Runtime.Rally;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace SquashClash.Runtime.Tests
{
    // «Devolver el reto» (docs/superpowers/specs/2026-12-15-devolver-reto.md, r3, approved by Rafael on 15 dec): the [P] criteria, on the real card.
    // The button is found by name and the sent text is captured through ChallengeShare.Copy. Expected seeds, counters and texts are literals.
    // Where a criterion says that nothing happens, the test also requires the button on a real challenge card: a game without the feature
    // must not pass as "nothing happened".
    public sealed class ZChallengeReturnTests : ZDeviceFixture
    {
        private const string Return = "match-result-challenge-return";
        private const string Original = "match-result-challenge";
        private const string Line = "match-result-challenge-line";
        private const string Key = FirstRunFlow.RivalMatchesKey;

        private Language language, previousLanguage;
        private Action<string> previousCopy;
        private string copied;
        private bool offeredThere;

        [SetUp]
        public void PreserveState()
        {
            previousLanguage = Loc.Current;
            previousCopy = ChallengeShare.Copy;
            copied = null;
            offeredThere = false;
            ChallengeShare.Copy = text => copied = text;
            ZCareerPrefs.SaveAndClear();
        }

        [OneTimeTearDown]
        public void RestorePrefs() => ZCareerPrefs.Restore();

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            SceneManager.sceneLoaded -= SelectLanguage;
            ChallengeShare.Copy = previousCopy;
            Loc.Current = previousLanguage;
            try { yield return Shutdown(); }
            finally { ZCareerPrefs.Restore(); }
        }

        private void SelectLanguage(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != "Main") return;
            Loc.Current = language;
            AppBootstrap.Instance.DevTools = false;
        }

        private IEnumerator Open(PhoneScreen screen, Language selected)
        {
            language = selected;
            SceneManager.sceneLoaded += SelectLanguage;
            yield return Boot(screen, true);
            PlayerPrefs.SetInt(FirstRunFlow.TutorialSeenKey, 1);
            rally.SetNewServe(false);
            yield return Settle();
            Assert.That(Loc.Current, Is.EqualTo(selected));
        }

        private IEnumerator Settle()
        {
            Refresh();
            yield return null;
            yield return null;
            Refresh();
            yield return null;
        }

        private static ChallengeCode Code(int human, int rival, int matchNumber)
        {
            Assert.That(ChallengeCode.TryCreate(AiLevel.Medium, RivalStyleId.Fondista, human, rival, matchNumber, out var code), Is.True);
            return code;
        }

        private long SeedFor(int matchNumber) => (long)(new RallyRng(rally.Seed * 1000003L + matchNumber).NextBits() >> 2);

        private static void AssertKey(bool exists, int value, string when)
        {
            Assert.That(PlayerPrefs.HasKey(Key), Is.EqualTo(exists), when + ": the key exists");
            if (exists) Assert.That(PlayerPrefs.GetInt(Key), Is.EqualTo(value), when + ": the key value");
        }

        private IEnumerator Accept(string message)
        {
            Click("menu-challenge");
            yield return Settle();
            Find<TextField>("challenge-input").value = message;
            Click("challenge-play");
            yield return Settle();
            Assert.That(flow.ChallengePlaying.HasValue, Is.True, "the challenge match started");
            Assert.That(rally.Match, Is.Not.Null);
        }

        // Fills the real MatchScore up to a final score (either winner), then lets the rally and the HUD finish the card.
        private IEnumerator Finish(int human, int rival)
        {
            var winner = human > rival ? PlayerId.Human : PlayerId.Rival;
            int low = Math.Min(human, rival);
            for (int i = 0; i < low; i++)
            {
                Assert.That(rally.Match.PointWon(PlayerId.Human), Is.True);
                Assert.That(rally.Match.PointWon(PlayerId.Rival), Is.True);
            }
            for (int i = low; i < Math.Max(human, rival); i++)
                Assert.That(rally.Match.PointWon(winner), Is.True);
            Assert.That(Drive(() => rally.Phase == RallyPhase.MatchOver, 600), Is.True);
            Assert.That(rally.Match.Human, Is.EqualTo(human));
            Assert.That(rally.Match.Rival, Is.EqualTo(rival));
            hud.Tick(RallyHud.ResultInSeconds);
            yield return Settle();
        }

        private bool Offered() => Shown(root.Q<Button>(Return));

        private Button RequireReturn(string why)
        {
            var button = root.Q<Button>(Return);
            Assert.That(button, Is.Not.Null, why + ": the card has no «Devolver el reto» (" + Return + ")");
            Assert.That(Shown(button), Is.True, why + ": «Devolver el reto» (" + Return + ") is not shown");
            return button;
        }

        // Taps «Devolver el reto» and gives back the text that reached ChallengeShare.
        private string TapReturn(string why)
        {
            RequireReturn(why);
            copied = null;
            Click(Return);
            Assert.That(copied, Is.Not.Null.And.Not.Empty, why + ": the tap sends a text through ChallengeShare.Send");
            return copied;
        }

        private static ChallengeCode Decode(string message)
        {
            Assert.That(ChallengeCode.TryDecode(message, out var code), Is.True, "the sent message holds a valid code: " + message);
            return code;
        }

        private static string Message(int friendHuman, int friendRival, int human, int rival, string tail, ChallengeCode returned) =>
            "Te devuelvo el reto en Squash Titans contra el Fondista (Media). Tú: " + friendHuman + "–" + friendRival +
            ". Yo: " + human + "–" + rival + ". " + tail + " Código: " + returned.Encode();

        private const string WonTail = "Te gané; te toca a ti.";
        private const string LostTail = "Me ganaste; juguemos otra.";
        private const string TiedTail = "Empatamos; ¿puedes desempatar?";

        // ---------- C4 [P]: persistence of the computed seed and counter ----------

        public enum Persisted { A_CounterIsNotN, D_LastCounterEqualToN, F_UnseededAt32767 }

        [UnityTest]
        public IEnumerator C4_TheFirstTapSharesMAndPersistsTheNewKey([Values] Persisted scenario)
        {
            yield return Open(Phones[0], Language.Spanish);
            int before, friendNumber, keyAfterStart, played, seed, keyAfterTap;
            switch (scenario)
            {
                case Persisted.A_CounterIsNotN:
                    before = 42; friendNumber = 7; keyAfterStart = 42; played = 7; seed = 42; keyAfterTap = 43; break;
                case Persisted.D_LastCounterEqualToN:
                    before = 32767; friendNumber = 32767; keyAfterStart = 32767; played = 32767; seed = 0; keyAfterTap = 32769; break;
                default:
                    before = 32767; friendNumber = ChallengeCode.NoMatchNumber; keyAfterStart = 32768; played = 32767; seed = 0; keyAfterTap = 32769; break;
            }
            PlayerPrefs.SetInt(Key, before);
            yield return Accept(Code(7, 4, friendNumber).ShareText);
            Assert.That(flow.MatchNumber, Is.EqualTo(played), "N");
            yield return Finish(7, 2);
            Assert.That(Shown(Find(Line)), Is.True);
            AssertKey(true, keyAfterStart, "before the tap");

            var returned = Decode(TapReturn("C4 " + scenario));
            Assert.That((returned.MatchNumber, returned.Seeded), Is.EqualTo((seed, true)), "the shared code carries M");
            AssertKey(true, keyAfterTap, "after the tap");
        }

        // ---------- C5 [P]: it shows if and only if the comparison line shows ----------

        public enum ChallengeCard { WonChallenge, LostChallenge, TiedChallenge, LostMatchWonChallenge }

        [UnityTest]
        public IEnumerator C5_TheReturnShowsWithTheComparisonLine([Values] ChallengeCard scenario)
        {
            yield return Open(Phones[0], Language.Spanish);
            int friendHuman = 7, friendRival = 4, human = 7, rival = 2;
            string tail = WonTail;
            switch (scenario)
            {
                case ChallengeCard.LostChallenge: friendRival = 2; rival = 4; tail = LostTail; break;
                case ChallengeCard.TiedChallenge: rival = 4; tail = TiedTail; break;
                case ChallengeCard.LostMatchWonChallenge: friendHuman = 4; friendRival = 7; human = 5; rival = 7; tail = WonTail; break;
            }
            PlayerPrefs.SetInt(Key, 3);
            yield return Accept(Code(friendHuman, friendRival, 42).ShareText);
            yield return Finish(human, rival);
            Assert.That(Shown(Find(Line)), Is.True, "control: the comparison line shows");

            string message = TapReturn("C5 " + scenario);
            Assert.That(message, Is.EqualTo(Message(friendHuman, friendRival, human, rival, tail, Code(human, rival, 3))));
        }

        public enum Origin { Jugar, Stage, Demo, DevMatch, Drill }

        // Plays one card (or drill) of the given origin, notes in offeredThere whether it offered the return, and goes back to the menu.
        private IEnumerator Play(Origin origin)
        {
            switch (origin)
            {
                case Origin.Jugar:
                    Click("menu-play");
                    yield return Settle();
                    Assert.That(flow.ChallengePlaying, Is.Null, "Jugar is not a challenge");
                    yield return Finish(7, 2);
                    break;
                case Origin.Stage:
                    Click("menu-career");
                    yield return Settle();
                    Click("career-stage-1");
                    yield return Settle();
                    Assert.That(flow.CareerStagePlaying, Is.EqualTo(0), "the stage match started");
                    yield return Finish(7, 2);
                    break;
                case Origin.Demo:
                    // A challenge match the autopilot played in: it does not count, so it has neither the line nor the return.
                    yield return Accept(Code(7, 4, 42).ShareText);
                    rally.Autopilot = true;
                    Refresh();
                    yield return Finish(7, 2);
                    rally.Autopilot = false;
                    break;
                case Origin.DevMatch:
                    app.DevTools = true;
                    yield return Settle();
                    Click("menu-practice");
                    yield return Settle();
                    Click("rally-match");
                    Refresh();
                    Assert.That(rally.Active, Is.True, "the DEV match started");
                    yield return Finish(7, 2);
                    break;
                case Origin.Drill:
                    // The serve drill as ZFirstMatchPracticeTests runs it, with the default new serve; the challenge matches use the old one.
                    rally.SetNewServe(true);
                    Click("menu-drill");
                    Click("drills-item-serve");
                    Click("drills-start");
                    Assert.That(app.ShotDrill.Active, Is.True, "the drill started");
                    yield return FinishDrill();
                    offeredThere = Offered();
                    Click("drill-end-menu");
                    yield return Settle();
                    rally.SetNewServe(false);
                    Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Menu));
                    yield break;
            }
            Assert.That(Shown(Find("match-result")), Is.True, origin + ": the result card is up");
            Assert.That(Shown(root.Q(Line)), Is.False, origin + ": no comparison line");
            offeredThere = Offered();
            Click("match-result-menu");
            yield return Settle();
            app.DevTools = false;
            yield return Settle();
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Menu));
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
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.DrillEnd));
        }

        [UnityTest]
        public IEnumerator C5_NoReturnOutsideACountedChallengeCard([Values] Origin origin)
        {
            yield return Open(Phones[0], Language.Spanish);
            yield return Play(origin);
            Assert.That(offeredThere, Is.False, origin + ": no «Devolver el reto» before any challenge card");

            yield return Accept(Code(7, 4, 42).ShareText);
            yield return Finish(7, 2);
            Assert.That(Shown(Find(Line)), Is.True, "control: the comparison line shows");
            RequireReturn("C5 control, a counted challenge card");
            Click("match-result-menu");
            yield return Settle();

            yield return Play(origin);
            Assert.That(offeredThere, Is.False, origin + ": no «Devolver el reto» after a challenge card that had it");
        }

        // ---------- C6 [P]: the match and «Retar a un amigo» stay as they are ----------

        [UnityTest]
        public IEnumerator C6_ReturningLeavesTheMatchAndTheOriginalShareUntouched()
        {
            yield return Open(Phones[0], Language.Spanish);
            PlayerPrefs.SetInt(Key, 3);
            yield return Accept(Code(7, 4, 42).ShareText);
            yield return Finish(7, 2);

            copied = null;
            Click(Original);
            string before = copied;
            Assert.That(Decode(before), Is.EqualTo(Code(7, 2, 42)), "before the tap, «Retar a un amigo» shares N");
            Assert.That(hud.ChallengeShareText, Is.EqualTo(before));
            var state = (rally.MatchSeed, rally.StyleCounter, rally.RandomStyles, flow.MatchNumber);
            Assert.That(flow.MatchNumber, Is.EqualTo(42));

            TapReturn("C6");
            Assert.That((rally.MatchSeed, rally.StyleCounter, rally.RandomStyles, flow.MatchNumber), Is.EqualTo(state),
                "the tap changes neither MatchSeed, StyleCounter, RandomStyles nor MatchNumber");
            Assert.That(hud.ChallengeShareText, Is.EqualTo(before));
            copied = null;
            Click(Original);
            Assert.That(copied, Is.EqualTo(before), "after the tap, «Retar a un amigo» still shares N");
        }

        // ---------- C7 [P]: the counter ----------

        [UnityTest]
        public IEnumerator C7_TheCounterIsReservedOnTheFirstTapOnly([Values] bool seeded, [Values] bool hasSavedCounter)
        {
            yield return Open(Phones[0], Language.Spanish);
            if (hasSavedCounter) PlayerPrefs.SetInt(Key, 3);
            else PlayerPrefs.DeleteKey(Key);
            bool existsAfterStart = !seeded || hasSavedCounter;
            int keyAfterStart = (hasSavedCounter ? 3 : 0) + (seeded ? 0 : 1);
            // c is the key after the start (0 without it). Seeded: N=42, so M=c. Unseeded: N=c-1, so M=c.
            int seed = keyAfterStart;
            int keyAfterTap = keyAfterStart + 1;

            yield return Accept(Code(7, 4, seeded ? 42 : ChallengeCode.NoMatchNumber).ShareText);
            yield return Finish(7, 2);
            // (a) Before the tap the key is as the start of the challenge left it, however long the card stays up.
            yield return Settle();
            AssertKey(existsAfterStart, keyAfterStart, "(a) before the tap");

            // (b) The first tap reserves the number.
            string first = TapReturn("C7 seeded=" + seeded + " hasSavedCounter=" + hasSavedCounter);
            Assert.That(Decode(first), Is.EqualTo(Code(7, 2, seed)));
            AssertKey(true, keyAfterTap, "(b) after the first tap");

            // (c) Later taps on the same card send the same text and reserve nothing.
            for (int tap = 2; tap <= 3; tap++)
            {
                yield return Settle();
                Assert.That(TapReturn("C7 tap " + tap), Is.EqualTo(first), "(c) tap " + tap + " sends the same text");
                AssertKey(true, keyAfterTap, "(c) after tap " + tap);
            }
        }

        // C7 (d)
        [UnityTest]
        public IEnumerator C7_TheReservationHappensWhenTheSendIsSkipped()
        {
            yield return Open(Phones[0], Language.Spanish);
            PlayerPrefs.SetInt(Key, 3);
            yield return Accept(Code(7, 4, 42).ShareText);
            yield return Finish(7, 2);
            AssertKey(true, 3, "before the tap");

            ChallengeShare.Copy = null;
            Assert.That(ChallengeShare.Active, Is.False, "control: in the Editor without a Copy override the send is skipped");
            RequireReturn("C7 (d)");
            Click(Return);
            AssertKey(true, 4, "(d) after a tap whose send was skipped");

            // The text was built and kept by that first tap: once a send goes through, it carries the reserved M.
            ChallengeShare.Copy = text => copied = text;
            Assert.That(Decode(TapReturn("C7 (d), second tap")), Is.EqualTo(Code(7, 2, 3)));
            AssertKey(true, 4, "(d) the second tap reserves nothing");
        }

        // ---------- C8 [P]: round trip ----------

        [UnityTest]
        public IEnumerator C8_TheReturnedChallengeIsPlayedAndReturnedAgain()
        {
            yield return Open(Phones[0], Language.Spanish);
            PlayerPrefs.SetInt(Key, 13);
            // 1. A challenges with seed 42 and B plays it.
            yield return Accept(Code(7, 4, 42).ShareText);
            long seedOfN = rally.MatchSeed;
            Assert.That(seedOfN, Is.EqualTo(SeedFor(42)));
            yield return Finish(7, 2);
            Assert.That(Shown(Find(Line)), Is.True);

            // 2. B taps «Devolver» and the captured text is pasted in «Aceptar reto».
            string message = TapReturn("C8 first return");
            var returned = Code(7, 2, 13);
            Assert.That(message, Is.EqualTo(Message(7, 4, 7, 2, WonTail, returned)));
            Click("match-result-menu");
            yield return Settle();
            yield return Accept(message);

            // 3. The match is the returned code, with the seed of M.
            Assert.That(flow.ChallengePlaying, Is.EqualTo(returned));
            Assert.That(rally.Level, Is.EqualTo(AiLevel.Medium));
            Assert.That(rally.Style, Is.EqualTo(RivalStyleId.Fondista));
            Assert.That(rally.MatchSeed, Is.EqualTo(SeedFor(13)));
            Assert.That(rally.MatchSeed, Is.Not.EqualTo(seedOfN));

            // 4. At the end the line shows B's score as the friend's.
            yield return Finish(7, 3);
            Assert.That(Find<Label>(Line).text, Does.StartWith("Tu amigo: 7–2."));

            // 5. That card offers the return again, with another seed, and it can be accepted again.
            AssertKey(true, 14, "before the second return");
            string second = TapReturn("C8 second return");
            var again = Decode(second);
            Assert.That(again, Is.EqualTo(Code(7, 3, 14)));
            Assert.That(again.MatchNumber, Is.Not.EqualTo(returned.MatchNumber), "M′ != M");
            AssertKey(true, 15, "after the second return");
            Click("match-result-menu");
            yield return Settle();
            yield return Accept(second);
            Assert.That(flow.ChallengePlaying, Is.EqualTo(again));
            Assert.That(rally.MatchSeed, Is.EqualTo(SeedFor(14)));
        }

        // ---------- C9 [P]: rematch ----------

        [UnityTest]
        public IEnumerator C9_TheRematchCardReservesItsOwnSeed()
        {
            yield return Open(Phones[0], Language.Spanish);
            PlayerPrefs.SetInt(Key, 3);
            yield return Accept(Code(7, 4, 42).ShareText);
            long seed = rally.MatchSeed;
            yield return Finish(7, 2);

            var first = Decode(TapReturn("C9 card 1"));
            Assert.That(first, Is.EqualTo(Code(7, 2, 3)), "M1");
            AssertKey(true, 4, "after card 1");

            Click("match-result-rematch");
            yield return Settle();
            Assert.That(rally.MatchSeed, Is.EqualTo(seed), "the rematch keeps N");
            Assert.That(flow.ChallengePlaying, Is.EqualTo(Code(7, 4, 42)));
            Assert.That(flow.MatchNumber, Is.EqualTo(42));
            yield return Finish(7, 5);
            Assert.That(Shown(Find(Line)), Is.True, "the rematch keeps the comparison line");

            string message = TapReturn("C9 card 2");
            var second = Code(7, 5, 4);
            Assert.That(message, Is.EqualTo(Message(7, 4, 7, 5, LostTail, second)), "text 2 carries the rematch's score and M2");
            Assert.That(Decode(message).MatchNumber, Is.Not.EqualTo(first.MatchNumber), "M2 != M1");
            AssertKey(true, 5, "after card 2");
        }

        // ---------- C10 [P]: without a tap nothing changes ----------

        // C10 (c): the next Jugar uses the install's own counter, as today.
        private IEnumerator AssertJugarUsesTheOwnCounter(int counter)
        {
            Click("menu-play");
            yield return Settle();
            Assert.That(flow.ChallengePlaying, Is.Null);
            Assert.That(flow.MatchNumber, Is.EqualTo(counter), "(c) Jugar plays with the own counter");
            Assert.That(rally.MatchSeed, Is.EqualTo(SeedFor(counter)), "(c) Jugar's seed comes from the own counter");
            AssertKey(true, counter + 1, "(c) Jugar counts its match");
            Click("rally-pause");
            yield return Settle();
            Click("pause-menu");
            yield return Settle();
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Menu));
        }

        [UnityTest]
        public IEnumerator C10a_AbandoningTheChallengeMatchReservesNothing([Values] bool seeded)
        {
            yield return Open(Phones[0], Language.Spanish);
            PlayerPrefs.SetInt(Key, 3);
            var friend = Code(7, 4, seeded ? 42 : ChallengeCode.NoMatchNumber);
            yield return Accept(friend.ShareText);
            int afterStart = seeded ? 3 : 4;
            AssertKey(true, afterStart, "after the start");

            Click("rally-pause");
            yield return Settle();
            Click("pause-menu");
            yield return Settle();
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Menu));
            Assert.That(Shown(Find("match-result")), Is.False, "no card");
            Assert.That(Offered(), Is.False, "no «Devolver el reto» without a card");
            AssertKey(true, afterStart, "(a) after abandoning");
            yield return AssertJugarUsesTheOwnCounter(afterStart);

            // Control: the same challenge, finished, does offer the return. Seeing it reserves nothing.
            yield return Accept(friend.ShareText);
            int afterSecondStart = afterStart + 1 + (seeded ? 0 : 1);
            yield return Finish(7, 2);
            RequireReturn("C10 (a) control, the same challenge finished");
            AssertKey(true, afterSecondStart, "showing the return reserves nothing");
        }

        [UnityTest]
        public IEnumerator C10b_LeavingTheCardWithoutTappingReservesNothing([Values] bool seeded)
        {
            yield return Open(Phones[0], Language.Spanish);
            PlayerPrefs.SetInt(Key, 3);
            yield return Accept(Code(7, 4, seeded ? 42 : ChallengeCode.NoMatchNumber).ShareText);
            int afterStart = seeded ? 3 : 4;
            yield return Finish(7, 2);
            Assert.That(Shown(Find(Line)), Is.True);
            bool offered = Offered();
            AssertKey(true, afterStart, "with the card up");

            Click("match-result-menu");
            yield return Settle();
            Assert.That(flow.Screen, Is.EqualTo(FirstRunScreen.Menu));
            AssertKey(true, afterStart, "(b) after leaving without a tap");
            yield return AssertJugarUsesTheOwnCounter(afterStart);
            Assert.That(offered, Is.True, "control: the card that was left without a tap offered «Devolver el reto» (" + Return + ")");
        }

        // ---------- C11 [P]: clipboard fallback ----------

        [UnityTest]
        public IEnumerator C11_TheCopiedNoticeShowsForTheSharedSecondsThenHides()
        {
            yield return Open(Phones[0], Language.Spanish);
            yield return Accept(Code(7, 4, 42).ShareText);
            yield return Finish(7, 2);
            Assert.That(hud.ChallengeCopiedShown, Is.False);

            TapReturn("C11");
            yield return Settle();
            var notice = Find<Label>("match-result-copied");
            Assert.That(Shown(notice), Is.True, "«Copiado» shows after the tap");
            Assert.That(notice.text, Is.EqualTo("Copiado. Pégalo en WhatsApp"));
            yield return new WaitForSecondsRealtime(RallyHud.ChallengeCopiedSeconds * .4f);
            Refresh();
            Assert.That(hud.ChallengeCopiedShown, Is.True, "still shown before ChallengeCopiedSeconds");
            yield return new WaitForSecondsRealtime(RallyHud.ChallengeCopiedSeconds * .6f + .3f);
            Refresh();
            Assert.That(hud.ChallengeCopiedShown, Is.False, "hidden after ChallengeCopiedSeconds");
        }

        [UnityTest]
        public IEnumerator C11_ASkippedSendShowsNoNotice()
        {
            yield return Open(Phones[0], Language.Spanish);
            PlayerPrefs.SetInt(Key, 3);
            yield return Accept(Code(7, 4, 42).ShareText);
            yield return Finish(7, 2);

            ChallengeShare.Copy = null;
            RequireReturn("C11, skipped send");
            Click(Return);
            yield return Settle();
            Assert.That(hud.ChallengeCopiedShown, Is.False, "a skipped send copies nothing and shows no notice");
            AssertKey(true, 4, "the reservation did happen");
        }

        // ---------- C12 [P]: layout on the fullest challenge card ----------

        [UnityTest]
        public IEnumerator C12_BothButtonsFitTheFullestCardOnEveryPhone(
            [ValueSource(nameof(Phones))] PhoneScreen screen,
            [Values(Language.Spanish, Language.English)] Language selected)
        {
            yield return Open(screen, selected);
            string where = phone + " " + selected;
            Assert.That(ChallengeCode.TryCreate(AiLevel.Medium, RivalStyleId.Completo, 28, 30, 1, out var friend), Is.True);
            yield return Accept(friend.ShareText);
            hud.ReceptionPracticeMatch = rally.Match;
            yield return Finish(31, 29);

            // The fullest card, as in ZChallengeTests.FullResultAndCopyNotice_FitEveryPhone: five records and the longest stroke line.
            SetVisibleText("match-result-highlight", StrokeOfTheMatch.Line(0, 99, 0));
            SetVisibleText("match-result-record", Loc.Format("records.new", string.Join(" · ", new[]
            {
                Loc.Format("records.line.longestRally", Loc.Count("unit.strokes", 23)),
                Loc.Format("records.line.bestStreak", Loc.Count("unit.wins", 2)),
                Loc.Format("records.line.margin", Loc.Count("unit.points", 7)),
                Loc.Format("records.line.fastestWin", "4:12"),
                Loc.Format("records.line.pointStreak", Loc.Format("records.inARow", 12))
            })));
            yield return Settle();

            bool spanish = selected == Language.Spanish;
            string returnLabel = spanish ? "Devolver el reto" : "Challenge back";
            string originalLabel = spanish ? "Retar a un amigo" : "Challenge a friend";

            // P3 comes before the button exists: do the approved labels fit one line in half of this row, with the card's own button style?
            // If they do not, the spec says to stop and report, not to shrink the type or change C12.
            var row = Find("match-result-challenge-row");
            var original = Find<Button>(Original);
            var style = original.resolvedStyle;
            float half = row.contentRect.width / 2f - style.marginLeft - style.marginRight
                - style.paddingLeft - style.paddingRight - style.borderLeftWidth - style.borderRightWidth;
            var tooWide = new List<string>();
            foreach (string label in new[] { returnLabel, originalLabel })
            {
                float need = original.MeasureTextSize(label, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined).x;
                TestContext.WriteLine("P3 " + where + " «" + label + "»: needs " + need.ToString("0.0") + ", half row gives " + half.ToString("0.0"));
                if (need > half) tooWide.Add("«" + label + "» needs " + need.ToString("0.0") + " of " + half.ToString("0.0"));
            }
            Assert.That(tooWide, Is.Empty, where + ": P3, the approved labels do not fit in half the row");

            var back = RequireReturn("C12 " + where);
            Assert.That(back.parent, Is.SameAs(row), where + ": the return is in match-result-challenge-row");
            Assert.That(original.parent, Is.SameAs(row), where + ": «Retar a un amigo» stays in the row");
            var buttons = row.Children().OfType<Button>().ToList();
            Assert.That(buttons.Select(b => b.name), Is.EqualTo(new[] { Return, Original }), where + ": «Devolver el reto» first");
            Assert.That(back.text, Is.EqualTo(returnLabel));
            Assert.That(original.text, Is.EqualTo(originalLabel));
            Assert.That(back.worldBound.width, Is.EqualTo(original.worldBound.width).Within(1f), where + ": same width");
            Assert.That(back.worldBound.yMin, Is.EqualTo(original.worldBound.yMin).Within(.5f), where + ": same line");
            Assert.That(back.worldBound.xMax, Is.LessThanOrEqualTo(original.worldBound.xMin + .5f), where + ": the return is on the left");
            foreach (var button in buttons)
            {
                var single = button.MeasureTextSize(button.text, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined);
                var fitted = button.MeasureTextSize(button.text, button.contentRect.width, VisualElement.MeasureMode.Exactly, 0, VisualElement.MeasureMode.Undefined);
                Assert.That(single.x, Is.LessThanOrEqualTo(button.contentRect.width + 1.5f), where + ": " + button.name + " is cut");
                Assert.That(fitted.y, Is.LessThanOrEqualTo(single.y + .5f), where + ": " + button.name + " takes more than one line");
            }

            Click(Return);
            yield return Settle();
            var notice = Find<Label>("match-result-copied");
            Assert.That(Shown(notice), Is.True);
            Assert.That(notice.text, Is.EqualTo(Loc.Get("challenge.copied")));
            var needed = notice.MeasureTextSize(notice.text, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined);
            Assert.That(needed.x, Is.LessThanOrEqualTo(notice.contentRect.width + 1.5f), where + " copy notice is cut");
            Assert.That(Shown(Find(Line)), Is.True);
            Assert.That(Shown(Find("match-result-practice-reception")), Is.True);
            Assert.That(Find("match-result-card").worldBound.yMin, Is.GreaterThanOrEqualTo(Find("boot-header").worldBound.yMax));
            AssertFits("match-result", where);
        }

        private void SetVisibleText(string name, string text)
        {
            var label = Find<Label>(name);
            label.text = text;
            label.style.display = DisplayStyle.Flex;
        }

        // ---------- C13 [P]: the metric ----------

        [Serializable] private sealed class MetricLine { public string kind, payload; }
        [Serializable] private sealed class MetricPayload { public string screen, action; }

        private string[] EventsAfter(int skip) => File.ReadAllLines(app.Metrics.CurrentFilePath).Skip(skip)
            .Select(JsonUtility.FromJson<MetricLine>)
            .Select(line =>
            {
                if (line.kind != "menu") return line.kind;
                var payload = JsonUtility.FromJson<MetricPayload>(line.payload);
                return "menu:" + payload.screen + "/" + payload.action;
            }).ToArray();

        [UnityTest]
        public IEnumerator C13_TheTapRecordsOnlyItsMenuEvent()
        {
            yield return Open(Phones[0], Language.Spanish);
            yield return Accept(Code(7, 4, 42).ShareText);
            yield return Finish(7, 2);

            int baseline = File.ReadAllLines(app.Metrics.CurrentFilePath).Length;
            Click(Original);
            Assert.That(EventsAfter(baseline), Is.EqualTo(new[] { "menu:result/" + Original }), "control: the existing button's event is read");

            RequireReturn("C13");
            baseline = File.ReadAllLines(app.Metrics.CurrentFilePath).Length;
            Click(Return);
            Assert.That(EventsAfter(baseline), Is.EqualTo(new[] { "menu:result/" + Return }));
        }
    }
}

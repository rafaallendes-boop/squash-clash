using System;
using System.Collections.Generic;
using NUnit.Framework;
using SquashClash.Core.Rally;
using SquashClash.Runtime.App;
using UnityEngine;

namespace SquashClash.Core.Tests.Rally
{
    // GameCenterService with a Game Center of the test's own: nothing reaches it without the player's yes, and what was earned before that
    // goes out with it (docs/superpowers/specs/2026-12-24-aviso-game-center.md, C1 to C5).
    public sealed class GameCenterServiceTests
    {
        private sealed class FakeGameCenter:IGameCenterApi
        {
            public bool Signed,Accepts=true;
            public int SignIns,Opened;
            public readonly List<string> Achievements=new List<string>(),Boards=new List<string>();
            public bool SignedIn=>Signed;
            public void SignIn(Action<bool> done){SignIns++;Signed=Accepts;done(Accepts);}
            public void SendScore(LeaderboardScore score)=>Boards.Add(score.Board);
            public void SendProgress(string id,Action<bool> done){Achievements.Add(id);done(true);}
            public void OpenAchievements()=>Opened++;
        }

        private static readonly string[] Keys={GameCenterConsent.Key,PendingAchievements.Key};
        private FakeGameCenter center;
        private int? priorAnswer;
        private string priorPending;

        [SetUp]
        public void Start()
        {
            priorAnswer=PlayerPrefs.HasKey(GameCenterConsent.Key)?PlayerPrefs.GetInt(GameCenterConsent.Key):(int?)null;
            priorPending=PlayerPrefs.HasKey(PendingAchievements.Key)?PlayerPrefs.GetString(PendingAchievements.Key):null;
            foreach(var key in Keys)PlayerPrefs.DeleteKey(key);
            center=new FakeGameCenter();
            GameCenterService.UseForTests(center);
        }

        [TearDown]
        public void Stop()
        {
            GameCenterService.UseForTests(null);
            foreach(var key in Keys)PlayerPrefs.DeleteKey(key);
            if(priorAnswer.HasValue)PlayerPrefs.SetInt(GameCenterConsent.Key,priorAnswer.Value);
            if(priorPending!=null)PlayerPrefs.SetString(PendingAchievements.Key,priorPending);
            PlayerPrefs.Save();
        }

        // A first win: at least one achievement, and the career board has a stage to show.
        private static AchievementReport FirstWin()=>AchievementRules.ForMatch(new MatchAchievementFacts(true,AiLevel.Easy,false,3,4,1,1,false,0));
        private static IReadOnlyList<string> Waiting=>PendingAchievements.Parse(PlayerPrefs.GetString(PendingAchievements.Key,"")).Ids;
        private void NothingLeft(string when)
        {
            Assert.That(center.SignIns,Is.Zero,when+": no sign-in");
            Assert.That(center.Achievements,Is.Empty,when+": no achievement sent");
            Assert.That(center.Boards,Is.Empty,when+": no score sent");
        }

        [Test]
        public void ABuildWithoutGameCenter_NeverAsksNorKeepsAnything()
        {
            GameCenterService.UseForTests(null);
            GameCenterService.Report(FirstWin());
            GameCenterService.SetAllowed(true);
            Assert.That(GameCenterService.Active,Is.False);
            Assert.That(GameCenterService.ShouldAsk(false),Is.False);
            foreach(var key in Keys)Assert.That(PlayerPrefs.HasKey(key),Is.False,key);
        }

        // The phone of a tester who came signed in to Game Center from an earlier build is the case that matters: it has no answer stored.
        [Test]
        public void WithoutAnAnswer_NothingSignsInNorLeaves_AndTheAchievementsWait([Values(false,true)] bool alreadySignedIn)
        {
            center.Signed=alreadySignedIn;
            GameCenterService.AuthenticateOnce();
            GameCenterService.Report(FirstWin());
            GameCenterService.AuthenticateOnce();
            NothingLeft("unasked");
            Assert.That(GameCenterService.Authenticated,Is.False,"«Logros» stays out of the records");
            GameCenterService.ShowAchievements();
            Assert.That(center.Opened,Is.Zero);
            Assert.That(Waiting,Does.Contain(GameCenterIds.FirstWin));
        }

        [Test]
        public void AskingWaitsForAFinishedMatch_AndForTheGuidedRally()
        {
            Assert.That(GameCenterService.ShouldAsk(false),Is.False,"the menu a launch opens with");
            GameCenterService.Report(FirstWin());
            Assert.That(GameCenterService.ShouldAsk(true),Is.False,"the guided rally is still ahead");
            Assert.That(GameCenterService.ShouldAsk(false),Is.True);
        }

        // Achievements kept from another launch do not bring the card up over the first menu.
        [Test]
        public void AskingWaits_EvenWithAchievementsKeptFromBefore()
        {
            PlayerPrefs.SetString(PendingAchievements.Key,GameCenterIds.FirstWin);
            GameCenterService.UseForTests(center);
            Assert.That(GameCenterService.ShouldAsk(false),Is.False);
        }

        [Test]
        public void AYes_SignsInOnce_AndSendsWhatWasWaiting()
        {
            GameCenterService.Report(FirstWin());
            var waiting=new List<string>(Waiting);
            GameCenterService.SetAllowed(true);
            Assert.That(center.SignIns,Is.EqualTo(1));
            Assert.That(center.Achievements,Is.EqualTo(waiting));
            Assert.That(Waiting,Is.Empty);
            Assert.That(GameCenterService.Authenticated,Is.True);
            Assert.That(GameCenterService.ShouldAsk(false),Is.False,"asked once");
            GameCenterService.AuthenticateOnce();
            Assert.That(center.SignIns,Is.EqualTo(1),"one sign-in per launch");
            GameCenterService.Report(FirstWin());
            Assert.That(center.Boards,Does.Contain(GameCenterIds.CareerStagesBoard),"the scores go with the next match");
            Assert.That(center.Achievements,Is.EqualTo(waiting),"an achievement already taken is not sent again");
        }

        [Test]
        public void AYes_IsRemembered_AndTheNextLaunchSignsInOnTheMenu()
        {
            GameCenterService.SetAllowed(true);
            var next=new FakeGameCenter();
            GameCenterService.UseForTests(next);
            GameCenterService.AuthenticateOnce();
            Assert.That(next.SignIns,Is.EqualTo(1));
        }

        [Test]
        public void ANo_IsRemembered_AndNothingLeaves()
        {
            GameCenterService.Report(FirstWin());
            GameCenterService.SetAllowed(false);
            GameCenterService.UseForTests(center);
            GameCenterService.AuthenticateOnce();
            GameCenterService.Report(FirstWin());
            NothingLeft("declined");
            Assert.That(GameCenterService.ShouldAsk(false),Is.False,"it does not ask again");
            Assert.That(Waiting,Does.Contain(GameCenterIds.FirstWin),"still kept, in case the player turns it on");
        }

        [Test]
        public void TurningItOff_StopsAtOnce_AndBackOnSendsWhatWasKept()
        {
            GameCenterService.SetAllowed(true);
            GameCenterService.SetAllowed(false);
            GameCenterService.Report(FirstWin());
            Assert.That(center.Achievements,Is.Empty,"off, although the iPhone is still signed in");
            Assert.That(center.Boards,Is.Empty);
            Assert.That(GameCenterService.Authenticated,Is.False);
            GameCenterService.SetAllowed(true);
            Assert.That(center.SignIns,Is.EqualTo(1),"still signed in, so it is not asked for again");
            Assert.That(center.Achievements,Does.Contain(GameCenterIds.FirstWin));
        }

        [Test]
        public void ASignInThatFailed_IsTriedAgainOnlyWhenThePlayerTurnsItOnAgain()
        {
            center.Accepts=false;
            GameCenterService.SetAllowed(true);
            GameCenterService.AuthenticateOnce();
            GameCenterService.Report(FirstWin());
            Assert.That(center.SignIns,Is.EqualTo(1));
            Assert.That(center.Achievements,Is.Empty);
            GameCenterService.SetAllowed(false);
            center.Accepts=true;
            GameCenterService.SetAllowed(true);
            Assert.That(center.SignIns,Is.EqualTo(2));
            Assert.That(center.Achievements,Does.Contain(GameCenterIds.FirstWin));
        }
    }
}

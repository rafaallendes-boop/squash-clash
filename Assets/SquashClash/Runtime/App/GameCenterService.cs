using System.Collections.Generic;
using SquashClash.Core.Rally;
using UnityEngine;
namespace SquashClash.Runtime.App
{
    // What the game asks of Game Center. The tests put their own in its place (UseForTests).
    internal interface IGameCenterApi
    {
        bool SignedIn {get;}
        void SignIn(System.Action<bool> done);
        void SendScore(LeaderboardScore score);
        void SendProgress(string id,System.Action<bool> done);
        void OpenAchievements();
    }
    // Game Center (docs/release/2026-12-22-game-center.md) through Unity's built-in Social API, which maps to Game Center on iOS; no plugin,
    // no server of ours. Only with the player's yes (GameCenterConsent; spec 2026-12-24-aviso-game-center.md): without it nothing signs in,
    // nothing is sent, and what is earned waits on the device. With it, one sign-in per launch, asked when the menu first opens: already
    // signed in to Game Center on the iPhone it is silent; if not, iOS may show its own sheet once. If it fails or the player cancels, the
    // game goes on and nothing asks again until the next launch or until the switch in Ajustes is turned on again. Nothing here waits on
    // Game Center: every call returns at once and answers come back later, on the main thread.
    // Compiled only into an iOS export that defines SQUASH_GAMECENTER, which BuildScript adds exactly when IosReleaseSettings adds the
    // capability: the distribution archive of scripts/release-ios.sh (SC_RELEASE_ARCHIVE=1). Every use of Social sits inside that #if,
    // so any other build (dev, prod, the Editor, the tests) keeps no reference to it and never calls Authenticate. A no-op in batch mode
    // too (tests, AutoQA). Taken from #193.
    // Unity marks Social as deprecated in 6000.3 (still shipped); the warning is silenced here only, the one file that touches it.
#pragma warning disable CS0618
    public static class GameCenterService
    {
#if UNITY_IOS && !UNITY_EDITOR && SQUASH_GAMECENTER
        private sealed class NativeApi:IGameCenterApi
        {
            public bool SignedIn=>Social.localUser.authenticated;
            public void SignIn(System.Action<bool> done)=>Social.localUser.Authenticate(done);
            public void SendScore(LeaderboardScore score)=>Social.ReportScore(score.Value,score.Board,_=>{});
            public void SendProgress(string id,System.Action<bool> done)=>Social.ReportProgress(id,100.0,done);
            public void OpenAchievements()=>Social.ShowAchievementsUI();
        }
        private static IGameCenterApi api=new NativeApi();
#else
        // No Game Center in this build.
        private static IGameCenterApi api=null;
#endif
        private static bool testing=false;
#if UNITY_EDITOR || UNITY_INCLUDE_TESTS
        // A launch with the given Game Center (null: a build without it). What is stored on the device stays as it is.
        internal static void UseForTests(IGameCenterApi replacement)
        {
            api=replacement;testing=replacement!=null;attempted=false;finished=false;reported.Clear();inFlight.Clear();pending=null;
        }
#endif
        private static bool attempted;
        // Ids Game Center accepted this launch (not queued again), and ids sent and not answered yet (not sent twice).
        private static readonly HashSet<string> reported=new HashSet<string>(),inFlight=new HashSet<string>();
        // Achievements earned while not signed in, or whose report failed: kept on the device until Game Center takes them.
        private static PendingAchievements pending;
        // A match or a drill finished in this launch.
        private static bool finished;
        public static bool Active=>api!=null&&(testing||!Application.isBatchMode&&Application.platform==RuntimePlatform.IPhonePlayer);
        public static GameCenterAnswer Answer=>GameCenterConsent.FromStored(PlayerPrefs.GetInt(GameCenterConsent.Key,0));
        public static bool Allowed=>Answer==GameCenterAnswer.Allowed;
        public static bool Authenticated=>Active&&Allowed&&api.SignedIn;
        public static bool ShouldAsk(bool guidedRallyPending)=>GameCenterConsent.ShouldAsk(Active,Answer,finished,guidedRallyPending);
        // The card's answer and the switch in Ajustes. A yes signs in and sends what was waiting; a no stops everything from here on. It
        // does not sign the iPhone out of Game Center nor take back what was sent: both belong to iOS.
        public static void SetAllowed(bool allowed)
        {
            if(!Active)return;
            bool was=Allowed;
            PlayerPrefs.SetInt(GameCenterConsent.Key,(int)(allowed?GameCenterAnswer.Allowed:GameCenterAnswer.Declined));PlayerPrefs.Save();
            if(!allowed||was)return;
            if(Authenticated){Flush();return;}
            attempted=false;AuthenticateOnce();
        }
        public static void AuthenticateOnce()
        {
            if(!Active||!Allowed||attempted)return;
            attempted=true;
            api.SignIn(ok=>{Debug.Log("[SquashClash] game-center authenticated="+ok);if(ok)Flush();});
        }
        private static PendingAchievements Pending
        {
            get
            {
                if(pending==null)pending=PendingAchievements.Parse(PlayerPrefs.GetString(PendingAchievements.Key,""));
                return pending;
            }
        }
        private static void SavePending(){PlayerPrefs.SetString(PendingAchievements.Key,Pending.Serialize());PlayerPrefs.Save();}
        // Every report queues its achievements first; allowed and signed in, the whole queue goes out. Otherwise they wait for the player's
        // yes, the sign-in or the next report. Scores are not queued: AchievementRules reports the stored bests again after every match.
        public static void Report(AchievementReport report)
        {
            if(!Active||report==null)return;
            finished=true;
            bool queued=false;
            foreach(var id in report.Achievements)if(!reported.Contains(id)&&Pending.Add(id))queued=true;
            if(queued)SavePending();
            if(!Authenticated)return;
            Flush();
            foreach(var score in report.Scores)api.SendScore(score);
        }
        private static void Flush()
        {
            if(!Authenticated)return;
            foreach(var id in Pending.Ids)
            {
                if(!inFlight.Add(id))continue;
                string sent=id;
                api.SendProgress(sent,ok=>
                {
                    inFlight.Remove(sent);
                    // A failed report stays pending for the next sign-in or report.
                    if(ok){reported.Add(sent);if(Pending.Remove(sent))SavePending();}
                });
            }
        }
        // The system achievements screen; its own tab shows the leaderboards too.
        public static void ShowAchievements()
        {
            if(Authenticated)api.OpenAchievements();
        }
    }
#pragma warning restore CS0618
}

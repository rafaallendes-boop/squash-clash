using System.Collections.Generic;
using SquashClash.Core.Rally;
using UnityEngine;
namespace SquashClash.Runtime.App
{
    // Game Center (docs/release/2026-12-11-game-center.md) through Unity's built-in Social API, which maps to Game Center on iOS; no plugin.
    // One silent sign-in per launch: if it fails or the player cancels, the game goes on and nothing asks again until the next launch.
    // Compiled only into an iOS export that defines SQUASH_GAMECENTER, which BuildScript adds exactly when IosReleaseSettings adds the
    // capability (GameCenterBuild, SQUASH_GAMECENTER=1): a build without the entitlement never calls Authenticate. A no-op in the
    // Editor and in batch mode (tests, AutoQA).
    // Unity marks Social as deprecated in 6000.3 (still shipped); the warning is silenced here only, the one file that touches it.
#pragma warning disable CS0618
    public static class GameCenterService
    {
#if UNITY_IOS && !UNITY_EDITOR && SQUASH_GAMECENTER
        private const bool Compiled=true;
#else
        private const bool Compiled=false;
#endif
        private static bool attempted;
        // Ids Game Center accepted this launch (not queued again), and ids sent and not answered yet (not sent twice).
        private static readonly HashSet<string> reported=new HashSet<string>(),inFlight=new HashSet<string>();
        // Achievements earned while not signed in, or whose report failed: kept on the device until Game Center takes them.
        private static PendingAchievements pending;
        public static bool Active=>Compiled&&!Application.isBatchMode&&Application.platform==RuntimePlatform.IPhonePlayer;
        public static bool Authenticated=>Active&&Social.localUser.authenticated;
        public static void AuthenticateOnce()
        {
            if(!Active||attempted)return;
            attempted=true;
            Social.localUser.Authenticate(ok=>{Debug.Log("[SquashClash] game-center authenticated="+ok);if(ok)Flush();});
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
        // Every report queues its achievements first; signed in, the whole queue goes out. Not signed in, they wait for the sign-in or the
        // next report. Scores are not queued: AchievementRules reports the stored bests again after every match.
        public static void Report(AchievementReport report)
        {
            if(!Active||report==null)return;
            bool queued=false;
            foreach(var id in report.Achievements)if(!reported.Contains(id)&&Pending.Add(id))queued=true;
            if(queued)SavePending();
            if(!Authenticated)return;
            Flush();
            foreach(var score in report.Scores)Social.ReportScore(score.Value,score.Board,_=>{});
        }
        private static void Flush()
        {
            if(!Authenticated)return;
            foreach(var id in Pending.Ids)
            {
                if(!inFlight.Add(id))continue;
                string sent=id;
                Social.ReportProgress(sent,100.0,ok=>
                {
                    inFlight.Remove(sent);
                    // A failed report stays pending for the next sign-in or report.
                    if(ok){reported.Add(sent);if(Pending.Remove(sent))SavePending();}
                });
            }
        }
        public static void ShowAchievements()
        {
            if(Authenticated)Social.ShowAchievementsUI();
        }
    }
#pragma warning restore CS0618
}

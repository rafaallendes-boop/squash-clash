using System.Collections.Generic;
using SquashClash.Core.Rally;
using UnityEngine;
namespace SquashClash.Runtime.App
{
    // Game Center (docs/release/2026-12-11-game-center.md) through Unity's built-in Social API, which maps to Game Center on iOS; no plugin.
    // One silent sign-in per launch: if it fails or the player cancels, the game goes on and nothing asks again until the next launch.
    // A no-op in the Editor, in batch mode (tests, AutoQA) and in DEV builds unless the build defines SQUASH_GAMECENTER.
    // Unity marks Social as deprecated in 6000.3 (still shipped); the warning is silenced here only, the one file that touches it.
#pragma warning disable CS0618
    public static class GameCenterService
    {
#if UNITY_IOS && !UNITY_EDITOR && (!SQUASH_DEV || SQUASH_GAMECENTER)
        private const bool Compiled=true;
#else
        private const bool Compiled=false;
#endif
        private static bool attempted;
        // Ids Game Center accepted this launch: a report already sent is not sent again.
        private static readonly HashSet<string> reported=new HashSet<string>();
        public static bool Active=>Compiled&&!Application.isBatchMode&&Application.platform==RuntimePlatform.IPhonePlayer;
        public static bool Authenticated=>Active&&Social.localUser.authenticated;
        public static void AuthenticateOnce()
        {
            if(!Active||attempted)return;
            attempted=true;
            Social.localUser.Authenticate(ok=>Debug.Log("[SquashClash] game-center authenticated="+ok));
        }
        public static void Report(AchievementReport report)
        {
            if(report==null||report.Empty||!Authenticated)return;
            foreach(var id in report.Achievements)
            {
                if(!reported.Add(id))continue;
                string sent=id;
                Social.ReportProgress(sent,100.0,ok=>{if(!ok)reported.Remove(sent);});
            }
            foreach(var score in report.Scores)Social.ReportScore(score.Value,score.Board,_=>{});
        }
        public static void ShowAchievements()
        {
            if(Authenticated)Social.ShowAchievementsUI();
        }
    }
#pragma warning restore CS0618
}

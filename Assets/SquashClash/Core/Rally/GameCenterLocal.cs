using System.Collections.Generic;
namespace SquashClash.Core.Rally
{
    // Game Center (docs/release/2026-12-22-game-center.md): the define GameCenterService compiles on. The one condition that turns Game
    // Center on in a build is the distribution archive of scripts/release-ios.sh (SC_RELEASE_ARCHIVE=1, IosReleaseSettings.IsDistributionExport):
    // it adds the capability and the entitlement (IosReleaseSettings) and defines SQUASH_GAMECENTER (BuildScript). Any other build, dev or
    // prod, has no entitlement and the code never calls Authenticate.
    public static class GameCenterBuild
    {
        public const string Define="SQUASH_GAMECENTER";
        public static string[] ScriptingDefines(bool dev,bool gameCenter)
        {
            var defines=new List<string>();
            if(dev)defines.Add("SQUASH_DEV");
            if(gameCenter)defines.Add(Define);
            return defines.ToArray();
        }
    }
    public enum GameCenterAnswer {Unasked=0,Allowed=1,Declined=2}
    // The player's own yes or no to Game Center (docs/superpowers/specs/2026-12-24-aviso-game-center.md). Nothing signs in and nothing is
    // sent without Allowed, whatever an earlier build did: a phone with no answer stored has not been asked.
    public static class GameCenterConsent
    {
        public const string Key="sc.gamecenter.consent";
        // Only the two stored answers count; anything else is a player who has not answered.
        public static GameCenterAnswer FromStored(int value)=>
            value==(int)GameCenterAnswer.Allowed?GameCenterAnswer.Allowed:value==(int)GameCenterAnswer.Declined?GameCenterAnswer.Declined:GameCenterAnswer.Unasked;
        // The card asks once, on the way back to the menu: after a match or drill finished in this launch, so never on the menu a launch
        // opens with, and never while the guided rally of the first time is still ahead.
        public static bool ShouldAsk(bool available,GameCenterAnswer answer,bool finishedThisLaunch,bool guidedRallyPending)=>
            available&&answer==GameCenterAnswer.Unasked&&finishedThisLaunch&&!guidedRallyPending;
    }
    // Achievements earned while Game Center was not signed in, or whose report failed: they wait on the device (PlayerPrefs, Key) and go
    // out on the next sign-in or the next report. Only ids of GameCenterIds.Achievements, each once, in the table's order; scores need no
    // queue because AchievementRules reports the stored bests again after every match.
    public sealed class PendingAchievements
    {
        public const string Key="sc.gamecenter.pending";
        private readonly HashSet<string> ids=new HashSet<string>();
        public IReadOnlyList<string> Ids
        {
            get
            {
                var list=new List<string>();
                foreach(var id in GameCenterIds.Achievements)if(ids.Contains(id))list.Add(id);
                return list;
            }
        }
        private static bool Known(string id)
        {
            if(string.IsNullOrEmpty(id))return false;
            foreach(var known in GameCenterIds.Achievements)if(known==id)return true;
            return false;
        }
        public bool Add(string id)=>Known(id)&&ids.Add(id);
        public void AddAll(IEnumerable<string> list){if(list!=null)foreach(var id in list)Add(id);}
        public bool Remove(string id)=>id!=null&&ids.Remove(id);
        // Comma-separated ids (an id never holds a comma); "" when nothing waits.
        public string Serialize()=>string.Join(",",Ids);
        // Missing or corrupt data keeps only the known ids, never an exception.
        public static PendingAchievements Parse(string text)
        {
            var pending=new PendingAchievements();
            if(!string.IsNullOrEmpty(text))pending.AddAll(text.Split(','));
            return pending;
        }
    }
}

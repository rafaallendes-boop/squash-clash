using System.Collections.Generic;
namespace SquashClash.Core.Rally
{
    // Game Center (docs/release/2026-12-11-game-center.md): the one switch that turns it on in a build. SQUASH_GAMECENTER=1 in the
    // environment of the export both adds the capability (IosReleaseSettings) and defines SQUASH_GAMECENTER (BuildScript), which is what
    // GameCenterService compiles on. Without it, dev or prod, the export has no entitlement and the code never calls Authenticate.
    public static class GameCenterBuild
    {
        public const string Define="SQUASH_GAMECENTER",Variable="SQUASH_GAMECENTER";
        public static bool Export(string variable)=>variable=="1";
        public static string[] ScriptingDefines(bool dev,bool gameCenter)
        {
            var defines=new List<string>();
            if(dev)defines.Add("SQUASH_DEV");
            if(gameCenter)defines.Add(Define);
            return defines.ToArray();
        }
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

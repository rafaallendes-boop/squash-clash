using System.Collections.Generic;
namespace SquashClash.Core.Rally
{
    public static class GameCenterBuild
    {
        public const string Define="SQUASH_GAMECENTER";
        public static string[] ScriptingDefines(bool dev,bool gameCenter)=>new string[0];
    }
    public sealed class PendingAchievements
    {
        public const string Key="sc.gamecenter.pending";
        public IReadOnlyList<string> Ids=>new string[0];
        public bool Add(string id)=>false;
        public void AddAll(IEnumerable<string> list){}
        public bool Remove(string id)=>false;
        public string Serialize()=>"x";
        public static PendingAchievements Parse(string text)=>new PendingAchievements();
    }
}

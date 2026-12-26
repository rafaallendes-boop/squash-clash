using SquashClash.Core.Rally;

namespace SquashClash.Runtime.Menu
{
    public static class WorldTourStore
    {
        public const string Key = "sc.worldTour.v1";
        public static string[] Keys => new[] { Key };
        public static WorldTourProgress Load(WorldTourCatalog catalog) => WorldTourProgress.Parse(catalog);
        public static bool Save(WorldTourProgress progress) => false;
    }
}

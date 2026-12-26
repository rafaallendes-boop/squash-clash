using SquashClash.Core.Localization;
using SquashClash.Core.Rally;
using UnityEditor;
using UnityEngine;

namespace SquashClash.EditorTools
{
    public static class WorldTourValidation
    {
        [MenuItem(GameBrand.Title + "/Validate World Tour")]
        public static void Validate()
        {
            var season = WorldTourCatalog.Parse(Resources.Load<TextAsset>("WorldTour")?.text);
            Debug.Log($"World Tour v{season.Version}: {season.Tours.Count} destinations, {season.Stages.Count} stages, {season.Stages.Count * 3} cups.");
        }
    }
}

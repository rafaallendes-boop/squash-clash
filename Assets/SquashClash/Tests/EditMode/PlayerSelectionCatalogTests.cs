using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace SquashClash.Core.Tests
{
    public class PlayerSelectionCatalogTests
    {
        private const string CatalogPath = "Assets/SquashClash/Editor/PlayerSelection/Players.v1.json";

        [Test]
        public void EditableRosterIsAvailableOutsideTheProductionResources()
        {
            var asset = AssetDatabase.LoadAssetAtPath<TextAsset>(CatalogPath);
            Assert.That(asset, Is.Not.Null, "The isolated player selector needs its editable V1 roster.");
        }
    }
}

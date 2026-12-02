using NUnit.Framework;
using SquashClash.EditorTools;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace SquashClash.Core.Tests
{
    public class PlayerSelectionWindowTests
    {
        [Test]
        public void LabOpensWithFourPlayersAndAnExplicitConfirmation()
        {
            var window = ScriptableObject.CreateInstance<PlayerSelectionWindow>();
            try
            {
                window.ShowUtility();
                var root = window.rootVisualElement;
                foreach (var id in new[] { "all-round", "retriever", "finisher", "tactician" })
                    Assert.That(root.Q<Button>("pick-" + id), Is.Not.Null, id);
                Assert.That(root.Q<Button>("confirm"), Is.Not.Null);
            }
            finally { window.Close(); }
        }
    }
}

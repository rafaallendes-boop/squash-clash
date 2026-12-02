using NUnit.Framework;
using SquashClash.EditorTools;
using SquashClash.Runtime.Players;
using UnityEngine.UIElements;

namespace SquashClash.Core.Tests
{
    public class PlayerSelectionWindowTests
    {
        [Test]
        public void LabOpensWithFourPlayersAndAnExplicitConfirmation()
        {
            var root = new VisualElement();
            PlayerSelectionWindow.Compose(root);
            foreach (var id in new[] { "all-round", "retriever", "finisher", "tactician" })
                Assert.That(root.Q<Button>("pick-" + id), Is.Not.Null, id);
            Assert.That(root.Q<Button>("confirm"), Is.Not.Null);
        }

        [Test]
        public void PhonePreviewKeepsItsDimensionsInASmallerEditorWindow()
        {
            var root = new VisualElement();
            root.style.width = 320;
            root.style.height = 480;
            PlayerSelectionWindow.Compose(root);
            var surface = root.Q<PlayerSelectorView>();
            Assert.That(surface.style.width.value, Is.EqualTo(new Length(375)));
            Assert.That(surface.style.height.value, Is.EqualTo(new Length(667)));
            Assert.That(surface.GetFirstAncestorOfType<ScrollView>(), Is.Not.Null);
        }
    }
}

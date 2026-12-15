using SquashClash.Core.Localization;
using SquashClash.Core.Players;
using UnityEngine;
using UnityEngine.UIElements;

namespace SquashClash.Runtime.Players
{
    // The forehand / backhand pair of a player (spec 2026-12-13, section 12) as two numbers around a two-colour bar. The pair adds up to 100,
    // so the bar is a split: what it shows is exactly what acts in the match (more power and control on the longer side).
    public sealed class SideBar : VisualElement
    {
        private readonly Label forehandName, forehandValue, backhandName, backhandValue;
        private readonly VisualElement forehandFill, backhandFill;
        private int forehand = PlayerCatalog.Neutral, backhand = PlayerCatalog.Neutral;

        public int Forehand => forehand;
        public int Backhand => backhand;

        public SideBar()
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("trait-sides");
            var left = Cell("sides-forehand", out forehandName, out forehandValue);
            var track = new VisualElement { name = "sides-track", pickingMode = PickingMode.Ignore };
            track.AddToClassList("sides-track");
            forehandFill = new VisualElement { name = "sides-forehand-fill", pickingMode = PickingMode.Ignore };
            forehandFill.AddToClassList("sides-forehand-fill");
            backhandFill = new VisualElement { name = "sides-backhand-fill", pickingMode = PickingMode.Ignore };
            backhandFill.AddToClassList("sides-backhand-fill");
            track.Add(forehandFill);
            track.Add(backhandFill);
            var right = Cell("sides-backhand", out backhandName, out backhandValue);
            Add(left);
            Add(track);
            Add(right);
            Relabel();
            Apply();
        }

        private static VisualElement Cell(string id, out Label name, out Label value)
        {
            var cell = new VisualElement { name = id, pickingMode = PickingMode.Ignore };
            cell.AddToClassList("sides-cell");
            name = new Label { name = id + "-name", pickingMode = PickingMode.Ignore };
            name.AddToClassList("trait-name");
            value = new Label { name = id + "-value", pickingMode = PickingMode.Ignore };
            value.AddToClassList("trait-value");
            cell.Add(name);
            cell.Add(value);
            return cell;
        }

        public void Show(PlayerProfile profile)
        {
            forehand = profile == null ? PlayerCatalog.Neutral : profile.Rating(PlayerAttribute.Forehand);
            backhand = profile == null ? PlayerCatalog.Neutral : profile.Rating(PlayerAttribute.Backhand);
            Apply();
        }

        public void Relabel()
        {
            forehandName.text = Loc.Get("trait.forehand");
            backhandName.text = Loc.Get("trait.backhand");
        }

        private void Apply()
        {
            forehandValue.text = forehand.ToString();
            backhandValue.text = backhand.ToString();
            forehandFill.style.flexGrow = Mathf.Max(1, forehand);
            backhandFill.style.flexGrow = Mathf.Max(1, backhand);
        }
    }
}

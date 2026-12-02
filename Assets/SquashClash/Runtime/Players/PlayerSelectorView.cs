using SquashClash.Core.Players;
using SquashClash.Core.Rally;
using UnityEngine.UIElements;

namespace SquashClash.Runtime.Players
{
    public sealed class PlayerSelectorView : VisualElement
    {
        private static readonly string[] Pillars = { "Físico", "Técnico", "Táctico", "Mental" };
        private static readonly (PlayerAttribute axis, string label)[][] Attributes =
        {
            new[] { (PlayerAttribute.Speed, "Velocidad"), (PlayerAttribute.Acceleration, "Aceleración"), (PlayerAttribute.Agility, "Agilidad"), (PlayerAttribute.Endurance, "Resistencia"), (PlayerAttribute.Reach, "Alcance") },
            new[] { (PlayerAttribute.Control, "Control"), (PlayerAttribute.Power, "Potencia"), (PlayerAttribute.Forehand, "Derecha"), (PlayerAttribute.Backhand, "Revés"), (PlayerAttribute.Drive, "Drive"), (PlayerAttribute.Volley, "Volea"), (PlayerAttribute.Drop, "Drop"), (PlayerAttribute.Lob, "Globo"), (PlayerAttribute.Deception, "Amague") },
            new[] { (PlayerAttribute.Anticipation, "Anticipación"), (PlayerAttribute.Positioning, "Posicionamiento"), (PlayerAttribute.Recovery, "Regreso a la T"), (PlayerAttribute.OpponentReading, "Lectura del rival"), (PlayerAttribute.ShotSelection, "Selección de golpe") },
            new[] { (PlayerAttribute.Focus, "Concentración"), (PlayerAttribute.Resilience, "Resiliencia"), (PlayerAttribute.Consistency, "Consistencia") }
        };

        private readonly PlayerSelection selection;
        private readonly PlayerProfile reference;
        private readonly MoveSettings movement;
        private readonly VisualElement choices = new VisualElement();
        private readonly VisualElement stats = new VisualElement();
        private readonly VisualElement tabs = new VisualElement();
        private readonly VisualElement trials = new VisualElement();
        private readonly Label nameLabel = Text("", "player-name");
        private readonly Label identity = Text("", "identity");
        private readonly Label strength = Text("", "description");
        private readonly Label weakness = Text("", "description");
        private readonly Label savedPlayer = Text("", "caption");
        private readonly Button confirm;
        private int pillar;

        public PlayerSelectorView(PlayerCatalog catalog, PlayerSelection selection, MoveSettings movement, StyleSheet sheet)
        {
            this.selection = selection;
            reference = catalog.Resolve(PlayerCatalog.ReferenceId);
            this.movement = movement;
            AddToClassList("player-selector");
            styleSheets.Add(sheet);

            var scroll = new ScrollView(ScrollViewMode.Vertical) { name = "player-scroll" };
            scroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            scroll.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            Add(scroll);
            var content = Block("sheet");
            scroll.Add(content);
            content.Add(Text("Elige tu jugador", "heading"));

            choices.AddToClassList("options");
            foreach (var player in catalog.Players)
            {
                var button = new Button(() => { selection.Browse(player.Id); Refresh(); })
                    { text = player.Name, name = "pick-" + player.Id };
                button.userData = player.Id;
                choices.Add(button);
            }
            content.Add(choices);
            var card = Block("profile-card");
            content.Add(card);
            card.Add(nameLabel);
            card.Add(identity);
            card.Add(Text("A favor", "field-label"));
            card.Add(strength);
            card.Add(Text("Punto débil", "field-label"));
            card.Add(weakness);

            content.Add(Text("Prueba de cancha", "section-title"));
            content.Add(Text("Desde parado. Cada resultado se compara con Completo.", "caption"));
            trials.AddToClassList("trials");
            content.Add(trials);
            content.Add(Text("Atributos propuestos", "section-title"));
            content.Add(Text("Escala de 0 a 100. La marca central es Completo (50).", "caption"));
            tabs.AddToClassList("options");
            for (int i = 0; i < Pillars.Length; i++)
            {
                int index = i;
                tabs.Add(new Button(() => { pillar = index; RefreshAttributes(); })
                    { text = Pillars[i], name = "pillar-" + i });
            }
            content.Add(tabs);
            content.Add(stats);

            var footer = Block("footer");
            Add(footer);
            savedPlayer.name = "saved-player";
            footer.Add(savedPlayer);
            confirm = new Button(() => { selection.Confirm(); Refresh(); }) { name = "confirm" };
            confirm.AddToClassList("confirm");
            footer.Add(confirm);
            Refresh();
        }

        private static Label Text(string value, string css)
        {
            var label = new Label(value);
            label.AddToClassList(css);
            return label;
        }

        private static VisualElement Block(string css)
        {
            var block = new VisualElement();
            block.AddToClassList(css);
            return block;
        }

        private void Refresh()
        {
            var player = selection.Preview;
            nameLabel.text = player.Name;
            identity.text = player.Identity;
            strength.text = player.Strength;
            weakness.text = player.Weakness;
            foreach (var child in choices.Children())
                child.EnableInClassList("chosen", (string)child.userData == player.Id);
            bool saved = player == selection.Saved;
            savedPlayer.text = "Selección del laboratorio · " + selection.Saved.Name;
            confirm.text = saved ? player.Name + " seleccionado" : "Elegir a " + player.Name;
            confirm.SetEnabled(!saved);
            trials.Clear();
            foreach (int meters in new[] { 1, 6 })
            {
                string Time(PlayerProfile p) => (PlayerTrials.RunSteps(p, movement, meters) /
                    (float)movement.StepHz).ToString("0.00") + " s";
                AddTrial("Llegada a " + meters + " m", Time(player), Time(reference));
            }
            string Error(PlayerProfile p) => PlayerTrials.BackhandDropErrorCm(p).ToString("0.0") + " cm";
            AddTrial("Error en drop de revés¹", Error(player), Error(reference));
            trials.Add(Text("¹ Modelo sobre 20 cm de error de posición inicial.", "caption"));
            RefreshAttributes();
        }

        private void AddTrial(string title, string value, string referenceValue)
        {
            var row = Block("trial");
            row.Add(Text(title, "trial-name"));
            row.Add(Text(value, "trial-value"));
            row.Add(Text("/ " + referenceValue, "reference-value"));
            trials.Add(row);
        }

        private void RefreshAttributes()
        {
            for (int i = 0; i < tabs.childCount; i++)
                tabs[i].EnableInClassList("chosen", i == pillar);
            stats.Clear();
            foreach (var (axis, label) in Attributes[pillar])
            {
                int score = selection.Preview.Rating(axis);
                var row = Block("stat");
                row.name = "stat-" + axis;
                row.Add(Text(label, "stat-label"));
                var track = Block("track");
                var fill = Block("fill");
                fill.style.width = Length.Percent(score);
                track.Add(fill);
                track.Add(Block("neutral-mark"));
                row.Add(track);
                row.Add(Text(score.ToString(), "stat-value"));
                stats.Add(row);
            }
        }
    }
}

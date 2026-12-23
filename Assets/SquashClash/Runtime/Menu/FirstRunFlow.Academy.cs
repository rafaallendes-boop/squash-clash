using SquashClash.Core.Localization;
using SquashClash.Core.Shot;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Shot;
using UnityEngine.UIElements;

namespace SquashClash.Runtime.Menu
{
    // «Academia de golpes» (spec 2026-12-23): a screen under «Entrena tu golpe» with one plate per stroke. It plays through the same drill
    // mode, bar and end card as the drills of the chooser.
    public sealed partial class FirstRunFlow
    {
        private VisualElement academy;
        private Label academyError;
        private AcademyStars[] academyStars;
        // The stroke in play or just finished; null when the drill came from the chooser or from a practice offer.
        private ShotDrill academyDrill;
        private FirstRunScreen ChooserScreen => academyDrill != null ? FirstRunScreen.Academy : FirstRunScreen.Drills;

        private void BuildAcademy()
        {
            academy = new VisualElement { name = "academy-layer" };
            foreach (var style in new[] { "sc-menu-layer", "sc-credits", "sc-wall" })
                academy.AddToClassList(style);
            academy.style.display = DisplayStyle.None;
            root.Add(academy);
            academy.Add(Decor("academy-outline", "sc-menu-outline"));
            var title = Text(Loc.Get("academy.title"), "sc-credits-title");
            title.name = "academy-title";
            title.AddToClassList("sc-drills-title");
            academy.Add(title);
            academy.Add(Decor("academy-rule", "sc-menu-rule"));
            var lead = Text(Loc.Get("academy.lead"), "sc-academy-lead");
            lead.name = "academy-lead";
            academy.Add(lead);

            academyStars = new AcademyStars[Academy.Drills.Count];
            for (int i = 0; i < academyStars.Length; i++)
            {
                var drill = Academy.Drills[i];
                var item = Add(academy, "academy-item-" + drill.Id, "", () => StartAcademy(drill));
                item.AddToClassList("sc-academy-item");
                var words = Row(item, "academy-words-" + drill.Id, "sc-academy-words");
                words.Add(Text(drill.Name, "sc-academy-name"));
                words.Add(Text(Academy.Detail(drill.Stroke.Value), "sc-academy-detail"));
                item.Add(academyStars[i] = new AcademyStars { name = "academy-stars-" + drill.Id });
            }

            academyError = Text(Loc.Get("drills.error"), "sc-drills-error");
            academyError.name = "academy-error";
            academy.Add(academyError);
            Add(academy, "academy-back", Loc.Get("common.back"), CloseAcademy).AddToClassList("sc-drills-action");
            academy.Add(Decor("academy-tin", "sc-menu-tin"));
            app.GetComponent<SafeAreaLayout>()?.Fit(academy, MenuTop, MenuBottom);
            gameObject.AddComponent<AcademyZoneView>().Initialize(app);
        }

        private void OpenAcademy()
        {
            if (Screen == FirstRunScreen.Drills)
                ShowAcademy();
        }

        private void ShowAcademy()
        {
            academyDrill = null;
            drillStartFailed = false;
            for (int i = 0; i < academyStars.Length; i++)
                academyStars[i].Count = PersonalRecords.AcademyStars(Academy.Drills[i].Id);
            Screen = FirstRunScreen.Academy;
            app.Clock.Paused = true;
            app.UserEvents?.Menu("academy", "open");
            Refresh();
        }

        private void CloseAcademy()
        {
            if (Screen == FirstRunScreen.Academy)
                ShowDrillChooser();
        }

        private void StartAcademy(ShotDrill drill)
        {
            if (Screen != FirstRunScreen.Academy)
                return;
            academyDrill = drill;
            LaunchDrill(false);
        }

        // The end card of a finished run: the stars, what they counted and one piece of advice. Applied once, like a drill's record.
        private void ShowAcademyEnd(ShotDrillRun run)
        {
            int stars = Academy.Stars(run.InTime, run.InZone);
            var (broken, best) = PersonalRecords.ApplyAcademy(run.Drill.Id, stars);
            drillEndText.text = Academy.Goal(stars);
            drillEndRecord.style.display = PersonalRecords.Enabled && best > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            drillEndRecord.text = Loc.Format(broken ? "academy.record.new" : "academy.record.best", Loc.Count("academy.stars", best));

            drillEndSummary.Clear();
            var row = new AcademyStars { name = "drill-end-stars", Count = stars };
            row.AddToClassList("sc-academy-stars--big");
            drillEndSummary.Add(row);
            AcademyRow("intime", "academy.row.inTime", run.InTime, run.Played);
            AcademyRow("inzone", "academy.row.inZone", run.InZone, run.Played);
            string tip = Academy.Tip(run);
            if (tip.Length == 0)
                return;
            var advice = Text(tip, "sc-academy-tip");
            advice.name = "drill-end-tip";
            drillEndSummary.Add(advice);
        }

        private void AcademyRow(string id, string key, int count, int played)
        {
            string name = "drill-end-row-" + id;
            var line = Row(drillEndSummary, name, "sc-drill-row");
            var label = Text(Loc.Get(key), "sc-drill-row-label");
            label.name = name + "-label";
            line.Add(label);
            var value = Text(Loc.Format("academy.count", count, played), "sc-drill-row-count");
            value.name = name + "-count";
            line.Add(value);
        }
    }
}

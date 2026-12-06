using System.Collections.Generic;

namespace SquashClash.Core.Shot
{
    public readonly struct ShotDrillSummaryRow
    {
        public string Id { get; }
        public string Label { get; }
        public int Count { get; }

        public ShotDrillSummaryRow(string id, string label, int count)
        {
            Id = id;
            Label = label;
            Count = count;
        }
    }

    // Pure view model of the end-of-run card: which rows are visible, in which order, with which text.
    public static class ShotDrillSummary
    {
        private const string VolleyId = "volley";

        public static IReadOnlyList<ShotDrillSummaryRow> Rows(ShotDrillRun run)
        {
            var rows = new List<ShotDrillSummaryRow>(7)
            {
                new ShotDrillSummaryRow("perfect", "Perfecto", run.Count(ShotDrillVerdict.Perfect)),
                new ShotDrillSummaryRow("valid", "Válido", run.Count(ShotDrillVerdict.ValidEarly) + run.Count(ShotDrillVerdict.ValidLate)),
                new ShotDrillSummaryRow("early", "¡Temprano!", run.Count(ShotDrillVerdict.Early)),
                new ShotDrillSummaryRow("late", "¡Tarde!", run.Count(ShotDrillVerdict.Late)),
                new ShotDrillSummaryRow("noswing", "Sin golpe", run.Count(ShotDrillVerdict.NoSwing)),
            };
            if (run.Drill.Id == VolleyId)
                rows.Add(new ShotDrillSummaryRow("afterbounce", "Después del bote", run.Count(ShotDrillVerdict.AfterBounce)));
            int other = run.Count(ShotDrillVerdict.Other);
            if (other > 0)
                rows.Add(new ShotDrillSummaryRow("other", "Otros", other));
            return rows;
        }

        public static string ValidSplit(ShotDrillRun run) =>
            $"Adelantado {run.Count(ShotDrillVerdict.ValidEarly)} · Atrasado {run.Count(ShotDrillVerdict.ValidLate)}";
    }
}

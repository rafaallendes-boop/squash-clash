using System.Collections.Generic;
using SquashClash.Core.Localization;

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
                new ShotDrillSummaryRow("perfect", Loc.Get("grade.perfect"), run.Count(ShotDrillVerdict.Perfect)),
                new ShotDrillSummaryRow("valid", Loc.Get("grade.valid"), run.Count(ShotDrillVerdict.ValidEarly) + run.Count(ShotDrillVerdict.ValidLate)),
                new ShotDrillSummaryRow("early", Loc.Get("grade.early"), run.Count(ShotDrillVerdict.Early)),
                new ShotDrillSummaryRow("late", Loc.Get("grade.late"), run.Count(ShotDrillVerdict.Late)),
                new ShotDrillSummaryRow("noswing", Loc.Get("grade.noSwing"), run.Count(ShotDrillVerdict.NoSwing)),
            };
            if (run.Drill.Id == VolleyId)
                rows.Add(new ShotDrillSummaryRow("afterbounce", Loc.Get("grade.afterBounce"), run.Count(ShotDrillVerdict.AfterBounce)));
            int other = run.Count(ShotDrillVerdict.Other);
            if (other > 0)
                rows.Add(new ShotDrillSummaryRow("other", Loc.Get("grade.others"), other));
            return rows;
        }

        public static string ValidSplit(ShotDrillRun run) =>
            Loc.Format("grade.split", run.Count(ShotDrillVerdict.ValidEarly), run.Count(ShotDrillVerdict.ValidLate));
    }
}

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
        public static IReadOnlyList<ShotDrillSummaryRow> Rows(ShotDrillRun run) => new List<ShotDrillSummaryRow>();

        public static string ValidSplit(ShotDrillRun run) => "";
    }
}

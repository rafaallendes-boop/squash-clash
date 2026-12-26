using System.Collections.Generic;
using SquashClash.Core.Localization;
using SquashClash.Core.Rally;

namespace SquashClash.Runtime.Menu
{
    internal static class WorldTourText
    {
        internal const string Title = "World Tour";
        internal static string Local(string es, string en) => Loc.Current == Language.English ? en : es;

        internal static int Count(int bits) => (bits & 1) + ((bits >> 1) & 1) + ((bits >> 2) & 1);

        internal static string Format(MatchFormat format) => format switch
        {
            MatchFormat.Eleven => Local("A 11", "To 11"),
            MatchFormat.BestOfThree => Local("Al mejor de 3", "Best of 3"),
            _ => Local("A 7", "To 7")
        };

        private static string Goal(WorldGoal goal)
        {
            int n = goal.Target;
            switch (goal.Metric)
            {
                case WorldMetric.Perfects:
                    return n == 1 ? Local("1 Perfecto", "1 Perfect") : n + Local(" Perfectos", " Perfects");
                case WorldMetric.Volleys:
                    return n == 1 ? Local("1 volea", "1 volley") : n + Local(" voleas", " volleys");
                case WorldMetric.BoastWinners:
                    return n + Local(" con dos paredes", n == 1 ? " boast winner" : " boast winners");
                case WorldMetric.PointStreak:
                    return n + Local(" puntos seguidos", " points in a row");
                case WorldMetric.Conceded:
                    return Local("Cede hasta ", "Concede up to ") + n;
                case WorldMetric.ForehandPoints:
                    return n + Local(" pt. de Drive", " forehand pts");
                case WorldMetric.BackhandPoints:
                    return n + Local(" pt. de revés", " backhand pts");
                default:
                    throw new System.ArgumentOutOfRangeException();
            }
        }

        // One line per stage. On a rematch the list and the result name only the missing goals.
        internal static string Goals(WorldStage stage, int mask, WorldFacts? attempt = null)
        {
            if (mask == 7) return Local("Dominio total", "Stage mastered");
            var goals = new List<string>(3);
            string Target(WorldGoal goal)
            {
                string label = Goal(goal);
                if (!attempt.HasValue) return label;
                int actual = attempt.Value.Value(goal.Metric);
                return goal.Metric == WorldMetric.Conceded ? label + " (" + actual + ")" : actual + "/" + label;
            }
            if ((mask & 1) == 0 || (attempt.HasValue && !attempt.Value.Won))
                goals.Add(Local("Gana", "Win"));
            if ((mask & 2) == 0) goals.Add(Target(stage.Technical));
            if ((mask & 4) == 0) goals.Add(Target(stage.Mastery));
            return string.Join("  ·  ", goals);
        }

        internal static string Gate(WorldTourCatalog catalog, WorldTourProgress progress, int tourIndex)
        {
            var next = catalog.Tours[tourIndex];
            var boss = catalog.Stages[next.FirstIndex - 1];
            int needed = progress.RequiredCups(tourIndex);
            bool beaten = (progress.Cups(next.FirstIndex - 1) & 1) != 0;
            string cups = progress.TotalCups + "/" + needed + Local(" copas", " cups");
            if (beaten) return next.Name + "   /   " + cups;
            string defeat = Local("Vence a ", "Beat ") + boss.Match.Rival;
            return next.Name + "   /   " + defeat + (progress.TotalCups >= needed ? "" : "  ·  " + cups);
        }
    }
}

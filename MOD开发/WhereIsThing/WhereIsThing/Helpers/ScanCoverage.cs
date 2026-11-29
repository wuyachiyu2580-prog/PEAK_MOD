using System;
using System.Collections.Generic;
using System.Text;

namespace WhereIsThing
{
    internal enum LabelOutcome { Filtered, Created, Reused }

    // Main-thread diagnostics. Lookup and reporting are disabled outside the recording window.
    internal sealed class ScanCoverage
    {
        internal sealed class Row
        {
            internal long Skipped, Starts, Complete, Partial, Zero, Interrupted, Queries, Initial, Fallback;
            internal long Candidates, Matches, Created, Reused, Unavailable;
            internal long SubtreeQueries;
            private long hitsAtStart;
            internal bool Open { get; private set; }

            internal void Begin()
            {
                Interrupt();
                Open = true;
                hitsAtStart = Matches;
                Starts++;
            }

            internal void End()
            {
                if (Open)
                {
                    Complete++;
                    if (Matches == hitsAtStart) Zero++;
                }
                else Partial++;
                Open = false;
            }

            internal void Interrupt() { if (Open) Interrupted++; Open = false; }
            internal void Match(LabelOutcome outcome)
            {
                Matches++;
                if (outcome == LabelOutcome.Created) Created++;
                if (outcome == LabelOutcome.Reused) Reused++;
            }
        }

        private sealed class Group
        {
            internal int Scene, Selection;
            internal readonly Dictionary<string, Row> Rows = new Dictionary<string, Row>();
        }

        private const int MaxGroups = 8;
        private readonly List<Group> groups = new List<Group>();
        private Group current;
        private int scene, selection;
        private long omittedLookups;
        private bool active;
        private static readonly string[] targetNames = Enum.GetNames(typeof(ThingSceneTargetType));
        internal static string Name(ThingSceneTargetType type) => targetNames[(int)type];

        internal void Start()
        {
            groups.Clear(); current = null; omittedLookups = 0; active = true;
        }

        internal void SetContext(int newScene, int newSelection)
        {
            if (scene == newScene && selection == newSelection) return;
            if (current != null) foreach (Row row in current.Rows.Values) row.Interrupt();
            scene = newScene; selection = newSelection; current = null;
        }

        internal Row For(string name)
        {
            if (!active) return null;
            if (current == null)
            {
                if (groups.Count == MaxGroups) { omittedLookups++; return null; }
                current = new Group { Scene = scene, Selection = selection };
                groups.Add(current);
            }
            if (!current.Rows.TryGetValue(name, out Row row)) current.Rows.Add(name, row = new Row());
            return row;
        }

        internal Row Begin(string name, bool selected)
        {
            Row row = For(name);
            if (row == null) return null;
            if (selected) { row.Begin(); return row; }
            row.Skipped++;
            return null;
        }

        internal void Finish(StringBuilder output)
        {
            active = false;
            foreach (var group in groups)
                foreach (var entry in group.Rows)
                {
                    Row r = entry.Value;
                    output.AppendLine().Append("ScanCoverage path=").Append(entry.Key)
                        .Append(" scene=").Append(group.Scene).Append(" selection=").Append(group.Selection)
                        .Append(" skipped=").Append(r.Skipped).Append(" starts=").Append(r.Starts)
                        .Append(" complete=").Append(r.Complete).Append(" zeroHitPasses=").Append(r.Zero)
                        .Append(" partialEnds=").Append(r.Partial).Append(" interrupted=").Append(r.Interrupted)
                        .Append(" openAtEnd=").Append(r.Open ? 1 : 0).Append(" queries=").Append(r.Queries)
                        .Append(" unavailable=").Append(r.Unavailable)
                        .Append(" initialQueries=").Append(r.Initial).Append(" fallbackQueries=").Append(r.Fallback)
                        .Append(" candidates=").Append(r.Candidates).Append(" matched=").Append(r.Matches)
                        .Append(" created=").Append(r.Created).Append(" reused=").Append(r.Reused);
                    if (entry.Key == "SporeCloud") output.Append(" subtreeQueries=").Append(r.SubtreeQueries);
                }
            output.AppendLine().Append("coverageOmittedLookups=").Append(omittedLookups);
        }
    }
}

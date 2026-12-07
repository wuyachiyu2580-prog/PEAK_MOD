using System;
using System.Collections.Generic;
using System.Text;
using System.Diagnostics;
using System.Globalization;

namespace WhereIsThing
{
    internal enum LabelOutcome { Filtered, Created, Reused, Candidate }

    // Main-thread diagnostics. Lookup and reporting are disabled outside the recording window.
    internal sealed class ScanCoverage
    {
        internal sealed class Row
        {
            internal long Skipped, Starts, Complete, Partial, Zero, Interrupted, Queries, Initial, Fallback;
            internal long Candidates, Matches, Created, Reused, Unavailable;
            internal long SubtreeQueries;
            internal enum Work { Query, Visit }
            internal readonly struct Timer : IDisposable
            {
                private readonly Row row;
                private readonly Work work;
                private readonly int frame, gcBefore;
                private readonly long start;
                internal Timer(Row row, Work work)
                {
                    this.row = row;
                    this.work = work;
                    frame = UnityEngine.Time.frameCount;
                    gcBefore = GC.CollectionCount(0);
                    start = Stopwatch.GetTimestamp();
                }
                public void Dispose()
                {
                    if (row == null) return;
                    long ticks = Stopwatch.GetTimestamp() - start;
                    if (work == Work.Query) row.query.Add(ticks, frame, gcBefore);
                    else row.visit.Add(ticks, frame, gcBefore);
                }
            }
            private struct Cost
            {
                internal long Count, Total, Peak;
                internal int PeakFrame, PeakGc0;
                internal void Add(long ticks, int frame, int gcBefore)
                {
                    Count++;
                    Total += ticks;
                    if (Count == 1 || ticks > Peak)
                    {
                        Peak = ticks;
                        PeakFrame = frame;
                        PeakGc0 = GC.CollectionCount(0) - gcBefore;
                    }
                }
            }
            private Cost query, visit;
            internal Timer Measure(Work work) => new Timer(this, work);
            internal void AppendCosts(StringBuilder output)
            {
                double scale = 1000d / Stopwatch.Frequency;
                if (hasPassFrame)
                    output.AppendFormat(CultureInfo.InvariantCulture, " firstCompletedFrame={0} maxPassFrames={1} passWallMs={2:F4}",
                        firstCompletedFrame, maxSpanFrames, passTicks * scale);
                output.AppendFormat(CultureInfo.InvariantCulture,
                    " timedQueries={0} queryMs={1:F4} queryPeakMs={2:F4} visitBatches={3} visitMs={4:F4} visitPeakMs={5:F4} queryPeakFrame={6} queryPeakGc0Delta={7} visitPeakFrame={8} visitPeakGc0Delta={9}",
                    query.Count, query.Total * scale, query.Peak * scale, visit.Count, visit.Total * scale, visit.Peak * scale,
                    query.Count == 0 ? -1 : query.PeakFrame, query.PeakGc0, visit.Count == 0 ? -1 : visit.PeakFrame, visit.PeakGc0);
            }
            private long hitsAtStart, startedAt, passTicks;
            private int firstFrame, maxSpanFrames;
            private bool hasPassFrame;
            private int firstCompletedFrame;
            internal bool Open { get; private set; }

            internal void Begin()
            {
                Interrupt();
                Open = true;
                hitsAtStart = Matches;
                Starts++;
                firstFrame = UnityEngine.Time.frameCount;
                startedAt = Stopwatch.GetTimestamp();
            }

            internal void End()
            {
                if (Open)
                {
                    Complete++;
                    int frame = UnityEngine.Time.frameCount;
                    if (!hasPassFrame) firstCompletedFrame = frame;
                    hasPassFrame = true;
                    maxSpanFrames = Math.Max(maxSpanFrames, frame - firstFrame + 1);
                    passTicks += Stopwatch.GetTimestamp() - startedAt;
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
                    r.AppendCosts(output);
                    if (entry.Key == "SporeCloud") output.Append(" subtreeQueries=").Append(r.SubtreeQueries);
                }
            output.AppendLine().Append("coverageOmittedLookups=").Append(omittedLookups);
        }
    }
}

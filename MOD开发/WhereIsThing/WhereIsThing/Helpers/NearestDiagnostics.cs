using System;
using System.Collections.Generic;
using System.Text;

namespace WhereIsThing
{
    internal sealed class NearestDiagnostics
    {
        internal readonly struct MemoryScope : IDisposable
        {
            private readonly NearestDiagnostics owner;
            private readonly int frame;
            private readonly bool showing;
            private readonly DiagnosticSample start;
            internal MemoryScope(NearestDiagnostics owner, int frame, bool showing)
            {
                this.owner = owner; this.frame = frame; this.showing = showing;
                start = DiagnosticSample.Read();
            }
            public void Dispose()
            {
                if (owner == null) return;
                var cost = DiagnosticSample.Read().Since(start);
                if (showing) owner.showMemory.Observe(frame, cost);
                else owner.selectionMemory.Observe(frame, cost);
            }
        }
        private StageMemory selectionMemory, showMemory;
        internal MemoryScope Measure(int frame, bool showing) => new MemoryScope(this, frame, showing);
        internal enum Kind { Eligible, Winner, Shown }
        private struct Counts
        {
            internal int Eligible, Winners, Shown;
            internal void Add(Counts value)
            {
                Eligible += value.Eligible; Winners += value.Winners; Shown += value.Shown;
            }
        }
        private struct TypeStats
        {
            internal Counts Peak, AtWorst;
            internal int WorstPass;
        }
        private sealed class Segment
        {
            internal int Start, Limit, Complete, Interrupted, PartialEnds, EmptyPumps, OverCap;
            internal bool PerType;
            internal int Index, WorstPass, WorstStart, WorstFrames, SelectionFrames, HideFrames, ShowFrames, End;
            internal int OmittedTypePassRows, FirstOverFrame = -1, FirstOverType, FirstOverWinners, FirstOverShown;
            internal Counts Totals;
            internal readonly Dictionary<int, TypeStats> Types = new Dictionary<int, TypeStats>();
        }
        private const int SegmentLimit = 16, TypeLimit = 48;
        private readonly List<Segment> segments = new List<Segment>(SegmentLimit);
        private readonly Dictionary<int, Counts> pass = new Dictionary<int, Counts>();
        private Segment current;
        private int lastLimit = -1, omittedSegments, completed, violations;
        private int firstOverFrame = -1, firstOverType, firstOverLimit;
        private bool lastPerType, firstOverPerType;
        private int start = -1, selection, hide, show, lastSelect, lastHide, lastShow;
        internal bool FullPass => start >= 0;
        internal void Reset()
        {
            segments.Clear(); current = null; lastLimit = start = firstOverFrame = -1;
            omittedSegments = completed = violations = 0;
            selectionMemory = showMemory = default;
            pass.Clear();
        }
        internal void Configure(int frame, int limit, bool perType)
        {
            if (limit == lastLimit && perType == lastPerType) return;
            lastLimit = limit; lastPerType = perType;
            if (current != null) current.End = frame;
            if (segments.Count == SegmentLimit) { omittedSegments++; current = null; return; }
            current = new Segment { Index = segments.Count, Start = frame, End = -1, Limit = limit, PerType = perType };
            segments.Add(current);
        }
        internal void Begin(int frame)
        {
            start = frame; selection = hide = show = 0;
            lastSelect = lastHide = lastShow = -1;
            pass.Clear();
        }
        internal void Interrupt()
        {
            if (current != null) current.Interrupted++;
            start = -1;
        }
        internal void PartialEnd() { if (current != null) current.PartialEnds++; }
        internal void EmptyPump() { if (current != null) current.EmptyPumps++; }
        internal void SelectionFrame(int frame) { if (lastSelect != frame) { lastSelect = frame; selection++; } }
        internal void HideFrame(int frame) { if (lastHide != frame) { lastHide = frame; hide++; } }
        internal void ShowFrame(int frame) { if (lastShow != frame) { lastShow = frame; show++; } }
        internal void Count(int type, Kind kind)
        {
            if (!FullPass) return;
            pass.TryGetValue(type, out var c);
            switch (kind)
            {
                case Kind.Eligible: c.Eligible++; break;
                case Kind.Winner: c.Winners++; break;
                case Kind.Shown: c.Shown++; break;
            }
            pass[type] = c;
        }
        internal void Complete(int frame)
        {
            if (!FullPass) return;
            int frames = frame - start + 1;
            bool longest = current != null && frames > current.WorstFrames;
            Counts total = default;
            bool over = false;
            int offendingType = 0;
            Counts evidence = default;
            foreach (var pair in pass)
            {
                var row = pair.Value;
                total.Add(row);
                var check = lastPerType ? row : total;
                if (!over && (check.Winners > lastLimit || check.Shown > lastLimit))
                {
                    over = true; offendingType = pair.Key; evidence = check;
                }
                if (current == null) continue;
                if (!current.Types.TryGetValue(pair.Key, out var stats) && current.Types.Count == TypeLimit)
                { current.OmittedTypePassRows++; continue; }
                stats.Peak.Eligible = Math.Max(stats.Peak.Eligible, row.Eligible);
                stats.Peak.Winners = Math.Max(stats.Peak.Winners, row.Winners);
                stats.Peak.Shown = Math.Max(stats.Peak.Shown, row.Shown);
                if (longest) { stats.AtWorst = row; stats.WorstPass = current.Complete + 1; }
                current.Types[pair.Key] = stats;
            }
            completed++;
            if (over)
            {
                violations++;
                if (firstOverFrame < 0)
                {
                    firstOverFrame = frame; firstOverType = offendingType;
                    firstOverLimit = lastLimit; firstOverPerType = lastPerType;
                }
            }
            if (current != null)
            {
                current.Complete++; current.Totals.Add(total);
                if (over)
                {
                    current.OverCap++;
                    if (current.FirstOverFrame < 0)
                    {
                        current.FirstOverFrame = frame; current.FirstOverType = offendingType;
                        if (!lastPerType) evidence = total;
                        current.FirstOverWinners = evidence.Winners; current.FirstOverShown = evidence.Shown;
                    }
                }
                if (longest)
                {
                    current.WorstPass = current.Complete;
                    current.WorstStart = start; current.WorstFrames = frames; current.SelectionFrames = selection;
                    current.HideFrames = hide; current.ShowFrames = show;
                }
            }
            start = -1;
        }
        internal void AppendReport(StringBuilder output)
        {
            if (segments.Count == 0) return;
            selectionMemory.Append(output, "NearestSelection");
            showMemory.Append(output, "NearestShow");
            output.AppendLine().Append("NearestValidation completed=").Append(completed).Append(" overCapPasses=").Append(violations)
                .Append(" omittedSegments=").Append(omittedSegments);
            if (violations > 0) output.Append(" firstOverFrame=").Append(firstOverFrame).Append(" firstOverType=").Append(firstOverType)
                .Append(" nearest=").Append(firstOverLimit).Append(" perType=").Append(firstOverPerType);
            foreach (var s in segments)
            {
                output.AppendLine().Append("NearestSegment frame=").Append(s.Start).Append(" nextChangeFrame=").Append(s.End)
                    .Append(" segment=").Append(s.Index).Append(" nearest=").Append(s.Limit).Append(" perType=").Append(s.PerType).Append(" complete=").Append(s.Complete)
                    .Append(" interrupted=").Append(s.Interrupted).Append(" partialEnds=").Append(s.PartialEnds).Append(" emptyPumps=").Append(s.EmptyPumps)
                    .Append(" eligibleSummed=").Append(s.Totals.Eligible).Append(" winnersSummed=").Append(s.Totals.Winners)
                    .Append(" shownSummed=").Append(s.Totals.Shown).Append(" overCapPasses=").Append(s.OverCap)
                    .Append(" worstStartFrame=").Append(s.WorstFrames == 0 ? -1 : s.WorstStart).Append(" worstSpanFrames=").Append(s.WorstFrames)
                    .Append(" selectionWorkFrames=").Append(s.SelectionFrames).Append(" hideWorkFrames=").Append(s.HideFrames)
                    .Append(" showWorkFrames=").Append(s.ShowFrames).Append(" omittedTypePassRows=").Append(s.OmittedTypePassRows);
                if (s.OverCap > 0) output.Append(" firstOverFrame=").Append(s.FirstOverFrame).Append(" firstOverType=").Append(s.FirstOverType)
                    .Append(" firstOverWinners=").Append(s.FirstOverWinners).Append(" firstOverShown=").Append(s.FirstOverShown);
                foreach (var pair in s.Types)
                {
                    var peak = pair.Value.Peak;
                    Counts worst = pair.Value.WorstPass == s.WorstPass ? pair.Value.AtWorst : default;
                    output.AppendLine().Append("NearestType segmentFrame=").Append(s.Start).Append(" id=").Append(pair.Key)
                        .Append(" maxEligible=").Append(peak.Eligible).Append(" maxWinners=").Append(peak.Winners)
                        .Append(" maxShown=").Append(peak.Shown).Append(" worstPassEligible=").Append(worst.Eligible)
                        .Append(" worstPassWinners=").Append(worst.Winners).Append(" worstPassShown=").Append(worst.Shown)
                        .Append(" segment=").Append(s.Index);
                }
            }
        }
    }
}

using System.Globalization;
using System.Text;

namespace WhereIsThing
{
    internal sealed class LuggageProfiler
    {
        internal struct Counts
        {
            internal int Visited, Invalid, WrongType, Open, TrapLookups, Created, Reused, Ranked, Filtered;
            internal void Add(Counts other)
            {
                Visited += other.Visited; Invalid += other.Invalid; WrongType += other.WrongType;
                Open += other.Open; TrapLookups += other.TrapLookups; Created += other.Created;
                Reused += other.Reused; Ranked += other.Ranked; Filtered += other.Filtered;
            }
            internal void Append(StringBuilder output)
            {
                output.Append(" visited=").Append(Visited).Append(" typeSkipped=").Append(WrongType)
                    .Append(" openSkipped=").Append(Open).Append(" invalid=").Append(Invalid)
                    .Append(" trapLookups=").Append(TrapLookups).Append(" created=").Append(Created)
                    .Append(" reused=").Append(Reused).Append(" ranked=").Append(Ranked).Append(" filtered=").Append(Filtered);
            }
        }
        private struct Batch { internal int Frame; internal Counts Counts; internal DiagnosticSample Cost; }
        private readonly Batch[] rows = new Batch[8];
        private readonly SlowBatchSlots slots = new SlowBatchSlots(8);
        private Counts totals;
        internal Counts Current;
        private DiagnosticSample start;
        private StageMemory memory;
        private int batches;

        internal void Begin() { Current = default; start = DiagnosticSample.Read(); }
        internal void Matched(LabelOutcome outcome)
        {
            switch (outcome)
            {
                case LabelOutcome.Created: Current.Created++; break;
                case LabelOutcome.Reused: Current.Reused++; break;
                case LabelOutcome.Candidate: Current.Ranked++; break;
                default: Current.Filtered++; break;
            }
        }
        internal void End(int frame)
        {
            var cost = DiagnosticSample.Read().Since(start);
            memory.Observe(frame, cost);
            totals.Add(Current);
            batches++;
            int slot = slots.Reserve(cost.Ticks);
            if (slot >= 0) rows[slot] = new Batch { Frame = frame, Counts = Current, Cost = cost };
        }
        internal void Reset() { totals = default; batches = 0; memory = default; slots.Reset(); }
        internal void AppendReport(StringBuilder output)
        {
            if (batches == 0) return;
            output.AppendLine().Append("LuggageWindow batches=").Append(batches)
                .Append(" thresholdMs=5 saved=").Append(slots.Count).Append(" omitted=").Append(slots.Omitted);
            totals.Append(output);
            memory.Append(output, "LuggageRegistry");
            for (int i = 0; i < slots.Count; i++)
            {
                var row = rows[i];
                output.AppendLine().Append("LuggageSlowBatch frame=").Append(row.Frame)
                    .Append(" elapsedMs=").Append(DiagnosticSample.Ms(row.Cost.Ticks).ToString("F4", CultureInfo.InvariantCulture));
                row.Counts.Append(output);
                row.Cost.Append(output);
            }
        }
    }
}

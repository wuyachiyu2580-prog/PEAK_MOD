using System;
using System.Diagnostics;
using System.Globalization;
using System.Text;

namespace WhereIsThing
{
    internal enum PhotonStep { Setup, Iterator, Index, Item, Backpack, Placed, Reconcile, Finish }
    internal enum PhotonDetail { IndexLookup, IndexIdentity, IndexFungi, IndexPlaced, ItemFilter, ItemIdentity, ItemLabel, BackpackData, BackpackSlots }

    // One reusable accumulator on the Unity thread. Every completed batch contributes to totals. Detailed rows are bounded.
    internal sealed class PhotonBatchProfiler
    {
        private const int Capacity = 32;
        internal const double ThresholdMs = SlowBatchSlots.ThresholdMs;
        private const int Steps = (int)PhotonStep.Finish + 1;
        private static readonly string[] StepNames = Enum.GetNames(typeof(PhotonStep));
        private static readonly string[] DetailNames = Enum.GetNames(typeof(PhotonDetail));
        private static double Milliseconds(long ticks) => ticks * 1000d / Stopwatch.Frequency;

        private struct Batch
        {
            internal int Frame, Processed, ViewId;
            internal long Total, LongestView, LongestStep;
            internal string Kind, Filter;
            internal Type ItemType;
            internal int ItemId;
            internal DiagnosticSample Memory;
            internal PhotonStep Step;
        }

        private readonly Batch[] saved = new Batch[Capacity];
        private readonly long[,] savedTotals = new long[Capacity, Steps];
        private readonly long[] totals = new long[Steps];
        private readonly long[] windowTotals = new long[Steps];
        private long batches, views, windowTicks;
        private readonly long[] viewDetails = new long[DetailNames.Length];
        private readonly long[] longestViewDetails = new long[DetailNames.Length];
        private readonly long[,] savedDetails = new long[Capacity, DetailNames.Length];
        private Batch current;
        private DiagnosticSample memoryStart;
        private StageMemory memory;
        private string itemFilter;
        private int itemId;
        private Type itemType;
        internal void SetItem(Type type, int id, string filter)
        {
            itemType = type; itemId = id; itemFilter = filter;
        }
        private readonly SlowBatchSlots slots = new SlowBatchSlots(Capacity);
        private long start, last, viewStart, longestStep, detailStart;
        private PhotonStep viewStep;
        private bool inView;

        internal void ResetWindow()
        {
            slots.Reset();
            memory = default;
            batches = views = windowTicks = 0;
            Array.Clear(windowTotals, 0, Steps);
        }

        internal void Begin(int frame, long now)
        {
            memoryStart = DiagnosticSample.Read();
            current = new Batch { Frame = frame, ItemId = -1 };
            start = last = now;
            inView = false;
            Array.Clear(totals, 0, Steps);
        }

        internal void Mark(PhotonStep step) => Mark(step, Stopwatch.GetTimestamp());

        internal void Mark(PhotonStep step, long now)
        {
            long ticks = now - last;
            totals[(int)step] += ticks;
            if (inView && ticks > longestStep) { longestStep = ticks; viewStep = step; }
            last = detailStart = now;
        }

        // Detail laps are nested within the original steps; their clocks never advance the parent.
        internal void MarkDetail(PhotonDetail detail) => MarkDetail(detail, Stopwatch.GetTimestamp());
        internal void MarkDetail(PhotonDetail detail, long now)
        {
            viewDetails[(int)detail] += now - detailStart;
            detailStart = now;
        }

        internal void BeginView()
        {
            itemId = -1; itemType = null; itemFilter = "NoItem";
            viewStart = detailStart = last;
            Array.Clear(viewDetails, 0, viewDetails.Length);
            longestStep = 0;
            viewStep = PhotonStep.Index;
            current.Processed++;
            inView = true;
        }

        internal bool EndView(long now, PhotonStep finalStep = PhotonStep.Reconcile)
        {
            Mark(finalStep, now);
            inView = false;
            long ticks = now - viewStart;
            if (ticks <= current.LongestView) return false;
            current.LongestView = ticks;
            current.LongestStep = longestStep;
            current.Step = viewStep;
            current.ItemId = itemId; current.ItemType = itemType; current.Filter = itemFilter;
            Array.Copy(viewDetails, longestViewDetails, viewDetails.Length);
            return true;
        }

        internal void SetLongestView(int viewId, string kind)
        {
            current.ViewId = viewId;
            current.Kind = kind;
        }

        internal void End(long now)
        {
            Mark(PhotonStep.Finish, now);
            current.Total = now - start;
            current.Memory = DiagnosticSample.Read().Since(memoryStart);
            memory.Observe(current.Frame, current.Memory);
            batches++;
            views += current.Processed;
            windowTicks += current.Total;
            for (int i = 0; i < Steps; i++) windowTotals[i] += totals[i];
            int slot = slots.Reserve(current.Total);
            if (slot < 0) return;
            saved[slot] = current;
            for (int i = 0; i < Steps; i++) savedTotals[slot, i] = totals[i];
            for (int i = 0; i < DetailNames.Length; i++) savedDetails[slot, i] = current.LongestView == 0 ? 0 : longestViewDetails[i];
        }

        internal void AppendReport(StringBuilder output)
        {
            output.AppendLine().AppendFormat(CultureInfo.InvariantCulture,
                "PhotonWindow batches={0} processed={1} totalMs={2:F4}", batches, views, Milliseconds(windowTicks));
            for (int i = 0; i < Steps; i++)
                output.AppendFormat(CultureInfo.InvariantCulture, " {0}Ms={1:F4}", StepNames[i], Milliseconds(windowTotals[i]));
            for (int i = 0; i < slots.Count; i++)
            {
                Batch row = saved[i];
                output.AppendLine().AppendFormat(CultureInfo.InvariantCulture,
                    "PhotonSlowBatch frame={0} processed={1} totalMs={2:F4} longestViewId={3} kind={4} viewMs={5:F4} viewStep={6} stepMs={7:F4}",
                    row.Frame, row.Processed, Milliseconds(row.Total), row.ViewId, row.Kind ?? "None",
                    Milliseconds(row.LongestView), row.Kind == null ? "None" : StepNames[(int)row.Step], Milliseconds(row.LongestStep));
                for (int j = 0; j < Steps; j++) output.AppendFormat(CultureInfo.InvariantCulture,
                    " {0}Ms={1:F4}", StepNames[j], Milliseconds(savedTotals[i, j]));
                for (int j = 0; j < DetailNames.Length; j++) output.AppendFormat(CultureInfo.InvariantCulture,
                    " view{0}Ms={1:F4}", DetailNames[j], Milliseconds(savedDetails[i, j]));
                output.Append(" itemType=").Append(row.ItemType?.Name ?? "None").Append(" itemId=").Append(row.ItemId)
                    .Append(" itemFilter=").Append(row.Filter ?? "NoView");
                row.Memory.Append(output);
            }
            memory.Append(output, "PhotonBatch");
            output.AppendLine().Append("photonSlowBatchThresholdMs=").Append(ThresholdMs.ToString(CultureInfo.InvariantCulture))
                .Append(" savedPhotonSlowBatches=").Append(slots.Count).Append(" omittedPhotonSlowBatches=").Append(slots.Omitted);
        }
    }
}

using System.Diagnostics;
using System.Globalization;
using System.Text;

namespace WhereIsThing
{
    // Retain the component costs from the same frame as the longest projection loop.
    internal sealed class ProjectionProfiler
    {
        private struct Frame
        {
            internal int Number, Labels, Names, Arrows, Hidden, TextWrites;
            internal DiagnosticSample Memory;
            internal long Setup, Validate, Position, Display, Remove, Total;
        }

        private readonly SlowBatchSlots slots = new SlowBatchSlots(8);
        private readonly Frame[] slow = new Frame[8];
        private StageMemory memory;
        private DiagnosticSample memoryStart;
        private Frame current, peak;
        internal void TextWritten(int count) => current.TextWrites += count;
        private Frame totals;
        private long frames, visible, arrows, hidden, screenTicks, arrowTicks, hiddenTicks;
        private int firstVisibleFrame = -1;
        internal enum DisplayMode { Hidden, Name, Arrow }
        private DisplayMode mode;
        private bool visibleThisFrame;
        private bool hasPeak;
        private long start, last;

        internal void ResetWindow()
        {
            hasPeak = false;
            slots.Reset();
            memory = default;
            totals = default;
            frames = visible = arrows = hidden = screenTicks = arrowTicks = hiddenTicks = 0;
            firstVisibleFrame = -1;
        }
        internal void Begin(int number, int labels)
        {
            current = new Frame { Number = number, Labels = labels };
            memoryStart = DiagnosticSample.Read();
            visibleThisFrame = false;
            start = last = Stopwatch.GetTimestamp();
        }
        private long Lap()
        {
            long now = Stopwatch.GetTimestamp();
            long ticks = now - last;
            last = now;
            return ticks;
        }
        internal void SetupDone() => current.Setup += Lap();
        internal void ValidationDone() => current.Validate += Lap();
        internal void PositionDone(DisplayMode result = DisplayMode.Hidden)
        {
            current.Position += Lap();
            mode = result;
        }
        internal void DisplayDone()
        {
            long ticks = Lap();
            current.Display += ticks;
            switch (mode)
            {
                case DisplayMode.Name: visible++; current.Names++; screenTicks += ticks; visibleThisFrame = true; break;
                case DisplayMode.Arrow: arrows++; current.Arrows++; arrowTicks += ticks; visibleThisFrame = true; break;
                default: hidden++; current.Hidden++; hiddenTicks += ticks; break;
            }
        }
        internal void RemovalDone() => current.Remove += Lap();
        internal void End()
        {
            current.Total = Stopwatch.GetTimestamp() - start;
            current.Memory = DiagnosticSample.Read().Since(memoryStart);
            memory.Observe(current.Number, current.Memory);
            int slot = slots.Reserve(current.Total);
            if (slot >= 0) slow[slot] = current;
            frames++;
            totals.Total += current.Total;
            totals.Setup += current.Setup;
            totals.Validate += current.Validate;
            totals.Position += current.Position;
            totals.Display += current.Display;
            totals.Remove += current.Remove;
            if (visibleThisFrame && firstVisibleFrame < 0) firstVisibleFrame = current.Number;
            if (!hasPeak || current.Total >= peak.Total) { peak = current; hasPeak = true; }
        }
        private static double Ms(long ticks) => ticks * 1000d / Stopwatch.Frequency;
        internal void AppendReport(StringBuilder output)
        {
            if (!hasPeak) return;
            output.AppendLine().AppendFormat(CultureInfo.InvariantCulture,
                "ProjectionTotals frames={0} firstVisibleFrame={1} totalMs={2:F4} setupMs={3:F4} validationMs={4:F4} positionMs={5:F4} displayMs={6:F4} removalMs={7:F4}",
                frames, firstVisibleFrame, Ms(totals.Total), Ms(totals.Setup), Ms(totals.Validate), Ms(totals.Position), Ms(totals.Display), Ms(totals.Remove));
            output.AppendLine().AppendFormat(CultureInfo.InvariantCulture,
                "ProjectionDisplay names={0} nameMs={1:F4} arrows={2} arrowMs={3:F4} hidden={4} hiddenMs={5:F4}",
                visible, Ms(screenTicks), arrows, Ms(arrowTicks), hidden, Ms(hiddenTicks));
            memory.Append(output, "Projection");
            output.AppendLine().Append("projectionThresholdMs=5 saved=").Append(slots.Count).Append(" omitted=").Append(slots.Omitted);
            for (int i = 0; i < slots.Count; i++) AppendFrame(output, "ProjectionSlowFrame", slow[i]);
            AppendFrame(output, "ProjectionPeak", peak);
        }
        private static void AppendFrame(StringBuilder output, string name, Frame peak)
        {
            output.AppendLine().Append(name).AppendFormat(CultureInfo.InvariantCulture,
                " frame={0} labels={1} totalMs={2:F4} setupMs={3:F4} validationMs={4:F4} positionMs={5:F4} displayMs={6:F4} removalMs={7:F4}",
                peak.Number, peak.Labels, Ms(peak.Total), Ms(peak.Setup), Ms(peak.Validate), Ms(peak.Position), Ms(peak.Display), Ms(peak.Remove));
            output.Append(" names=").Append(peak.Names).Append(" arrows=").Append(peak.Arrows)
                .Append(" hidden=").Append(peak.Hidden).Append(" tmpTextWrites=").Append(peak.TextWrites);
            peak.Memory.Append(output);
        }
    }
}

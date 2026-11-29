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
            internal int Number, Labels;
            internal long Setup, Validate, Position, Display, Remove, Total;
        }

        private Frame current, peak;
        private bool hasPeak;
        private long start, last;

        internal void ResetWindow() => hasPeak = false;
        internal void Begin(int number, int labels)
        {
            current = new Frame { Number = number, Labels = labels };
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
        internal void PositionDone() => current.Position += Lap();
        internal void DisplayDone() => current.Display += Lap();
        internal void RemovalDone() => current.Remove += Lap();
        internal void End()
        {
            current.Total = Stopwatch.GetTimestamp() - start;
            if (!hasPeak || current.Total >= peak.Total) { peak = current; hasPeak = true; }
        }
        private static double Ms(long ticks) => ticks * 1000d / Stopwatch.Frequency;
        internal void AppendReport(StringBuilder output)
        {
            if (!hasPeak) return;
            output.AppendLine().AppendFormat(CultureInfo.InvariantCulture,
                "ProjectionPeak frame={0} labels={1} totalMs={2:F4} setupMs={3:F4} validationMs={4:F4} positionMs={5:F4} displayMs={6:F4} removalMs={7:F4}",
                peak.Number, peak.Labels, Ms(peak.Total), Ms(peak.Setup), Ms(peak.Validate), Ms(peak.Position), Ms(peak.Display), Ms(peak.Remove));
        }
    }
}

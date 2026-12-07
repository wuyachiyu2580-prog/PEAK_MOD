using System;
using System.Diagnostics;
using System.Globalization;
using UnityEngine;

namespace WhereIsThing
{
    internal sealed class ScanStallLog
    {
        private readonly Action<string> write;
        private bool? lastEnabled;
        private bool lastActive;
        private long projectionStart;
        private int projectionGcStart;

        internal readonly struct Operation : IDisposable
        {
            private readonly Action<string> sink;
            private readonly string name;
            private readonly int frame, gcBefore;
            private readonly long started;
            internal Operation(Action<string> sink, string name)
            {
                this.sink = sink;
                this.name = name;
                frame = Time.frameCount;
                gcBefore = GC.CollectionCount(0);
                started = Stopwatch.GetTimestamp();
            }
            public void Dispose()
            {
                if (sink == null) return;
                double ms = (Stopwatch.GetTimestamp() - started) * 1000d / Stopwatch.Frequency;
                sink(string.Format(CultureInfo.InvariantCulture,
                    "ScanOperation name={0} frame={1} elapsedMs={2:F4} gc0Delta={3}",
                    name, frame, ms, GC.CollectionCount(0) - gcBefore));
            }
        }
        internal Operation MeasureOperation(string name) => new Operation(write, name);

        internal ScanStallLog(Action<string> write) => this.write = write;

        internal void ObserveState(bool logging, bool enabled, bool active)
        {
            if (!logging)
            {
                if (lastEnabled.HasValue)
                    write($"ScanState frame={Time.frameCount} logging=False");
                lastEnabled = null;
                return;
            }
            if (lastEnabled == enabled && lastActive == active) return;
            lastEnabled = enabled;
            lastActive = active;
            write($"ScanState frame={Time.frameCount} logging=True enabled={enabled} active={active}");
        }

        internal void BeginProjection()
        {
            projectionGcStart = GC.CollectionCount(0);
            projectionStart = Stopwatch.GetTimestamp();
        }

        internal void EndProjection(int labels)
        {
            long elapsed = Stopwatch.GetTimestamp() - projectionStart;
            if (elapsed < Stopwatch.Frequency / 20) return;
            int collections = GC.CollectionCount(0) - projectionGcStart;
            double ms = elapsed * 1000d / Stopwatch.Frequency;
            write(string.Format(CultureInfo.InvariantCulture,
                "SlowProjection frame={0} labels={1} elapsedMs={2:F3} gc0Delta={3}",
                Time.frameCount, labels, ms, collections));
        }
    }
}

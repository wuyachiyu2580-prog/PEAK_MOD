using System;
using System.Diagnostics;
using System.Text;

namespace WhereIsThing
{
    // One boundary read per measured batch or input phase, on the Unity thread.
    internal struct DiagnosticSample
    {
        private static readonly Func<long> allocations = FindAllocationCounter();
        private static Func<long> FindAllocationCounter()
        {
            var method = typeof(GC).GetMethod("GetAllocatedBytesForCurrentThread", Type.EmptyTypes);
            if (method == null) return null;
            try
            {
                var read = (Func<long>)Delegate.CreateDelegate(typeof(Func<long>), method);
                long before = read();
                // Some Unity Mono versions expose a stub that always returns zero.
                object probe = new byte[128];
                long after = read();
                GC.KeepAlive(probe);
                return after > before ? read : null;
            }
            catch (NotImplementedException) { return null; }
            catch (NotSupportedException) { return null; }
            catch (MissingMethodException) { return null; }
        }

        internal long Ticks, Bytes;
        internal int Gc0, Gc1, Gc2;
        internal static DiagnosticSample Read() => new DiagnosticSample {
            Bytes = allocations == null ? -1 : allocations(), Gc0 = GC.CollectionCount(0),
            Gc1 = GC.MaxGeneration >= 1 ? GC.CollectionCount(1) : -1,
            Gc2 = GC.MaxGeneration >= 2 ? GC.CollectionCount(2) : -1, Ticks = Stopwatch.GetTimestamp()
        };
        internal DiagnosticSample Since(DiagnosticSample start) => new DiagnosticSample {
            Ticks = Ticks - start.Ticks, Bytes = Bytes < 0 || start.Bytes < 0 ? -1 : Bytes - start.Bytes,
            Gc0 = Gc0 - start.Gc0, Gc1 = Gc1 < 0 ? -1 : Gc1 - start.Gc1, Gc2 = Gc2 < 0 ? -1 : Gc2 - start.Gc2
        };
        internal static double Ms(long ticks) => ticks * 1000d / Stopwatch.Frequency;
        internal void Append(StringBuilder report)
        {
            report.Append(" gc0Delta=").Append(Gc0).Append(" gc1Delta=").Append(Gc1)
                .Append(" gc2Delta=").Append(Gc2).Append(" threadAllocBytes=").Append(Bytes);
        }

        internal static void AppendLegend(StringBuilder report)
        {
            report.AppendLine().Append("MemoryCounters threadAllocationAvailable=").Append(allocations != null)
                .Append(" maxGeneration=").Append(GC.MaxGeneration)
                .Append(" unavailable=-1 collections=processWide allocations=currentThread samples=nested");
        }
    }

    internal struct StageMemory
    {
        private long samples, withGc, bytes, bytesWithGc, measured;
        private long peakBytes;
        private int peakFrame, previousFrame, gcFrame, beforeGcFrame;
        private long previousBytes, gcBytes, beforeGcBytes;
        internal void Observe(int frame, DiagnosticSample delta)
        {
            if (delta.Gc0 > 0)
            {
                withGc++;
                gcFrame = frame; gcBytes = delta.Bytes;
                beforeGcFrame = samples == 0 ? -1 : previousFrame;
                beforeGcBytes = samples == 0 ? -1 : previousBytes;
            }
            previousFrame = frame; previousBytes = delta.Bytes;
            samples++;
            if (delta.Bytes < 0) return;
            measured++;
            bytes += delta.Bytes;
            if (delta.Gc0 > 0) bytesWithGc += delta.Bytes;
            if (measured == 1 || delta.Bytes > peakBytes) { peakBytes = delta.Bytes; peakFrame = frame; }
        }
        internal void Append(StringBuilder output, string stage)
        {
            if (samples == 0) return;
            output.AppendLine().Append("StageMemory stage=").Append(stage).Append(" samples=").Append(samples)
                .Append(" samplesWithGc0=").Append(withGc).Append(" allocationSamples=").Append(measured)
                .Append(" threadAllocBytes=").Append(measured == 0 ? -1 : bytes)
                .Append(" allocBytesInGc0Samples=").Append(measured == 0 ? -1 : bytesWithGc)
                .Append(" peakAllocBytes=").Append(measured == 0 ? -1 : peakBytes)
                .Append(" peakAllocFrame=").Append(measured == 0 ? -1 : peakFrame);
            if (withGc != 0)
                output.Append(" lastGc0Frame=").Append(gcFrame).Append(" lastGc0SampleBytes=").Append(gcBytes)
                    .Append(" previousSampleFrame=").Append(beforeGcFrame).Append(" previousSampleBytes=").Append(beforeGcBytes);
        }
    }

    // Keep the longest qualifying observations; the caller owns the payload at each slot.
    internal sealed class SlowBatchSlots
    {
        internal const double ThresholdMs = 5;
        private readonly long[] ticks;
        internal int Count { get; private set; }
        internal int Omitted { get; private set; }
        internal SlowBatchSlots(int capacity) => ticks = new long[capacity];
        internal void Reset() { Count = Omitted = 0; }
        internal int Reserve(long elapsed)
        {
            if (DiagnosticSample.Ms(elapsed) < ThresholdMs) return -1;
            int slot = Count;
            if (Count == ticks.Length)
            {
                Omitted++;
                slot = 0;
                for (int i = 1; i < Count; i++) if (ticks[i] < ticks[slot]) slot = i;
                if (elapsed <= ticks[slot]) return -1;
            }
            else Count++;
            ticks[slot] = elapsed;
            return slot;
        }
    }
}

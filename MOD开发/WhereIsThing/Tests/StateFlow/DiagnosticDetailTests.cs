using System;
using System.Linq;
using System.Text;
using System.Threading;
using UnityEngine;

namespace WhereIsThing
{
    public sealed partial class WhereIsThingPlugin
    {
        private static void TestDiagnosticDetails(Action<string, bool> check)
        {
            var n = new NearestDiagnostics();
            n.Reset();
            n.Configure(10, 1, true);
            n.Begin(10);
            n.SelectionFrame(10); n.SelectionFrame(10); n.HideFrame(13); n.ShowFrame(13);
            for (int type = 0; type < 49; type++)
            {
                n.Count(type, NearestDiagnostics.Kind.Eligible);
                n.Count(type, NearestDiagnostics.Kind.Winner);
                n.Count(type, NearestDiagnostics.Kind.Shown);
            }
            n.Count(48, NearestDiagnostics.Kind.Shown);
            n.Complete(13);
            var report = new StringBuilder();
            n.AppendReport(report);
            check("type detail overflow still checks the exact cap on that type", report.ToString().Contains("omittedTypePassRows=1 firstOverFrame=13 firstOverType=48 firstOverWinners=1 firstOverShown=2"));
            check("pass span includes intervening idle frames and work phases may overlap", report.ToString().Contains("worstSpanFrames=4 selectionWorkFrames=1 hideWorkFrames=1 showWorkFrames=1"));
            n.Configure(14, 1, false); n.Begin(14);
            n.Count(4, NearestDiagnostics.Kind.Winner); n.Count(8, NearestDiagnostics.Kind.Winner);
            n.Complete(14);
            for (int i = 1; i <= 16; i++) n.Configure(15 + i, 1 + i, false);
            n.Begin(32);
            for (int i = 0; i < 18; i++) n.Count(1, NearestDiagnostics.Kind.Shown);
            n.Complete(32);
            report.Clear(); n.AppendReport(report);
            check("combined cap checks cross-type totals and later omitted segments still contribute", report.ToString().Contains("completed=3 overCapPasses=3 omittedSegments=2") &&
                report.ToString().Contains("firstOverFrame=14 firstOverType=8 firstOverWinners=2 firstOverShown=0"));

            var p = NewHost("luggage-details");
            var bags = p._phaseProfiler.Luggage;
            p._selectedLuggageTypes.Clear();
            bags.Begin();
            p.RefreshLuggageLabel(null, bags);
            var bag = new Luggage { spawnPool = SpawnPool.LuggageBeach };
            p.RefreshLuggageLabel(bag, bags);
            p._selectedLuggageTypes.Add(ThingCatalog.GetLuggageType(bag));
            bag.IsOpen = true; p.RefreshLuggageLabel(bag, bags);
            bag.IsOpen = false; p.RefreshLuggageLabel(bag, bags); p.RefreshLuggageLabel(bag, bags);
            GC.Collect(0); Thread.Sleep(8);
            bags.End(37);
            bags.Begin(); bags.End(38);
            report.Clear(); bags.AppendReport(report);
            var slowBag = report.ToString().Split('\n').Single(line => line.StartsWith("LuggageSlowBatch frame=37 "));
            check("slow luggage counts match the same traversed batch and observed collection", slowBag.Contains("visited=5 typeSkipped=1 openSkipped=1 invalid=1 trapLookups=3 created=1 reused=1") && !slowBag.Contains("gc0Delta=0") && slowBag.Contains("threadAllocBytes="));
            bags.Reset(); report.Clear(); bags.AppendReport(report);
            check("new luggage window drops old samples", report.Length == 0);

            var projection = new ProjectionProfiler();
            var label = new TestLabelText();
            projection.Begin(12, 1);
            projection.PositionDone(ProjectionProfiler.DisplayMode.Name);
            label.Render("a", "", "2m", true, projection);
            label.Render("a", "", "2m", true, projection);
            label.Render("a", "", "3m", true, projection);
            projection.DisplayDone();
            Thread.Sleep(8); projection.End();
            projection.Begin(13, 1); projection.PositionDone(ProjectionProfiler.DisplayMode.Arrow); projection.DisplayDone(); projection.End();
            report.Clear(); projection.AppendReport(report);
            string slowProjection = report.ToString().Split('\n').Single(line => line.StartsWith("ProjectionSlowFrame frame=12 "));
            check("slow projection retains this frame's modes and actual text setter calls", slowProjection.Contains("names=1 arrows=0 hidden=0 tmpTextWrites=4 gc0Delta="));

            var slots = new SlowBatchSlots(2);
            long ms = System.Diagnostics.Stopwatch.Frequency / 1000;
            check("bounded slow retention keeps worst frames and counts both kinds of omission",
                slots.Reserve(2 * ms) == -1 && slots.Reserve(8 * ms) == 0 && slots.Reserve(6 * ms) == 1 &&
                slots.Reserve(7 * ms) == 1 && slots.Reserve(5 * ms) == -1 && slots.Count == 2 && slots.Omitted == 2);
            var memory = new StageMemory();
            memory.Observe(10, new DiagnosticSample { Bytes = -1 });
            memory.Observe(11, new DiagnosticSample { Bytes = -1, Gc0 = 1 });
            report.Clear(); memory.Append(report, "test");
            check("unavailable allocation data remain explicit across a GC boundary", report.ToString().Contains("allocationSamples=0 threadAllocBytes=-1") &&
                report.ToString().Contains("lastGc0Frame=11 lastGc0SampleBytes=-1 previousSampleFrame=10 previousSampleBytes=-1"));
            memory = default;
            memory.Observe(14, new DiagnosticSample { Bytes = 256 });
            memory.Observe(19, new DiagnosticSample { Bytes = 32, Gc0 = 1 });
            report.Clear(); memory.Append(report, "test");
            check("GC sample retains preceding stage allocation and peak allocation frame", report.ToString().Contains("threadAllocBytes=288 allocBytesInGc0Samples=32 peakAllocBytes=256 peakAllocFrame=14") &&
                report.ToString().Contains("previousSampleFrame=14 previousSampleBytes=256"));
        }
    }
}

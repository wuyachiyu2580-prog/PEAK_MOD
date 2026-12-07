using System;
using System.Globalization;
using System.Text;

namespace WhereIsThing
{
    internal sealed class ScanWindow
    {
        internal struct Settings
        {
            internal int Scene, Selection, Nearest, Map, Scopes, Mode;
            internal float Distance, Duration;
            internal bool Enabled, Display, Warnings, Arrows, NearestPerType;
            internal bool Same(Settings other) =>
                Scene == other.Scene && Selection == other.Selection && Nearest == other.Nearest && NearestPerType == other.NearestPerType &&
                Map == other.Map && Scopes == other.Scopes && Mode == other.Mode &&
                Distance.Equals(other.Distance) && Duration.Equals(other.Duration) &&
                Enabled == other.Enabled && Display == other.Display && Warnings == other.Warnings && Arrows == other.Arrows;
        }

        private Settings last;
        private bool hasSettings;
        private readonly string[] snapshots = new string[16];
        private int count, omitted;
        internal string Request;
        internal long LabelsCreated, LabelsRemoved, LabelsReused, RangeRejected, MapRejected, Unavailable;
        internal int SkyMaskSeen;
        internal readonly NearestDiagnostics Nearest = new NearestDiagnostics();
        private int nearestStart = -1, nearestFirstComplete = -1, nearestMaxFrames;
        private bool nearestPartial;
        internal long NearestPumps, NearestEmptyPumps, NearestInterrupted, NearestPartialEnds;
        internal void StartNearest(int frame)
        {
            CancelNearest();
            nearestStart = frame;
            Nearest.Begin(frame);
        }
        internal void ObserveNearestContinuation()
        {
            if (nearestStart < 0) nearestPartial = true;
        }
        internal void FinishNearest(int frame)
        {
            if (nearestPartial) { NearestPartialEnds++; Nearest.PartialEnd(); nearestPartial = false; return; }
            if (nearestStart < 0) return;
            Nearest.Complete(frame);
            if (nearestFirstComplete < 0) nearestFirstComplete = frame;
            nearestMaxFrames = Math.Max(nearestMaxFrames, frame - nearestStart + 1);
            nearestStart = -1;
        }
        internal void CancelNearest()
        {
            if (nearestStart >= 0 || nearestPartial) { NearestInterrupted++; Nearest.Interrupt(); }
            nearestStart = -1;
            nearestPartial = false;
        }
        internal long NearestVisited, NearestPasses, NearestWinners, NearestCreated, NearestDisplaced;

        internal void Reset()
        {
            Nearest.Reset();
            hasSettings = false;
            Array.Clear(snapshots, 0, count);
            count = omitted = 0;
            Request = null;
            LabelsCreated = LabelsRemoved = LabelsReused = RangeRejected = MapRejected = Unavailable = 0;
            SkyMaskSeen = 0;
            nearestStart = nearestFirstComplete = -1;
            nearestMaxFrames = 0;
            nearestPartial = false;
            NearestPumps = NearestEmptyPumps = NearestInterrupted = NearestPartialEnds = 0;
            NearestVisited = NearestPasses = NearestWinners = NearestCreated = NearestDisplaced = 0;
        }

        internal bool NeedsSnapshot(Settings current)
        {
            if (hasSettings && current.Same(last)) return false;
            hasSettings = true;
            last = current;
            if (count < snapshots.Length) return true;
            omitted++;
            return false;
        }

        internal void SaveSnapshot(int frame, string selection)
        {
            snapshots[count++] = string.Format(CultureInfo.InvariantCulture,
                "ScanSettings frame={0} scene={1} selection={2} enabled={3} display={4} nearest={5} maxDistance={6} map={7} scopes={8} mode={9} duration={10} warnings={11} arrows={12} nearestPerType={14} {13}",
                frame, last.Scene, last.Selection, last.Enabled, last.Display, last.Nearest, last.Distance,
                last.Map, last.Scopes, last.Mode, last.Duration, last.Warnings, last.Arrows, selection, last.NearestPerType);
        }

        internal void AppendReport(StringBuilder report)
        {
            if (Request != null) report.AppendLine().Append(Request);
            for (int i = 0; i < count; i++) report.AppendLine().Append(snapshots[i]);
            if (omitted != 0) report.AppendLine().Append("omittedScanSettings=").Append(omitted);
            report.AppendLine().AppendFormat(CultureInfo.InvariantCulture,
                "LabelLifecycle created={0} removed={1} reusedOnAdd={2} rejectedRange={3} rejectedMap={4} unavailableUI={5}",
                LabelsCreated, LabelsRemoved, LabelsReused, RangeRejected, MapRejected, Unavailable);
            report.AppendLine().Append("SkyStates maskSeen=").Append(SkyMaskSeen)
                .Append(" noneSeen=").Append((SkyMaskSeen & 1) != 0).Append(" sunOnlySeen=").Append((SkyMaskSeen & 2) != 0)
                .Append(" moonOnlySeen=").Append((SkyMaskSeen & 4) != 0).Append(" combinedSeen=").Append((SkyMaskSeen & 8) != 0);
            Nearest.AppendReport(report);
            if (NearestPumps != 0)
                report.AppendLine().AppendFormat(CultureInfo.InvariantCulture,
                    "NearestWindow visited={0} finishedSelections={1} winnersSummed={2} created={3} displaced={4} firstShownPassFrame={5} maxPassFrames={6} openAtEnd={7} pumps={8} emptyPumps={9} interrupted={10} partialEnds={11}",
                    NearestVisited, NearestPasses, NearestWinners, NearestCreated, NearestDisplaced,
                    nearestFirstComplete, nearestMaxFrames, nearestStart >= 0 || nearestPartial,
                    NearestPumps, NearestEmptyPumps, NearestInterrupted, NearestPartialEnds);
        }
    }
}

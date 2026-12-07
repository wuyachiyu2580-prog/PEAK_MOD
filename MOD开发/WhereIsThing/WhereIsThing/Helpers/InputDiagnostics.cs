using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace WhereIsThing
{
    // Only constructed for a key event with diagnostics enabled. Adjacent stages share a boundary.
    internal sealed class InputDiagnostics
    {
        private struct Phase { internal string Name; internal DiagnosticSample Cost; }
        private readonly List<Phase> phases = new List<Phase>(8);
        private readonly DiagnosticSample start;
        private DiagnosticSample boundary;
        private string active;
        internal InputDiagnostics(string first)
        {
            active = first;
            start = boundary = DiagnosticSample.Read();
        }
        internal void Step(string name)
        {
            var now = DiagnosticSample.Read();
            phases.Add(new Phase { Name = active, Cost = now.Since(boundary) });
            active = name;
            boundary = now;
        }
        internal string Finish(string name, string action, string result, int frame, bool alreadyActive = false, int labels = 0)
        {
            Step(null);
            var total = boundary.Since(start);
            var output = new StringBuilder(name).Append(" frame=").Append(frame).Append(" result=").Append(result);
            bool scan = name == "ScanRequest";
            if (scan)
                output.Append(" alreadyActive=").Append(alreadyActive).Append(" labelsBeforeRefresh=").Append(labels)
                    .Append(" beginMs=").Append(DiagnosticSample.Ms(phases[0].Cost.Ticks).ToString("F4", CultureInfo.InvariantCulture))
                    .Append(" handlerMs=").Append(DiagnosticSample.Ms(total.Ticks).ToString("F4", CultureInfo.InvariantCulture));
            else output.Append(" action=").Append(action).Append(" elapsedMs=")
                    .Append(DiagnosticSample.Ms(total.Ticks).ToString("F4", CultureInfo.InvariantCulture));
            total.Append(output);
            for (int i = 0; i < phases.Count; i++)
            {
                var phase = phases[i];
                if (!scan || i != 0)
                    output.Append(' ').Append(phase.Name).Append("Ms=").Append(DiagnosticSample.Ms(phase.Cost.Ticks).ToString("F4", CultureInfo.InvariantCulture));
                output.Append(' ').Append(phase.Name).Append("Memory{");
                phase.Cost.Append(output);
                output.Append('}');
            }
            return output.ToString();
        }
    }
}

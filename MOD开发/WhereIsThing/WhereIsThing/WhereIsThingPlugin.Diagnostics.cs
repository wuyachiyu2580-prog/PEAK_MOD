using System;
using System.IO;
using System.Globalization;
using System.Linq;
using BepInEx;
using BepInEx.Configuration;
using UnityEngine;

namespace WhereIsThing
{
    public sealed partial class WhereIsThingPlugin
    {
        private const int RunSettingQueryStage = 26, PickupQueryStage = 27, RegisteredTargetsStage = 28,
            LabelTextStage = 29, StatueParentsStage = 30, StatueFragmentStage = 31, CreateLabelStage = 32,
            NetworkClassifyStage = 33, CondorStage = 34, CondorQueryStage = 35,
            ZombieProximityStage = 36, WarningHudStage = 37, CondorWarningStage = 38,
            WarningSoundPrepareStage = 39, CondorSoundPlayStage = 40, ZombieSoundPlayStage = 41, SpikeQueryStage = 42;
        private ConfigEntry<bool> _debugPhaseTiming;
        private ConfigEntry<bool> _phaseTimingOnScan;
        private bool _scanKeyTimingActive;
        private ConfigEntry<int> _debugPhaseTimingSeconds;
        private Action<string> _phaseTimingOutput;
        private readonly BoundedPhaseProfiler _phaseProfiler=new BoundedPhaseProfiler(
            "Update","NetworkDiscovery","ClassificationRetries","NetworkCleanup","LabelRefresh","LabelProjection",
            "Scene00Statues","Scene01Tumbleweed","Scene02GloomBell","Scene03Spider","Scene04Bees",
            "Scene05Scoutmaster","Scene06Spikes","Scene07Antlion","Scene08Venus","Scene09Tornado",
            "Scene10Napberry","Scene11Arrows","Scene12Saw","Scene13Roller","Scene14Axe","Scene15Jellyfish",
            "Scene16Spores","Scene17RunSettings","Scene18RootItems","Scene19RootFakeItems","RunSettingObjectQuery","PickupSceneQuery",
            "RegisteredTargets","LabelTextRefresh","StatueParents","StatueFragment","CreateLabel","NetworkClassify",
            "Scene20Condor","CondorSceneQuery","ZombieProximityCheck","WarningHudUpdate","CondorWarningEvent",
            "WarningSoundPrepare","CondorSoundPlay","ZombieSoundPlay","SpikeSceneQuery","LabelRecolorBatch","NearestSelection","NearestShow","SkyUpdate","TfaSkyLateUpdate");
        private void TickPhaseTiming()
        {
            if(_debugPhaseTiming==null)return;
            bool requested = _debugPhaseTiming.Value || (_scanKeyTimingActive && _phaseTimingOnScan.Value);
            if (_phaseTimingOutput == null && requested) _phaseTimingOutput = ReportPhaseTiming;
            if (_phaseProfiler.Tick(requested, _debugPhaseTimingSeconds.Value, Time.realtimeSinceStartup,
                _phaseTimingOutput, _displayActive && _enabled.Value) && _debugPhaseTiming.Value)
                _debugPhaseTiming.Value=false;
            if (!_phaseProfiler.Active) _scanKeyTimingActive = false;
            UpdatePhaseContext();
        }
        private void RestartScanTiming(InputDiagnostics keyTiming)
        {
            if (_phaseTimingOutput == null) _phaseTimingOutput = ReportPhaseTiming;
            keyTiming?.Step(_phaseProfiler.Active ? "flushOldWindow" : "checkOldWindow");
            _phaseProfiler.Stop(Time.realtimeSinceStartup, _phaseTimingOutput, "scan-restarted");
            keyTiming?.Step("startWindow");
            _phaseProfiler.StartWindow(_debugPhaseTimingSeconds.Value, Time.realtimeSinceStartup);
            _scanKeyTimingActive = true;
            keyTiming?.Step("contextSnapshot");
            UpdatePhaseContext();
        }
        private void UpdatePhaseContext()
        {
            if(!_phaseProfiler.Active)return;
            _phaseProfiler.Current=new BoundedPhaseProfiler.Context{Objects=_networkObjects.Count,Labels=_labels.Count,
                Selection=_diagnosticSelectionGeneration,Scene=_sceneGeneration,SelectedItems=_selectedIds.Count,
                LocationScopes=(int)_effectiveScopes,MapScope=(int)_mapScope.Value,Frame=Time.frameCount};
            _phaseProfiler.Window.Nearest.Configure(Time.frameCount, _nearestLimit, _perType);
            var settings = new ScanWindow.Settings {
                Scene = _sceneGeneration, Selection = _diagnosticSelectionGeneration, Nearest = _nearestItemCount.Value, NearestPerType = _nearestPerItemType.Value,
                Map = (int)_mapScope.Value, Scopes = (int)_effectiveScopes, Mode = (int)_effectiveScanMode,
                Distance = _maxDistance.Value, Duration = _effectiveDisplayDuration, Enabled = _enabled.Value,
                Display = _displayActive, Warnings = _threatWarnings.Value, Arrows = _showOffscreen.Value
            };
            if (_phaseProfiler.Window.NeedsSnapshot(settings))
            {
                string presets = _selectionWasRestricted ? GetCurrentEffectivePreset()?.Id : string.Join(",", _activeLocalPresetIds);
                _phaseProfiler.Window.SaveSnapshot(Time.frameCount,
                    "presetSource=" + (_selectionWasRestricted ? (_selectionUsedShared ? "shared" : "fallback") : "local") +
                    " presetIds=" + presets + " items=" + string.Join(",", _selectedIds.OrderBy(id => id)) +
                    " luggage=" + string.Join(",", _selectedLuggageTypes.OrderBy(t => t)) +
                    " sceneTargets=" + string.Join(",", _selectedSceneTargetTypes.OrderBy(t => t)));
            }
        }
        private void RecordScanRequest(InputDiagnostics keyTiming, string result, bool alreadyActive)
        {
            string line = keyTiming.Finish("ScanRequest", null, result, Time.frameCount, alreadyActive, _labels.Count);
            if (result == "started" && _phaseTimingOnScan.Value) _phaseProfiler.Window.Request = line;
            WriteScanDiagnostic(line);
        }
        private bool OperationLoggingEnabled()
        {
            return _scanStallLogging.Value || _phaseProfiler.Active || _phaseTimingOnScan.Value || _debugPhaseTiming.Value;
        }

        private ScanStallLog.Operation MeasureOperation(string name)
        {
            return OperationLoggingEnabled()
                ? _scanStalls.MeasureOperation(name) : default;
        }

        private void WriteScanDiagnostic(string line) => _log?.LogInfo(line);
        private void ReportPhaseTiming(string report)
        {
            var start = DiagnosticSample.Read();
            string file = null;
            try
            {
                file = BoundedPhaseProfiler.SaveReport(Path.Combine(Paths.BepInExRootPath, "WhereIsThing", "diagnostics"), report);
            }
            catch (IOException ex)
            {
                _log?.LogWarning("Could not save phase timing report: " + ex.Message);
            }
            catch (UnauthorizedAccessException ex)
            {
                _log?.LogWarning("Could not save phase timing report: " + ex.Message);
            }
            var savedAt = DiagnosticSample.Read();
            _log?.LogInfo(report);
            var loggedAt = DiagnosticSample.Read();
            var fileCost = savedAt.Since(start);
            var logCost = loggedAt.Since(savedAt);
            var line = new System.Text.StringBuilder().AppendFormat(CultureInfo.InvariantCulture,
                "PhaseReportIO frame={0} saved={1} buildMs={2:F4} fileMs={3:F4} logMs={4:F4} file={5}",
                Time.frameCount, file != null, _phaseProfiler.LastBuildMs, DiagnosticSample.Ms(fileCost.Ticks),
                DiagnosticSample.Ms(logCost.Ticks), Path.GetFileName(file) ?? "-");
            line.Append(" buildMemory{"); _phaseProfiler.LastBuildMemory.Append(line);
            line.Append("} fileMemory{"); fileCost.Append(line);
            line.Append("} logMemory{"); logCost.Append(line);
            WriteScanDiagnostic(line.Append('}').ToString());
        }
    }
}

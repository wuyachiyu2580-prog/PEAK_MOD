using System;
using System.IO;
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
            "WarningSoundPrepare","CondorSoundPlay","ZombieSoundPlay","SpikeSceneQuery","LabelRecolorBatch");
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
        private void RestartScanTiming()
        {
            if (_phaseTimingOutput == null) _phaseTimingOutput = ReportPhaseTiming;
            _phaseProfiler.Stop(Time.realtimeSinceStartup, _phaseTimingOutput, "scan-restarted");
            _phaseProfiler.StartWindow(_debugPhaseTimingSeconds.Value, Time.realtimeSinceStartup);
            _scanKeyTimingActive = true;
            UpdatePhaseContext();
        }
        private void UpdatePhaseContext()
        {
            if(!_phaseProfiler.Active)return;
            _phaseProfiler.Current=new BoundedPhaseProfiler.Context{Objects=_networkObjects.Count,Labels=_labels.Count,
                Selection=_diagnosticSelectionGeneration,Scene=_sceneGeneration,SelectedItems=_selectedIds.Count,
                LocationScopes=(int)_effectiveScopes,MapScope=(int)_mapScope.Value,Frame=Time.frameCount};
        }
        private void ReportPhaseTiming(string report)
        {
            try
            {
                BoundedPhaseProfiler.SaveReport(Path.Combine(Paths.BepInExRootPath, "WhereIsThing", "diagnostics"), report);
            }
            catch (IOException ex)
            {
                _log?.LogWarning("Could not save phase timing report: " + ex.Message);
            }
            catch (UnauthorizedAccessException ex)
            {
                _log?.LogWarning("Could not save phase timing report: " + ex.Message);
            }
            _log?.LogInfo(report);
        }
    }
}

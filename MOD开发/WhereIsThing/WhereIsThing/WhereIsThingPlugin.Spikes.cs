using System;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace WhereIsThing
{
    public sealed partial class WhereIsThingPlugin
    {
        private readonly SceneComponentIndex<Peak.SpikeTrap> _spikes = new SceneComponentIndex<Peak.SpikeTrap>();
        private static SceneComponentIndex<Peak.SpikeTrap> _liveSpikes;
        private readonly ConditionalWeakTable<Peak.SpikeTrap, SpikeMarker> _spikeMarkers = new ConditionalWeakTable<Peak.SpikeTrap, SpikeMarker>();
        private Action<Peak.SpikeTrap> _visitSpike;
        private Func<string> _spikeTitle;
        private bool _spikePassActive;

        private sealed class SpikeMarker
        {
            internal readonly string Key;
            internal readonly Func<bool> IsValid;

            internal SpikeMarker(Peak.SpikeTrap trap, WhereIsThingPlugin plugin)
            {
                Key = "scene:SpikeTrap:" + trap.GetInstanceID();
                IsValid = () => trap != null && trap.gameObject.activeInHierarchy &&
                    plugin._selectedSceneTargetTypes.Contains(ThingSceneTargetType.SpikeTrap);
            }
        }

        private static void OnSpikeStarted(Peak.SpikeTrap __instance)
        {
            if (_liveSpikes == null || !_liveSpikes.Seeded || __instance == null) return;
            if ((__instance.hideFlags & HideFlags.DontSave) == HideFlags.DontSave ||
                (__instance.gameObject.hideFlags & HideFlags.DontSave) == HideFlags.DontSave) return;
            _liveSpikes.Observe(__instance);
        }

        private void CancelSpikePass()
        {
            if (!_spikePassActive) return;
            _phaseProfiler.Coverage.For("SpikeTrap")?.Interrupt();
            _spikePassActive = false;
            _spikes.RestartPass();
        }

        private void ResetSpikeIndex()
        {
            CancelSpikePass();
            _spikes.Clear();
        }

        private bool RefreshSpikeTraps()
        {
            if (!_selectedSceneTargetTypes.Contains(ThingSceneTargetType.SpikeTrap))
            {
                CancelSpikePass();
                _phaseProfiler.Coverage.Begin("SpikeTrap", false);
                return true;
            }
            var row = _phaseProfiler.Coverage.For("SpikeTrap");
            if (!_spikePassActive)
            {
                _spikePassActive = true;
                row?.Begin();
                bool fallback = _liveSpikes != _spikes;
                if (fallback) _spikes.Clear();
                if (!_spikes.Seeded)
                {
                    using (_phaseProfiler.Measure(SpikeQueryStage))
                    using (row?.Measure(ScanCoverage.Row.Work.Query) ?? default)
                        _spikes.Seed(FindObjectsByType<Peak.SpikeTrap>(FindObjectsInactive.Include, FindObjectsSortMode.None));
                    if (row != null)
                    {
                        row.Queries++;
                        if (fallback) row.Fallback++; else row.Initial++;
                    }
                    return false;
                }
            }
            if (_visitSpike == null)
            {
                _visitSpike = VisitSpike;
                _spikeTitle = () => ThingCatalog.GetSceneTargetDisplayName(ThingSceneTargetType.SpikeTrap, _nameLanguage.Value);
            }
            using (row?.Measure(ScanCoverage.Row.Work.Visit) ?? default)
                if (!_spikes.VisitBatch(_visitSpike, NetworkObjectsPerFrame, DiscoveryBudgetMilliseconds)) return false;
            row?.End();
            _spikePassActive = false;
            return true;
        }

        private void VisitSpike(Peak.SpikeTrap trap)
        {
            var row = _phaseProfiler.Coverage.For("SpikeTrap");
            if (row != null) row.Candidates++;
            if (!IsWithinLabelRange(trap.transform)) return;
            if (!_spikeMarkers.TryGetValue(trap, out var marker))
            {
                marker = new SpikeMarker(trap, this);
                _spikeMarkers.Add(trap, marker);
            }
            var outcome = AddLabel(marker.Key, trap.transform, _spikeTitle, marker.IsValid, colorId: SceneColorId(ThingSceneTargetType.SpikeTrap));
            row?.Match(outcome);
        }
    }
}

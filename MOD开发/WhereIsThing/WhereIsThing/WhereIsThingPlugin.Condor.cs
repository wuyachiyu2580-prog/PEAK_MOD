using System;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace WhereIsThing
{
    public sealed partial class WhereIsThingPlugin
    {
        private readonly SceneComponentIndex<Condor> _condors = new SceneComponentIndex<Condor>();
        private static SceneComponentIndex<Condor> _liveCondors;
        private readonly ConditionalWeakTable<Condor, CondorMarker> _condorMarkers = new ConditionalWeakTable<Condor, CondorMarker>();
        private Action<Condor> _visitCondor;
        private Func<string> _condorTitle;
        private bool _condorPassActive;

        private sealed class CondorMarker
        {
            internal readonly string Key;
            internal readonly Func<bool> IsValid;

            internal CondorMarker(Condor bird, WhereIsThingPlugin plugin)
            {
                Key = "scene:Condor:" + bird.GetInstanceID();
                IsValid = () => bird != null && bird.isActiveAndEnabled &&
                    plugin._selectedSceneTargetTypes.Contains(ThingSceneTargetType.Condor);
            }
        }

        private static void OnCondorStarted(Condor __instance)
        {
            if (_liveCondors == null || !_liveCondors.Seeded || __instance == null) return;
            if ((__instance.hideFlags & HideFlags.DontSave) == HideFlags.DontSave ||
                (__instance.gameObject.hideFlags & HideFlags.DontSave) == HideFlags.DontSave) return;
            _liveCondors.Observe(__instance);
        }

        private int BeginCondorTracking()
        {
            // Catch birds that started before the hook, including those now inactive. Future Start calls keep the index current.
            var existing = FindObjectsByType<Condor>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            _condors.Seed(null);
            foreach (var bird in existing) _condors.Observe(bird);
            _liveCondors = _condors;
            return existing.Length;
        }

        private void CancelCondorPass()
        {
            if (!_condorPassActive) return;
            _phaseProfiler.Coverage.For("Condor")?.Interrupt();
            _condorPassActive = false;
            _condors.RestartPass();
        }

        private void OnCondorSceneChange()
        {
            CancelCondorPass();
            if (_liveCondors == _condors) _condors.PruneInvalid();
            else _condors.Clear();
        }

        private bool RefreshCondors()
        {
            if (!_selectedSceneTargetTypes.Contains(ThingSceneTargetType.Condor))
            {
                CancelCondorPass();
                _phaseProfiler.Coverage.Begin("Condor", false);
                return true;
            }

            using (_phaseProfiler.Measure(CondorStage))
            {
                var row = _phaseProfiler.Coverage.For("Condor");
                if (!_condorPassActive)
                {
                    _condorPassActive = true;
                    row?.Begin();
                    bool fallback = _liveCondors != _condors;
                    if (!_condors.Seeded || fallback)
                    {
                        if (fallback) _condors.Clear();
                        using (_phaseProfiler.Measure(CondorQueryStage))
                        using (row?.Measure(ScanCoverage.Row.Work.Query) ?? default)
                            _condors.Seed(FindObjectsByType<Condor>(FindObjectsInactive.Include, FindObjectsSortMode.None));
                        if (row != null)
                        {
                            row.Queries++;
                            if (fallback) row.Fallback++; else row.Initial++;
                        }
                        return false;
                    }
                }
                if (_visitCondor == null)
                {
                    _visitCondor = VisitCondor;
                    _condorTitle = () => ThingCatalog.GetSceneTargetDisplayName(ThingSceneTargetType.Condor, _nameLanguage.Value);
                }
                using (row?.Measure(ScanCoverage.Row.Work.Visit) ?? default)
                    if (!_condors.VisitBatch(_visitCondor, NetworkObjectsPerFrame, DiscoveryBudgetMilliseconds)) return false;
                row?.End();
                _condorPassActive = false;
                return true;
            }
        }

        private void VisitCondor(Condor bird)
        {
            var row = _phaseProfiler.Coverage.For("Condor");
            if (row != null) row.Candidates++;
            if (!bird.isActiveAndEnabled) return;
            if (!_condorMarkers.TryGetValue(bird, out var marker))
            {
                marker = new CondorMarker(bird, this);
                _condorMarkers.Add(bird, marker);
            }
            Transform target = bird.rb != null ? bird.rb.transform : bird.transform;
            var outcome = AddLabel(marker.Key, target, _condorTitle, marker.IsValid, colorId: SceneColorId(ThingSceneTargetType.Condor));
            row?.Match(outcome);
        }
    }
}

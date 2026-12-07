using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace WhereIsThing
{
    public sealed partial class WhereIsThingPlugin
    {
        private readonly SceneComponentIndex<FakeItem> _scenePickups = new SceneComponentIndex<FakeItem>();
        private readonly HashSet<Peak.PropSpawner_AmuletStatues> _visitedStatues = new HashSet<Peak.PropSpawner_AmuletStatues>();
        private readonly List<Peak.PropSpawner_AmuletStatues> _statueParents = new List<Peak.PropSpawner_AmuletStatues>();
        private static SceneComponentIndex<FakeItem> _awakePickupIndex;

        private void InstallPickupTracking()
        {
            try
            {
                _harmony.Patch(AccessTools.DeclaredMethod(typeof(FakeItem), "Awake"),
                    prefix: new HarmonyMethod(typeof(WhereIsThingPlugin), nameof(OnFakeItemAwake)));
                _awakePickupIndex = _scenePickups;
            }
            catch (Exception ex)
            {
                _log.LogWarning("Could not track new scene pickups. Using a fresh snapshot each validation cycle. " + ex.Message);
            }
        }

        private static void OnFakeItemAwake(FakeItem __instance) => _awakePickupIndex?.Observe(__instance);

        private void InstallHazardTracking()
        {
            try
            {
                var observer = new HarmonyMethod(typeof(WhereIsThingPlugin), nameof(OnHazardObserved));
                _harmony.Patch(AccessTools.DeclaredMethod(typeof(DisableBasedOnRunSettings), "Awake"), postfix: observer);
                _harmony.Patch(AccessTools.DeclaredMethod(typeof(DisableBasedOnRunSettings), "OnEnable"), postfix: observer);
                _liveHazards = _hazards;
            }
            catch (Exception ex)
            {
                _log.LogWarning("Could not track scene hazards. Using a fresh snapshot each validation cycle. " + ex.Message);
            }
        }

        private static void OnHazardObserved(DisableBasedOnRunSettings __instance)
        {
            if (_liveHazards == null || !_liveHazards.Seeded || __instance == null) return;
            if ((__instance.hideFlags & HideFlags.DontSave) == HideFlags.DontSave ||
                (__instance.gameObject.hideFlags & HideFlags.DontSave) == HideFlags.DontSave) return;
            _liveHazards.Observe(__instance);
        }

        private OrbThatMakesYouSleepy[] FindNapberryPlants() =>
            FindObjectsByType<OrbThatMakesYouSleepy>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        private void InstallNapberryTracking()
        {
            try
            {
                _harmony.Patch(AccessTools.DeclaredMethod(typeof(OrbThatMakesYouSleepy), "Start"),
                    postfix: new HarmonyMethod(typeof(WhereIsThingPlugin), nameof(OnNapberryStarted)));
                _liveNapberryPlants = _napberryPlants;
            }
            catch (Exception ex)
            {
                _log.LogWarning("Could not track newly started Napberry plants. Using a fresh snapshot per selected scan cycle. " + ex.Message);
            }
        }

        private void InstallSpikeTracking()
        {
            try
            {
                _harmony.Patch(AccessTools.DeclaredMethod(typeof(Peak.SpikeTrap), "Start"),
                    postfix: new HarmonyMethod(typeof(WhereIsThingPlugin), nameof(OnSpikeStarted)));
                _liveSpikes = _spikes;
            }
            catch (Exception ex)
            {
                _log.LogWarning("Could not observe new spike traps. Refreshing the snapshot each selected pass. " + ex.Message);
            }
        }

        private void InstallCondorTracking()
        {
            try
            {
                _harmony.Patch(AccessTools.DeclaredMethod(typeof(Condor), "Start"),
                    postfix: new HarmonyMethod(typeof(WhereIsThingPlugin), nameof(OnCondorStarted)));
                var timer = _debugPhaseTiming.Value || _phaseTimingOnScan.Value
                    ? System.Diagnostics.Stopwatch.StartNew() : null;
                int count = BeginCondorTracking();
                if (timer != null)
                    _log.LogInfo($"Condor startup snapshot: candidates={count} elapsedMs={timer.Elapsed.TotalMilliseconds:F3}");
            }
            catch (Exception ex)
            {
                _log.LogWarning("Could not track newly started condors. Using a fresh snapshot per selected scan cycle. " + ex.Message);
            }
        }

        private void OnHazardSceneUnloaded(UnityEngine.SceneManagement.Scene scene)
        {
            ResetHazardIndex();
            OnCondorSceneChange();
            ResetSpikeIndex();
            ResetNapberryIndex();
        }

        private void RestartSceneDiscovery()
        {
            CancelHazardPass();
            CancelPickupPass();
            CancelCondorPass();
            CancelSpikePass();
            CancelNapberryPass();
            _sceneDiscoveryStep = 0;
            _nextSceneDiscovery = Time.unscaledTime + FullValidationInterval;
            _visitedStatues.Clear();
            if (_awakePickupIndex != _scenePickups) _scenePickups.Clear();
        }

        private string _pickupPass;

        private void CancelPickupPass()
        {
            if (_pickupPass != null) _phaseProfiler.Coverage.For(_pickupPass)?.Interrupt();
            _pickupPass = null;
            _scenePickups.RestartPass();
        }

        private void SkipPickupPass(string path)
        {
            CancelPickupPass();
            _phaseProfiler.Coverage.Begin(path, false);
        }

        private bool VisitScenePickups(string path, Action<FakeItem> visit)
        {
            var row = _phaseProfiler.Coverage.For(path);
            if (_pickupPass != path)
            {
                CancelPickupPass();
                _pickupPass = path;
                row?.Begin();
            }
            if (!_scenePickups.Seeded)
            {
                if (row != null) { row.Queries++; if (_awakePickupIndex == _scenePickups) row.Initial++; else row.Fallback++; }
                using (_phaseProfiler.Measure(PickupQueryStage))
                using (row?.Measure(ScanCoverage.Row.Work.Query) ?? default)
                    _scenePickups.Seed(Resources.FindObjectsOfTypeAll<FakeItem>());
                // Keep discovery of the first batch off the native query's frame.
                return false;
            }
            using (row?.Measure(ScanCoverage.Row.Work.Visit) ?? default)
                if (!_scenePickups.VisitBatch(visit, NetworkObjectsPerFrame, DiscoveryBudgetMilliseconds)) return false;
            _pickupPass = null;
            row?.End();
            return true;
        }

        private void VisitStatueParents(FakeItem carrier)
        {
            using (_phaseProfiler.Measure(StatueParentsStage)) carrier.GetComponentsInParent(false, _statueParents);
            foreach (var statue in _statueParents)
                if (statue != null && _visitedStatues.Add(statue)) RefreshAmuletStatueLabel(statue);
            _statueParents.Clear();
        }
    }
}

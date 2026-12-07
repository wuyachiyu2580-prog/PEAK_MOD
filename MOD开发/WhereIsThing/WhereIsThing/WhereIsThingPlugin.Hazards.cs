using System;
using UnityEngine;

namespace WhereIsThing
{
    public sealed partial class WhereIsThingPlugin
    {
        private readonly SceneComponentIndex<DisableBasedOnRunSettings> _hazards = new SceneComponentIndex<DisableBasedOnRunSettings>();
        private static SceneComponentIndex<DisableBasedOnRunSettings> _liveHazards;
        private static readonly ThingSceneTargetType[] HazardTypes = { ThingSceneTargetType.Urch,
            ThingSceneTargetType.ExplodingMushroom, ThingSceneTargetType.Geyser, ThingSceneTargetType.TrapChest, ThingSceneTargetType.SporeCloud };
        private int _hazardMask;
        private bool _hazardPassActive, _hazardSourcesDone;
        private Action<DisableBasedOnRunSettings> _visitHazard;

        private void CancelHazardPass()
        {
            if (_hazardPassActive)
                for (int i = 0; i < HazardTypes.Length; i++)
                    if ((_hazardMask & (1 << i)) != 0) _phaseProfiler.Coverage.For(ScanCoverage.Name(HazardTypes[i]))?.Interrupt();
            _hazardPassActive = false;
            _hazardSourcesDone = false;
            ClearSporePass();
            _hazards.RestartPass();
        }

        private void ResetHazardIndex()
        {
            CancelHazardPass();
            _hazards.Clear();
        }

        private void RefreshRunSettingHazards()
        {
            int mask = 0;
            for (int i = 0; i < HazardTypes.Length; i++)
                if (_selectedSceneTargetTypes.Contains(HazardTypes[i])) mask |= 1 << i;
            if (_hazardPassActive && mask != _hazardMask) CancelHazardPass();
            if (!_hazardPassActive)
            {
                _hazardMask = mask;
                for (int i = 0; i < HazardTypes.Length; i++)
                {
                    var row = _phaseProfiler.Coverage.For(ScanCoverage.Name(HazardTypes[i]));
                    if (row == null) continue;
                    if ((mask & (1 << i)) != 0) row.Begin(); else row.Skipped++;
                }
                if (mask == 0) return;
                _hazardPassActive = true;
                bool fallback = _liveHazards != _hazards;
                if (!_hazards.Seeded || fallback)
                {
                    if (fallback) _hazards.Clear();
                    var row = _phaseProfiler.Coverage.For("RunSettingSources");
                    using (_phaseProfiler.Measure(RunSettingQueryStage))
                    using (row?.Measure(ScanCoverage.Row.Work.Query) ?? default)
                    {
                        var snapshot = FindObjectsByType<DisableBasedOnRunSettings>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                        _hazards.Seed(snapshot);
                        if (row != null)
                        {
                            row.Queries++; row.Candidates += snapshot.Length;
                            if (fallback) row.Fallback++; else row.Initial++;
                        }
                    }
                    return;
                }
            }
            if (!_hazardSourcesDone)
            {
                if (_visitHazard == null) _visitHazard = VisitRunSettingHazard;
                using (_phaseProfiler.Coverage.For("RunSettingSources")?.Measure(ScanCoverage.Row.Work.Visit) ?? default)
                    if (!_hazards.VisitBatch(_visitHazard, NetworkObjectsPerFrame, DiscoveryBudgetMilliseconds)) return;
                _hazardSourcesDone = true;
                if (_sporeRoots.Count > 0) return; // The parent scan has consumed its frame budget.
            }
            if (_sporeRoots.Count > 0 && !VisitSporeBatch()) return;
            ClearSporePass();
            _hazardSourcesDone = false;
            _hazardPassActive = false;
            for (int i = 0; i < HazardTypes.Length; i++)
                if ((mask & (1 << i)) != 0) _phaseProfiler.Coverage.For(ScanCoverage.Name(HazardTypes[i]))?.End();
        }

        private void VisitRunSettingHazard(DisableBasedOnRunSettings target)
        {
            ThingSceneTargetType type;
            switch (target.disableIfSettingDisabled)
            {
                case RunSettings.SETTINGTYPE.Hazard_Urchins: type = ThingSceneTargetType.Urch; break;
                case RunSettings.SETTINGTYPE.Hazard_ExplodingMushrooms: type = ThingSceneTargetType.ExplodingMushroom; break;
                case RunSettings.SETTINGTYPE.Hazard_Geysers: type = ThingSceneTargetType.Geyser; break;
                case RunSettings.SETTINGTYPE.Hazard_TrapChest: type = ThingSceneTargetType.TrapChest; break;
                case RunSettings.SETTINGTYPE.Hazard_SporeClouds:
                    if (_selectedSceneTargetTypes.Contains(ThingSceneTargetType.SporeCloud)) _sporeRoots.Add(target);
                    return;
                default: return;
            }
            if (!_selectedSceneTargetTypes.Contains(type)) return;
            RefreshRunSettingHazardLabel(target, type);
        }

        private void RefreshRunSettingHazardLabel(DisableBasedOnRunSettings target, ThingSceneTargetType type)
        {
            var row = _phaseProfiler.Coverage.For(ScanCoverage.Name(type));
            if (row != null) row.Candidates++;
            Vector3? position = null;
            switch (type)
            {
                case ThingSceneTargetType.Urch:
                    if (!HasObjectNameInHierarchy(target, "Urch")) return;
                    break;
                case ThingSceneTargetType.ExplodingMushroom:
                    if (!HasObjectNameInHierarchy(target, "Forest_SporeFungus", "Jungle_SporeMushroom", "Jungle_SporeMushroomExplo")) return;
                    break;
                case ThingSceneTargetType.Geyser:
                    if (!HasObjectNameInHierarchy(target, "Geyser") || HasObjectNameInHierarchy(target, "Eruption") ||
                        !HasComponentInHierarchy<TriggerEvent>(target) || !HasComponentInHierarchy<TimeEvent>(target) ||
                        !HasComponentInHierarchy<MultipleGroundPoints>(target)) return;
                    position = GetMultipleGroundPointsPosition(target);
                    break;
                case ThingSceneTargetType.TrapChest:
                    if (!HasObjectNameInHierarchy(target, "LuggageTrick") || !HasComponentInHierarchy<Luggage>(target) ||
                        !HasComponentInHierarchy<Peak.TrickLuggage>(target) || !HasComponentInHierarchy<SpineCheck>(target)) return;
                    var luggage = target.GetComponentInParent<Luggage>(true) ?? target.GetComponentInChildren<Luggage>(true);
                    var trapOutcome = RefreshLuggageLabel(luggage);
                    if (trapOutcome.HasValue) row?.Match(trapOutcome.Value);
                    return;
            }
            var outcome = AddSceneLabel(type, target, () => ThingCatalog.GetSceneTargetDisplayName(type, _nameLanguage.Value),
                () => target != null && target.gameObject.activeInHierarchy && _selectedSceneTargetTypes.Contains(type),
                position.HasValue ? (Func<Vector3>)(() => position.Value) : null);
            row?.Match(outcome);
        }
    }
}

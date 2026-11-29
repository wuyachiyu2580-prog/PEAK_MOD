using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace WhereIsThing
{
    public sealed partial class WhereIsThingPlugin
    {
        private const int SporeStage = 22; // Scene16Spores in existing reports.
        private readonly List<DisableBasedOnRunSettings> _sporeRoots = new List<DisableBasedOnRunSettings>();
        private readonly List<WindAffectedStatusEmitter> _sporeEmitters = new List<WindAffectedStatusEmitter>();
        private readonly ConditionalWeakTable<WindAffectedStatusEmitter, SporeMarker> _sporeMarkers = new ConditionalWeakTable<WindAffectedStatusEmitter, SporeMarker>();
        private int _nextSporeRoot, _nextSporeEmitter;
        private Func<string> _sporeTitle;

        private sealed class SporeMarker
        {
            internal readonly string Key;
            internal readonly Func<bool> IsValid;

            internal SporeMarker(WindAffectedStatusEmitter emitter, WhereIsThingPlugin plugin)
            {
                Key = "scene:SporeCloud:" + emitter.GetInstanceID();
                float nextCheck = 0f;
                bool matches = true;
                IsValid = () =>
                {
                    if (emitter == null || !emitter.gameObject.activeInHierarchy ||
                        !plugin._selectedSceneTargetTypes.Contains(ThingSceneTargetType.SporeCloud)) return false;
                    if (Time.unscaledTime >= nextCheck)
                    {
                        matches = HasRunSetting(emitter, RunSettings.SETTINGTYPE.Hazard_SporeClouds);
                        nextCheck = Time.unscaledTime + 0.25f;
                    }
                    return matches;
                };
            }
        }

        private void ClearSporePass()
        {
            _sporeRoots.Clear();
            _sporeEmitters.Clear();
            _nextSporeRoot = _nextSporeEmitter = 0;
        }

        private bool VisitSporeBatch()
        {
            using (_phaseProfiler.Measure(SporeStage))
            {
                long start = Stopwatch.GetTimestamp();
                var row = _phaseProfiler.Coverage.For("SporeCloud");
                for (int work = 0; work < NetworkObjectsPerFrame; work++)
                {
                    if (_nextSporeEmitter < _sporeEmitters.Count)
                    {
                        VisitSporeEmitter(_sporeEmitters[_nextSporeEmitter++], _sporeRoots[_nextSporeRoot - 1], row);
                    }
                    else
                    {
                        if (_nextSporeRoot == _sporeRoots.Count) return true;
                        var root = _sporeRoots[_nextSporeRoot++];
                        _sporeEmitters.Clear();
                        _nextSporeEmitter = 0;
                        if (root != null && root.gameObject.activeInHierarchy && root.disableIfSettingDisabled == RunSettings.SETTINGTYPE.Hazard_SporeClouds)
                        {
                            root.GetComponentsInChildren(false, _sporeEmitters);
                            if (row != null) row.SubtreeQueries++;
                        }
                    }
                    if ((Stopwatch.GetTimestamp() - start) * 1000.0 / Stopwatch.Frequency >= DiscoveryBudgetMilliseconds) break;
                }
                return _nextSporeRoot == _sporeRoots.Count && _nextSporeEmitter == _sporeEmitters.Count;
            }
        }

        private void VisitSporeEmitter(WindAffectedStatusEmitter emitter, DisableBasedOnRunSettings root, ScanCoverage.Row row)
        {
            if (emitter == null || root == null || root.disableIfSettingDisabled != RunSettings.SETTINGTYPE.Hazard_SporeClouds ||
                !emitter.gameObject.activeInHierarchy || (emitter.hideFlags & HideFlags.DontSave) == HideFlags.DontSave ||
                (emitter.gameObject.hideFlags & HideFlags.DontSave) == HideFlags.DontSave) return;
            // Only the nearest gate owns this emitter. Nested gates can represent a different hazard.
            if (emitter.GetComponentInParent<DisableBasedOnRunSettings>() != root) return;
            if (row != null) row.Candidates++;
            if (!IsWithinLabelRange(emitter.transform)) return;
            if (!_sporeMarkers.TryGetValue(emitter, out var marker))
            {
                marker = new SporeMarker(emitter, this);
                _sporeMarkers.Add(emitter, marker);
            }
            if (_sporeTitle == null) _sporeTitle = () => ThingCatalog.GetSceneTargetDisplayName(ThingSceneTargetType.SporeCloud, _nameLanguage.Value);
            var outcome = AddLabel(marker.Key, emitter.transform, _sporeTitle, marker.IsValid, colorId: SceneColorId(ThingSceneTargetType.SporeCloud));
            row?.Match(outcome);
        }
    }
}

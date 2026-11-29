using System;
using System.Linq;
using UnityEngine;

namespace WhereIsThing
{
    public sealed partial class WhereIsThingPlugin
    {
        private static void TestSporeScan(Action<string, bool> check)
        {
            var p = NewHost("spores");
            _liveHazards = p._hazards;
            const ThingSceneTargetType spores = ThingSceneTargetType.SporeCloud;
            const RunSettings.SETTINGTYPE sporeGate = RunSettings.SETTINGTYPE.Hazard_SporeClouds;
            DisableBasedOnRunSettings Gate(RunSettings.SETTINGTYPE setting, Transform parent = null)
            {
                var gate = new DisableBasedOnRunSettings { disableIfSettingDisabled = setting };
                gate.transform.parent = parent;
                return gate;
            }
            WindAffectedStatusEmitter Cloud(Transform parent)
            {
                var cloud = new WindAffectedStatusEmitter();
                cloud.transform.parent = parent;
                return cloud;
            }
            void Scan()
            {
                for (int i = 0; i < 2048; i++)
                {
                    p.RefreshRunSettingHazards();
                    if (!p._hazardPassActive) return;
                }
                throw new Exception("Spore scan did not finish");
            }
            string CoverageRow() => p._phaseProfiler.LastReport.Split((char)10).Single(line => line.Contains("path=SporeCloud "));

            var root = Gate(sporeGate);
            var nested = Gate(sporeGate, root.transform);
            var unrelated = Gate(RunSettings.SETTINGTYPE.Hazard_Urchins, root.transform);
            var moving = Cloud(root.transform);
            var nestedCloud = Cloud(nested.transform);
            nestedCloud.isActiveAndEnabled = false;
            nestedCloud.emitterDisabledByWind = true;
            var dormant = Cloud(root.transform);
            dormant.gameObject.activeInHierarchy = false;
            Cloud(unrelated.transform);
            Cloud(root.transform).hideFlags = HideFlags.DontSave;
            p._worldHazards = new[] { root, nested, unrelated };
            p._phaseProfiler.StartWindow(45, 100);
            Scan();
            check("unselected spores do not start a scene query", p._nativeHazardQueries == 0);
            p._selectedSceneTargetTypes.Add(spores);
            for (int i = 0; i < 9; i++) Scan();
            p._phaseProfiler.Stop(145, null, "test");
            string row = CoverageRow();
            check("nine spore passes share a single scene seed", p._nativeHazardQueries == 1 && row.Contains("complete=9") && row.Contains("queries=0"));
            check("nested spore gates report each eligible emitter once per pass", row.Contains("candidates=18 matched=18 created=2 reused=16") && row.Contains("subtreeQueries=18"));
            var marker = p.Labels["scene:SporeCloud:" + moving.GetInstanceID()];
            moving.transform.position = new Vector3(91, 0, 0);
            check("spore label follows the live emitter as it moves", marker.target == moving.transform && marker.target.position.x == 91 && marker.valid());
            check("wind-suppressed and disabled components on active objects retain their labels", p.Labels.Count == 2 && p.Labels.Values.Any(x => x.target == nestedCloud.transform && x.valid()));
            moving.transform.parent = unrelated.transform;
            Time.unscaledTime += .26f;
            check("moving under a different hazard invalidates a spore label", !marker.valid());
            moving.transform.parent = root.transform;
            dormant.gameObject.activeInHierarchy = true;
            var late = Gate(sporeGate);
            OnHazardObserved(late); OnHazardObserved(late);
            Cloud(late.transform); Cloud(root.transform);
            Scan(); Time.unscaledTime += .26f;
            check("new groups, new children and reactivated clouds appear without reseeding", p._nativeHazardQueries == 1 && p.Labels.Count == 5 && marker.valid());
            moving.gameObject.activeInHierarchy = false;
            check("inactive spore targets stop drawing", !marker.valid());
            moving.gameObject.activeInHierarchy = true;
            for (int i = 0; i < 32; i++) Scan();
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 1024; i++) Scan();
            long bytes = GC.GetAllocatedBytesForCurrentThread() - before;
            check("1024 warm spore passes allocate no managed bytes in game doubles", bytes == 0);

            p.ResetHazardIndex(); p.Labels.Clear(); p._worldHazards = new[] { root };
            for (int i = 0; i < NetworkObjectsPerFrame + 20; i++) Cloud(root.transform);
            for (int i = 0; i < 2048 && !p._hazardSourcesDone; i++) p.RefreshRunSettingHazards();
            p.RefreshRunSettingHazards();
            check("a large spore group yields within the pass", p._hazardPassActive && p.Labels.Count < NetworkObjectsPerFrame + 20);
            p._selectedSceneTargetTypes.Clear(); p.RefreshRunSettingHazards();
            check("deselecting mid-batch drops pending roots and children", !p._hazardPassActive && p._sporeRoots.Count == 0 && p._sporeEmitters.Count == 0 && !marker.valid());
            p.ResetHazardIndex(); p.Labels.Clear(); p._worldHazards = Array.Empty<DisableBasedOnRunSettings>();
            p._selectedSceneTargetTypes.Add(spores);
            p._phaseProfiler.StartWindow(45, 200);
            int queries = p._nativeHazardQueries;
            Scan(); Scan(); p._phaseProfiler.Stop(245, null, "test");
            row = CoverageRow();
            check("empty replacement scene completes without scanning any emitter subtrees", p.Labels.Count == 0 && p._nativeHazardQueries == queries + 1 && row.Contains("zeroHitPasses=2") && row.Contains("subtreeQueries=0"));
            _liveHazards = null; Scan(); p._worldHazards = new[] { late }; Scan();
            check("observer fallback still finds new spore groups", p.Labels.Count == 1 && p._nativeHazardQueries == queries + 3);
        }
    }
}

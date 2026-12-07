using System;
using System.Collections.Generic;
using System.Linq;
using Photon.Pun;
using UnityEngine;

namespace WhereIsThing
{
    public sealed partial class WhereIsThingPlugin
    {
        private static void TestEmptyPresets(Action<string, bool> check)
        {
            var p = NewHost("presets-empty");
            p.LoadPresetState();
            check("first run seeds four default presets and one active", p._localPresets.Count == 4 && p._activeLocalPresetIds.Count == 1);
            p.SelectLocalPreset(p.PrimaryLocalPresetId);
            check("all off stops a running scan immediately", !p._displayActive && p._activeLocalPresetIds.Count == 0 && p._selectedSceneTargetTypes.Count == 0);
            p.LoadPresetState();
            check("all off persists alongside four editable presets", p._activeLocalPresetIds.Count == 0 && p._localPresets.Count == 4 && p.GetCurrentLocalPreset() == null);
            check("scan with all disabled raises a hint", !p.BeginScan(out string reason) && reason == "no-preset" && p._emptyPresetHints == 1);
            PhotonNetwork.IsMasterClient = false;
            p.DeleteLocalPreset(ThingPresetFactory.AchievementPresetId);
            check("restricted client cannot delete local built-ins", p._localPresets.Count == 4);
            p._restrictClientPresets.Value = false;
            var ids = p._localPresets.Select(preset => preset.Id).ToArray();
            foreach (string id in ids) p.DeleteLocalPreset(id);
            p.LoadPresetState();
            check("unrestricted deletion of all four persists as an empty local catalog", p._localPresets.Count == 0 && p._activeLocalPresetIds.Count == 0);
            p.BuildBuiltInPresetCache();
            p._restrictClientPresets.Value = true;
            check("fallback presets remain available with an empty local catalog", p.GetSharedPresetSource().Count() == 4 && p.GetCurrentEffectivePreset() != null);
            p._restrictClientPresets.Value = false;
            check("leaving fallback restores intentional local emptiness", p.GetCurrentEffectivePreset() == null && p._localPresets.Count == 0);
            p._presetSchemaVersion.Value = 6;
            p.LoadPresetState();
            check("version six migration still seeds defaults", p._localPresets.Count == 4 && p._activeLocalPresetIds.Count == 1);
        }

        private static void TestNearestItems(Action<string, bool> check)
        {
            var p = NewHost("nearest");
            p.SetNearestCount(2);
            p._phaseProfiler.StartWindow(45, 100);
            p.PumpNearestItems(Vector3.zero, 1);
            p._phaseProfiler.Stop(101, null, "empty");
            check("active nearest with no candidates is reported separately from skipped",
                p._phaseProfiler.LastReport.Contains("pumps=1 emptyPumps=1") && p._phaseProfiler.LastReport.Contains("visited=0 finishedSelections=0"));
            var targets = new Dictionary<string, Transform>();
            var collected = new HashSet<string>();
            void Add(string key, float x, int type = 1)
            {
                var target = new GameObject().transform;
                target.position = new Vector3(x, 0, 0);
                targets[key] = target;
                p.RegisterNearestItem(key, target, () => key, () => !collected.Contains(key), null, null, type);
            }
            void Refresh(float x, float range)
            {
                Time.unscaledTime += 1;
                int frames = 0;
                do
                {
                    Time.frameCount++;
                    p.PumpNearestItems(new Vector3(x, 0, 0), range);
                    if (++frames > 1000) throw new Exception("nearest pass did not complete");
                } while (p._nearestCursor != null || p._nearestToShow.Count != 0 || p._nearestToHide.Count != 0);
            }
            Add("slot:b", 4); Add("slot:a", 4); Add("berry", 2); Add("far", 20);
            check("item discovery retains candidates without instantiating labels", p._labels.Count == 0 && p._nearestItems.Count == 4);
            p._labels.Add("sky", new ThingLabel());
            Refresh(0, 10);
            check("cap uses stable tie-break and does not count sky", p._labels.Count == 3 && p._labels.ContainsKey("sky") && p._labels.ContainsKey("slot:a") && p._labels.ContainsKey("berry"));
            collected.Add("berry"); Refresh(0, 10);
            check("next item fills a collected slot", !p._labels.ContainsKey("berry") && p._labels.ContainsKey("slot:b"));
            Refresh(20, 5);
            check("camera motion and distance filter update membership", p._labels.Count == 2 && p._labels.ContainsKey("far"));
            Refresh(20, 0);
            check("unlimited distance retains the quantity limit", p._labels.Count == 3 && p._labels.ContainsKey("slot:a"));
            targets["far"].position = new Vector3(70, 0, 0);
            Refresh(20, 0);
            check("moving targets reorder with a stationary camera", !p._labels.ContainsKey("far") && p._labels.ContainsKey("slot:b"));
            p.SetNearestCount(10);
            for (int i = 0; i < 450; i++) Add("item" + i.ToString("D3"), i + 100);
            p._phaseProfiler.StartWindow(45, 110);
            p.PumpNearestItems(Vector3.zero, 0);
            check("large candidate set is scanned in batches", p._nearestCursor != null);
            p._phaseProfiler.Stop(111, null, "restart");
            check("unfinished nearest selection is reported on a window boundary", p._phaseProfiler.LastReport.Contains("openAtEnd=True"));
            p._phaseProfiler.StartWindow(45, 111);
            string removed = p._nearestCursor.Value.Key;
            p.RemoveLabel(removed);
            Add("late", .1f);
            Refresh(0, 0); Refresh(0, 0);
            p._phaseProfiler.Stop(115, null, "done");
            check("continued nearest pass is disclosed and the next full pass spans frames",
                p._phaseProfiler.LastReport.Contains("openAtEnd=False") && p._phaseProfiler.LastReport.Contains("partialEnds=1") &&
                !p._phaseProfiler.LastReport.Contains("maxPassFrames=0 ") && !p._phaseProfiler.LastReport.Contains("maxPassFrames=1 "));
            var expected = targets.Where(pair => pair.Key != removed && !collected.Contains(pair.Key))
                .OrderBy(pair => pair.Value.position.sqrMagnitude).ThenBy(pair => pair.Key, StringComparer.Ordinal).Take(10).Select(pair => pair.Key);
            check("batched top N matches full reference sort after removal and insertion", new HashSet<string>(expected).SetEquals(p._labels.Keys.Where(key => key != "sky")));
            p.SetNearestCount(1);
            int napberry = SceneColorId(ThingSceneTargetType.NapberryHypnoOrb);
            p._colorAliases[91] = napberry;
            p._phaseProfiler.StartWindow(45, 115);
            Add("plant-fruit", 4, napberry);
            Add("ground-fruit", 5, 91);
            Add("held-bandage", 8, 92);
            Add("bag-bandage", 9, 92);
            Add("big-case", 10, LuggageColorId(ThingLuggageType.Big));
            Add("explorer-case", 11, LuggageColorId(ThingLuggageType.Explorer));
            Refresh(0, 0);
            check("per type shares Napberry forms and bandage locations, with separate luggage types",
                new HashSet<string> { "sky", "late", "plant-fruit", "held-bandage", "big-case", "explorer-case" }.SetEquals(p._labels.Keys));
            p._nearestPerItemType.Value = false;
            p.SyncNearestLimit();
            Refresh(0, 0);
            check("combined config applies immediately to existing candidates",
                new HashSet<string> { "sky", "late" }.SetEquals(p._labels.Keys));
            collected.Add("plant-fruit");
            p._nearestPerItemType.Value = true;
            p.SyncNearestLimit();
            p.PumpNearestItems(Vector3.zero, 0);
            p._nearestPerItemType.Value = false;
            p.SyncNearestLimit();
            p._nearestPerItemType.Value = true;
            p.SyncNearestLimit();
            Refresh(0, 0);
            check("last mode wins during an unfinished pass and a collected fruit is replaced",
                p._labels.Count == 6 && p._labels.ContainsKey("ground-fruit") && !p._labels.ContainsKey("plant-fruit"));
            p._phaseProfiler.Stop(120, null, "mixed");
            var report = p._phaseProfiler.LastReport;
            check("switching away and back retains distinct segments and actual canonical fruit counts",
                report.Split('\n').Count(line => line.StartsWith("NearestSegment ")) == 5 &&
                report.Contains("id=" + napberry + " maxEligible=2 maxWinners=1 maxShown=1") &&
                report.Contains("NearestValidation completed=3 overCapPasses=0") && report.Contains("shownSummed=1 overCapPasses=0"));
            p.SetNearestCount(0);
            check("returning to unlimited clears rank state and schedules rediscovery", p._nearestByKey.Count == 0 && p._nearestToShow.Count == 0 && p._nearestCursor == null && p._nextRefresh == 0);
        }
    }
}

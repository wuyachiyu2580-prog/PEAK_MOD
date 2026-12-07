using System;
using System.Linq;
using System.Text;
using UnityEngine;

namespace WhereIsThing
{
    public sealed partial class WhereIsThingPlugin
    {
        private static void TestTimedScanRestart(Action<string, bool> check)
        {
            var p = NewHost("timed-scene-restart");
            var preset = p._localPresets[0];
            preset.SelectedSceneTargetTypes.Add(ThingSceneTargetType.SpikeTrap);
            p._catalog.Add(ThingTargetDefinition.CreateSceneTarget(ThingSceneTargetType.SpikeTrap));
            p.SaveLocalPresets();
            p._displayDuration.Value = 2f;
            p._displayActive = false;
            _liveSpikes = p._spikes;
            p._worldSpikes = Enumerable.Range(0, 234).Select(_ => new Peak.SpikeTrap()).ToArray();

            void Frame(bool press = false)
            {
                if (press) Input.Down.Add(KeyCode.C);
                p.Update();
                Input.Down.Clear();
                Time.unscaledTime += .01f;
            }
            Frame(true);
            for (int i = 0; i < 120 && p._sceneDiscoveryStep < SceneDiscoveryStepCount; i++) Frame();
            check("two-second scan completes the first scene pass", p.Labels.Count == 234 && p._sceneDiscoveryStep == SceneDiscoveryStepCount);
            float firstDeadline = p._nextSceneDiscovery;
            Time.unscaledTime = p._hideAt;
            Frame();
            check("timed scan clears labels before the normal validation deadline", !p._displayActive && p.Labels.Count == 0 && Time.unscaledTime < firstDeadline);
            Frame(true);
            check("a new timed scan starts discovery immediately and schedules its next validation", p._displayActive && p._sceneDiscoveryStep == 1 && p._nextSceneDiscovery > firstDeadline);
            for (int i = 0; i < 30 && !p._spikePassActive; i++) Frame();
            int partial = p.Labels.Count;
            float deadline = p._nextSceneDiscovery;
            Frame(true);
            check("pressing C mid-batch preserves the cursor and moves on to new spikes", partial > 0 && partial < 234 && p.Labels.Count > partial && p._nextSceneDiscovery == deadline);
            for (int i = 0; i < 120 && p._sceneDiscoveryStep < SceneDiscoveryStepCount; i++) Frame();
            check("reactivation restores every spike before expiry without another native lookup", p.Labels.Count == 234 && p._nativeSpikeQueries == 1 && Time.unscaledTime < p._hideAt);

            preset.Name = "Renamed";
            p.SaveLocalPresets();
            p.RefreshEffectivePresetState(false, false);
            check("saving only a preset name preserves the finished pass", p._sceneDiscoveryStep == SceneDiscoveryStepCount && p._nextSceneDiscovery == deadline);
            var extra = new ThingPresetDefinition("overlap", "Overlap");
            extra.SelectedSceneTargetTypes.Add(ThingSceneTargetType.SpikeTrap);
            p._localPresets.Add(extra);
            p.SelectLocalPreset(extra.Id);
            check("enabling a preset with identical targets preserves the validation deadline", p._sceneDiscoveryStep == SceneDiscoveryStepCount && p._nextSceneDiscovery == deadline);
            extra.SelectedSceneTargetTypes.Clear();
            extra.SelectedSceneTargetTypes.Add(ThingSceneTargetType.Spider);
            p.SaveLocalPresets();
            p.RefreshEffectivePresetState(false, false);
            check("changing effective scene targets starts a fresh pass", p._sceneDiscoveryStep == 0 && p._nextSceneDiscovery == Time.unscaledTime + FullValidationInterval && p._selectedSceneTargetTypes.Contains(ThingSceneTargetType.Spider));
            _liveSpikes = null;
        }

        private static void TestNapberryIndex(Action<string, bool> check)
        {
            var p = NewHost("napberry-index");
            p._selectedSceneTargetTypes.Add(ThingSceneTargetType.NapberryHypnoOrb);
            p._effectiveScopes = ThingLocationScope.Ground;
            _liveNapberryPlants = p._napberryPlants;
            NapberryPlants.Clear();
            p._phaseProfiler.StartWindow(45, 100);
            for (int i = 0; i < 10; i++) p.Napberries();
            p._phaseProfiler.Stop(101, null, "empty");
            check("empty Napberry scene is scanned once across ten validations",
                p._phaseProfiler.LastReport.Contains("zeroHitPasses=10") && p._phaseProfiler.LastReport.Contains("initialQueries=1 fallbackQueries=0"));
            var plant = new OrbThatMakesYouSleepy { fakeBerry = new FakeItem { realItemPrefab = new Item() } };
            plant.fakeBerry.realItemPrefab.UIData = new UIData { itemName = "Napberry" };
            plant.gameObject.activeInHierarchy = false;
            OnNapberryStarted(plant); OnNapberryStarted(plant);
            p.Napberries();
            check("inactive late plant stays hidden", p.Labels.Count == 0);
            plant.gameObject.activeInHierarchy = true;
            p.Napberries();
            check("reactivated late plant is discovered once by fruit position", p.Labels.Count == 1 &&
                p.Labels.Values.Single().target == plant.fakeBerry.transform);
            p.ResetNapberryIndex();
            p.Labels.Clear();
            p.Napberries();
            check("changing scenes discards previously observed plants", p.Labels.Count == 0);
            _liveNapberryPlants = null;
            NapberryPlants.Add(plant);
            p._phaseProfiler.StartWindow(45, 104);
            p.Napberries(); p.Napberries();
            p._phaseProfiler.Stop(106, null, "fallback");
            check("missing Napberry hook falls back each pass", p.Labels.Count == 1 &&
                p._phaseProfiler.LastReport.Contains("fallbackQueries=2"));
            NapberryPlants.Clear();
        }

        private static void TestSpikeScan(Action<string, bool> check)
        {
            var p = NewHost("spikes");
            _liveSpikes = p._spikes;
            p._worldSpikes = Enumerable.Range(0, 234).Select(i => new Peak.SpikeTrap()).ToArray();
            void Scan()
            {
                for (int i = 0; i < 1024; i++) if (p.RefreshSpikeTraps()) return;
                throw new Exception("Spike scan did not finish");
            }
            check("unselected spikes skip native lookup", p.RefreshSpikeTraps() && p._nativeSpikeQueries == 0);
            p._selectedSceneTargetTypes.Add(ThingSceneTargetType.SpikeTrap);
            p._phaseProfiler.StartWindow(45, 100);
            check("initial spike query defers label work", !p.RefreshSpikeTraps() && p.Labels.Count == 0);
            bool yielded = false;
            while (!p.RefreshSpikeTraps()) if (p.Labels.Count > 0 && p.Labels.Count < 234) yielded = true;
            Scan();
            p._phaseProfiler.Stop(145, null, "test");
            check("234 spike labels span multiple batches and are all reused", yielded && p.Labels.Count == 234 &&
                p._nativeSpikeQueries == 1 && p._phaseProfiler.LastReport.Contains("created=234 reused=234"));
            check("indexed spike query and traversal record distinct peak frames",
                p._phaseProfiler.LastReport.Contains("timedQueries=1 queryMs=") &&
                p._phaseProfiler.LastReport.Contains("queryPeakFrame=" + Time.frameCount + " queryPeakGc0Delta=") &&
                p._phaseProfiler.LastReport.Contains("visitPeakFrame=" + Time.frameCount + " visitPeakGc0Delta="));
            for (int i = 0; i < 32; i++) Scan();
            long start = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 64; i++) Scan();
            long allocated = GC.GetAllocatedBytesForCurrentThread() - start;
            check("warm spike label reuse allocates no managed bytes in fixture", allocated == 0 && p._nativeSpikeQueries == 1);
            var first = p._worldSpikes[0];
            var marker = p.Labels["scene:SpikeTrap:" + first.GetInstanceID()];
            first.gameObject.activeInHierarchy = false;
            check("deactivation invalidates the spike label", !marker.valid());
            p.Labels.Clear(); Scan();
            check("inactive spike is skipped", p.Labels.Count == 233);
            first.gameObject.activeInHierarchy = true;
            var late = new Peak.SpikeTrap(); OnSpikeStarted(late); OnSpikeStarted(late);
            Scan();
            check("late and reactivated spikes appear without another snapshot", p.Labels.Count == 235 && p._nativeSpikeQueries == 1);
            p._phaseProfiler.StartWindow(45, 200);
            p.RefreshSpikeTraps();
            p._selectedSceneTargetTypes.Clear(); Scan();
            p._phaseProfiler.Stop(245, null, "test");
            check("deselection cancels an open spike pass and invalidates labels", !marker.valid() && p._phaseProfiler.LastReport.Contains("interrupted=1"));
            p.ResetSpikeIndex(); p.Labels.Clear();
            p._worldSpikes = new[] { late };
            p._selectedSceneTargetTypes.Add(ThingSceneTargetType.SpikeTrap); Scan();
            check("new scene discards stale spikes and reseeds only on selection", p._nativeSpikeQueries == 2 && p.Labels.Count == 1);
            _liveSpikes = null;
            p._phaseProfiler.StartWindow(45, 300); Scan();
            p._worldSpikes = new[] { late, new Peak.SpikeTrap() }; Scan();
            p._phaseProfiler.Stop(345, null, "test");
            check("missing spike hook rescans each pass and reports fallback", p.Labels.Count == 2 && p._phaseProfiler.LastReport.Contains("fallbackQueries=2"));

            var projection = new ProjectionProfiler();
            projection.Begin(42, 234); projection.SetupDone(); projection.ValidationDone();
            projection.PositionDone(); projection.DisplayDone(); projection.RemovalDone(); projection.End();
            var text = new StringBuilder(); projection.AppendReport(text);
            check("projection peak reports frame, labels and subdivisions", text.ToString().Contains("ProjectionPeak frame=42 labels=234") &&
                text.ToString().Contains("validationMs=") && text.ToString().Contains("displayMs="));
            check("hidden-only projection has no first visible frame", text.ToString().Contains("firstVisibleFrame=-1"));
            projection.Begin(43, 2);
            projection.PositionDone(ProjectionProfiler.DisplayMode.Arrow); projection.DisplayDone();
            projection.PositionDone(ProjectionProfiler.DisplayMode.Name); projection.DisplayDone(); projection.End();
            text.Clear(); projection.AppendReport(text);
            check("projection totals distinguish visible modes and retain the first visible frame across frames",
                text.ToString().Contains("frames=2 firstVisibleFrame=43") && text.ToString().Contains("names=1 nameMs=") &&
                text.ToString().Contains("arrows=1 arrowMs=") && text.ToString().Contains("hidden=1 hiddenMs="));
            projection.ResetWindow(); text.Clear(); projection.AppendReport(text);
            check("new window clears the projection peak", text.Length == 0);
        }
    }
}

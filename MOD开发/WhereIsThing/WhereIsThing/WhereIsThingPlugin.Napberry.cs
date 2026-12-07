using UnityEngine;

namespace WhereIsThing
{
    public sealed partial class WhereIsThingPlugin
    {
        private readonly SceneComponentIndex<OrbThatMakesYouSleepy> _napberryPlants = new SceneComponentIndex<OrbThatMakesYouSleepy>();
        private static SceneComponentIndex<OrbThatMakesYouSleepy> _liveNapberryPlants;
        private System.Action<OrbThatMakesYouSleepy> _visitNapberry;
        private bool _napberryPassActive;

        private static void OnNapberryStarted(OrbThatMakesYouSleepy __instance)
        {
            if (_liveNapberryPlants == null || !_liveNapberryPlants.Seeded || __instance == null) return;
            if ((__instance.hideFlags & HideFlags.DontSave) == HideFlags.DontSave ||
                (__instance.gameObject.hideFlags & HideFlags.DontSave) == HideFlags.DontSave) return;
            _liveNapberryPlants.Observe(__instance);
        }

        private void CancelNapberryPass()
        {
            if (!_napberryPassActive) return;
            _phaseProfiler.Coverage.For("NapberryPlant")?.Interrupt();
            _napberryPassActive = false;
            _napberryPlants.RestartPass();
        }

        private void ResetNapberryIndex()
        {
            CancelNapberryPass();
            _napberryPlants.Clear();
        }

        private bool RefreshNapberryPlants()
        {
            bool selected = (_effectiveScopes & ThingLocationScope.Ground) != 0 &&
                _selectedSceneTargetTypes.Contains(ThingSceneTargetType.NapberryHypnoOrb);
            if (!selected)
            {
                CancelNapberryPass();
                _phaseProfiler.Coverage.Begin("NapberryPlant", false);
                return true;
            }
            var row = _phaseProfiler.Coverage.For("NapberryPlant");
            if (!_napberryPassActive)
            {
                row?.Begin();
                _napberryPassActive = true;
                bool fallback = _liveNapberryPlants != _napberryPlants;
                if (fallback) _napberryPlants.Clear();
                if (!_napberryPlants.Seeded)
                {
                    using (row?.Measure(ScanCoverage.Row.Work.Query) ?? default)
                        _napberryPlants.Seed(FindNapberryPlants());
                    if (row != null)
                    {
                        row.Queries++;
                        if (fallback) row.Fallback++; else row.Initial++;
                    }
                }
            }
            if (_visitNapberry == null) _visitNapberry = VisitNapberry;
            using (row?.Measure(ScanCoverage.Row.Work.Visit) ?? default)
                if (!_napberryPlants.VisitBatch(_visitNapberry, NetworkObjectsPerFrame, DiscoveryBudgetMilliseconds)) return false;
            row?.End();
            _napberryPassActive = false;
            return true;
        }

        private void VisitNapberry(OrbThatMakesYouSleepy plant)
        {
            var row = _phaseProfiler.Coverage.For("NapberryPlant");
            if (row != null) row.Candidates++;
            FakeItem fruit = plant.fakeBerry;
            if (!IsSelectedNapberryPlant(plant, fruit)) return;
            var outcome = AddLabel("plant:" + fruit.GetInstanceID(), fruit.transform,
                () => ThingCatalog.GetDisplayName(ThingPickupIdentity.Resolve(fruit), _nameLanguage.Value),
                () => IsSelectedNapberryPlant(plant, fruit), colorId: SceneColorId(ThingSceneTargetType.NapberryHypnoOrb), nearestItem: true);
            row?.Match(outcome);
        }

        private bool IsSelectedNapberryPlant(OrbThatMakesYouSleepy plant, FakeItem fruit)
        {
            return plant != null && plant.gameObject.activeInHierarchy && plant.fakeBerry == fruit &&
                ThingNapberry.IsAvailable(fruit) && (_effectiveScopes & ThingLocationScope.Ground) != 0 &&
                _selectedSceneTargetTypes.Contains(ThingSceneTargetType.NapberryHypnoOrb);
        }
    }
}

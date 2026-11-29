using UnityEngine;

namespace WhereIsThing
{
    public sealed partial class WhereIsThingPlugin
    {
        private void RefreshNapberryPlants()
        {
            bool selected = (_effectiveScopes & ThingLocationScope.Ground) != 0 &&
                _selectedSceneTargetTypes.Contains(ThingSceneTargetType.NapberryHypnoOrb);
            var row = _phaseProfiler.Coverage.Begin("NapberryPlant", selected);
            if (!selected) return;

            var plants = FindObjectsByType<OrbThatMakesYouSleepy>(FindObjectsSortMode.None);
            if (row != null) { row.Queries++; row.Candidates += plants.Length; }
            foreach (OrbThatMakesYouSleepy plant in plants)
            {
                FakeItem fruit = plant == null ? null : plant.fakeBerry;
                if (!IsSelectedNapberryPlant(plant, fruit)) continue;
                OrbThatMakesYouSleepy capturedPlant = plant;
                FakeItem capturedFruit = fruit;
                // The fruit is hidden on pickup; the plant root remains in the scene.
                var outcome = AddLabel("plant:" + capturedFruit.GetInstanceID(), capturedFruit.transform,
                    () => ThingCatalog.GetDisplayName(ThingPickupIdentity.Resolve(capturedFruit), _nameLanguage.Value),
                    () => IsSelectedNapberryPlant(capturedPlant, capturedFruit), colorId: SceneColorId(ThingSceneTargetType.NapberryHypnoOrb));
                row?.Match(outcome);
            }
            row?.End();
        }

        private bool IsSelectedNapberryPlant(OrbThatMakesYouSleepy plant, FakeItem fruit)
        {
            return plant != null && plant.gameObject.activeInHierarchy && plant.fakeBerry == fruit &&
                ThingNapberry.IsAvailable(fruit) && (_effectiveScopes & ThingLocationScope.Ground) != 0 &&
                _selectedSceneTargetTypes.Contains(ThingSceneTargetType.NapberryHypnoOrb);
        }
    }
}

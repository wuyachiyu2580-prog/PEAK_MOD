using System;
using System.Collections.Generic;
using UnityEngine;

namespace WhereIsThing
{
    public sealed partial class WhereIsThingPlugin
    {
        private bool IsSelectedGroundItem(Item carrier, Item identity)
        {
            return carrier != null && identity != null && carrier.gameObject.activeInHierarchy &&
                carrier.itemState == ItemState.Ground && (_effectiveScopes & ThingLocationScope.Ground) != 0 &&
                _selectedIds.Contains(identity.itemID);
        }

        private readonly HashSet<ushort> _rootPlantIds = new HashSet<ushort>();

        private void IndexRootPlantIds()
        {
            _rootPlantIds.Clear();
            foreach (var definition in _catalog)
                if (ThingPickupIdentity.IsRootPlant(definition.Prefab)) _rootPlantIds.UnionWith(definition.ItemIds);
        }

        private bool ShouldScanRootPlants() => (_effectiveScopes & ThingLocationScope.Ground) != 0 &&
            _rootPlantIds.Overlaps(_selectedIds);

        private void RefreshRootPlantItems()
        {
            bool selected = ShouldScanRootPlants();
            var row = _phaseProfiler.Coverage.Begin("RootItem", selected);
            if (!selected) return;
            // The registry also includes terrain Items that have no registered PhotonView.
            foreach (Item carrier in Item.ALL_ITEMS)
            {
                if (row != null) row.Candidates++;
                Item identity = ThingPickupIdentity.Resolve(carrier);
                if (!ThingPickupIdentity.IsRootPlant(identity) || !IsSelectedGroundItem(carrier, identity) ||
                    !carrier.gameObject.scene.IsValid()) continue;
                Item captured = carrier;
                var outcome = AddLabel("item:" + captured.GetInstanceID(), captured.transform,
                    () => ThingCatalog.GetDisplayName(identity, _nameLanguage.Value),
                    () => IsSelectedGroundItem(captured, identity), colorId: identity.itemID, nearestItem: true);
                row?.Match(outcome);
            }
            row?.End();
        }

        private bool RefreshRootPlantFakeItems()
        {
            if (!ShouldScanRootPlants())
            {
                SkipPickupPass("RootFakeItem");
                return true;
            }
            return VisitScenePickups("RootFakeItem", RefreshRootPlantLabel);
        }

        private void RefreshRootPlantLabel(FakeItem carrier)
        {
            var row = _phaseProfiler.Coverage.For("RootFakeItem");
            if (row != null) row.Candidates++;
            Item identity = ThingPickupIdentity.Resolve(carrier);
            if (carrier.pickedUp || !ThingPickupIdentity.IsRootPlant(identity) || !_selectedIds.Contains(identity.itemID) ||
                carrier.GetComponentInParent<Item>() != null) return;
            var outcome = AddLabel("plant:" + carrier.GetInstanceID(), carrier.transform,
                () => ThingCatalog.GetDisplayName(identity, _nameLanguage.Value),
                () => carrier != null && carrier.gameObject.activeInHierarchy && !carrier.pickedUp &&
                    (_effectiveScopes & ThingLocationScope.Ground) != 0 && _selectedIds.Contains(identity.itemID), colorId: identity.itemID, nearestItem: true);
            row?.Match(outcome);
        }

        private void NormalizePickupSelection(HashSet<ushort> selection)
        {
            foreach (ThingTargetDefinition definition in _catalog)
            {
                foreach (Item carrier in definition.Prefabs)
                {
                    Item identity = ThingPickupIdentity.Resolve(carrier);
                    if (identity != null && carrier.itemID != identity.itemID && selection.Remove(carrier.itemID))
                        selection.Add(identity.itemID);
                }
            }
        }

        private void MigratePickupSelections()
        {
            if (_pickupIdentityVersion.Value >= 1) return;
            // Only replace the untouched built-in survival selection. Custom selections keep both identities.
            var legacySurvivalIds = new HashSet<ushort>();
            var survival = ThingPresetFactory.CreateSurvivalPreset();
            ThingPresetFactory.ResolveBuiltInItemTargets(survival, _catalog);
            foreach (ThingTargetDefinition definition in _catalog)
                foreach (Item carrier in definition.Prefabs)
                {
                    Item identity = ThingPickupIdentity.Resolve(carrier);
                    if (survival.SelectedItemIds.Contains(identity.itemID) ||
                        (carrier.UIData != null && string.Equals(carrier.UIData.itemName, "Medicinal Root", StringComparison.OrdinalIgnoreCase)))
                        legacySurvivalIds.Add(carrier.itemID);
                }
            foreach (ThingPresetDefinition preset in _localPresets)
            {
                if (preset.Id == ThingPresetFactory.SurvivalPresetId && preset.SelectedItemIds.SetEquals(legacySurvivalIds))
                {
                    preset.SelectedItemIds.Clear();
                    preset.SelectedItemIds.UnionWith(survival.SelectedItemIds);
                }
                else NormalizePickupSelection(preset.SelectedItemIds);
            }
            NormalizePickupSelection(_selectedIds);
            _pickupIdentityVersion.Value = 1;
            _log.LogInfo("[Selection] Migrated pickup identities; hidden mandrakes are separate from medicinal roots.");
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace WhereIsThing
{
    public sealed partial class WhereIsThingPlugin
    {
        private const int RunSettingsStep = 17;

        private void RefreshRegisteredTargets()
        {
            bool scanLuggage = _selectedLuggageTypes.Count > 0 || _selectedSceneTargetTypes.Contains(ThingSceneTargetType.TrapChest);
            var luggageRow = _phaseProfiler.Coverage.Begin("LuggageRegistry", scanLuggage);
            if (scanLuggage)
            {
                using var visitCost = luggageRow?.Measure(ScanCoverage.Row.Work.Visit) ?? default;
                var detail = _phaseProfiler.Active ? _phaseProfiler.Luggage : null;
                detail?.Begin();
                foreach (Luggage luggage in Luggage.ALL_LUGGAGE)
                {
                    if (luggageRow != null) luggageRow.Candidates++;
                    var outcome = RefreshLuggageLabel(luggage, detail);
                    if (outcome.HasValue) luggageRow?.Match(outcome.Value);
                }
                detail?.End(Time.frameCount);
                luggageRow?.End();
            }

            bool scanZombies = _selectedSceneTargetTypes.Contains(ThingSceneTargetType.MushroomZombie);
            var zombieRow = _phaseProfiler.Coverage.Begin("MushroomZombie", scanZombies);
            if (scanZombies)
            {
                using var visitCost = zombieRow?.Measure(ScanCoverage.Row.Work.Visit) ?? default;
                ZombieManager zombieManager = GetExistingZombieManager();
                if (zombieManager != null && zombieManager.zombies != null)
                {
                    foreach (MushroomZombie zombie in zombieManager.zombies)
                    {
                        if (zombieRow != null) zombieRow.Candidates++;
                        if (zombie == null || !zombie.gameObject.activeInHierarchy ||
                            zombie.currentState == MushroomZombie.State.Dead)
                        {
                            continue;
                        }

                        MushroomZombie captured = zombie;
                        Character zombieCharacter = captured.GetComponent<Character>();
                        var outcome = AddSceneLabel(ThingSceneTargetType.MushroomZombie, captured,
                            delegate { return ThingCatalog.GetSceneTargetDisplayName(ThingSceneTargetType.MushroomZombie, _nameLanguage.Value); },
                            delegate
                            {
                                return captured != null && captured.gameObject.activeInHierarchy &&
                                    captured.currentState != MushroomZombie.State.Dead &&
                                    _selectedSceneTargetTypes.Contains(ThingSceneTargetType.MushroomZombie);
                            }, delegate { return zombieCharacter == null ? captured.transform.position : zombieCharacter.Center; });
                        zombieRow?.Match(outcome);
                    }
                    zombieRow?.End();
                }
                else if (zombieRow != null) { zombieRow.Unavailable++; zombieRow.Interrupt(); }
            }

            RefreshMobLabels();

            bool scanGhostBall = _selectedSceneTargetTypes.Contains(ThingSceneTargetType.GhostBall);
            var ballRow = _phaseProfiler.Coverage.Begin("GhostBall", scanGhostBall);
            if (scanGhostBall)
            {
                using var visitCost = ballRow?.Measure(ScanCoverage.Row.Work.Visit) ?? default;
                Peak.GhostBallSpawner spawner = Peak.GhostBallSpawner.Instance;
                Peak.GhostBall ghostBall = spawner == null ? null : spawner.currentGhostBall;
                if (ballRow != null && ghostBall != null) ballRow.Candidates++;
                if (ghostBall != null && ghostBall.gameObject.activeInHierarchy)
                {
                    Peak.GhostBall captured = ghostBall;
                    var outcome = AddSceneLabel(ThingSceneTargetType.GhostBall, captured,
                        delegate { return ThingCatalog.GetSceneTargetDisplayName(ThingSceneTargetType.GhostBall, _nameLanguage.Value); },
                        delegate
                        {
                            return captured != null && captured.gameObject.activeInHierarchy &&
                                _selectedSceneTargetTypes.Contains(ThingSceneTargetType.GhostBall);
                        });
                    ballRow?.Match(outcome);
                }
                if (spawner != null) ballRow?.End();
                else if (ballRow != null) { ballRow.Unavailable++; ballRow.Interrupt(); }
            }
        }

        private void ProcessSceneDiscovery()
        {
            if (_sceneDiscoveryStep >= SceneDiscoveryStepCount)
            {
                if (_hazardPassActive)
                {
                    using (_phaseProfiler.Measure(6 + RunSettingsStep))
                        RefreshRunSettingHazards();
                }
                return;
            }

            if (_sceneDiscoveryStep == CondorStep)
            {
                if (RefreshCondors()) _sceneDiscoveryStep++;
                return;
            }
            if (_sceneDiscoveryStep == 0 && !ShouldScanStatues())
            {
                SkipPickupPass("Statue");
                _sceneDiscoveryStep++;
                return;
            }
            // Step 17 now discovers spore roots with the other hazards. Its spore work still reports under Scene16Spores.
            if (_sceneDiscoveryStep == 16) _sceneDiscoveryStep = RunSettingsStep;
            using(_phaseProfiler.Measure(6+_sceneDiscoveryStep))
            switch (_sceneDiscoveryStep++)
            {
                case 0:
                    if (!VisitScenePickups("Statue", VisitStatueParents)) _sceneDiscoveryStep--;
                    break;
                case 1:
                    RefreshActiveSceneTargets<TumbleWeed>(ThingSceneTargetType.TumbleWeed);
                    break;
                case 2:
                    bool selected = _selectedSceneTargetTypes.Contains(ThingSceneTargetType.GloomBellTower);
                    var bellRow = _phaseProfiler.Coverage.Begin("GloomBellTower", selected);
                    if (selected)
                    {
                        foreach (GhostFire ghostFire in Peak.GloomSafeZone.ALL_GLOOM_SAFE_ZONES.OfType<GhostFire>())
                        {
                            if (bellRow != null) bellRow.Candidates++;
                            if (ghostFire == null || !ghostFire.gameObject.activeInHierarchy)
                            {
                                continue;
                            }
                            GhostFire captured = ghostFire;
                            var outcome = AddSceneLabel(ThingSceneTargetType.GloomBellTower, captured,
                                delegate { return ThingCatalog.GetGloomBellTowerLabelName(captured, _nameLanguage.Value); },
                                delegate
                                {
                                    return captured != null && captured.gameObject.activeInHierarchy &&
                                        _selectedSceneTargetTypes.Contains(ThingSceneTargetType.GloomBellTower);
                                });
                            bellRow?.Match(outcome);
                        }
                        bellRow?.End();
                    }
                    break;
                case 3:
                    RefreshActiveSceneTargets<Spider>(ThingSceneTargetType.Spider);
                    break;
                case 4:
                    RefreshActiveSceneTargets<BeeSwarm>(ThingSceneTargetType.BeeSwarm);
                    break;
                case 5:
                    RefreshActiveSceneTargets<Scoutmaster>(ThingSceneTargetType.Scoutmaster);
                    break;
                case 6:
                    if (!RefreshSpikeTraps()) _sceneDiscoveryStep--;
                    break;
                case 7:
                    RefreshActiveSceneTargets<Antlion>(ThingSceneTargetType.Antlion);
                    break;
                case 8:
                    RefreshActiveSceneTargets<VenusFlyTrap>(ThingSceneTargetType.VenusFlyTrap);
                    break;
                case 9:
                    RefreshActiveSceneTargets<Tornado>(ThingSceneTargetType.Tornado);
                    break;
                case 10:
                    if (!RefreshNapberryPlants()) _sceneDiscoveryStep--;
                    break;
                case 11:
                    RefreshActiveSceneTargets<ArrowShooter>(ThingSceneTargetType.ArrowShooter);
                    break;
                case 12:
                    RefreshActiveSceneTargets<Peak.MovingSawBlade>(ThingSceneTargetType.MovingSawBlade);
                    break;
                case 13:
                    RefreshActiveSceneTargets<Peak.SpikeRoller>(ThingSceneTargetType.SpikeRoller);
                    break;
                case 14:
                    RefreshActiveSceneTargets<SwingingAxe>(ThingSceneTargetType.SwingingAxe);
                    break;
                case 15:
                    RefreshActiveSceneTargets<SlipperyJellyfish>(ThingSceneTargetType.SlipperyJellyfish,
                        delegate(SlipperyJellyfish target)
                        {
                            return HasRunSetting(target, RunSettings.SETTINGTYPE.Hazard_Jellyfish);
                        });
                    break;
                case RunSettingsStep:
                    RefreshRunSettingHazards();
                    break;
                case 18:
                    RefreshRootPlantItems();
                    break;
                case 19:
                    if (!RefreshRootPlantFakeItems()) _sceneDiscoveryStep--;
                    break;
            }
        }

        private void RefreshAmuletStatueLabel(Peak.PropSpawner_AmuletStatues statue)
        {
            var row = _phaseProfiler.Coverage.For("Statue");
            if (row != null) row.Candidates++;
            if (statue.transform.childCount == 0) return;
            Transform prop = statue.transform.GetChild(0);
            if (!prop.gameObject.activeInHierarchy) return;

            FakeItem fragment;
            using (_phaseProfiler.Measure(StatueFragmentStage)) fragment = FindAmuletStatueFakeItem(statue, prop.gameObject);
            if (fragment == null || !fragment.gameObject.activeInHierarchy || fragment.pickedUp) return;
            if (!TryGetAmuletStatueItem(statue, prop.gameObject, fragment, out ushort itemId, out Item definition) ||
                !_selectedIds.Contains(itemId)) return;

            string key = "statue:" + statue.GetInstanceID();
            var outcome = AddLabel(key, fragment.transform, () => GetAmuletStatueLabelName(definition),
                () => statue != null && prop != null && fragment != null && fragment.gameObject.activeInHierarchy &&
                    !fragment.pickedUp && statue.transform.childCount > 0 && statue.transform.GetChild(0) == prop &&
                    fragment.transform.IsChildOf(prop) && _selectedIds.Contains(itemId) &&
                    (_effectiveScopes & ThingLocationScope.Statue) != 0, colorId: itemId, nearestItem: true);
            row?.Match(outcome);
        }

        private static FakeItem FindAmuletStatueFakeItem(Peak.PropSpawner_AmuletStatues statue, GameObject statueObject)
        {
            if (statueObject == null)
            {
                return null;
            }

            int statueAmuletIndex;
            bool hasStatueAmuletIndex = TryGetAmuletIndexFromStatue(statue, statueObject, out statueAmuletIndex);
            FakeItem fallback = null;
            FakeItem[] fakeItems = statueObject.GetComponentsInChildren<FakeItem>(true);
            foreach (FakeItem fakeItem in fakeItems)
            {
                if (fakeItem == null)
                {
                    continue;
                }

                if (fallback == null)
                {
                    fallback = fakeItem;
                }

                int fakeAmuletIndex;
                if (hasStatueAmuletIndex && fakeItem.realItemPrefab != null &&
                    TryGetAmuletIndex(fakeItem.realItemPrefab, out fakeAmuletIndex) &&
                    fakeAmuletIndex == statueAmuletIndex)
                {
                    return fakeItem;
                }
            }

            return fakeItems.Length == 1 ? fallback : null;
        }

        private bool TryGetAmuletStatueItem(Peak.PropSpawner_AmuletStatues statue, GameObject statueObject, FakeItem statueFragment, out ushort itemId, out Item definition)
        {
            itemId = ushort.MaxValue;
            definition = null;

            Item fragmentPrefab = statueFragment != null ? statueFragment.realItemPrefab : null;
            int fragmentIndex;
            if (fragmentPrefab != null && TryGetAmuletIndex(fragmentPrefab, out fragmentIndex))
            {
                definition = fragmentPrefab;
                itemId = definition.itemID;
                return true;
            }

            int amuletIndex;
            if (!TryGetAmuletIndexFromStatue(statue, statueObject, out amuletIndex))
            {
                return false;
            }

            definition = _amuletByIndex[amuletIndex];
            if (definition == null)
            {
                return false;
            }

            itemId = definition.itemID;
            return true;
        }

        private static bool TryGetAmuletIndexFromStatue(Peak.PropSpawner_AmuletStatues statue, GameObject statueObject, out int index)
        {
            index = -1;
            if (TryGetAmuletIndexFromName(statueObject == null ? null : statueObject.name, out index))
            {
                return true;
            }

            if (statue != null && statue.props != null && statue.props.Length == 4 && statue.statueIndex >= 0 && statue.statueIndex < 4)
            {
                index = statue.statueIndex;
                return true;
            }

            return false;
        }

        private static bool TryGetAmuletIndexFromName(string value, out int index)
        {
            index = -1;
            if (string.IsNullOrEmpty(value))
            {
                return false;
            }

            string name = value.ToLowerInvariant();
            if (name.Contains("doublejump") || name.Contains("double_jump") || name.Contains("superjump") || name.Contains("initiative"))
            {
                index = 0;
                return true;
            }
            if (name.Contains("infinitestam") || name.Contains("infinite_stam") || name.Contains("stamina") || name.Contains("ambition"))
            {
                index = 1;
                return true;
            }
            if (name.Contains("healing") || name.Contains("heal") || name.Contains("tenacity"))
            {
                index = 2;
                return true;
            }
            if (name.Contains("clone") || name.Contains("generosity"))
            {
                index = 3;
                return true;
            }

            return false;
        }

        private static bool TryGetAmuletIndex(Item item, out int index)
        {
            index = -1;
            if (item == null || !item.TryGetComponent<Peak.AmuletBase>(out Peak.AmuletBase amulet))
            {
                return false;
            }

            index = amulet.amuletIndex;
            return index >= 0 && index < 4;
        }

        private readonly HashSet<ushort> _catalogItemIds = new HashSet<ushort>();
        private readonly HashSet<ushort> _amuletIds = new HashSet<ushort>();
        private readonly Item[] _amuletByIndex = new Item[4];

        private bool ShouldScanStatues()
        {
            if ((_effectiveScopes & ThingLocationScope.Statue) == 0) return false;
            foreach (ushort id in _selectedIds)
                if (_amuletIds.Contains(id) || !_catalogItemIds.Contains(id)) return true;
            return false;
        }

        private string GetAmuletStatueLabelName(Item definition)
        {
            string suffix = ThingCatalog.GetStatueSuffix(_nameLanguage.Value);
            if (definition == null)
            {
                return suffix;
            }

            return ThingCatalog.GetDisplayName(definition, _nameLanguage.Value) + "\n" + suffix;
        }

        private string GetPlacedItemName(Item definition, string fallbackName)
        {
            return definition == null ? fallbackName : ThingCatalog.GetDisplayName(definition, _nameLanguage.Value);
        }


        private Item FindCatalogItemPrefab(params string[] itemPrefabNames)
        {
            if (itemPrefabNames == null || itemPrefabNames.Length == 0)
            {
                return null;
            }

            foreach (string itemPrefabName in itemPrefabNames)
            {
                if (string.IsNullOrWhiteSpace(itemPrefabName))
                {
                    continue;
                }
                Item definition;
                if (_itemDefinitionsByPrefabName.TryGetValue(NormalizeObjectName(itemPrefabName), out definition))
                {
                    return definition;
                }
            }

            return null;
        }


        private void BuildCatalogIndexes()
        {
            BuildPaletteIndex();
            _itemDefinitionsByPrefabName.Clear();
            _catalogItemIds.Clear();
            _amuletIds.Clear();
            Array.Clear(_amuletByIndex, 0, _amuletByIndex.Length);
            IndexRootPlantIds();
            foreach (ThingTargetDefinition targetDefinition in _catalog)
            {
                if (targetDefinition == null || targetDefinition.IsLuggage || targetDefinition.IsSceneTarget)
                {
                    continue;
                }

                foreach (Item prefab in targetDefinition.Prefabs)
                {
                    if (prefab == null || prefab.gameObject == null)
                    {
                        continue;
                    }

                    _itemDefinitionsByPrefabName[NormalizeObjectName(prefab.gameObject.name)] = prefab;
                    _catalogItemIds.Add(prefab.itemID);
                    if (TryGetAmuletIndex(prefab, out int index))
                    {
                        _amuletIds.Add(prefab.itemID);
                        if (_amuletByIndex[index] == null) _amuletByIndex[index] = prefab;
                    }
                }
            }
            BuildPlacedSourceIndexes();
        }
    }
}

using System;
using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;
using Stopwatch = System.Diagnostics.Stopwatch;

namespace WhereIsThing
{
    public sealed partial class WhereIsThingPlugin
    {
        private static readonly string[] PhotonPaths = { "PhotonGround", "PhotonHeld", "PhotonBackpack", "PhotonPlaced" };
        private int _photonCoverageMask;

        private void BeginPhotonCoverage()
        {
            if (!_phaseProfiler.Active) return;
            bool items = _selectedIds.Count > 0;
            bool placed = (items && _labelPlacedFromItemSelection) ||
                _selectedSceneTargetTypes.Contains(ThingSceneTargetType.CheckpointFlagPlaced) ||
                _selectedSceneTargetTypes.Contains(ThingSceneTargetType.BounceShroomPlaced) ||
                _selectedSceneTargetTypes.Contains(ThingSceneTargetType.RopePlaced) ||
                _selectedSceneTargetTypes.Contains(ThingSceneTargetType.PitonPlaced) ||
                _selectedSceneTargetTypes.Contains(ThingSceneTargetType.MagicBeanVine);
            _photonCoverageMask = (items && (_effectiveScopes & ThingLocationScope.Ground) != 0 ? 1 : 0) |
                (items && (_effectiveScopes & ThingLocationScope.Held) != 0 ? 2 : 0) |
                (items && (_effectiveScopes & ThingLocationScope.Backpack) != 0 ? 4 : 0) | (placed ? 8 : 0);
            for (int i = 0; i < PhotonPaths.Length; i++)
                _phaseProfiler.Coverage.Begin(PhotonPaths[i], (_photonCoverageMask & (1 << i)) != 0);
        }

        private void EndPhotonCoverage(bool interrupted)
        {
            if (_phaseProfiler.Active)
                for (int i = 0; i < PhotonPaths.Length; i++)
                {
                    if ((_photonCoverageMask & (1 << i)) == 0) continue;
                    var row = _phaseProfiler.Coverage.For(PhotonPaths[i]);
                    if (interrupted) row?.Interrupt(); else row?.End();
                }
            _photonCoverageMask = 0;
        }

        private void StartPhotonDiscoveryCycle()
        {
            if (_photonDiscoveryActive)
            {
                return;
            }

            _photonViewIterator = PhotonNetwork.PhotonViewCollection;
            _photonViewIterator.Reset();
            _photonDiscoveryGeneration++;
            _photonDiscoveryActive = true;
            BeginPhotonCoverage();
            _nextNetworkDiscovery = Time.unscaledTime + NetworkDiscoveryInterval;
        }

        private void ProcessPhotonDiscovery()
        {
            using(_phaseProfiler.Measure(1))
            {
                PhotonBatchProfiler timing = _phaseProfiler.Active ? _phaseProfiler.Photon : null;
                if (timing != null) timing.Begin(_phaseProfiler.Current.Frame, Stopwatch.GetTimestamp());
                try { ProcessPhotonBatch(timing); }
                finally { if (timing != null) timing.End(Stopwatch.GetTimestamp()); }
            }
        }

        private void ProcessPhotonBatch(PhotonBatchProfiler timing)
        {
            ProcessClassificationRetries();
            if (!_photonDiscoveryActive)
            {
                if (PhotonNetwork.ViewCount != _lastPhotonViewCount || Time.unscaledTime >= _nextNetworkDiscovery)
                {
                    StartPhotonDiscoveryCycle();
                }
                else
                {
                    timing?.Mark(PhotonStep.Setup);
                    return;
                }
            }

            long startedAt = Stopwatch.GetTimestamp();
            timing?.Mark(PhotonStep.Setup, startedAt);
            int processed = 0;
            while (processed < NetworkObjectsPerFrame)
            {
                if (!_photonViewIterator.MoveNext())
                {
                    timing?.Mark(PhotonStep.Iterator);
                    _photonDiscoveryActive = false;
                    EndPhotonCoverage(false);
                    _lastPhotonViewCount = PhotonNetwork.ViewCount;
                    CleanupNetworkObjectsIfDue();
                    break;
                }

                PhotonView view = _photonViewIterator.Current;
                processed++;
                timing?.Mark(PhotonStep.Iterator);
                timing?.BeginView();
                NetworkObjectRecord record = null;
                int viewId = 0;
                if (view != null && view.gameObject != null)
                {
                    record = IndexAndSyncPhotonView(view, timing, out viewId);
                }

                long now = Stopwatch.GetTimestamp();
                if (timing != null && timing.EndView(now, record == null ? PhotonStep.Index : PhotonStep.Reconcile))
                    timing.SetLongestView(viewId, PhotonRecordKind(record));
                double elapsedMilliseconds = (now - startedAt) * 1000.0 / Stopwatch.Frequency;
                if (elapsedMilliseconds >= DiscoveryBudgetMilliseconds)
                {
                    break;
                }
            }
        }

        private static string PhotonRecordKind(NetworkObjectRecord record)
        {
            if (record == null) return "Skipped";
            if (record.PlacedTargets.Count > 0 && record.Item != null) return "ItemAndPlaced";
            if (record.PlacedTargets.Count > 0) return "Placed";
            if (record.Item is Backpack) return "Backpack";
            return record.Item != null ? "Item" : "Other";
        }

        private NetworkObjectRecord IndexAndSyncPhotonView(PhotonView view, PhotonBatchProfiler timing, out int viewId)
        {
            viewId = view.ViewID;
            if (viewId == 0)
            {
                viewId = -view.GetInstanceID();
            }

            NetworkObjectRecord record;
            if (!_networkObjects.TryGetValue(viewId, out record) || record.View != view)
            {
                if (record != null)
                {
                    RemoveNetworkRecordLabels(record);
                    RemoveClassificationRetry(record);
                }

                timing?.MarkDetail(PhotonDetail.IndexLookup);
                using (_phaseProfiler.Measure(NetworkClassifyStage)) record = BuildNetworkObjectRecord(view, timing);
                _networkObjects[viewId] = record;
                if (record.NeedsLateClassification)
                {
                    _classificationRetries.Add(record);
                }
            }
            record.LastSeenGeneration = _photonDiscoveryGeneration;
            timing?.Mark(PhotonStep.Index);
            SyncNetworkObject(record, timing != null, timing);
            return record;
        }

        private NetworkObjectRecord BuildNetworkObjectRecord(PhotonView view, PhotonBatchProfiler timing = null)
        {
            Item hierarchyItem = view.GetComponentInParent<Item>(true);
            bool playerCreated = IsPlayerCreatedView(view);
            NetworkObjectRecord record = new NetworkObjectRecord
            {
                View = view,
                Item = hierarchyItem != null && GetNearestNetworkView(hierarchyItem) == view ? hierarchyItem : null,
                FirstSeenAt = Time.unscaledTime
            };

            PlacedPrefabSource source;
            Transform sourceRoot;
            bool awaitingThrownOwner = false;
            timing?.MarkDetail(PhotonDetail.IndexIdentity);

            MushroomBounceBadgeTracker bounceShroom = FindComponentInViewHierarchy<MushroomBounceBadgeTracker>(view);
            if (bounceShroom != null && TryGetPlacedSource(view, PlacedSourceKind.BounceShroom, out source, out sourceRoot))
            {
                int ownerActorNumber = MatchThrownOwner(source, bounceShroom.transform.position);
                record.PreferPlacedItemLabel = AddPlacedTarget(record, "bounce-shroom", bounceShroom, view,
                    source.SourceItem, "Bounce Shroom", ThingSceneTargetType.BounceShroomPlaced, null,
                    ownerActorNumber, false) != null;
                awaitingThrownOwner |= !view.IsRoomView && ownerActorNumber <= 0;
            }

            if (TryGetPlacedSource(view, PlacedSourceKind.ShelfShroom, out source, out sourceRoot))
            {
                Component shelfTarget = sourceRoot.GetComponentInChildren<ShelfShroom>(true) ?? (Component)sourceRoot;
                int ownerActorNumber = MatchThrownOwner(source, shelfTarget.transform.position);
                record.PreferPlacedItemLabel = AddPlacedTarget(record, "shelf-shroom", shelfTarget, view,
                    source.SourceItem, "Shelf Shroom", null, null,
                    ownerActorNumber, false) != null ||
                    record.PreferPlacedItemLabel;
                awaitingThrownOwner |= !view.IsRoomView && ownerActorNumber <= 0;
            }

            if (TryGetPlacedSource(view, PlacedSourceKind.CloudFungus, out source, out sourceRoot))
            {
                Component cloudTarget = sourceRoot.GetComponentInChildren<CloudFungus>(true) ?? (Component)sourceRoot;
                int ownerActorNumber = MatchThrownOwner(source, cloudTarget.transform.position);
                record.PreferPlacedItemLabel = AddPlacedTarget(record, "cloud-fungus", cloudTarget, view,
                    source.SourceItem, "Cloud Fungus", null, null,
                    ownerActorNumber, false) != null ||
                    record.PreferPlacedItemLabel;
                awaitingThrownOwner |= !view.IsRoomView && ownerActorNumber <= 0;
            }

            timing?.MarkDetail(PhotonDetail.IndexFungi);
            if (playerCreated)
            {
                CheckpointFlag checkpoint = FindComponentInViewHierarchy<CheckpointFlag>(view);
                if (checkpoint != null && TryGetPlacedSource(view, PlacedSourceKind.CheckpointFlag, out source, out sourceRoot))
                {
                    AddPlacedTarget(record, "checkpoint", checkpoint, view, source.SourceItem,
                        "Checkpoint Flag", ThingSceneTargetType.CheckpointFlagPlaced);
                }

                ScoutCannon scoutCannon = FindComponentInViewHierarchy<ScoutCannon>(view);
                if (scoutCannon != null && TryGetPlacedSource(view, PlacedSourceKind.ScoutCannon, out source, out sourceRoot))
                {
                    AddPlacedTarget(record, "scout-cannon", scoutCannon, view, source.SourceItem, "Scout Cannon", null);
                }

                JungleVine chainVine = FindComponentInViewHierarchy<JungleVine>(view);
                if (chainVine != null && !IsBridgeVine(chainVine) &&
                    TryGetPlacedSource(view, PlacedSourceKind.ChainLauncher, out source, out sourceRoot))
                {
                    AddPlacedTarget(record, "chain-shooter", chainVine, view, source.SourceItem, "Chain Launcher", null,
                        () => chainVine.hangCenter == null ? chainVine.transform.position : chainVine.hangCenter.position);
                }

                Rope rope = FindComponentInViewHierarchy<Rope>(view);
                RopeAnchor ropeAnchor = GetAttachedRopeAnchor(rope);
                PhotonView ropeView = ResolveOwnerView(rope, view);
                PhotonView anchorView = ropeAnchor == null ? null : ResolveOwnerView(ropeAnchor, ropeAnchor.photonView);
                if (rope != null && rope.attachmenState == Rope.ATTACHMENT.anchored && !IsExcludedRope(rope, ropeAnchor) &&
                    ropeView == view && anchorView != null &&
                    TryGetPlacedSource(anchorView, PlacedSourceKind.Rope, out source, out sourceRoot))
                {
                    PlacedTargetRecord ropeRecord = AddPlacedTarget(record, "rope-spool-" + source.SpawnPrefabName,
                        rope, anchorView, source.SourceItem, "Rope", ThingSceneTargetType.RopePlaced);
                    if (ropeRecord != null)
                    {
                        ropeRecord.OwnerView = anchorView;
                        ropeRecord.OwnerActorNumber = GetActorNumber(anchorView);
                        ropeRecord.ShowOwner = ropeRecord.OwnerActorNumber > 0;
                        ropeRecord.Rope = rope;
                        ropeRecord.IsRope = true;
                        ropeRecord.RopeAnchor = ropeAnchor;
                        ropeRecord.PositionProvider = delegate
                        {
                            return ropeRecord.RopeAnchor != null && ropeRecord.RopeAnchor.anchorPoint != null
                                ? ropeRecord.RopeAnchor.anchorPoint.position
                                : rope.transform.position;
                        };
                    }
                }

                ClimbHandle pitonHandle = FindComponentInViewHierarchy<ClimbHandle>(view);
                ShittyPiton piton = FindComponentInViewHierarchy<ShittyPiton>(view);
                Component pitonTarget = (Component)pitonHandle ?? piton;
                PlacedTargetRecord pitonRecord = null;
                if (pitonTarget != null && TryGetPlacedSource(view, PlacedSourceKind.Piton, out source, out sourceRoot))
                {
                    pitonRecord = AddPlacedTarget(record, "piton", pitonTarget, view,
                        source.SourceItem, "Piton", ThingSceneTargetType.PitonPlaced);
                }
                if (pitonRecord != null)
                {
                    pitonRecord.PitonHandle = pitonHandle;
                }
            }

            MagicBeanVine magicBeanVine = FindComponentInViewHierarchy<MagicBeanVine>(view);
            PlacedTargetRecord beanRecord = AddPlacedTarget(record, "magic-bean-vine", magicBeanVine, view,
                FindCatalogItemPrefab("MagicBean"), "Magic Bean Vine", ThingSceneTargetType.MagicBeanVine);
            if (beanRecord != null)
            {
                beanRecord.ShowOwner = false;
            }

            record.NeedsLateClassification = !view.IsRoomView &&
                (record.PlacedTargets.Count == 0 || awaitingThrownOwner);
            timing?.MarkDetail(PhotonDetail.IndexPlaced);

            return record;
        }

        private void ProcessClassificationRetries()
        {
            using(_phaseProfiler.Measure(2))
            {
                float now = Time.unscaledTime;
                long startedAt = Stopwatch.GetTimestamp();
                int processed = 0;
                int inspected = 0;
                int inspectionLimit = Math.Min(_classificationRetries.Count, NetworkObjectsPerFrame);
                while (_classificationRetries.Count > 0 && inspected < inspectionLimit &&
                    processed < ClassificationRetriesPerFrame)
                {
                    if (_classificationRetryCursor >= _classificationRetries.Count)
                    {
                        _classificationRetryCursor = 0;
                    }
                    int index = _classificationRetryCursor;
                    NetworkObjectRecord record = _classificationRetries[index];
                    inspected++;
                    if (record == null || !record.NeedsLateClassification || record.View == null ||
                        record.NextRetryIndex >= ClassificationRetryDelays.Length || now - record.FirstSeenAt > 2.1f)
                    {
                        _classificationRetries.RemoveAt(index);
                        continue;
                    }
                    if (now - record.FirstSeenAt < ClassificationRetryDelays[record.NextRetryIndex])
                    {
                        _classificationRetryCursor++;
                        continue;
                    }

                    processed++;
                    record.NextRetryIndex++;
                    int viewId = record.View.ViewID == 0 ? -record.View.GetInstanceID() : record.View.ViewID;
                    NetworkObjectRecord replacement = BuildNetworkObjectRecord(record.View);
                    if (SameClassification(record, replacement))
                    {
                        // Keep the record captured by existing label delegates.
                        record.NeedsLateClassification = replacement.NeedsLateClassification;
                        replacement = record;
                    }
                    else
                    {
                        RemoveNetworkRecordLabels(record);
                        replacement.FirstSeenAt = record.FirstSeenAt;
                        replacement.NextRetryIndex = record.NextRetryIndex;
                        replacement.LastSeenGeneration = record.LastSeenGeneration;
                        _networkObjects[viewId] = replacement;
                    }
                    SyncNetworkObject(replacement);
                    if (!replacement.NeedsLateClassification || replacement.NextRetryIndex >= ClassificationRetryDelays.Length)
                    {
                        _classificationRetries.RemoveAt(index);
                    }
                    else
                    {
                        _classificationRetries[index] = replacement;
                        _classificationRetryCursor++;
                    }

                    double elapsedMilliseconds = (Stopwatch.GetTimestamp() - startedAt) * 1000.0 / Stopwatch.Frequency;
                    if (elapsedMilliseconds >= ClassificationRetryBudgetMilliseconds)
                    {
                        break;
                    }
                }
            }
        }

        private static bool SameClassification(NetworkObjectRecord left, NetworkObjectRecord right)
        {
            if (left.View != right.View || left.Item != right.Item || left.PreferPlacedItemLabel != right.PreferPlacedItemLabel ||
                left.PlacedTargets.Count != right.PlacedTargets.Count) return false;
            for (int i = 0; i < left.PlacedTargets.Count; i++)
            {
                PlacedTargetRecord a = left.PlacedTargets[i];
                PlacedTargetRecord b = right.PlacedTargets[i];
                if (a.Key != b.Key || a.FallbackName != b.FallbackName || a.Target != b.Target || a.Definition != b.Definition ||
                    a.View != b.View || a.OwnerView != b.OwnerView || a.OwnerActorNumber != b.OwnerActorNumber ||
                    a.LegacySceneTargetType != b.LegacySceneTargetType || a.Rope != b.Rope || a.IsRope != b.IsRope ||
                    a.RopeAnchor != b.RopeAnchor || a.PitonHandle != b.PitonHandle || a.ShowOwner != b.ShowOwner ||
                    (a.PositionProvider == null) != (b.PositionProvider == null)) return false;
            }
            return true;
        }

        private static bool IsBridgeVine(JungleVine vine)
        {
            if (vine == null)
            {
                return false;
            }

            return vine.GetComponentInParent<BreakableBridge>(true) != null ||
                vine.GetComponentInChildren<BreakableBridge>(true) != null;
        }

        private PlacedTargetRecord AddPlacedTarget(NetworkObjectRecord record, string keyPrefix, Component target,
            PhotonView view, Item definition, string fallbackName, ThingSceneTargetType? legacySceneTargetType,
            Func<Vector3> positionProvider = null, int ownerActorNumber = 0,
            bool allowViewOwner = true)
        {
            if (target == null || view == null)
            {
                return null;
            }

            bool magicBean = legacySceneTargetType == ThingSceneTargetType.MagicBeanVine;
            if ((!magicBean && allowViewOwner && !IsPlayerCreatedView(view)) ||
                (magicBean && GetNearestNetworkView(target) != view))
            {
                return null;
            }

            PlacedTargetRecord placed = new PlacedTargetRecord
            {
                Key = "placed:" + keyPrefix + ":" + view.ViewID,
                FallbackName = fallbackName,
                Target = target,
                Definition = definition,
                View = view,
                OwnerView = allowViewOwner ? ResolveOwnerView(target, view) : null,
                OwnerActorNumber = ownerActorNumber,
                LegacySceneTargetType = legacySceneTargetType,
                PositionProvider = positionProvider
            };
            if (placed.OwnerActorNumber <= 0 && allowViewOwner)
            {
                placed.OwnerActorNumber = GetActorNumber(placed.OwnerView);
            }
            placed.ShowOwner = placed.OwnerActorNumber > 0;
            record.PlacedTargets.Add(placed);
            return placed;
        }

        private static T FindComponentInViewHierarchy<T>(PhotonView view) where T : Component
        {
            if (view == null)
            {
                return null;
            }

            T target = view.GetComponentInParent<T>(true);
            return target != null ? target : view.GetComponentInChildren<T>(true);
        }

        private static PhotonView GetNearestNetworkView(Component target)
        {
            if (target == null)
            {
                return null;
            }

            PhotonView view = target.GetComponentInParent<PhotonView>(true);
            return view != null ? view : target.GetComponentInChildren<PhotonView>(true);
        }

        private void SyncNetworkObject(NetworkObjectRecord record, bool reportScan = false, PhotonBatchProfiler timing = null)
        {
            record.DesiredLabelKeys.Clear();
            if (record.Item != null)
            {
                SyncNetworkItem(record, reportScan, timing);
                timing?.Mark(PhotonStep.Item);
            }
            if (record.PlacedTargets.Count != 0)
            {
                foreach (PlacedTargetRecord placed in record.PlacedTargets)
                    SyncPlacedTarget(record, placed, reportScan);
                timing?.Mark(PhotonStep.Placed);
            }
            ReconcileNetworkRecordLabels(record);
        }

        private void SyncNetworkItem(NetworkObjectRecord record, bool reportScan, PhotonBatchProfiler timing)
        {
            Item item = record.Item;
            string filter = item == null ? "MissingItem" :
                item.gameObject == null ? "MissingObject" : !item.gameObject.activeInHierarchy ? "Inactive" :
                record.PreferPlacedItemLabel ? "PlacedPreferred" : ShouldPreferMobSceneLabel(item) ? "MobPreferred" : null;
            timing?.MarkDetail(PhotonDetail.ItemFilter);
            if (filter != null)
            {
                timing?.SetItem(item?.GetType(), item == null ? -1 : item.itemID, filter);
                return;
            }

            Item identity = ThingPickupIdentity.Resolve(item);
            timing?.MarkDetail(PhotonDetail.ItemIdentity);
            ScanCoverage.Row itemRow = null;
            if (reportScan && (item.itemState == ItemState.Ground || item.itemState == ItemState.Held))
            {
                var scope = item.itemState == ItemState.Ground ? ThingLocationScope.Ground : ThingLocationScope.Held;
                if ((_effectiveScopes & scope) != 0 && _selectedIds.Count > 0)
                    itemRow = _phaseProfiler.Coverage.For(scope == ThingLocationScope.Ground ? "PhotonGround" : "PhotonHeld");
                if (itemRow != null) itemRow.Candidates++;
            }
            if (_selectedIds.Contains(identity.itemID))
            {
                if ((_effectiveScopes & ThingLocationScope.Ground) != 0 && item.itemState == ItemState.Ground && ThingItemTraits.IsReusableGroundItem(item))
                {
                    filter = "GroundMatched";
                    string key = "item:" + item.GetInstanceID();
                    var outcome = LabelOutcome.Reused;
                    if (PrepareNetworkLabel(record, key, item.transform, item, identity, false))
                        outcome = AddNetworkLabel(record, key, item.transform,
                        delegate { return ThingCatalog.GetDisplayName(identity, _nameLanguage.Value); },
                        delegate { return IsSelectedGroundItem(item, identity) && ThingItemTraits.IsReusableGroundItem(item); }, identity.itemID);
                    itemRow?.Match(outcome);
                }
                else if ((_effectiveScopes & ThingLocationScope.Held) != 0 && item.itemState == ItemState.Held &&
                    ShouldShowHeldItem(item))
                {
                    filter = "HeldMatched";
                    string key = "held:" + item.GetInstanceID();
                    var outcome = LabelOutcome.Reused;
                    if (PrepareNetworkLabel(record, key, item.transform, item, identity, false))
                        outcome = AddNetworkLabel(record, key, item.transform,
                        delegate { return ThingCatalog.GetDisplayName(identity, _nameLanguage.Value); },
                        delegate { return item != null && item.itemState == ItemState.Held && ShouldShowHeldItem(item) &&
                            (_effectiveScopes & ThingLocationScope.Held) != 0 && _selectedIds.Contains(identity.itemID); }, identity.itemID);
                    itemRow?.Match(outcome);
                }
                else if (timing != null)
                {
                    if (item.itemState == ItemState.Ground)
                        filter = (_effectiveScopes & ThingLocationScope.Ground) == 0 ? "GroundScopeOff" : "GroundNotReusable";
                    else if (item.itemState == ItemState.Held)
                        filter = (_effectiveScopes & ThingLocationScope.Held) == 0 ? "HeldScopeOff" : "HeldHidden";
                    else filter = "OtherState";
                }
            }
            else filter = "NotSelected";
            timing?.SetItem(item.GetType(), identity.itemID, filter);
            timing?.MarkDetail(PhotonDetail.ItemLabel);
            Backpack backpack = item as Backpack;
            if (backpack == null) return;
            timing?.Mark(PhotonStep.Item);
            SyncBackpackSlots(record, backpack, reportScan, timing);
            timing?.Mark(PhotonStep.Backpack);
        }

        private void SyncBackpackSlots(NetworkObjectRecord record, Backpack backpack, bool reportScan, PhotonBatchProfiler timing)
        {
            BackpackData backpackData;
            if ((_effectiveScopes & ThingLocationScope.Backpack) == 0 ||
                backpack.itemState != ItemState.Ground || !TryGetBackpackData(backpack.data, out backpackData))
            {
                timing?.MarkDetail(PhotonDetail.BackpackData);
                return;
            }

            timing?.MarkDetail(PhotonDetail.BackpackData);
            var bagRow = reportScan && _selectedIds.Count > 0 ? _phaseProfiler.Coverage.For("PhotonBackpack") : null;
            foreach (ItemSlot slot in backpackData.itemSlots)
            {
                if (bagRow != null) bagRow.Candidates++;
                if (slot == null || slot.IsEmpty() || slot.prefab == null ||
                    !_selectedIds.Contains(ThingPickupIdentity.Resolve(slot.prefab).itemID))
                {
                    continue;
                }

                Item contentPrefab = slot.prefab;
                string key = "backpack:" + backpack.GetInstanceID() + ":" + slot.itemSlotID;
                if (!PrepareNetworkLabel(record, key, backpack.transform, slot, contentPrefab, false))
                {
                    bagRow?.Match(LabelOutcome.Reused);
                    continue;
                }
                var outcome = AddNetworkLabel(record, key, backpack.transform, delegate
                {
                    return ThingCatalog.GetDisplayName(contentPrefab, _nameLanguage.Value) + "\n" +
                        ThingCatalog.GetContainerSuffix(_nameLanguage.Value);
                }, delegate
                {
                    return backpack != null && backpack.itemState == ItemState.Ground &&
                        (_effectiveScopes & ThingLocationScope.Backpack) != 0 && !slot.IsEmpty() &&
                        slot.prefab == contentPrefab && _selectedIds.Contains(ThingPickupIdentity.Resolve(contentPrefab).itemID);
                }, ThingPickupIdentity.Resolve(contentPrefab).itemID);
                bagRow?.Match(outcome);
            }
            timing?.MarkDetail(PhotonDetail.BackpackSlots);
        }

        private bool PrepareNetworkLabel(NetworkObjectRecord record, string key, Transform target,
            object source, Item definition, bool showOwner)
        {
            // Desired keys must be recorded even when the existing label is reused.
            record.DesiredLabelKeys.Add(key);
            record.LabelKeys.Add(key);
            NetworkLabelBinding binding;
            if (record.LabelBindings.TryGetValue(key, out binding) && binding.Target == target &&
                ReferenceEquals(binding.Source, source) && binding.Definition == definition && binding.ShowOwner == showOwner)
                return !_labels.ContainsKey(key) && (_nearestLimit == 0 || !_nearestByKey.ContainsKey(key));
            RemoveLabel(key);
            record.LabelBindings[key] = new NetworkLabelBinding
            {
                Target = target, Source = source, Definition = definition, ShowOwner = showOwner
            };
            return true;
        }

        private LabelOutcome AddNetworkLabel(NetworkObjectRecord record, string key, Transform target, Func<string> titleProvider,
            Func<bool> additionalValidity, int colorId)
        {
            record.DesiredLabelKeys.Add(key);
            record.LabelKeys.Add(key);
            return AddLabel(key, target, titleProvider,
                delegate { return target != null && target.gameObject != null && target.gameObject.activeInHierarchy &&
                    (additionalValidity == null || additionalValidity()); }, colorId: colorId, nearestItem: true);
        }

        private void SyncPlacedTarget(NetworkObjectRecord record, PlacedTargetRecord placed, bool reportScan)
        {
            var row = reportScan && (_photonCoverageMask & 8) != 0 ? _phaseProfiler.Coverage.For("PhotonPlaced") : null;
            if (row != null) row.Candidates++;
            RefreshPlacedRecordState(placed);
            if (!IsPlacedRecordValid(placed) || !IsPlacedRecordSelected(placed))
            {
                return;
            }

            if (!PrepareNetworkLabel(record, placed.Key, placed.Target.transform, placed, placed.Definition, placed.ShowOwner))
            {
                row?.Match(LabelOutcome.Reused);
                return;
            }
            Func<bool> isValid = delegate
            {
                return placed.Target != null && placed.Target.gameObject != null &&
                    placed.Target.gameObject.activeInHierarchy && placed.View != null &&
                    placed.View.gameObject != null && placed.View.gameObject.activeInHierarchy;
            };
            Func<string> titleProvider = delegate { return GetPlacedItemName(placed.Definition, placed.FallbackName); };
            int colorId = placed.Definition != null ? placed.Definition.itemID : placed.LegacySceneTargetType.HasValue ? SceneColorId(placed.LegacySceneTargetType.Value) : -1;
            LabelOutcome outcome;
            if (placed.ShowOwner)
            {
                outcome = AddLabel(placed.Key, placed.Target.transform, titleProvider, isValid, placed.PositionProvider,
                    delegate { return GetOwnerName(placed.OwnerActorNumber, placed.OwnerView); }, colorId, nearestItem: true);
            }
            else
            {
                outcome = AddLabel(placed.Key, placed.Target.transform, titleProvider, isValid, placed.PositionProvider, colorId: colorId, nearestItem: true);
            }
            row?.Match(outcome);
        }

        private void RefreshPlacedRecordState(PlacedTargetRecord placed)
        {
            if (placed == null || placed.Rope == null)
            {
                return;
            }

            RopeAnchor anchor = GetAttachedRopeAnchor(placed.Rope);
            if (anchor == null || anchor.anchorPoint == null)
            {
                placed.RopeAnchor = anchor;
                return;
            }

            if (placed.RopeAnchor == anchor)
            {
                return;
            }

            placed.RopeAnchor = anchor;
            placed.Target = anchor;
        }

        private bool IsPlacedRecordSelected(PlacedTargetRecord placed)
        {
            if (_labelPlacedFromItemSelection && placed.Definition != null && _selectedIds.Contains(placed.Definition.itemID))
            {
                return true;
            }

            return placed.LegacySceneTargetType.HasValue &&
                _selectedSceneTargetTypes.Contains(placed.LegacySceneTargetType.Value);
        }

        private bool IsPlacedRecordValid(PlacedTargetRecord placed)
        {
            if (placed == null || placed.Target == null || placed.Target.gameObject == null ||
                !placed.Target.gameObject.activeInHierarchy || placed.View == null || placed.View.gameObject == null ||
                !placed.View.gameObject.activeInHierarchy)
            {
                return false;
            }

            if (placed.IsRope)
            {
                return placed.Rope != null && placed.RopeAnchor != null && placed.RopeAnchor.anchorPoint != null &&
                    placed.Rope.attachmenState == Rope.ATTACHMENT.anchored &&
                    GetAttachedRopeAnchor(placed.Rope) == placed.RopeAnchor &&
                    !IsExcludedRope(placed.Rope, placed.RopeAnchor);
            }

            return placed.PitonHandle == null || IsPitonActive(placed.PitonHandle);
        }

        private void ReconcileNetworkRecordLabels(NetworkObjectRecord record)
        {
            _labelKeyRemovalBuffer.Clear();
            foreach (string key in record.LabelKeys)
            {
                if (!record.DesiredLabelKeys.Contains(key))
                {
                    _labelKeyRemovalBuffer.Add(key);
                }
            }
            foreach (string key in _labelKeyRemovalBuffer)
            {
                RemoveLabel(key);
                record.LabelKeys.Remove(key);
                record.LabelBindings.Remove(key);
            }
        }

        private void CleanupNetworkObjectsIfDue()
        {
            if (Time.unscaledTime < _nextNetworkCleanup)
            {
                return;
            }

            using(_phaseProfiler.Measure(3))
            {
                _nextNetworkCleanup = Time.unscaledTime + FullValidationInterval;
                _networkRecordRemovalBuffer.Clear();
                foreach (KeyValuePair<int, NetworkObjectRecord> entry in _networkObjects)
                {
                    NetworkObjectRecord record = entry.Value;
                    if (record == null || record.LastSeenGeneration != _photonDiscoveryGeneration ||
                        record.View == null || record.View.gameObject == null)
                    {
                        _networkRecordRemovalBuffer.Add(entry.Key);
                    }
                }

                foreach (int viewId in _networkRecordRemovalBuffer)
                {
                    NetworkObjectRecord record;
                    if (_networkObjects.TryGetValue(viewId, out record))
                    {
                        RemoveNetworkRecordLabels(record);
                        RemoveClassificationRetry(record);
                    }
                    _networkObjects.Remove(viewId);
                }
            }
        }

        private void RemoveClassificationRetry(NetworkObjectRecord record)
        {
            for (int i = _classificationRetries.Count - 1; i >= 0; i--)
            {
                if (ReferenceEquals(_classificationRetries[i], record))
                {
                    _classificationRetries.RemoveAt(i);
                    if (_classificationRetryCursor > i)
                    {
                        _classificationRetryCursor--;
                    }
                }
            }
        }

        private void RemoveNetworkRecordLabels(NetworkObjectRecord record)
        {
            if (record == null)
            {
                return;
            }
            foreach (string key in record.LabelKeys)
            {
                RemoveLabel(key);
            }
            record.LabelKeys.Clear();
            record.DesiredLabelKeys.Clear();
            record.LabelBindings.Clear();
        }

        private void ClearDiscoveryCaches()
        {
            CancelPickupPass();
            _scenePickups.Clear();
            _visitedStatues.Clear();
            _statueParents.Clear();
            ResetHazardIndex();
            OnCondorSceneChange();
            ResetSpikeIndex();
            ResetNapberryIndex();
            EndPhotonCoverage(true);
            _photonDiscoveryActive = false;
            _networkObjects.Clear();
            _classificationRetries.Clear();
            _classificationRetryCursor = 0;
            _thrownItemEvidence.Clear();
            _peakSequences.Clear();
            _sceneDiscoveryStep = SceneDiscoveryStepCount;
            _nextNetworkDiscovery = 0f;
            _lastPhotonViewCount = -1;
            _nextNetworkCleanup = 0f;
            _nextSceneDiscovery = 0f;
        }
    }
}

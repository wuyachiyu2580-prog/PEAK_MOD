using System;
using System.Collections.Generic;
using UnityEngine;
using Stopwatch = System.Diagnostics.Stopwatch;

namespace WhereIsThing
{
    public sealed partial class WhereIsThingPlugin
    {
        internal const int NearestItemMaximum = 100;
        private const int NearestSelectionStage = 44, NearestShowStage = 45;
        private const int NearestBatchSize = 128;
        private sealed class ItemCandidate
        {
            internal string Key;
            internal Transform Target;
            internal Func<string> Title, Owner;
            internal Func<bool> Valid;
            internal Func<Vector3> Position;
            internal int Color, TypeId;
            internal float DistanceSquared;
            internal bool Registered = true;
        }

        private readonly LinkedList<ItemCandidate> _nearestItems = new LinkedList<ItemCandidate>();
        private readonly Dictionary<string, LinkedListNode<ItemCandidate>> _nearestByKey = new Dictionary<string, LinkedListNode<ItemCandidate>>(StringComparer.Ordinal);
        private readonly Dictionary<int, List<ItemCandidate>> _nearestHeaps = new Dictionary<int, List<ItemCandidate>>();
        private readonly HashSet<ItemCandidate> _nearestShown = new HashSet<ItemCandidate>();
        private readonly Queue<ItemCandidate> _nearestToHide = new Queue<ItemCandidate>();
        private readonly HashSet<ItemCandidate> _nearestWinners = new HashSet<ItemCandidate>();
        private readonly Queue<ItemCandidate> _nearestToShow = new Queue<ItemCandidate>(NearestItemMaximum);
        private LinkedListNode<ItemCandidate> _nearestCursor;
        private int _nearestLimit;
        private bool _perType = true;
        private float _nextNearestPass, _nearestRange;
        private Vector3 _nearestOrigin;

        private void SyncNearestLimit()
        {
            int limit = _nearestItemCount.Value;
            bool perType = _nearestPerItemType.Value;
            if (limit == _nearestLimit && perType == _perType) return;
            if (limit != _nearestLimit && (limit == 0 || _nearestLimit == 0))
            {
                ClearLabels();
                RestartSceneDiscovery();
                _nextRefresh = 0f;
            }
            if (_phaseProfiler.Active) _phaseProfiler.Window.CancelNearest();
            _nearestLimit = limit;
            _perType = perType;
            if (_phaseProfiler.Active) _phaseProfiler.Window.Nearest.Configure(Time.frameCount, limit, perType);
            _nearestHeaps.Clear();
            _nearestCursor = null;
            _nearestToShow.Clear();
            _nearestToHide.Clear();
            _nextNearestPass = 0f;
            RefreshPickerSettings();
        }

        private void RegisterNearestItem(string key, Transform target, Func<string> title, Func<bool> valid,
            Func<Vector3> position, Func<string> owner, int color)
        {
            int typeId = _colorAliases.TryGetValue(color, out int alias) ? alias : color;
            var item = new ItemCandidate { Key = key, Target = target, Title = title, Valid = valid,
                Position = position, Owner = owner, Color = color, TypeId = typeId };
            // New entries wait for the next pass if a batch is already in progress.
            _nearestByKey.Add(key, _nearestItems.AddFirst(item));
        }

        private void ForgetNearestItem(string key)
        {
            if (!_nearestByKey.TryGetValue(key, out var node)) return;
            node.Value.Registered = false;
            if (_nearestCursor == node) _nearestCursor = node.Next;
            _nearestItems.Remove(node);
            _nearestByKey.Remove(key);
            if (_nearestShown.Remove(node.Value)) _nextNearestPass = 0f;
        }

        private void ResetNearestItems()
        {
            if (_phaseProfiler.Active) _phaseProfiler.Window.CancelNearest();
            _nearestCursor = null;
            _nearestByKey.Clear();
            _nearestItems.Clear();
            _nearestHeaps.Clear();
            _nearestShown.Clear();
            _nearestWinners.Clear();
            _nearestToShow.Clear();
            _nearestToHide.Clear();
            _nextNearestPass = 0f;
        }

        private void PumpNearestItems(Vector3 origin, float range)
        {
            var window = _phaseProfiler.Active ? _phaseProfiler.Window : null;
            if (window != null)
            {
                window.Nearest.Configure(Time.frameCount, _nearestLimit, _perType);
                window.NearestPumps++;
                if (_nearestToShow.Count > 0 || _nearestToHide.Count > 0 || _nearestCursor != null) window.ObserveNearestContinuation();
            }
            if (_nearestItems.Count == 0)
            {
                if (window != null) { window.NearestEmptyPumps++; window.Nearest.EmptyPump(); window.CancelNearest(); }
                return;
            }
            if (_nearestToShow.Count > 0 || _nearestToHide.Count > 0)
            {
                if (_nearestRange == range) { ShowNearestBatch(origin, range); return; }
                _nearestToShow.Clear();
                _nearestToHide.Clear();
            }
            if (_nearestCursor == null || range != _nearestRange)
            {
                if (range == _nearestRange && Time.unscaledTime < _nextNearestPass) return;
                window?.StartNearest(Time.frameCount);
                foreach (var heap in _nearestHeaps.Values) heap.Clear();
                _nearestCursor = _nearestItems.First;
                _nearestOrigin = origin;
                _nearestRange = range;
            }
            using (_phaseProfiler.Measure(NearestSelectionStage))
            {
                using var memory = window?.Nearest.Measure(Time.frameCount, false) ?? default;
                long start = Stopwatch.GetTimestamp();
                window?.Nearest.SelectionFrame(Time.frameCount);
                int examined = 0;
                while (examined < NearestBatchSize && _nearestCursor != null)
                {
                    examined++;
                    var item = _nearestCursor.Value;
                    _nearestCursor = _nearestCursor.Next;
                    if (item.Target == null || !item.Valid()) RemoveLabel(item.Key);
                    else
                    {
                        Vector3 position = item.Position == null ? item.Target.position : item.Position();
                        item.DistanceSquared = (position - _nearestOrigin).sqrMagnitude;
                        if (ThingLabelRange.WithinSquared(item.DistanceSquared, range))
                        {
                            window?.Nearest.Count(item.TypeId, NearestDiagnostics.Kind.Eligible);
                            ConsiderNearestItem(item);
                        }
                    }
                    if (Stopwatch.GetTimestamp() - start >= Stopwatch.Frequency / 2500) break;
                }
                if (window != null) window.NearestVisited += examined;
                if (_nearestCursor != null) return;
                _nearestWinners.Clear();
                foreach (var heap in _nearestHeaps.Values)
                {
                    foreach (var item in heap)
                    {
                        if (!item.Registered) continue;
                        _nearestWinners.Add(item);
                        window?.Nearest.Count(item.TypeId, NearestDiagnostics.Kind.Winner);
                        if (!_labels.ContainsKey(item.Key)) _nearestToShow.Enqueue(item);
                    }
                }
                foreach (var shown in _nearestShown)
                    if (!_nearestWinners.Contains(shown)) _nearestToHide.Enqueue(shown);
                if (window != null)
                {
                    window.NearestPasses++;
                    window.NearestWinners += _nearestWinners.Count;
                }
            }
            ShowNearestBatch(origin, range);
            _nextNearestPass = Time.unscaledTime + 0.15f;
        }

        private void ShowNearestBatch(Vector3 origin, float range)
        {
            if (_nearestToShow.Count == 0 && _nearestToHide.Count == 0)
            {
                if (_phaseProfiler.Active) FinishNearestDiagnostics();
                return;
            }
            using var timing = _phaseProfiler.Measure(NearestShowStage);
            using var memory = _phaseProfiler.Active ? _phaseProfiler.Window.Nearest.Measure(Time.frameCount, true) : default;
            long start = Stopwatch.GetTimestamp();
            for (int n = 0; n < 4 && (_nearestToHide.Count > 0 || _nearestToShow.Count > 0); n++)
            {
                if (n > 0 && Stopwatch.GetTimestamp() - start >= Stopwatch.Frequency / 2500) break;
                if (_nearestToHide.Count > 0)
                {
                    if (_phaseProfiler.Active) _phaseProfiler.Window.Nearest.HideFrame(Time.frameCount);
                    var previous = _nearestToHide.Dequeue();
                    if (_nearestShown.Remove(previous))
                    {
                        RemoveRenderedLabel(previous.Key);
                        if (_phaseProfiler.Active) _phaseProfiler.Window.NearestDisplaced++;
                    }
                    continue;
                }
                if (_phaseProfiler.Active) _phaseProfiler.Window.Nearest.ShowFrame(Time.frameCount);
                var item = _nearestToShow.Dequeue();
                if (!item.Registered || item.Target == null || !item.Valid()) continue;
                Vector3 position = item.Position == null ? item.Target.position : item.Position();
                if (!ThingLabelRange.Within(position, origin, range)) continue;
                using (_phaseProfiler.Measure(CreateLabelStage))
                    CreateColoredLabel(item.Key, item.Target, item.Title, item.Valid, item.Position, item.Owner, item.Color, false);
                _nearestShown.Add(item);
                if (_phaseProfiler.Active) _phaseProfiler.Window.NearestCreated++;
            }
            if (_phaseProfiler.Active && _nearestToShow.Count == 0 && _nearestToHide.Count == 0) FinishNearestDiagnostics();
        }

        private void FinishNearestDiagnostics()
        {
            var window = _phaseProfiler.Window;
            if (window.Nearest.FullPass)
                foreach (var item in _nearestShown)
                    if (_labels.ContainsKey(item.Key)) window.Nearest.Count(item.TypeId, NearestDiagnostics.Kind.Shown);
            window.FinishNearest(Time.frameCount);
        }

        private static bool Farther(ItemCandidate a, ItemCandidate b) => a.DistanceSquared > b.DistanceSquared ||
            (a.DistanceSquared == b.DistanceSquared && string.CompareOrdinal(a.Key, b.Key) > 0);

        // A max-heap of at most N items; the farthest winner is always at index zero.
        private void ConsiderNearestItem(ItemCandidate item)
        {
            int group = _perType ? item.TypeId : 0;
            if (!_nearestHeaps.TryGetValue(group, out var heap))
            {
                heap = new List<ItemCandidate>();
                _nearestHeaps.Add(group, heap);
            }
            if (heap.Count < _nearestLimit)
            {
                int i = heap.Count;
                heap.Add(item);
                while (i > 0)
                {
                    int parent = (i - 1) / 2;
                    if (!Farther(item, heap[parent])) break;
                    heap[i] = heap[parent];
                    i = parent;
                }
                heap[i] = item;
                return;
            }
            if (!Farther(heap[0], item)) return;
            int root = 0;
            for (int child = 1; child < heap.Count; child = root * 2 + 1)
            {
                if (child + 1 < heap.Count && Farther(heap[child + 1], heap[child])) child++;
                if (!Farther(heap[child], item)) break;
                heap[root] = heap[child];
                root = child;
            }
            heap[root] = item;
        }
    }
}

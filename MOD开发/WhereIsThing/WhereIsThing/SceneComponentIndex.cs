using System;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;

namespace WhereIsThing
{
    // Only used on Unity's main thread. Each pass visits the candidates present at its start.
    internal sealed class SceneComponentIndex<T> where T : Component
    {
        private readonly List<T> items = new List<T>();
        private readonly HashSet<T> unique = new HashSet<T>();
        private T[] pendingSeed;
        private int seedAt;
        private int next = -1;
        internal bool Seeded { get; private set; }

        internal void Clear()
        {
            items.Clear();
            unique.Clear();
            pendingSeed = null;
            Seeded = false;
            RestartPass();
        }

        internal void Seed(T[] existing)
        {
            Seeded = true;
            pendingSeed = existing;
            seedAt = 0;
        }

        internal void Observe(T item)
        {
            if (Seeded && item != null && item.gameObject.scene.IsValid() && unique.Add(item))
                items.Add(item);
        }

        internal void RestartPass() => next = -1;

        internal void PruneInvalid()
        {
            RestartPass();
            for (int i = items.Count - 1; i >= 0; i--)
            {
                var item = items[i];
                if (item == null || !item.gameObject.scene.IsValid()) RemoveAt(i, item);
            }
        }

        private void RemoveAt(int index, T item)
        {
            unique.Remove(item);
            int last = items.Count - 1;
            items[index] = items[last];
            items.RemoveAt(last);
        }

        internal bool VisitBatch(Action<T> visit, int limit, double budgetMs)
        {
            long started = Stopwatch.GetTimestamp();
            if (pendingSeed != null)
            {
                int end = Math.Min(pendingSeed.Length, seedAt + limit);
                while (seedAt < end)
                {
                    Observe(pendingSeed[seedAt++]);
                    if (ElapsedMs(started) >= budgetMs) break;
                }
                if (seedAt == pendingSeed.Length) pendingSeed = null;
                return false;
            }
            if (next < 0) next = items.Count - 1;
            for (int count = 0; next >= 0 && count < limit; count++)
            {
                int index = next--;
                T item = items[index];
                if (item == null || !item.gameObject.scene.IsValid())
                {
                    // The tail has been visited or was appended since the start of this pass.
                    RemoveAt(index, item);
                }
                else if (item.gameObject.activeInHierarchy) visit(item);

                if (ElapsedMs(started) >= budgetMs) break;
            }
            return next < 0;
        }

        private static double ElapsedMs(long started) => (Stopwatch.GetTimestamp() - started) * 1000.0 / Stopwatch.Frequency;
    }
}

using System;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace WhereIsThing;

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
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		if (Seeded && (Object)(object)item != (Object)null)
		{
			Scene scene = ((Component)item).gameObject.scene;
			if (scene.IsValid() && unique.Add(item))
			{
				items.Add(item);
			}
		}
	}

	internal void RestartPass()
	{
		next = -1;
	}

	internal void PruneInvalid()
	{
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Unknown result type (might be due to invalid IL or missing references)
		RestartPass();
		for (int num = items.Count - 1; num >= 0; num--)
		{
			T val = items[num];
			if (!((Object)(object)val == (Object)null))
			{
				Scene scene = ((Component)val).gameObject.scene;
				if (scene.IsValid())
				{
					continue;
				}
			}
			RemoveAt(num, val);
		}
	}

	private void RemoveAt(int index, T item)
	{
		unique.Remove(item);
		int index2 = items.Count - 1;
		items[index] = items[index2];
		items.RemoveAt(index2);
	}

	internal bool VisitBatch(Action<T> visit, int limit, double budgetMs)
	{
		//IL_00d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d8: Unknown result type (might be due to invalid IL or missing references)
		long timestamp = Stopwatch.GetTimestamp();
		if (pendingSeed != null)
		{
			int num = Math.Min(pendingSeed.Length, seedAt + limit);
			while (seedAt < num)
			{
				Observe(pendingSeed[seedAt++]);
				if (ElapsedMs(timestamp) >= budgetMs)
				{
					break;
				}
			}
			if (seedAt == pendingSeed.Length)
			{
				pendingSeed = null;
			}
			return false;
		}
		if (next < 0)
		{
			next = items.Count - 1;
		}
		int num2 = 0;
		while (next >= 0 && num2 < limit)
		{
			int index = next--;
			T val = items[index];
			if (!((Object)(object)val == (Object)null))
			{
				Scene scene = ((Component)val).gameObject.scene;
				if (scene.IsValid())
				{
					if (((Component)val).gameObject.activeInHierarchy)
					{
						visit(val);
					}
					goto IL_010a;
				}
			}
			RemoveAt(index, val);
			goto IL_010a;
			IL_010a:
			if (ElapsedMs(timestamp) >= budgetMs)
			{
				break;
			}
			num2++;
		}
		return next < 0;
	}

	private static double ElapsedMs(long started)
	{
		return (double)(Stopwatch.GetTimestamp() - started) * 1000.0 / (double)Stopwatch.Frequency;
	}
}

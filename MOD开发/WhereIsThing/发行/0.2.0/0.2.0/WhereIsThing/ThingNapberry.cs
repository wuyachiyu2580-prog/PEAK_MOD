using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace WhereIsThing;

internal static class ThingNapberry
{
	internal static bool IsNapberry(Item item)
	{
		Item val = ThingPickupIdentity.Resolve(item);
		if ((Object)(object)val != (Object)null && val.UIData != null)
		{
			return string.Equals(val.UIData.itemName, "Napberry", StringComparison.OrdinalIgnoreCase);
		}
		return false;
	}

	internal static bool IsAvailable(FakeItem fruit)
	{
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)(object)fruit != (Object)null && ((Component)fruit).gameObject.activeInHierarchy && !fruit.pickedUp)
		{
			Scene scene = ((Component)fruit).gameObject.scene;
			if (scene.IsValid())
			{
				return IsNapberry(fruit.realItemPrefab);
			}
		}
		return false;
	}

	internal static void ExpandSelection(IEnumerable<ThingTargetDefinition> catalog, HashSet<ushort> items, HashSet<ThingSceneTargetType> scenes)
	{
		foreach (ThingTargetDefinition item in catalog)
		{
			if (item.IsSceneTarget && item.SceneTargetType == ThingSceneTargetType.NapberryHypnoOrb && (scenes.Contains(ThingSceneTargetType.NapberryHypnoOrb) || item.ItemIds.Any(items.Contains)))
			{
				items.UnionWith(item.ItemIds);
				scenes.Add(ThingSceneTargetType.NapberryHypnoOrb);
			}
		}
	}
}

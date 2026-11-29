using System;
using UnityEngine;

namespace WhereIsThing;

internal static class ThingItemTraits
{
	internal static bool TryGetMushroomVariant(Item item, out bool poisonous, out string variant)
	{
		poisonous = false;
		variant = (((Object)(object)item == (Object)null || (Object)(object)((Component)item).gameObject == (Object)null) ? string.Empty : ((Object)((Component)item).gameObject).name);
		if (variant.EndsWith("(Clone)", StringComparison.OrdinalIgnoreCase))
		{
			variant = variant.Substring(0, variant.Length - 7).TrimEnd();
		}
		switch (variant.ToLowerInvariant())
		{
		case "mushroom cluster":
		case "mushroom lace":
		case "mushroom normie":
			return true;
		case "mushroom cluster poison":
		case "mushroom lace poison":
		case "mushroom normie poison":
			poisonous = true;
			return true;
		default:
			return false;
		}
	}

	internal static bool IsReusableGroundItem(Item item)
	{
		if ((Object)(object)item != (Object)null && !item.blockInteraction)
		{
			if (!((Object)(object)((Component)item).GetComponent<Flare>() == (Object)null) && item.UIData != null && !item.UIData.canPocket)
			{
				return item.UIData.canBackpack;
			}
			return true;
		}
		return false;
	}
}

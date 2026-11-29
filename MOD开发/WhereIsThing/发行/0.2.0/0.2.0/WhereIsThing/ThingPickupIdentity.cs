using System;
using UnityEngine;

namespace WhereIsThing;

internal static class ThingPickupIdentity
{
	public static Item Resolve(Item carrier)
	{
		if (!((Object)(object)carrier != (Object)null) || !((Object)(object)carrier.isSecretlyOtherItemPrefab != (Object)null))
		{
			return carrier;
		}
		return carrier.isSecretlyOtherItemPrefab;
	}

	public static Item Resolve(FakeItem carrier)
	{
		if (!((Object)(object)carrier == (Object)null))
		{
			return carrier.realItemPrefab;
		}
		return null;
	}

	public static bool IsRootPlant(Item identity)
	{
		if ((Object)(object)identity == (Object)null || identity.UIData == null)
		{
			return false;
		}
		if (!string.Equals(identity.UIData.itemName, "Mandrake", StringComparison.OrdinalIgnoreCase))
		{
			return string.Equals(identity.UIData.itemName, "Medicinal Root", StringComparison.OrdinalIgnoreCase);
		}
		return true;
	}
}

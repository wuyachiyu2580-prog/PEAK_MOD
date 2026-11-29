using UnityEngine;

namespace WhereIsThing;

internal static class ThingLabelRange
{
	internal static bool Within(Vector3 position, Vector3 cameraPosition, float maxDistance, float margin = 0f)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		Vector3 val = position - cameraPosition;
		return WithinSquared(val.sqrMagnitude, maxDistance, margin);
	}

	internal static bool WithinSquared(float squaredDistance, float maxDistance, float margin = 0f)
	{
		if (maxDistance <= 0f)
		{
			return true;
		}
		float num = maxDistance + margin;
		return squaredDistance <= num * num;
	}
}

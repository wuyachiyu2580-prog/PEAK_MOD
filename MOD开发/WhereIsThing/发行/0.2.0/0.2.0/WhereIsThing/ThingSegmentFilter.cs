using System;
using UnityEngine;
using Zorro.Core;

namespace WhereIsThing;

internal sealed class ThingSegmentFilter
{
	private Transform[] _roots = new Transform[0];

	private Transform[] _camps = new Transform[0];

	private float[] _starts = new float[0];

	private int _current = -1;

	private MapHandler _map;

	private float _refreshAt;

	private bool _spatialReady;

	private int _progressSegmentCount;

	private readonly RaycastHit[] _groundHits = new RaycastHit[32];

	public int Revision { get; private set; }

	public void Reset()
	{
		_map = null;
		_current = -1;
		_roots = new Transform[0];
		_camps = new Transform[0];
		_starts = new float[0];
		_refreshAt = 0f;
		_spatialReady = false;
		_progressSegmentCount = 0;
		Revision++;
	}

	public void Refresh()
	{
		//IL_0168: Unknown result type (might be due to invalid IL or missing references)
		//IL_016f: Invalid comparison between Unknown and I4
		//IL_025e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0265: Unknown result type (might be due to invalid IL or missing references)
		//IL_0277: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_029e: Unknown result type (might be due to invalid IL or missing references)
		if (Time.unscaledTime < _refreshAt)
		{
			return;
		}
		_refreshAt = Time.unscaledTime + 0.25f;
		MapHandler instance = Singleton<MapHandler>.Instance;
		if ((Object)(object)instance == (Object)null || instance.segments == null || instance.segments.Length == 0)
		{
			if ((Object)(object)_map != (Object)null || _current >= 0)
			{
				Reset();
			}
			return;
		}
		MapSegment currentMapSegment;
		try
		{
			currentMapSegment = MapHandler.CurrentMapSegment;
		}
		catch (IndexOutOfRangeException)
		{
			_map = instance;
			if (_current != -1)
			{
				Revision++;
			}
			_current = -1;
			return;
		}
		int num = Array.IndexOf(instance.segments, currentMapSegment);
		bool flag = (Object)(object)_map != (Object)(object)instance || _current != num || _roots.Length != instance.segments.Length;
		_map = instance;
		_current = num;
		if (_roots.Length != instance.segments.Length)
		{
			_roots = new Transform[instance.segments.Length];
			_camps = new Transform[instance.segments.Length];
			_starts = new float[instance.segments.Length];
		}
		MountainProgressHandler instance2 = Singleton<MountainProgressHandler>.Instance;
		bool spatialReady = _spatialReady;
		_spatialReady = true;
		_progressSegmentCount = instance.segments.Length;
		for (int i = 0; i < instance.segments.Length; i++)
		{
			MapSegment val = instance.segments[i];
			if (val != null && (int)val.biome == 17)
			{
				_progressSegmentCount = Math.Min(_progressSegmentCount, i);
			}
			Transform val2 = ((val == null || (Object)(object)val.segmentParent == (Object)null) ? null : val.segmentParent.transform);
			Transform val3 = ((val == null || (Object)(object)val.segmentCampfire == (Object)null) ? null : val.segmentCampfire.transform);
			flag |= (Object)(object)_roots[i] != (Object)(object)val2 || (Object)(object)_camps[i] != (Object)(object)val3;
			_roots[i] = val2;
			_camps[i] = val3;
			float num2 = float.NaN;
			if (val != null && (Object)(object)instance2 != (Object)null && instance2.progressPoints != null)
			{
				ProgressPoint[] progressPoints = instance2.progressPoints;
				foreach (ProgressPoint val4 in progressPoints)
				{
					if (val4 != null && (Object)(object)val4.transform != (Object)null && val4.biome == val.biome && (i == 0 || val4.transform.position.z > _starts[i - 1]) && (float.IsNaN(num2) || val4.transform.position.z < num2))
					{
						num2 = val4.transform.position.z;
					}
				}
			}
			flag |= !_starts[i].Equals(num2);
			_starts[i] = num2;
			if (i < _progressSegmentCount && i <= _current + 1 && (float.IsNaN(num2) || (i > 0 && num2 <= _starts[i - 1])))
			{
				_spatialReady = false;
			}
		}
		if (_current >= _progressSegmentCount)
		{
			_spatialReady = false;
		}
		if (flag | (spatialReady != _spatialReady))
		{
			Revision++;
		}
	}

	public bool Includes(Transform target, Vector3 position)
	{
		//IL_0125: Unknown result type (might be due to invalid IL or missing references)
		//IL_0156: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f7: Unknown result type (might be due to invalid IL or missing references)
		//IL_0107: Unknown result type (might be due to invalid IL or missing references)
		//IL_010c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0111: Unknown result type (might be due to invalid IL or missing references)
		//IL_0181: Unknown result type (might be due to invalid IL or missing references)
		//IL_0187: Unknown result type (might be due to invalid IL or missing references)
		//IL_018c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0191: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)(object)target == (Object)null)
		{
			return false;
		}
		if ((Object)(object)_map == (Object)null)
		{
			return true;
		}
		if (_current < 0 || _current >= _roots.Length)
		{
			return false;
		}
		if (!((Object)(object)((Component)target).GetComponentInParent<Item>() != (Object)null) && !((Object)(object)((Component)target).GetComponentInParent<Character>() != (Object)null))
		{
			for (int i = 0; i < _camps.Length; i++)
			{
				if (Under(target, _camps[i]))
				{
					if (i != _current)
					{
						return i == _current - 1;
					}
					return true;
				}
			}
			for (int j = 0; j < _roots.Length; j++)
			{
				if (Under(target, _roots[j]))
				{
					return j == _current;
				}
			}
		}
		Vector3 val;
		if (_current > 0 && (Object)(object)_camps[_current - 1] != (Object)null && ((Component)_camps[_current - 1]).gameObject.activeInHierarchy)
		{
			val = position - _camps[_current - 1].position;
			if (val.sqrMagnitude <= 1600f)
			{
				return true;
			}
		}
		int num = FindSupportingSegment(target, position, out var onCamp);
		if (num >= 0)
		{
			if (num != _current)
			{
				if (onCamp)
				{
					return num == _current - 1;
				}
				return false;
			}
			return true;
		}
		if (_spatialReady)
		{
			return InBand(position.z, _starts, _current, _progressSegmentCount);
		}
		if ((Object)(object)Character.localCharacter != (Object)null)
		{
			val = position - Character.localCharacter.Center;
			return val.sqrMagnitude <= 1600f;
		}
		return false;
	}

	internal static bool InBand(float z, float[] starts, int current, int count = -1)
	{
		if (count < 0)
		{
			count = starts.Length;
		}
		if (current >= 0 && current < count && !float.IsNaN(z) && (current == 0 || z >= starts[current]))
		{
			if (current != count - 1)
			{
				return z < starts[current + 1];
			}
			return true;
		}
		return false;
	}

	private int FindSupportingSegment(Transform target, Vector3 position, out bool onCamp)
	{
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		onCamp = false;
		int result = -1;
		float num = float.PositiveInfinity;
		int num2 = Physics.RaycastNonAlloc(position + Vector3.up * 0.5f, Vector3.down, _groundHits, 80f, -5, (QueryTriggerInteraction)1);
		for (int i = 0; i < num2; i++)
		{
			Transform transform = _groundHits[i].transform;
			if ((Object)(object)transform == (Object)null || (Object)(object)transform == (Object)(object)target || transform.IsChildOf(target) || (Object)(object)((Component)transform).GetComponentInParent<Item>() != (Object)null || (Object)(object)((Component)transform).GetComponentInParent<Character>() != (Object)null || _groundHits[i].distance >= num)
			{
				continue;
			}
			int num3 = -1;
			bool flag = false;
			for (int j = 0; j < _camps.Length; j++)
			{
				if (Under(transform, _camps[j]))
				{
					num3 = j;
					flag = true;
					break;
				}
			}
			if (num3 < 0)
			{
				for (int k = 0; k < _roots.Length; k++)
				{
					if (Under(transform, _roots[k]))
					{
						num3 = k;
						break;
					}
				}
			}
			if (num3 >= 0)
			{
				num = _groundHits[i].distance;
				result = num3;
				onCamp = flag;
			}
		}
		return result;
	}

	private static bool Under(Transform target, Transform root)
	{
		if ((Object)(object)root != (Object)null)
		{
			if (!((Object)(object)target == (Object)(object)root))
			{
				return target.IsChildOf(root);
			}
			return true;
		}
		return false;
	}
}

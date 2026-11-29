using System;
using System.Collections.Generic;
using System.Linq;

namespace WhereIsThing;

internal static class ThingPresetSelection
{
	internal static bool IsClientRestricted(bool enabled, bool inRoom, bool offline, bool host)
	{
		if ((enabled & inRoom) && !offline)
		{
			return !host;
		}
		return false;
	}

	internal static List<string> Load(string serialized, string legacy, IEnumerable<string> available)
	{
		HashSet<string> hashSet = new HashSet<string>(available, StringComparer.Ordinal);
		List<string> list = (from id in (serialized ?? string.Empty).Split(',')
			select id.Trim()).Where(hashSet.Contains).Distinct(StringComparer.Ordinal).ToList();
		if (list.Count == 0 && hashSet.Contains(legacy ?? string.Empty))
		{
			list.Add(legacy);
		}
		if (list.Count == 0 && available.Any())
		{
			list.Add(available.First());
		}
		return list;
	}

	internal static bool Toggle(List<string> active, string id)
	{
		if (active.Contains(id))
		{
			if (active.Count <= 1)
			{
				return false;
			}
			active.Remove(id);
		}
		else
		{
			active.Add(id);
		}
		return true;
	}

	internal static bool Combine(IEnumerable<ThingPresetDefinition> presets, HashSet<ushort> items, HashSet<ThingLuggageType> luggage, HashSet<ThingSceneTargetType> scenes)
	{
		items.Clear();
		luggage.Clear();
		scenes.Clear();
		bool flag = false;
		foreach (ThingPresetDefinition item in presets.Where((ThingPresetDefinition value) => value != null))
		{
			items.UnionWith(item.SelectedItemIds);
			luggage.UnionWith(item.SelectedLuggageTypes);
			scenes.UnionWith(item.SelectedSceneTargetTypes);
			flag |= string.Equals(item.Id, "preset-player-placed", StringComparison.Ordinal);
		}
		return flag;
	}
}

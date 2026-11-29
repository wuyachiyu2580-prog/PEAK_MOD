using System;
using System.Collections.Generic;

namespace WhereIsThing;

internal sealed class ThingPresetDefinition
{
	public string Id { get; set; }

	public string Name { get; set; }

	public bool Published { get; set; }

	public HashSet<ushort> SelectedItemIds { get; private set; }

	public HashSet<ThingLuggageType> SelectedLuggageTypes { get; private set; }

	public HashSet<ThingSceneTargetType> SelectedSceneTargetTypes { get; private set; }

	public ThingPresetDefinition(string id, string name)
	{
		Id = (string.IsNullOrWhiteSpace(id) ? Guid.NewGuid().ToString("N") : id);
		Name = (string.IsNullOrWhiteSpace(name) ? ThingUi.Text("Preset", "预设") : name);
		SelectedItemIds = new HashSet<ushort>();
		SelectedLuggageTypes = new HashSet<ThingLuggageType>();
		SelectedSceneTargetTypes = new HashSet<ThingSceneTargetType>();
	}

	public ThingPresetDefinition Clone(string newId = null, string newName = null)
	{
		ThingPresetDefinition thingPresetDefinition = new ThingPresetDefinition(newId ?? Id, newName ?? Name);
		thingPresetDefinition.Published = Published;
		thingPresetDefinition.SelectedItemIds.UnionWith(SelectedItemIds);
		thingPresetDefinition.SelectedLuggageTypes.UnionWith(SelectedLuggageTypes);
		thingPresetDefinition.SelectedSceneTargetTypes.UnionWith(SelectedSceneTargetTypes);
		return thingPresetDefinition;
	}
}

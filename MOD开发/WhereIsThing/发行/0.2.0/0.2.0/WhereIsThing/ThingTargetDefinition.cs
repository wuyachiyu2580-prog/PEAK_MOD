using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace WhereIsThing;

internal sealed class ThingTargetDefinition
{
	private readonly List<Item> _prefabs;

	private readonly List<ushort> _itemIds;

	private readonly ThingLuggageType _luggageType;

	private readonly ThingLuggageType[] _luggageMembers;

	private readonly ThingSceneTargetType _sceneTargetType;

	public ThingTargetKind Kind { get; private set; }

	public bool IsLuggage => Kind == ThingTargetKind.Luggage;

	public bool IsLuggageGroup
	{
		get
		{
			if (IsLuggage)
			{
				return _luggageMembers.Length > 1;
			}
			return false;
		}
	}

	public int LuggageMemberCount
	{
		get
		{
			if (!IsLuggage)
			{
				return 0;
			}
			return _luggageMembers.Length;
		}
	}

	public bool IsSceneTarget => Kind == ThingTargetKind.SceneTarget;

	public Item Prefab => ThingPickupIdentity.Resolve(_prefabs.FirstOrDefault());

	public ushort ItemId
	{
		get
		{
			if (_itemIds.Count != 0)
			{
				return _itemIds[0];
			}
			return ushort.MaxValue;
		}
	}

	public IReadOnlyList<ushort> ItemIds => _itemIds;

	public IReadOnlyList<Item> Prefabs => _prefabs;

	public ThingLuggageType LuggageType => _luggageType;

	public ThingSceneTargetType SceneTargetType => _sceneTargetType;

	public string PrefabName
	{
		get
		{
			if (IsLuggageGroup)
			{
				return "Ordinary luggage " + string.Join(" ", _luggageMembers.Select((ThingLuggageType type) => type.ToString()).ToArray());
			}
			if (IsLuggage)
			{
				return _luggageType.ToString();
			}
			if (IsSceneTarget)
			{
				return _sceneTargetType.ToString() + " " + string.Join(" / ", _prefabs.Select((Item item) => ((Object)((Component)item).gameObject).name).Distinct().ToArray());
			}
			return string.Join(" / ", _prefabs.Select((Item item) => ((Object)((Component)item).gameObject).name).Distinct().ToArray());
		}
	}

	public string Category { get; private set; }

	public int VariantCount => _itemIds.Count;

	public ThingTargetDefinition(IEnumerable<Item> prefabs)
	{
		_prefabs = (from item in prefabs ?? Enumerable.Empty<Item>()
			where (Object)(object)item != (Object)null && (Object)(object)((Component)item).gameObject != (Object)null && item.UIData != null
			group item by item.itemID into @group
			select @group.First()).ToList();
		_itemIds = _prefabs.Select((Item item) => ThingPickupIdentity.Resolve(item).itemID).Distinct().ToList();
		Kind = ThingTargetKind.ItemGroup;
		Category = ThingCatalog.GetCategory(ThingPickupIdentity.Resolve(_prefabs.FirstOrDefault()));
	}

	private ThingTargetDefinition(ThingLuggageType luggageType)
	{
		_prefabs = new List<Item>();
		_itemIds = new List<ushort>();
		_luggageType = luggageType;
		_luggageMembers = new ThingLuggageType[1] { luggageType };
		Kind = ThingTargetKind.Luggage;
		Category = ((luggageType == ThingLuggageType.RespawnChest) ? "Landmarks" : "Luggage");
	}

	private ThingTargetDefinition(ThingLuggageType[] members)
	{
		_prefabs = new List<Item>();
		_itemIds = new List<ushort>();
		_luggageMembers = members;
		Kind = ThingTargetKind.Luggage;
		Category = "Luggage";
	}

	public static ThingTargetDefinition CreateOrdinaryLuggage()
	{
		return new ThingTargetDefinition(Enum.GetValues(typeof(ThingLuggageType)).Cast<ThingLuggageType>().Where(ThingCatalog.IsOrdinaryLuggageType)
			.ToArray());
	}

	private ThingTargetDefinition(ThingSceneTargetType sceneTargetType, IEnumerable<Item> prefabs)
	{
		_prefabs = (from item in prefabs ?? Enumerable.Empty<Item>()
			where (Object)(object)item != (Object)null && (Object)(object)((Component)item).gameObject != (Object)null && item.UIData != null
			group item by item.itemID into @group
			select @group.First()).ToList();
		_itemIds = _prefabs.Select((Item item) => ThingPickupIdentity.Resolve(item).itemID).Distinct().ToList();
		_sceneTargetType = sceneTargetType;
		Kind = ThingTargetKind.SceneTarget;
		Category = ThingCatalog.GetSceneTargetCategory(sceneTargetType);
	}

	public static ThingTargetDefinition CreateLuggage(ThingLuggageType luggageType)
	{
		return new ThingTargetDefinition(luggageType);
	}

	public static ThingTargetDefinition CreateSceneTarget(ThingSceneTargetType sceneTargetType)
	{
		return new ThingTargetDefinition(sceneTargetType, null);
	}

	public static ThingTargetDefinition CreateSceneTarget(ThingSceneTargetType sceneTargetType, IEnumerable<Item> prefabs)
	{
		return new ThingTargetDefinition(sceneTargetType, prefabs);
	}

	public int SelectedLuggageCount(HashSet<ThingLuggageType> selected)
	{
		if (!IsLuggage)
		{
			return 0;
		}
		return _luggageMembers.Count(selected.Contains);
	}

	public string GetDisplayName(ThingNameLanguage language)
	{
		if (IsLuggageGroup)
		{
			return ThingCatalog.GetOrdinaryLuggageName(language);
		}
		if (IsLuggage)
		{
			return ThingCatalog.GetLuggageDisplayName(_luggageType, language);
		}
		if (IsSceneTarget && _sceneTargetType == ThingSceneTargetType.NapberryHypnoOrb && (Object)(object)Prefab != (Object)null)
		{
			return ThingCatalog.GetDisplayName(Prefab, language);
		}
		if (IsSceneTarget)
		{
			return ThingCatalog.GetSceneTargetDisplayName(_sceneTargetType, language);
		}
		return ThingCatalog.GetDisplayName(Prefab, language);
	}

	public string GetSearchText(ThingNameLanguage language)
	{
		string displayName = GetDisplayName(language);
		return displayName + " " + PrefabName + " " + string.Join(" ", _prefabs.Select((Item item) => item.UIData.itemName).ToArray());
	}

	public string GetVariantSuffix(ThingNameLanguage language)
	{
		if (VariantCount <= 1)
		{
			return string.Empty;
		}
		return string.Format(ThingCatalog.UseChineseNames(language) ? " ({0} 个变体)" : " ({0} variants)", VariantCount);
	}

	public bool IsSelected(HashSet<ushort> selectedIds, HashSet<ThingLuggageType> selectedLuggageTypes, HashSet<ThingSceneTargetType> selectedSceneTargetTypes)
	{
		if (IsLuggage)
		{
			return _luggageMembers.Any(selectedLuggageTypes.Contains);
		}
		if (IsSceneTarget)
		{
			if (!selectedSceneTargetTypes.Contains(_sceneTargetType))
			{
				return _itemIds.Any(selectedIds.Contains);
			}
			return true;
		}
		if (!_itemIds.Any(selectedIds.Contains))
		{
			return _prefabs.Any((Item item) => selectedIds.Contains(item.itemID));
		}
		return true;
	}

	public void SetSelected(HashSet<ushort> selectedIds, HashSet<ThingLuggageType> selectedLuggageTypes, HashSet<ThingSceneTargetType> selectedSceneTargetTypes, bool selected)
	{
		if (IsLuggage)
		{
			ThingLuggageType[] luggageMembers = _luggageMembers;
			foreach (ThingLuggageType item in luggageMembers)
			{
				if (selected)
				{
					selectedLuggageTypes.Add(item);
				}
				else
				{
					selectedLuggageTypes.Remove(item);
				}
			}
			return;
		}
		if (IsSceneTarget)
		{
			if (selected)
			{
				selectedSceneTargetTypes.Add(_sceneTargetType);
			}
			else
			{
				selectedSceneTargetTypes.Remove(_sceneTargetType);
			}
		}
		foreach (ushort itemId in _itemIds)
		{
			if (selected)
			{
				selectedIds.Add(itemId);
			}
			else
			{
				selectedIds.Remove(itemId);
			}
		}
	}
}

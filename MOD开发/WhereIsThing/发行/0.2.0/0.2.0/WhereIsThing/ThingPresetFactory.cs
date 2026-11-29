using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace WhereIsThing;

internal static class ThingPresetFactory
{
	public const string AchievementPresetId = "preset-achievement";

	public const string SurvivalPresetId = "preset-survival";

	public const string AscentEightPresetId = "preset-ascent-8";

	public const string PlayerPlacedPresetId = "preset-player-placed";

	private static readonly string[] PlayerPlacedPrefabNames = new string[11]
	{
		"Flag_Plantable_Checkpoint", "BounceShroom", "ShelfShroom", "CloudFungus", "ScoutCannonItem", "ChainShooter", "ClimbingSpike", "RopeSpool", "Anti-Rope Spool", "RopeShooter",
		"RopeShooterAnti"
	};

	public static ThingPresetDefinition CreateAchievementPreset()
	{
		return new ThingPresetDefinition("preset-achievement", ThingUi.AchievementPresetName())
		{
			Published = true,
			SelectedLuggageTypes = { ThingLuggageType.Clown },
			SelectedSceneTargetTypes = { ThingSceneTargetType.GloomBellTower }
		};
	}

	public static ThingPresetDefinition CreateSurvivalPreset()
	{
		return new ThingPresetDefinition("preset-survival", ThingUi.SurvivalPresetName())
		{
			Published = true
		};
	}

	public static ThingPresetDefinition CreateAscentEightPreset()
	{
		return new ThingPresetDefinition("preset-ascent-8", ThingUi.AscentEightPresetName())
		{
			Published = true
		};
	}

	public static ThingPresetDefinition CreatePlayerPlacedPreset()
	{
		return new ThingPresetDefinition("preset-player-placed", ThingUi.PlayerPlacedPresetName())
		{
			Published = true
		};
	}

	public static ThingPresetDefinition CreateCustomPreset(int index)
	{
		return new ThingPresetDefinition(Guid.NewGuid().ToString("N"), ThingUi.CustomPresetName(index))
		{
			Published = false
		};
	}

	public static bool IsBuiltInPresetId(string presetId)
	{
		if (!string.Equals(presetId, "preset-achievement", StringComparison.Ordinal) && !string.Equals(presetId, "preset-survival", StringComparison.Ordinal) && !string.Equals(presetId, "preset-ascent-8", StringComparison.Ordinal))
		{
			return string.Equals(presetId, "preset-player-placed", StringComparison.Ordinal);
		}
		return true;
	}

	public static string GetDisplayName(ThingPresetDefinition preset)
	{
		if (preset == null)
		{
			return string.Empty;
		}
		if (string.Equals(preset.Id, "preset-achievement", StringComparison.Ordinal))
		{
			return ThingUi.AchievementPresetName();
		}
		if (string.Equals(preset.Id, "preset-survival", StringComparison.Ordinal))
		{
			return ThingUi.SurvivalPresetName();
		}
		if (string.Equals(preset.Id, "preset-ascent-8", StringComparison.Ordinal))
		{
			return ThingUi.AscentEightPresetName();
		}
		if (string.Equals(preset.Id, "preset-player-placed", StringComparison.Ordinal))
		{
			return ThingUi.PlayerPlacedPresetName();
		}
		return preset.Name;
	}

	public static int ResolveBuiltInItemTargets(ThingPresetDefinition preset, IEnumerable<ThingTargetDefinition> catalog)
	{
		if (preset == null || catalog == null || preset.SelectedItemIds.Count > 0)
		{
			return 0;
		}
		string[] localizationKeys;
		string[] source;
		if (string.Equals(preset.Id, "preset-survival", StringComparison.Ordinal))
		{
			localizationKeys = new string[0];
			source = new string[4] { "First Aid Kit", "Bandages", "Medicinal Root", "Remedy Fungus" };
		}
		else if (string.Equals(preset.Id, "preset-ascent-8", StringComparison.Ordinal))
		{
			localizationKeys = new string[4] { "NAME_AMULET_HEALING", "NAME_AMULET_CLONE", "NAME_AMULET_DOUBLEJUMP", "NAME_AMULET_INFINITESTAM" };
			source = new string[4] { "Scout's Tenacity", "Scout's Generosity", "Scout's Initiative", "Scout's Ambition" };
		}
		else
		{
			if (!string.Equals(preset.Id, "preset-player-placed", StringComparison.Ordinal))
			{
				return 0;
			}
			localizationKeys = new string[0];
			source = new string[0];
		}
		int count = preset.SelectedItemIds.Count;
		foreach (ThingTargetDefinition item in catalog)
		{
			if (item == null || item.IsLuggage || item.IsSceneTarget)
			{
				continue;
			}
			string displayName = item.GetDisplayName(ThingNameLanguage.English);
			bool flag = item.Prefabs.Any((Item item) => (Object)(object)item != (Object)null && item.UIData != null && localizationKeys.Any((string key) => string.Equals(item.UIData.itemName, key, StringComparison.OrdinalIgnoreCase)));
			bool flag2 = source.Any((string name) => string.Equals(NormalizeTargetName(displayName), NormalizeTargetName(name), StringComparison.OrdinalIgnoreCase));
			bool flag3 = string.Equals(preset.Id, "preset-player-placed", StringComparison.Ordinal) && item.Prefabs.Any((Item item) => (Object)(object)item != (Object)null && (Object)(object)((Component)item).gameObject != (Object)null && PlayerPlacedPrefabNames.Any((string name) => string.Equals(((Object)((Component)item).gameObject).name, name, StringComparison.OrdinalIgnoreCase)));
			if (flag | flag2 | flag3)
			{
				preset.SelectedItemIds.UnionWith(item.ItemIds);
			}
		}
		return preset.SelectedItemIds.Count - count;
	}

	private static string NormalizeTargetName(string value)
	{
		return (value ?? string.Empty).Trim().Replace('‘', '\'').Replace('’', '\'');
	}

	public static string BuildSummary(ThingPresetDefinition preset, IEnumerable<ThingTargetDefinition> catalog, ThingNameLanguage language = ThingNameLanguage.Game)
	{
		if (preset == null)
		{
			return string.Empty;
		}
		List<string> list = new List<string>();
		if (catalog != null)
		{
			List<string> list2 = (from value in (from definition in catalog
					where definition?.IsSelected(preset.SelectedItemIds, preset.SelectedLuggageTypes, preset.SelectedSceneTargetTypes) ?? false
					select definition.GetDisplayName(language)).Distinct()
				orderby value
				select value).Take(6).ToList();
			if (list2.Count > 0)
			{
				list.Add(string.Join(ThingCatalog.UseChineseNames(language) ? "、" : ", ", list2.ToArray()));
			}
		}
		if (list.Count == 0)
		{
			list.Add(ThingUi.NoTargets());
		}
		if (IsBuiltInPresetId(preset.Id))
		{
			list.Add(ThingUi.BuiltInTag());
		}
		else if (preset.Published)
		{
			list.Add(ThingUi.PublishedTag());
		}
		return string.Join("  |  ", list.ToArray());
	}
}

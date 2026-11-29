using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Peak;
using UnityEngine;
using Zorro.Core;

namespace WhereIsThing;

internal static class ThingCatalog
{
	private static readonly ThingLuggageType[] LuggageTypes = new ThingLuggageType[14]
	{
		ThingLuggageType.RespawnChest,
		ThingLuggageType.Beach,
		ThingLuggageType.Jungle,
		ThingLuggageType.Tundra,
		ThingLuggageType.Caldera,
		ThingLuggageType.Climber,
		ThingLuggageType.Ancient,
		ThingLuggageType.Cursed,
		ThingLuggageType.Mesa,
		ThingLuggageType.Roots,
		ThingLuggageType.Gloom,
		ThingLuggageType.Citadel,
		ThingLuggageType.Clown,
		ThingLuggageType.Other
	};

	private static readonly ThingSceneTargetType[] SceneTargetTypes = new ThingSceneTargetType[25]
	{
		ThingSceneTargetType.MushroomZombie,
		ThingSceneTargetType.Beetle,
		ThingSceneTargetType.Scorpion,
		ThingSceneTargetType.Spider,
		ThingSceneTargetType.Condor,
		ThingSceneTargetType.BeeSwarm,
		ThingSceneTargetType.Scoutmaster,
		ThingSceneTargetType.TumbleWeed,
		ThingSceneTargetType.GhostBall,
		ThingSceneTargetType.SpikeTrap,
		ThingSceneTargetType.Antlion,
		ThingSceneTargetType.VenusFlyTrap,
		ThingSceneTargetType.Tornado,
		ThingSceneTargetType.NapberryHypnoOrb,
		ThingSceneTargetType.ArrowShooter,
		ThingSceneTargetType.MovingSawBlade,
		ThingSceneTargetType.SpikeRoller,
		ThingSceneTargetType.SwingingAxe,
		ThingSceneTargetType.GloomBellTower,
		ThingSceneTargetType.SlipperyJellyfish,
		ThingSceneTargetType.Urch,
		ThingSceneTargetType.SporeCloud,
		ThingSceneTargetType.ExplodingMushroom,
		ThingSceneTargetType.Geyser,
		ThingSceneTargetType.TrapChest
	};

	private static readonly string[] SpecialWords = new string[2] { "scoutmaster's soul", "scoutmastersoul" };

	private static readonly string[] FoodWords = new string[9] { "airplane food", "berrynana", "coconut", "crispberry", "fungus", "kingberry", "mandrake", "marshmallow", "hot dog" };

	private static readonly string[] MedicineWords = new string[11]
	{
		"aloe vera", "first aid kit", "bandage", "medkit", "medicine", "medic", "antidote", "cure", "remedy", "gauze",
		"sunscreen"
	};

	private static readonly string[] ClimbingWords = new string[7] { "rope", "piton", "climbing", "grip", "spike", "hook", "grapple" };

	private static readonly string[] MobilityWords = new string[7] { "parachute", "parasol", "glider", "rocketpack", "jetpack", "balloon", "spring" };

	private static readonly string[] LightWords = new string[5] { "lantern", "torch", "candle", "flare", "flashlight" };

	private static readonly string[] NavigationWords = new string[6] { "compass", "binocular", "bugle", "guidebook", "passport", "map" };

	private static readonly string[] CombatWords = new string[12]
	{
		"chain launcher", "chainshooter", "dagger", "dart", "cannon", "dynamite", "gun", "weapon", "sword", "bomb",
		"spear", "blowgun"
	};

	private static readonly string[] ContainerWords = new string[7] { "backpack", "back pack", "bag", "pack", "luggage", "chest", "case" };

	private static readonly string[] CreatureWords = new string[10] { "beehive", "bird", "beetle", "scorpion", "spider", "frog", "bug", "egg", "moth", "snake" };

	private static readonly string[] SurvivalToolWords = new string[8] { "checkpoint flag", "conch", "magic bean", "megaphone", "portable stove", "firewood", "stick", "stone" };

	private static readonly string[] ToyWords = new string[13]
	{
		"bishop", "basketball", "ball", "frisbee", "king", "knight", "pawn", "queen", "rook", "toy",
		"bingbong", "boombox", "record"
	};

	private static readonly Dictionary<string, string> ExactCategoryOverrides = BuildExactCategoryOverrides();

	private static readonly MethodInfo GetSpawnPoolMethod = typeof(Spawner).GetMethod("GetSpawnPool", BindingFlags.Instance | BindingFlags.NonPublic);

	private static readonly Func<Spawner, SpawnPool> ReadSpawnPool = ((GetSpawnPoolMethod == null) ? null : ((Func<Spawner, SpawnPool>)Delegate.CreateDelegate(typeof(Func<Spawner, SpawnPool>), GetSpawnPoolMethod, throwOnBindFailure: false)));

	private static readonly (SpawnPool Pool, ThingLuggageType Type)[] LuggagePools = new (SpawnPool, ThingLuggageType)[10]
	{
		((SpawnPool)1024, ThingLuggageType.Beach),
		((SpawnPool)2048, ThingLuggageType.Jungle),
		((SpawnPool)4096, ThingLuggageType.Tundra),
		((SpawnPool)8192, ThingLuggageType.Caldera),
		((SpawnPool)16384, ThingLuggageType.Climber),
		((SpawnPool)32768, ThingLuggageType.Ancient),
		((SpawnPool)16777216, ThingLuggageType.Mesa),
		((SpawnPool)67108864, ThingLuggageType.Roots),
		((SpawnPool)268435456, ThingLuggageType.Gloom),
		((SpawnPool)536870912, ThingLuggageType.Citadel)
	};

	private static Dictionary<string, string> BuildExactCategoryOverrides()
	{
		return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
		{
			{ "Jetpack", "Mobility" },
			{ "Rocketpack", "Mobility" },
			{ "Heat Pack", "Medicine" },
			{ "HealingDart Variant", "Medicine" },
			{ "HealingPuffShroom", "Medicine" },
			{ "Anti-Rope Spool", "Mystical" },
			{ "RopeShooterAnti", "Mystical" },
			{ "Bugle_Magic", "Mystical" },
			{ "Bugle_Scoutmaster Variant", "Mystical" },
			{ "Warp Compass", "Mystical" },
			{ "Faerie Lantern", "Mystical" },
			{ "Lantern_Faerie", "Mystical" },
			{ "RitualDagger", "Mystical" },
			{ "Cure-All", "Mystical" },
			{ "PandorasBox", "Mystical" },
			{ "ScoutEffigy", "Mystical" },
			{ "Cursed Skull", "Mystical" },
			{ "BookOfBones", "Mystical" },
			{ "EarlyWorm", "Creatures" },
			{ "Beehive", "Creatures" },
			{ "Item_Honeycomb", "Food" },
			{ "Scorpion", "Hostile Creatures" },
			{ "C_Bishop_f", "Toys and Sports" },
			{ "C_Bishop_f Variant", "Toys and Sports" },
			{ "C_Bishop_m", "Toys and Sports" },
			{ "C_Bishop_m Variant", "Toys and Sports" },
			{ "C_King", "Toys and Sports" },
			{ "C_King Variant", "Toys and Sports" },
			{ "C_Knight", "Toys and Sports" },
			{ "C_Knight Variant", "Toys and Sports" },
			{ "C_Pawn_f", "Toys and Sports" },
			{ "C_Pawn_f Variant", "Toys and Sports" },
			{ "C_Pawn_m", "Toys and Sports" },
			{ "C_Pawn_m Variant", "Toys and Sports" },
			{ "C_Queen", "Toys and Sports" },
			{ "C_Queen Variant", "Toys and Sports" },
			{ "C_Rook_f", "Toys and Sports" },
			{ "C_Rook_f Variant", "Toys and Sports" },
			{ "C_Rook_m", "Toys and Sports" },
			{ "C_Rook_m Variant", "Toys and Sports" },
			{ "ShelfShroom", "Survival Tools" },
			{ "BounceShroom", "Survival Tools" },
			{ "CloudFungus", "Survival Tools" },
			{ "MagicBean", "Survival Tools" },
			{ "Flag_Plantable_Checkpoint", "Survival Tools" },
			{ "PortableStovetopItem", "Survival Tools" },
			{ "ChainShooter", "Weapons and Explosives" },
			{ "ScoutCannonItem", "Weapons and Explosives" },
			{ "RopeSpool", "Climbing Gear" },
			{ "RopeShooter", "Climbing Gear" },
			{ "ClimbingSpike", "Climbing Gear" }
		};
	}

	public static List<ThingTargetDefinition> Load()
	{
		List<Item> list = new List<Item>();
		try
		{
			if ((Object)(object)SingletonAsset<ItemDatabase>.Instance == (Object)null || SingletonAsset<ItemDatabase>.Instance.itemLookup == null)
			{
				return new List<ThingTargetDefinition>();
			}
			list.AddRange(SingletonAsset<ItemDatabase>.Instance.itemLookup.Values.Where((Item item) => (Object)(object)item != (Object)null && (Object)(object)((Component)item).gameObject != (Object)null && item.UIData != null));
		}
		catch
		{
			return new List<ThingTargetDefinition>();
		}
		List<ThingTargetDefinition> list2 = (from @group in list.GroupBy(GetMergeKey, StringComparer.OrdinalIgnoreCase)
			select new ThingTargetDefinition(@group) into definition
			where (Object)(object)definition.Prefab != (Object)null
			select definition).ToList();
		List<ThingTargetDefinition> list3 = new List<ThingTargetDefinition>(list2);
		list3.AddRange(LuggageTypes.Select(ThingTargetDefinition.CreateLuggage));
		ThingSceneTargetType[] sceneTargetTypes = SceneTargetTypes;
		foreach (ThingSceneTargetType thingSceneTargetType in sceneTargetTypes)
		{
			if (thingSceneTargetType == ThingSceneTargetType.NapberryHypnoOrb)
			{
				List<ThingTargetDefinition> list4 = list2.Where((ThingTargetDefinition definition) => definition.Prefabs.Any(ThingNapberry.IsNapberry)).ToList();
				foreach (ThingTargetDefinition item in list4)
				{
					list3.Remove(item);
				}
				list3.Add(ThingTargetDefinition.CreateSceneTarget(thingSceneTargetType, list4.SelectMany((ThingTargetDefinition definition) => definition.Prefabs)));
			}
			else
			{
				string sceneMergeKey = NormalizeMergeKey(GetSceneTargetDisplayName(thingSceneTargetType, ThingNameLanguage.English));
				ThingTargetDefinition thingTargetDefinition = list2.FirstOrDefault((ThingTargetDefinition definition) => string.Equals(GetMergeKey(definition.Prefab), sceneMergeKey, StringComparison.OrdinalIgnoreCase));
				if (thingTargetDefinition != null && !IsIndependentSceneTarget(thingSceneTargetType))
				{
					list3.Remove(thingTargetDefinition);
					list3.Add(ThingTargetDefinition.CreateSceneTarget(thingSceneTargetType, thingTargetDefinition.Prefabs));
				}
				else
				{
					list3.Add(ThingTargetDefinition.CreateSceneTarget(thingSceneTargetType));
				}
			}
		}
		return list3.OrderBy((ThingTargetDefinition item) => GetCategoryOrder(item.Category)).ThenBy((ThingTargetDefinition item) => item.GetDisplayName(ThingNameLanguage.Game), StringComparer.OrdinalIgnoreCase).ToList();
	}

	private static bool IsIndependentSceneTarget(ThingSceneTargetType sceneTargetType)
	{
		if ((uint)(sceneTargetType - 18) <= 11u)
		{
			return true;
		}
		return false;
	}

	public static string GetDisplayName(Item item, ThingNameLanguage language)
	{
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0043: Unknown result type (might be due to invalid IL or missing references)
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		item = ThingPickupIdentity.Resolve(item);
		if ((Object)(object)item == (Object)null || item.UIData == null)
		{
			return "Unknown item";
		}
		try
		{
			if (language == ThingNameLanguage.Game)
			{
				string name = item.GetName();
				if (IsUsableName(name))
				{
					return AddMushroomVariety(item, name, language);
				}
			}
			Language val = ResolveNameLanguage(language);
			string text = LocalizedText.GetText(LocalizedText.GetNameIndex(item.UIData.itemName), val);
			if (IsUsableName(text))
			{
				return AddMushroomVariety(item, text, language);
			}
		}
		catch
		{
		}
		return AddMushroomVariety(item, string.IsNullOrEmpty(item.UIData.itemName) ? ((Object)((Component)item).gameObject).name : item.UIData.itemName, language);
	}

	private static string AddMushroomVariety(Item item, string name, ThingNameLanguage language)
	{
		if (!ThingItemTraits.TryGetMushroomVariant(item, out var poisonous, out var _))
		{
			return name;
		}
		string text = name;
		string text2;
		if (UseChineseNames(language))
		{
			text2 = (poisonous ? "（有毒品种）" : "（无毒品种）");
		}
		else
		{
			text2 = (poisonous ? " (Poisonous variety)" : " (Non-poisonous variety)");
		}
		return text + text2;
	}

	public static string GetLuggageDisplayName(ThingLuggageType luggageType, ThingNameLanguage language)
	{
		if (UseChineseNames(language))
		{
			return luggageType switch
			{
				ThingLuggageType.RespawnChest => "复活雕像", 
				ThingLuggageType.Beach => "海滩行李箱", 
				ThingLuggageType.Jungle => "丛林行李箱", 
				ThingLuggageType.Tundra => "苔原行李箱", 
				ThingLuggageType.Caldera => "火山口行李箱", 
				ThingLuggageType.Climber => "攀登行李箱", 
				ThingLuggageType.Ancient => "远古行李箱", 
				ThingLuggageType.Cursed => "诅咒行李箱", 
				ThingLuggageType.Mesa => "台地行李箱", 
				ThingLuggageType.Roots => "根系行李箱", 
				ThingLuggageType.Gloom => "阴郁行李箱", 
				ThingLuggageType.Citadel => "城塞行李箱", 
				ThingLuggageType.Clown => "小丑行李箱", 
				_ => "其他行李箱", 
			};
		}
		return luggageType switch
		{
			ThingLuggageType.RespawnChest => "Revival Statue", 
			ThingLuggageType.Beach => "Beach Luggage", 
			ThingLuggageType.Jungle => "Jungle Luggage", 
			ThingLuggageType.Tundra => "Tundra Luggage", 
			ThingLuggageType.Caldera => "Caldera Luggage", 
			ThingLuggageType.Climber => "Climber Luggage", 
			ThingLuggageType.Ancient => "Ancient Luggage", 
			ThingLuggageType.Cursed => "Cursed Luggage", 
			ThingLuggageType.Mesa => "Mesa Luggage", 
			ThingLuggageType.Roots => "Roots Luggage", 
			ThingLuggageType.Gloom => "Gloom Luggage", 
			ThingLuggageType.Citadel => "Citadel Luggage", 
			ThingLuggageType.Clown => "Clown Luggage", 
			_ => "Other Luggage", 
		};
	}

	public static string GetSceneTargetDisplayName(ThingSceneTargetType sceneTargetType, ThingNameLanguage language)
	{
		if (UseChineseNames(language))
		{
			return sceneTargetType switch
			{
				ThingSceneTargetType.MushroomZombie => "森蕈僵尸", 
				ThingSceneTargetType.Beetle => "甲虫", 
				ThingSceneTargetType.Scorpion => "蝎子", 
				ThingSceneTargetType.Spider => "蜘蛛", 
				ThingSceneTargetType.Condor => "秃鹫", 
				ThingSceneTargetType.BeeSwarm => "蜂群", 
				ThingSceneTargetType.Scoutmaster => "童军领队", 
				ThingSceneTargetType.TumbleWeed => "风滚草", 
				ThingSceneTargetType.GhostBall => "鬼球", 
				ThingSceneTargetType.SpikeTrap => "地刺", 
				ThingSceneTargetType.Antlion => "蚁狮", 
				ThingSceneTargetType.VenusFlyTrap => "捕蝇草", 
				ThingSceneTargetType.Tornado => "龙卷风", 
				ThingSceneTargetType.NapberryHypnoOrb => "晚安莓", 
				ThingSceneTargetType.ArrowShooter => "箭矢发射器", 
				ThingSceneTargetType.MovingSawBlade => "移动锯刃", 
				ThingSceneTargetType.SpikeRoller => "滚刺机关", 
				ThingSceneTargetType.SwingingAxe => "摆斧机关", 
				ThingSceneTargetType.SlipperyJellyfish => "滑溜水母", 
				ThingSceneTargetType.Urch => "海胆", 
				ThingSceneTargetType.SporeCloud => "孢子云", 
				ThingSceneTargetType.ExplodingMushroom => "爆炸/孢子蘑菇", 
				ThingSceneTargetType.Geyser => "间歇泉", 
				ThingSceneTargetType.TrapChest => "陷阱箱", 
				ThingSceneTargetType.CheckpointFlagPlaced => "检查点旗", 
				ThingSceneTargetType.BounceShroomPlaced => "弹力菇", 
				ThingSceneTargetType.RopePlaced => "绳索", 
				ThingSceneTargetType.PitonPlaced => "岩钉", 
				ThingSceneTargetType.MagicBeanVine => "魔豆藤", 
				_ => "雾沼钟塔", 
			};
		}
		return sceneTargetType switch
		{
			ThingSceneTargetType.MushroomZombie => "Mushroom Zombie", 
			ThingSceneTargetType.Beetle => "Beetle", 
			ThingSceneTargetType.Scorpion => "Scorpion", 
			ThingSceneTargetType.Spider => "Spider", 
			ThingSceneTargetType.Condor => "Condor", 
			ThingSceneTargetType.BeeSwarm => "Bee Swarm", 
			ThingSceneTargetType.Scoutmaster => "Scoutmaster", 
			ThingSceneTargetType.TumbleWeed => "Tumbleweed", 
			ThingSceneTargetType.GhostBall => "Ghost Ball", 
			ThingSceneTargetType.SpikeTrap => "Spike Trap", 
			ThingSceneTargetType.Antlion => "Antlion", 
			ThingSceneTargetType.VenusFlyTrap => "Venus Flytrap", 
			ThingSceneTargetType.Tornado => "Tornado", 
			ThingSceneTargetType.NapberryHypnoOrb => "Napberry", 
			ThingSceneTargetType.ArrowShooter => "Arrow Shooter", 
			ThingSceneTargetType.MovingSawBlade => "Moving Sawblade", 
			ThingSceneTargetType.SpikeRoller => "Spike Roller", 
			ThingSceneTargetType.SwingingAxe => "Swinging Axe", 
			ThingSceneTargetType.SlipperyJellyfish => "Slippery Jellyfish", 
			ThingSceneTargetType.Urch => "Urchin", 
			ThingSceneTargetType.SporeCloud => "Spore Cloud", 
			ThingSceneTargetType.ExplodingMushroom => "Exploding / Spore Mushroom", 
			ThingSceneTargetType.Geyser => "Geyser", 
			ThingSceneTargetType.TrapChest => "Trap Chest", 
			ThingSceneTargetType.CheckpointFlagPlaced => "Checkpoint Flag", 
			ThingSceneTargetType.BounceShroomPlaced => "Bounce Shroom", 
			ThingSceneTargetType.RopePlaced => "Rope", 
			ThingSceneTargetType.PitonPlaced => "Piton", 
			ThingSceneTargetType.MagicBeanVine => "Magic Bean Vine", 
			_ => "Gloom Bell Tower", 
		};
	}

	public static string GetGloomBellTowerLabelName(GhostFire ghostFire, ThingNameLanguage language)
	{
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		string text = GetSceneTargetDisplayName(ThingSceneTargetType.GloomBellTower, language);
		try
		{
			int num;
			switch (language)
			{
			case ThingNameLanguage.Game:
			{
				string name = ghostFire.GetName();
				if (IsUsableName(name))
				{
					text = name;
				}
				goto end_IL_0009;
			}
			default:
				num = 9;
				break;
			case ThingNameLanguage.English:
				num = 0;
				break;
			}
			Language val = (Language)num;
			string text2 = LocalizedText.GetText(ghostFire.displayNameIndex, val);
			if (!string.IsNullOrEmpty(text2) && !text2.StartsWith("LOC: ", StringComparison.OrdinalIgnoreCase))
			{
				text = text2;
			}
			end_IL_0009:;
		}
		catch
		{
		}
		bool flag = UseChineseNames(language);
		string text3 = text;
		string text4;
		if (((GloomSafeZone)ghostFire).isLit)
		{
			text4 = (flag ? "\n已点亮" : "\nLit");
		}
		else
		{
			text4 = (flag ? "\n未点亮" : "\nUnlit");
		}
		return text3 + text4;
	}

	public static ThingLuggageType GetLuggageType(Luggage luggage)
	{
		//IL_0062: Unknown result type (might be due to invalid IL or missing references)
		//IL_0067: Unknown result type (might be due to invalid IL or missing references)
		//IL_0089: Unknown result type (might be due to invalid IL or missing references)
		//IL_008f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0095: Invalid comparison between Unknown and I4
		//IL_00ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b8: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)(object)luggage == (Object)null)
		{
			return ThingLuggageType.Other;
		}
		if (luggage is RespawnChest)
		{
			return ThingLuggageType.RespawnChest;
		}
		string text = (((Object)(object)((Component)luggage).gameObject == (Object)null) ? string.Empty : ((Object)((Component)luggage).gameObject).name);
		if (luggage is LuggageCursed || text.IndexOf("cursed", StringComparison.OrdinalIgnoreCase) >= 0)
		{
			return ThingLuggageType.Cursed;
		}
		if (text.IndexOf("ancient", StringComparison.OrdinalIgnoreCase) >= 0)
		{
			return ThingLuggageType.Ancient;
		}
		SpawnPool effectiveLuggageSpawnPool = GetEffectiveLuggageSpawnPool(luggage);
		if (((Component)luggage).gameObject.CompareTag("ClownLuggage") || text.IndexOf("clown", StringComparison.OrdinalIgnoreCase) >= 0 || (effectiveLuggageSpawnPool & 0x40000000) == 1073741824)
		{
			return ThingLuggageType.Clown;
		}
		(SpawnPool, ThingLuggageType)[] luggagePools = LuggagePools;
		for (int i = 0; i < luggagePools.Length; i++)
		{
			(SpawnPool, ThingLuggageType) tuple = luggagePools[i];
			if ((SpawnPool)(effectiveLuggageSpawnPool & tuple.Item1) == tuple.Item1)
			{
				return tuple.Item2;
			}
		}
		return ThingLuggageType.Other;
	}

	public static bool IsOrdinaryLuggageType(ThingLuggageType type)
	{
		if (type != ThingLuggageType.RespawnChest && type != ThingLuggageType.Ancient && type != ThingLuggageType.Cursed)
		{
			return type != ThingLuggageType.Clown;
		}
		return false;
	}

	private static SpawnPool GetEffectiveLuggageSpawnPool(Luggage luggage)
	{
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
		//IL_003d: Unknown result type (might be due to invalid IL or missing references)
		//IL_004c: Unknown result type (might be due to invalid IL or missing references)
		if (GetSpawnPoolMethod != null)
		{
			try
			{
				if (ReadSpawnPool != null)
				{
					return ReadSpawnPool((Spawner)(object)luggage);
				}
				if (GetSpawnPoolMethod.Invoke(luggage, null) is SpawnPool result)
				{
					return result;
				}
			}
			catch
			{
			}
		}
		return ((Spawner)luggage).spawnPool;
	}

	public static Language ResolveNameLanguage(ThingNameLanguage language)
	{
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		return language switch
		{
			ThingNameLanguage.English => (Language)0, 
			ThingNameLanguage.Game => LocalizedText.CURRENT_LANGUAGE, 
			_ => (Language)9, 
		};
	}

	public static bool UseChineseNames(ThingNameLanguage language)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_000a: Invalid comparison between Unknown and I4
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_000f: Invalid comparison between Unknown and I4
		Language val = ResolveNameLanguage(language);
		if ((int)val != 9)
		{
			return (int)val == 10;
		}
		return true;
	}

	private static bool IsUsableName(string value)
	{
		if (!string.IsNullOrWhiteSpace(value))
		{
			return !value.TrimStart().StartsWith("LOC:", StringComparison.OrdinalIgnoreCase);
		}
		return false;
	}

	public static string GetOrdinaryLuggageName(ThingNameLanguage language)
	{
		if (!UseChineseNames(language))
		{
			return "Ordinary Luggage";
		}
		return "普通行李箱";
	}

	public static string GetActiveTrapSuffix(ThingNameLanguage language)
	{
		if (!UseChineseNames(language))
		{
			return "Active hazard";
		}
		return "危险仍在生效";
	}

	public static string GetSceneTargetCategory(ThingSceneTargetType sceneTargetType)
	{
		switch (sceneTargetType)
		{
		case ThingSceneTargetType.MushroomZombie:
		case ThingSceneTargetType.Beetle:
		case ThingSceneTargetType.Scorpion:
		case ThingSceneTargetType.Spider:
		case ThingSceneTargetType.BeeSwarm:
		case ThingSceneTargetType.Scoutmaster:
		case ThingSceneTargetType.Condor:
			return "Hostile Creatures";
		case ThingSceneTargetType.TumbleWeed:
		case ThingSceneTargetType.GhostBall:
		case ThingSceneTargetType.SpikeTrap:
		case ThingSceneTargetType.Antlion:
		case ThingSceneTargetType.VenusFlyTrap:
		case ThingSceneTargetType.Tornado:
			return "Natural Hazards";
		case ThingSceneTargetType.NapberryHypnoOrb:
			return "Food";
		case ThingSceneTargetType.ArrowShooter:
		case ThingSceneTargetType.MovingSawBlade:
		case ThingSceneTargetType.SpikeRoller:
		case ThingSceneTargetType.SwingingAxe:
			return "Mechanical Traps";
		case ThingSceneTargetType.SlipperyJellyfish:
		case ThingSceneTargetType.Urch:
		case ThingSceneTargetType.SporeCloud:
		case ThingSceneTargetType.ExplodingMushroom:
		case ThingSceneTargetType.Geyser:
			return "Natural Hazards";
		case ThingSceneTargetType.TrapChest:
			return "Luggage";
		case ThingSceneTargetType.CheckpointFlagPlaced:
		case ThingSceneTargetType.BounceShroomPlaced:
		case ThingSceneTargetType.RopePlaced:
		case ThingSceneTargetType.PitonPlaced:
		case ThingSceneTargetType.MagicBeanVine:
			return "Player Placed";
		case ThingSceneTargetType.GloomBellTower:
			return "Landmarks";
		default:
			return "Misc";
		}
	}

	public static string GetCategory(Item item)
	{
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
		//IL_0092: Unknown result type (might be due to invalid IL or missing references)
		//IL_0095: Unknown result type (might be due to invalid IL or missing references)
		//IL_019d: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a3: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)(object)item == (Object)null)
		{
			return "Misc";
		}
		ItemTags itemTags = item.itemTags;
		if ((itemTags & 0x250) != 0)
		{
			return "Special";
		}
		if ((itemTags & 1) != 0)
		{
			return "Mystical";
		}
		if ((Object)(object)((Component)item).gameObject != (Object)null && ExactCategoryOverrides.TryGetValue(((Object)((Component)item).gameObject).name, out var value))
		{
			return value;
		}
		if ((Object)(object)((Component)item).GetComponent<EarlyWorm>() != (Object)null || ContainsAny(((Object)((Component)item).gameObject).name.ToLowerInvariant(), new string[1] { "earlyworm" }))
		{
			return "Creatures";
		}
		if ((itemTags & 0x2E) != 0)
		{
			return "Food";
		}
		string value2 = (((Object)((Component)item).gameObject).name + " " + item.UIData.itemName + " " + GetDisplayName(item, ThingNameLanguage.English)).ToLowerInvariant();
		if (ContainsAny(value2, SpecialWords))
		{
			return "Special";
		}
		if (ContainsAny(value2, FoodWords))
		{
			return "Food";
		}
		if (ContainsAny(value2, MedicineWords))
		{
			return "Medicine";
		}
		if (ContainsAny(value2, ContainerWords))
		{
			return "Containers";
		}
		if (ContainsAny(value2, ClimbingWords))
		{
			return "Climbing Gear";
		}
		if (ContainsAny(value2, MobilityWords))
		{
			return "Mobility";
		}
		if (ContainsAny(value2, LightWords))
		{
			return "Lighting";
		}
		if (ContainsAny(value2, NavigationWords))
		{
			return "Navigation";
		}
		if (IsNamed(item, "AK") || ContainsAny(value2, CombatWords))
		{
			return "Weapons and Explosives";
		}
		if ((itemTags & 0x80) != 0 || ContainsAny(value2, CreatureWords))
		{
			return "Creatures";
		}
		if (ContainsAny(value2, SurvivalToolWords))
		{
			return "Survival Tools";
		}
		if (ContainsAny(value2, ToyWords))
		{
			return "Toys and Sports";
		}
		return "Misc";
	}

	public static string GetCategoryDisplay(string category, ThingNameLanguage language)
	{
		if (category == "Luggage")
		{
			if (!UseChineseNames(language))
			{
				return "Luggage";
			}
			return "行李箱";
		}
		if (category == "All")
		{
			if (!UseChineseNames(language))
			{
				return "All";
			}
			return "全部";
		}
		if (!UseChineseNames(language))
		{
			return category;
		}
		return category switch
		{
			"Special" => "特殊物品", 
			"Mystical" => "神秘物品", 
			"Food" => "食物", 
			"Medicine" => "医疗与状态", 
			"Containers" => "容器与背包", 
			"Survival Tools" => "生存工具", 
			"Climbing Gear" => "攀爬装备", 
			"Mobility" => "移动装备", 
			"Lighting" => "照明", 
			"Navigation" => "导航与观测", 
			"Weapons and Explosives" => "武器与爆炸物", 
			"Creatures" => "生物", 
			"Toys and Sports" => "玩具与运动", 
			"Hostile Creatures" => "危险生物", 
			"Natural Hazards" => "自然危险", 
			"Mechanical Traps" => "机关陷阱", 
			"Hazards" => "危险", 
			"Landmarks" => "地标", 
			"Player Placed" => "玩家放置物", 
			_ => "其他", 
		};
	}

	public static string GetContainerSuffix(ThingNameLanguage language)
	{
		if (!UseChineseNames(language))
		{
			return "In backpack";
		}
		return "背包内";
	}

	public static string GetStatueSuffix(ThingNameLanguage language)
	{
		if (!UseChineseNames(language))
		{
			return "On statue";
		}
		return "雕像上";
	}

	private static string GetMergeKey(Item item)
	{
		item = ThingPickupIdentity.Resolve(item);
		if (ThingItemTraits.TryGetMushroomVariant(item, out var _, out var variant))
		{
			return "MUSHROOM:" + NormalizeMergeKey(variant);
		}
		string text = GetDisplayName(item, ThingNameLanguage.English);
		if (string.IsNullOrEmpty(text) || text.StartsWith("LOC: ", StringComparison.OrdinalIgnoreCase))
		{
			text = item.UIData.itemName;
		}
		return NormalizeMergeKey(text);
	}

	private static string NormalizeMergeKey(string value)
	{
		if (string.IsNullOrEmpty(value))
		{
			return "UNKNOWN";
		}
		return string.Join(" ", value.Trim().Split(new char[4] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)).ToUpperInvariant();
	}

	private static int GetCategoryOrder(string category)
	{
		return category switch
		{
			"Special" => 0, 
			"Mystical" => 1, 
			"Food" => 2, 
			"Medicine" => 3, 
			"Containers" => 4, 
			"Survival Tools" => 5, 
			"Luggage" => 6, 
			"Hostile Creatures" => 7, 
			"Natural Hazards" => 8, 
			"Mechanical Traps" => 9, 
			"Hazards" => 10, 
			"Landmarks" => 11, 
			"Player Placed" => 12, 
			"Climbing Gear" => 13, 
			"Mobility" => 14, 
			"Lighting" => 15, 
			"Navigation" => 16, 
			"Weapons and Explosives" => 17, 
			"Creatures" => 18, 
			"Toys and Sports" => 19, 
			_ => 19, 
		};
	}

	private static bool ContainsAny(string value, IEnumerable<string> words)
	{
		return words.Any(value.Contains);
	}

	private static bool IsNamed(Item item, string expectedName)
	{
		if (!string.Equals(((Object)((Component)item).gameObject).name, expectedName, StringComparison.OrdinalIgnoreCase) && !string.Equals(item.UIData.itemName, expectedName, StringComparison.OrdinalIgnoreCase))
		{
			return string.Equals(GetDisplayName(item, ThingNameLanguage.English), expectedName, StringComparison.OrdinalIgnoreCase);
		}
		return true;
	}
}

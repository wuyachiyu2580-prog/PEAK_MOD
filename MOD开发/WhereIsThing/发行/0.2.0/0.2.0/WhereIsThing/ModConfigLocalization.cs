using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace WhereIsThing;

internal static class ModConfigLocalization
{
	private const string ConfigFileName = "com.wuyachiyu.WhereIsThing.cfg";

	private static readonly FieldInfo DescriptionBackingField = typeof(ConfigDescription).GetField("<Description>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic);

	private static bool IsChinese
	{
		get
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			//IL_0007: Invalid comparison between Unknown and I4
			//IL_0009: Unknown result type (might be due to invalid IL or missing references)
			//IL_0010: Invalid comparison between Unknown and I4
			if ((int)LocalizedText.CURRENT_LANGUAGE != 9)
			{
				return (int)LocalizedText.CURRENT_LANGUAGE == 10;
			}
			return true;
		}
	}

	public static void PatchDisplayNames(Harmony harmony)
	{
		ModConfigUiAdapter.Install(harmony, "com.wuyachiyu.WhereIsThing.cfg", "WhereIsThing", (ConfigEntryBase entry) => GetLocalizedConfigText(entry.Definition.Section, entry.Definition.Key), GetLocalizedToken, (string message) =>
		{
			Debug.LogWarning((object)("[WhereIsThing] " + message));
		});
	}

	public static void RefreshVisibleUi()
	{
		ModConfigUiAdapter.RefreshVisibleUi();
	}

	public static void Shutdown()
	{
		ModConfigUiAdapter.Shutdown();
	}

	public static void ApplyLocalizedDescriptions(IEnumerable<ConfigEntryBase> entries)
	{
		if (entries == null)
		{
			return;
		}
		foreach (ConfigEntryBase item in entries.Where((ConfigEntryBase entry) => entry != null))
		{
			if (IsKnownConfigKey(item.Definition.Section, item.Definition.Key))
			{
				SetDescription(item, GetLocalizedDescription(item.Definition.Key));
			}
		}
	}

	private static string GetLocalizedConfigText(string section, string key)
	{
		string canonicalToken = GetCanonicalToken((section == null) ? string.Empty : section.Replace(" ", string.Empty));
		string canonicalToken2 = GetCanonicalToken((key == null) ? string.Empty : key.Replace(" ", string.Empty));
		if (string.IsNullOrEmpty(canonicalToken2))
		{
			return null;
		}
		if (!IsKnownConfigKey(canonicalToken, canonicalToken2))
		{
			return null;
		}
		return GetLocalizedToken(canonicalToken2);
	}

	private static bool IsKnownConfigKey(string section, string key)
	{
		switch (section)
		{
		case "Diagnostics":
			if (!(key == "PhaseTiming") && !(key == "PhaseTimingSeconds"))
			{
				return key == "PhaseTimingOnScan";
			}
			return true;
		case "General":
			switch (key)
			{
			default:
				return key == "ZombieWarningDistance";
			case "Enabled":
			case "ScanKey":
			case "WindowKey":
			case "ScanMode":
			case "DisplayDurationSeconds":
				return true;
			}
		case "Display":
			switch (key)
			{
			default:
				return key == "ShowOwnerNames";
			case "NameLanguage":
			case "MaxDistance":
			case "MapScope":
			case "FontSize":
			case "LabelFont":
			case "ShowOffscreenDirection":
				return true;
			}
		case "Presets":
			switch (key)
			{
			default:
				return key == "ShareMode";
			case "PresetSchemaVersion":
			case "PickupIdentityVersion":
			case "LocalPresets":
			case "ActiveLocalPresetId":
			case "ActiveLocalPresetIds":
			case "RestrictClientPresets":
			case "SelectedSharedPresetId":
				return true;
			}
		case "Selection":
			switch (key)
			{
			default:
				return key == "LocationScopes";
			case "SelectedItemIds":
			case "SelectedLuggage":
			case "SelectedLuggageTypes":
			case "SelectedSceneTargetTypes":
				return true;
			}
		default:
			return false;
		}
	}

	private static string GetCanonicalToken(string value)
	{
		if (string.IsNullOrEmpty(value))
		{
			return null;
		}
		return value switch
		{
			"物品在哪" => "WhereIsThing", 
			"常规" => "General", 
			"蘑菇僵尸预警距离" => "ZombieWarningDistance", 
			"诊断" => "Diagnostics", 
			"限时阶段计时" => "PhaseTiming", 
			"按扫描键开始计时" => "PhaseTimingOnScan", 
			"阶段计时秒数" => "PhaseTimingSeconds", 
			"显示" => "Display", 
			"选择" => "Selection", 
			"预设" => "Presets", 
			"启用MOD" => "Enabled", 
			"扫描快捷键" => "ScanKey", 
			"选择窗口快捷键" => "WindowKey", 
			"显示模式" => "ScanMode", 
			"定时显示秒数" => "DisplayDurationSeconds", 
			"名称语言" => "NameLanguage", 
			"最大距离" => "MaxDistance", 
			"地图范围" => "MapScope", 
			"当前关卡及入口营地" => "CurrentSegment", 
			"整张地图" => "WholeMap", 
			"拾取类型迁移版本" => "PickupIdentityVersion", 
			"标签字号" => "FontSize", 
			"标签字体" => "LabelFont", 
			"屏外方向提示" => "ShowOffscreenDirection", 
			"玩家名" => "ShowOwnerNames", 
			"已选物品ID" => "SelectedItemIds", 
			"兼容行李箱开关" => "SelectedLuggage", 
			"已选行李箱类型" => "SelectedLuggageTypes", 
			"已选场景目标" => "SelectedSceneTargetTypes", 
			"位置范围" => "LocationScopes", 
			"预设版本号" => "PresetSchemaVersion", 
			"本地预设数据" => "LocalPresets", 
			"当前本地预设" => "ActiveLocalPresetId", 
			"启用的本地预设" => "ActiveLocalPresetIds", 
			"客机预设限制" => "RestrictClientPresets", 
			"当前共享预设" => "SelectedSharedPresetId", 
			"房主共享模式" => "ShareMode", 
			"常驻" => "Persistent", 
			"定时" => "Timed", 
			"关闭" => "Off", 
			"仅默认预设" => "BuiltInOnly", 
			"已发布预设" => "PublishedPresets", 
			"跟随游戏" => "Game", 
			"简体中文" => "SimplifiedChinese", 
			"自动" => "Auto", 
			"游戏默认" => "GameDefault", 
			"TMP默认字体" => "TmpDefault", 
			"无" => "None", 
			"地面" => "Ground", 
			"手持" => "Held", 
			"背包" => "Backpack", 
			"行李箱" => "Luggage", 
			_ => value, 
		};
	}

	private static string GetLocalizedToken(string key)
	{
		bool isChinese = IsChinese;
		switch (key)
		{
		case "WhereIsThing":
			if (!isChinese)
			{
				return "WhereIsThing";
			}
			return "物品在哪";
		case "General":
			if (!isChinese)
			{
				return "General";
			}
			return "常规";
		case "ZombieWarningDistance":
			if (!isChinese)
			{
				return "Zombie Warning Distance";
			}
			return "蘑菇僵尸预警距离";
		case "Diagnostics":
			if (!isChinese)
			{
				return "Diagnostics";
			}
			return "诊断";
		case "PhaseTiming":
			if (!isChinese)
			{
				return "Phase Timing";
			}
			return "限时阶段计时";
		case "PhaseTimingOnScan":
			if (!isChinese)
			{
				return "Time Each Scan";
			}
			return "按扫描键开始计时";
		case "PhaseTimingSeconds":
			if (!isChinese)
			{
				return "Phase Timing Seconds";
			}
			return "阶段计时秒数";
		case "Display":
			if (!isChinese)
			{
				return "Display";
			}
			return "显示";
		case "Selection":
			if (!isChinese)
			{
				return "Selection";
			}
			return "选择";
		case "Presets":
			if (!isChinese)
			{
				return "Presets";
			}
			return "预设";
		case "Enabled":
			if (!isChinese)
			{
				return "Enabled";
			}
			return "启用 MOD";
		case "ScanKey":
			if (!isChinese)
			{
				return "Scan Key";
			}
			return "扫描快捷键";
		case "WindowKey":
			if (!isChinese)
			{
				return "Window Key";
			}
			return "选择窗口快捷键";
		case "ScanMode":
			if (!isChinese)
			{
				return "Display Mode";
			}
			return "显示模式";
		case "DisplayDurationSeconds":
			if (!isChinese)
			{
				return "Display Duration";
			}
			return "定时显示秒数";
		case "NameLanguage":
			if (!isChinese)
			{
				return "Name Language";
			}
			return "名称语言";
		case "MaxDistance":
			if (!isChinese)
			{
				return "Max Distance";
			}
			return "最大距离";
		case "FontSize":
			if (!isChinese)
			{
				return "Label Font Size";
			}
			return "标签字号";
		case "LabelFont":
			if (!isChinese)
			{
				return "Label Font";
			}
			return "标签字体";
		case "ShowOffscreenDirection":
			if (!isChinese)
			{
				return "Off-screen Direction";
			}
			return "屏外方向提示";
		case "ShowOwnerNames":
			if (!isChinese)
			{
				return "Player Names";
			}
			return "玩家名";
		case "SelectedItemIds":
			if (!isChinese)
			{
				return "Selected Item IDs";
			}
			return "已选物品 ID";
		case "SelectedLuggage":
			if (!isChinese)
			{
				return "Legacy Luggage Toggle";
			}
			return "兼容行李箱开关";
		case "SelectedLuggageTypes":
			if (!isChinese)
			{
				return "Selected Luggage Types";
			}
			return "已选行李箱类型";
		case "SelectedSceneTargetTypes":
			if (!isChinese)
			{
				return "Selected Scene Targets";
			}
			return "已选场景目标";
		case "LocationScopes":
			if (!isChinese)
			{
				return "Location Scopes";
			}
			return "位置范围";
		case "PresetSchemaVersion":
			if (!isChinese)
			{
				return "Preset Schema Version";
			}
			return "预设版本号";
		case "LocalPresets":
			if (!isChinese)
			{
				return "Local Presets";
			}
			return "本地预设数据";
		case "ActiveLocalPresetId":
			if (!isChinese)
			{
				return "Active Local Preset";
			}
			return "当前本地预设";
		case "ActiveLocalPresetIds":
			if (!isChinese)
			{
				return "Enabled Local Presets";
			}
			return "启用的本地预设";
		case "RestrictClientPresets":
			if (!isChinese)
			{
				return "Restrict Client Presets";
			}
			return "客机预设限制";
		case "SelectedSharedPresetId":
			if (!isChinese)
			{
				return "Selected Shared Preset";
			}
			return "当前共享预设";
		case "ShareMode":
			if (!isChinese)
			{
				return "Share Mode";
			}
			return "房主共享模式";
		case "MushroomZombie":
			if (!isChinese)
			{
				return "Mushroom Zombie";
			}
			return "森蕈僵尸";
		case "Beetle":
			if (!isChinese)
			{
				return "Beetle";
			}
			return "甲虫";
		case "Scorpion":
			if (!isChinese)
			{
				return "Scorpion";
			}
			return "蝎子";
		case "Spider":
			if (!isChinese)
			{
				return "Spider";
			}
			return "蜘蛛";
		case "BeeSwarm":
			if (!isChinese)
			{
				return "Bee Swarm";
			}
			return "蜂群";
		case "Scoutmaster":
			if (!isChinese)
			{
				return "Scoutmaster";
			}
			return "童军领队";
		case "TumbleWeed":
			if (!isChinese)
			{
				return "Tumbleweed";
			}
			return "风滚草";
		case "GhostBall":
			if (!isChinese)
			{
				return "Ghost Ball";
			}
			return "鬼球";
		case "SpikeTrap":
			if (!isChinese)
			{
				return "Spike Trap";
			}
			return "地刺";
		case "Antlion":
			if (!isChinese)
			{
				return "Antlion";
			}
			return "蚁狮";
		case "VenusFlyTrap":
			if (!isChinese)
			{
				return "Venus Flytrap";
			}
			return "捕蝇草";
		case "Tornado":
			if (!isChinese)
			{
				return "Tornado";
			}
			return "龙卷风";
		case "NapberryHypnoOrb":
			if (!isChinese)
			{
				return "Napberry";
			}
			return "晚安莓";
		case "ArrowShooter":
			if (!isChinese)
			{
				return "Arrow Shooter";
			}
			return "箭矢发射器";
		case "MovingSawBlade":
			if (!isChinese)
			{
				return "Moving Sawblade";
			}
			return "移动锯刃";
		case "SpikeRoller":
			if (!isChinese)
			{
				return "Spike Roller";
			}
			return "滚刺机关";
		case "SwingingAxe":
			if (!isChinese)
			{
				return "Swinging Axe";
			}
			return "摆斧机关";
		case "GloomBellTower":
			if (!isChinese)
			{
				return "Gloom Bell Tower";
			}
			return "雾沼钟塔";
		case "Persistent":
			if (!isChinese)
			{
				return "Persistent";
			}
			return "常驻";
		case "Timed":
			if (!isChinese)
			{
				return "Timed";
			}
			return "定时";
		case "Off":
			if (!isChinese)
			{
				return "Off";
			}
			return "关闭";
		case "BuiltInOnly":
			if (!isChinese)
			{
				return "Built-in Only";
			}
			return "仅默认预设";
		case "PublishedPresets":
			if (!isChinese)
			{
				return "Published Presets";
			}
			return "已发布预设";
		case "Game":
			if (!isChinese)
			{
				return "Follow Game";
			}
			return "跟随游戏";
		case "MapScope":
			if (!isChinese)
			{
				return "Map Scope";
			}
			return "地图范围";
		case "CurrentSegment":
			if (!isChinese)
			{
				return "Current Segment and Entry Camp";
			}
			return "当前关卡及入口营地";
		case "WholeMap":
			if (!isChinese)
			{
				return "Whole Map";
			}
			return "整张地图";
		case "PickupIdentityVersion":
			if (!isChinese)
			{
				return "Pickup Identity Version";
			}
			return "拾取类型迁移版本";
		case "English":
			return "English";
		case "SimplifiedChinese":
			if (!isChinese)
			{
				return "Simplified Chinese";
			}
			return "简体中文";
		case "Auto":
			if (!isChinese)
			{
				return "Auto";
			}
			return "自动";
		case "GameDefault":
			if (!isChinese)
			{
				return "Game Default";
			}
			return "游戏默认";
		case "TmpDefault":
			if (!isChinese)
			{
				return "TMP Default";
			}
			return "TMP 默认字体";
		case "KoreanBinggrae":
			return "KoreanBinggrae";
		case "Crazk":
			return "Crazk";
		case "None":
			if (!isChinese)
			{
				return "None";
			}
			return "无";
		case "Ground":
			if (!isChinese)
			{
				return "Ground";
			}
			return "地面";
		case "Held":
			if (!isChinese)
			{
				return "Held";
			}
			return "手持";
		case "Backpack":
			if (!isChinese)
			{
				return "Backpack";
			}
			return "背包";
		case "Luggage":
			if (!isChinese)
			{
				return "Luggage";
			}
			return "行李箱";
		case "Statue":
			if (!isChinese)
			{
				return "Statue";
			}
			return "雕像";
		default:
			return null;
		}
	}

	private static string GetLocalizedDescription(string key)
	{
		bool isChinese = IsChinese;
		switch (key)
		{
		case "PhaseTiming":
			if (!isChinese)
			{
				return "When scanning is active, record one timing window and then switch off. Start a scan with the scan key.";
			}
			return "开启后等待扫描启动，计时一轮后自动关闭。使用扫描键开始扫描。";
		case "PhaseTimingOnScan":
			if (!isChinese)
			{
				return "Each successful scan key press starts timing. Scanning again saves the current report and starts a new window.";
			}
			return "每次按扫描键成功扫描时开始计时。提前再按会保存已有记录并重新计时。";
		case "PhaseTimingSeconds":
			if (!isChinese)
			{
				return "Diagnostic window duration, 30 to 60 seconds. P95 is a histogram upper bound; GC deltas are counts, not pause durations.";
			}
			return "诊断窗口持续 30 至 60 秒。P95 为直方图上界；GC 增量是次数，不是暂停耗时。";
		case "Enabled":
			if (!isChinese)
			{
				return "Enable or disable WhereIsThing.";
			}
			return "启用或关闭 WhereIsThing。";
		case "ScanKey":
			if (!isChinese)
			{
				return "Key used to show the locations of selected targets.";
			}
			return "显示当前已选目标位置的快捷键。";
		case "WindowKey":
			if (!isChinese)
			{
				return "Hold Alt and press this key to open the target selection window.";
			}
			return "按住 Alt 后使用此键打开物品选择窗口。";
		case "ScanMode":
			if (!isChinese)
			{
				return "Keep location labels visible or hide them automatically after a few seconds.";
			}
			return "选择位置标签常驻显示，或在数秒后自动隐藏。";
		case "DisplayDurationSeconds":
			if (!isChinese)
			{
				return "Number of seconds labels remain visible in Timed mode.";
			}
			return "定时模式下标签持续显示的秒数。";
		case "NameLanguage":
			if (!isChinese)
			{
				return "Follow the game language for item names, or force English/Simplified Chinese.";
			}
			return "物品名称跟随游戏语言，或强制使用英文/简体中文。";
		case "MaxDistance":
			if (!isChinese)
			{
				return "Maximum distance within the selected map scope. 0 is unlimited distance, not unlimited map scope.";
			}
			return "所选地图范围内的最大距离，单位米。0 表示不限距离，仍遵守地图范围。";
		case "ZombieWarningDistance":
			if (!isChinese)
			{
				return "Warn when a mushroom zombie comes within this distance in metres. The alert clears when all zombies are more than 5 metres beyond this distance.";
			}
			return "蘑菇僵尸进入此距离时预警，单位为米。所有僵尸离开设定距离 5 米以外后解除。";
		case "MapScope":
			if (!isChinese)
			{
				return "Show the current segment and its entry camp, or the whole map. Maps without valid boundaries use scene hierarchy and a nearby 40m fallback.";
			}
			return "默认只显示当前关卡及入口营地，可切换到整张地图。自定义地图缺少有效关卡边界时，按场景归属和附近 40 米回退。";
		case "PickupIdentityVersion":
			if (!isChinese)
			{
				return "Internal pickup selection migration version. Do not edit manually.";
			}
			return "内部拾取类型迁移版本，请勿手动编辑。";
		case "FontSize":
			if (!isChinese)
			{
				return "Font size used by location and distance labels.";
			}
			return "位置与距离标签的字号。";
		case "LabelFont":
			if (!isChinese)
			{
				return "Choose the label font. Chinese names use an available Chinese-capable game font when needed.";
			}
			return "选择位置标签字体；显示中文时会优先使用已有的中文字体补足缺字。";
		case "ShowOffscreenDirection":
			if (!isChinese)
			{
				return "Show a direction indicator when a target is off-screen.";
			}
			return "目标在屏幕外时显示方向提示。";
		case "ShowOwnerNames":
			if (!isChinese)
			{
				return "Show the placer name after supported labels.";
			}
			return "在支持的目标后显示放置者玩家名。";
		case "SelectedItemIds":
			if (!isChinese)
			{
				return "Item IDs managed by the Alt+C selection window. Do not edit manually.";
			}
			return "由 Alt+C 选择窗口维护的物品 ID，请勿手动编辑。";
		case "SelectedLuggage":
			if (!isChinese)
			{
				return "Legacy compatibility setting. Choose luggage types in the selection window.";
			}
			return "旧版配置兼容项，请使用选择窗口设置行李箱类型。";
		case "SelectedLuggageTypes":
			if (!isChinese)
			{
				return "Luggage types managed by the Alt+C selection window. Do not edit manually.";
			}
			return "由 Alt+C 选择窗口维护的行李箱类型，请勿手动编辑。";
		case "SelectedSceneTargetTypes":
			if (!isChinese)
			{
				return "Scene target types managed by the Alt+C selection window. Do not edit manually.";
			}
			return "由 Alt+C 选择窗口维护的动态危险和钟塔类型，请勿手动编辑。";
		case "LocationScopes":
			if (!isChinese)
			{
				return "Target location scopes. Statue scope shows selected amulet fragments held by scene statues. Luggage scanning is controlled automatically by the luggage types selected in the Alt+C window.";
			}
			return "目标位置范围。雕像范围会显示已选护符在场景雕像手中的碎片；行李箱是否扫描由 Alt+C 窗口中已选的行李箱类型自动控制。";
		case "PresetSchemaVersion":
			if (!isChinese)
			{
				return "Internal preset schema version used by WhereIsThing. Do not edit manually.";
			}
			return "WhereIsThing 内部使用的预设数据版本，请勿手动编辑。";
		case "LocalPresets":
			if (!isChinese)
			{
				return "Serialized local presets managed by WhereIsThing. Do not edit manually.";
			}
			return "WhereIsThing 保存的本地预设内容，请勿手动编辑。";
		case "ActiveLocalPresetId":
			if (!isChinese)
			{
				return "Preset ID currently selected for local use. Do not edit manually.";
			}
			return "当前本地玩家使用的预设 ID，请勿手动编辑。";
		case "ActiveLocalPresetIds":
			if (!isChinese)
			{
				return "Enabled local preset IDs, whose targets are combined. Do not edit manually.";
			}
			return "启用的本地预设 ID，目标合并显示，请勿手动编辑。";
		case "RestrictClientPresets":
			if (!isChinese)
			{
				return "Enabled by default. As a client, use host-shared presets (or fallback presets). Disable to use and edit local presets. This is a local preference, not a host-enforced rule.";
			}
			return "默认开启。作为客机时使用房主共享预设（未共享时使用保底预设）；关闭后可使用和编辑本地预设。这是本地偏好，不是房主强制规则。";
		case "SelectedSharedPresetId":
			if (!isChinese)
			{
				return "Shared preset ID currently selected by this client. Do not edit manually.";
			}
			return "当前客户端选择的共享预设 ID，请勿手动编辑。";
		case "ShareMode":
			if (!isChinese)
			{
				return "Whether the host shares built-in presets or published presets with clients.";
			}
			return "房主是否向客机共享默认预设或已发布预设。";
		default:
			return string.Empty;
		}
	}

	private static void SetDescription(ConfigEntryBase entry, string text)
	{
		if (!ModConfigUiAdapter.Owns(entry, "com.wuyachiyu.WhereIsThing.cfg") || entry.Description == null || DescriptionBackingField == null || string.IsNullOrEmpty(text))
		{
			return;
		}
		try
		{
			DescriptionBackingField.SetValue(entry.Description, text);
		}
		catch (Exception ex)
		{
			Debug.LogWarning((object)("[WhereIsThing] Description localization skipped: " + ex.Message));
		}
	}
}

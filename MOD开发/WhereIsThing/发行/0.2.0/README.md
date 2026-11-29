![141594](https://bee-reg-ab.imagency.cn/p/3ee253f22bdd98f1539ea9fcb7ac9ba4.png)
![141595](https://bee-reg-ab.imagency.cn/p/a3aafb5894408fa1f5bda16726df6594.png)
![141596](https://bee-reg-ab.imagency.cn/p/66d3bfa86df766b77969e0306d9953eb.png)

# WhereIsThing 0.2.0

WhereIsThing places location labels on selected items, luggage, hazards, landmarks, and visible amulet fragments on statues in PEAK.

## 多人预设兼容说明 / Multiplayer compatibility

**0.2.0 只部分放开了房主对预设的限制。** 默认情况下，客机使用房主共享的预设，共享数据不可用时使用内置预设。想在客机使用和编辑自己的预设，可以打开本机的 `BepInEx/config/com.wuyachiyu.WhereIsThing.cfg`，将 `[Presets]` 下的 `RestrictClientPresets` 从 `true` 改为 `false`。这个设置只影响本机。

原有的房主共享功能仍然保留，但可能出现兼容问题，例如房主已发布的自定义预设没有出现在客机列表中。要使用房主列表，房主应选择“共享：已发布预设”并发布该自定义预设，客机保持 `RestrictClientPresets = true`。若仍只看到内置预设，客机可以关闭限制，改用本地预设。

**Clients can now opt out of host preset restrictions.** Joining players use shared presets by default and fall back to built-in presets when shared data is unavailable. Set `RestrictClientPresets = false` under `[Presets]` in your own configuration to use and edit local presets. The setting affects only your client. The original host-sharing feature may have compatibility issues. A published custom preset may be missing from the client’s list.

[![242605](https://bee-reg-ab.imagency.cn/mr/202611/22/6b02d2895a9bd.png)](https://bee-reg-ab.imagency.cn/mr/202611/22/6b02d2895a9bd.png)

## What's new in 0.2.0

- Combine local presets in one scan. A single Napberry selection marks both visible fruit on the plant and fruit that has been picked up.
- Enable threat warnings in the preset window and select Condor or Mushroom Zombie to receive alerts. A condor diving at you or a mushroom zombie within range triggers a red on-screen warning and the lava-rise sound. Warnings default to off. The zombie warning radius defaults to 30 metres and can be changed with `General.ZombieWarningDistance`.
[![242603](https://bee-reg-ab.imagency.cn/mr/202611/22/6b02d288c9b05.png)](https://bee-reg-ab.imagency.cn/mr/202611/22/6b02d288c9b05.png)
[![242604](https://bee-reg-ab.imagency.cn/mr/202611/22/6b02d28905b60.png)](https://bee-reg-ab.imagency.cn/mr/202611/22/6b02d28905b60.png)
- Spike traps, spore clouds and condors reuse scene data across scans. After timed labels expire, the next scan immediately starts looking for scene targets. Press the scan key again while labels are visible to extend their display and keep the current batch moving.

## Installation

Install BepInEx for PEAK, then place `WhereIsThing.dll` in the game's `BepInEx/plugins` folder.

## How to use

The default keys are `Alt+C` for the preset window and `C` to scan. Enable the local presets you want to combine, or choose one preset from the host’s list when using host sharing. Close the window and press the scan key.

The scan range controls in the lower part of the window support:

- Ground items, including terrain-grown mandrakes and medicinal roots
- Held items
- Items inside dropped backpacks
- Amulet fragments shown on statues

Use `Current Segment` to limit labels to the current segment and its entry camp, or `Whole Map` to scan across segments. The maximum-distance setting applies within the selected scope; `0` removes the distance limit, not the segment filter. Carried items are checked at their current position.

Ordinary luggage is grouped into one entry. Expand the luggage section's advanced filters to choose individual regions and loot pools. Ancient, cursed, clown, and trap chests remain separate; revival statues are listed under Landmarks. Existing partial luggage selections are preserved.

Each player controls their own scan range, map scope, display mode, and display duration. The host does not override these personal settings.

## Presets and multiplayer

The four built-in presets are available even when the host does not have WhereIsThing installed:

1. Survival Medical
2. Achievement
3. Ascent 8 amulets
4. Player Placed

Hosts can create, edit, rename, publish, hide, and delete custom presets. To offer a custom preset to clients, publish it and select `Share: Published presets`.

After a master-client switch, clients briefly keep the previous shared presets while waiting for the new host. They fall back to the built-in presets when compatible shared data is unavailable.

## Configuration

The configuration file is `BepInEx/config/com.wuyachiyu.WhereIsThing.cfg`.

- `General.Enabled`: enable or disable the mod. Default: enabled.
- `General.ScanKey`: scan hotkey. Default: `C`.
- `General.WindowKey`: window hotkey used with Alt. Default: `C`.
- `General.ScanMode`: `Persistent` or `Timed`. Default: `Persistent`.
- `General.DisplayDurationSeconds`: label duration in Timed mode. Default: `8` seconds.
- `Display.NameLanguage`: follow the game language, or force English/Simplified Chinese.
- `Display.MapScope`: `CurrentSegment` or `WholeMap`. Default: `CurrentSegment`, including the current segment and its entry camp.
- `Display.MaxDistance`: maximum label distance in metres within the selected map scope. `0` means unlimited distance within that scope. The window slider uses 20-metre steps.
- `Display.FontSize`: label font size.
- `Display.LabelFont`: font used by English labels. Chinese text uses a Chinese-capable game font when needed.
- `Display.ShowOwnerNames`: show player names for supported placed targets when the source can be identified. Default: enabled.
- `Display.ShowOffscreenDirection`: show a direction indicator for targets outside the screen.
- In `[Diagnostics]`, both `PhaseTiming` and `PhaseTimingOnScan` default to `false`. The first enables one timing window. The second starts a window on each scan key press. If you enabled either option for testing, your saved settings carry over when you upgrade. Set both to `false` to turn off timing reports.

PEAKLib.ModConfig is optional. When installed, WhereIsThing provides localized configuration names, descriptions, and enum choices without changing the original configuration keys or values.

## Notes

WhereIsThing only reads existing game objects. It does not create, move, pick up, or modify items, luggage, hazards, landmarks, or statue fragments.

Large presets can create many labels and may reduce frame rate. Selecting only the targets you need is recommended.

On custom maps without usable segment boundaries, objects that cannot be assigned to a segment are limited to the nearby 40 metres in `CurrentSegment` mode. Use `WholeMap` if you need labels beyond that fallback range.

Custom UI text is available in English and Chinese. Other game languages use English fallback text for custom labels, while item names follow the game's available localization.

**Player-name labels are for fun only, not reliable proof of who placed an object.** They depend on the information available to your client and may be missing or incomplete.

- If you join a session in progress, objects placed before you joined may not show a player name, especially mushrooms whose names depend on locally observed throws.
- Some placed objects may show only the item name and distance, without a player name. Magic bean vines do not show a planter name.
- Shelf shrooms, bounce shrooms, and cloud fungus only show a player name when your client can match the spawned object to a single recent throw. Missing or ambiguous records leave the player name blank.


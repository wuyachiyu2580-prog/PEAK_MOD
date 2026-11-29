using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

namespace WhereIsThing;

internal static class FontHelper
{
	private const string ChineseSample = "物品在哪简体中文急救箱绷带药用根茎灵药菇曼德拉草行李箱雕像关卡营地陷阱有毒无毒品种启用停用预设限制";

	private static TMP_FontAsset _cached;

	public static TMP_FontAsset GetChineseCapable()
	{
		if (IsChineseCapable(_cached))
		{
			return _cached;
		}
		try
		{
			TMP_FontAsset val = FindPreferredFont();
			if ((Object)(object)val != (Object)null)
			{
				_cached = val;
				return val;
			}
		}
		catch
		{
		}
		return null;
	}

	public static void InvalidateCache()
	{
		_cached = null;
	}

	public static bool IsChineseCapable(TMP_FontAsset font)
	{
		return IsChineseCapable(font, new HashSet<TMP_FontAsset>());
	}

	public static TMP_FontAsset GetLabelFont(ThingLabelFont choice)
	{
		TMP_FontAsset val = GetFontForChoice(choice);
		if ((Object)(object)val == (Object)null)
		{
			val = GetGameDefaultFont();
		}
		return val;
	}

	private static bool IsChineseCapable(TMP_FontAsset font, HashSet<TMP_FontAsset> visited)
	{
		if ((Object)(object)font == (Object)null || !visited.Add(font))
		{
			return false;
		}
		try
		{
			if (font.HasCharacters("物品在哪简体中文急救箱绷带药用根茎灵药菇曼德拉草行李箱雕像关卡营地陷阱有毒无毒品种启用停用预设限制"))
			{
				return true;
			}
		}
		catch
		{
		}
		if (font.fallbackFontAssetTable == null)
		{
			return false;
		}
		foreach (TMP_FontAsset item in font.fallbackFontAssetTable)
		{
			if ((Object)(object)item != (Object)null && item != font && IsChineseCapable(item, visited))
			{
				return true;
			}
		}
		return false;
	}

	private static TMP_FontAsset FindPreferredFont()
	{
		TMP_FontAsset[] candidateFonts = GetCandidateFonts();
		TMP_FontAsset[] array = candidateFonts;
		foreach (TMP_FontAsset val in array)
		{
			if (IsChineseCapable(val))
			{
				return val;
			}
		}
		array = candidateFonts;
		foreach (TMP_FontAsset val2 in array)
		{
			if ((Object)(object)val2 != (Object)null)
			{
				return val2;
			}
		}
		return null;
	}

	private static TMP_FontAsset GetFontForChoice(ThingLabelFont choice)
	{
		return choice switch
		{
			ThingLabelFont.TmpDefault => TMP_Settings.defaultFontAsset, 
			ThingLabelFont.KoreanBinggrae => FindFontAsset("Korean Binggrae-Bold SDF"), 
			ThingLabelFont.Crazk => FindFontAsset("CRAZK___ SDF"), 
			ThingLabelFont.Auto => GetGameDefaultFont() ?? TMP_Settings.defaultFontAsset, 
			_ => GetGameDefaultFont(), 
		};
	}

	private static TMP_FontAsset GetGameDefaultFont()
	{
		if (!((Object)(object)FontFallbackSwapper.instance == (Object)null))
		{
			return FontFallbackSwapper.instance.mainBaseFont;
		}
		return null;
	}

	private static TMP_FontAsset FindFontAsset(string assetName)
	{
		IEnumerable<TMP_FontAsset> first = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
		IEnumerable<TMP_FontAsset> second;
		try
		{
			second = Resources.LoadAll<TMP_FontAsset>(string.Empty);
		}
		catch
		{
			second = Enumerable.Empty<TMP_FontAsset>();
		}
		return (from font in first.Concat(second)
			where (Object)(object)font != (Object)null
			select font).Distinct().FirstOrDefault((TMP_FontAsset font) => string.Equals(NormalizeFontName(((Object)font).name), NormalizeFontName(assetName), StringComparison.OrdinalIgnoreCase));
	}

	private static string NormalizeFontName(string name)
	{
		if (string.IsNullOrEmpty(name))
		{
			return string.Empty;
		}
		int num = name.IndexOf(" (Clone)", StringComparison.OrdinalIgnoreCase);
		return ((num < 0) ? name : name.Substring(0, num)).Trim();
	}

	private static TMP_FontAsset[] GetCandidateFonts()
	{
		List<TMP_FontAsset> list = new List<TMP_FontAsset>();
		TMP_FontAsset gameDefaultFont = GetGameDefaultFont();
		if ((Object)(object)gameDefaultFont != (Object)null)
		{
			list.Add(gameDefaultFont);
		}
		if ((Object)(object)FontFallbackSwapper.instance != (Object)null)
		{
			if ((Object)(object)FontFallbackSwapper.instance.simplifiedChineseFont != (Object)null)
			{
				list.Add(FontFallbackSwapper.instance.simplifiedChineseFont);
			}
			if ((Object)(object)FontFallbackSwapper.instance.traditionalChineseFont != (Object)null)
			{
				list.Add(FontFallbackSwapper.instance.traditionalChineseFont);
			}
		}
		TextMeshProUGUI val = Object.FindAnyObjectByType<TextMeshProUGUI>();
		if ((Object)(object)val != (Object)null && (Object)(object)((TMP_Text)val).font != (Object)null)
		{
			list.Add(((TMP_Text)val).font);
		}
		if ((Object)(object)TMP_Settings.defaultFontAsset != (Object)null)
		{
			list.Add(TMP_Settings.defaultFontAsset);
		}
		TMP_FontAsset[] array = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
		foreach (TMP_FontAsset val2 in array)
		{
			if ((Object)(object)val2 != (Object)null)
			{
				list.Add(val2);
			}
		}
		return list.Distinct().ToArray();
	}
}

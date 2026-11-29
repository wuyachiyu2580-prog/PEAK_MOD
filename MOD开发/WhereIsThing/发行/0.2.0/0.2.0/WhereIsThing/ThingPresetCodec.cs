using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace WhereIsThing;

internal static class ThingPresetCodec
{
	private const char RecordSeparator = '\n';

	private const char FieldSeparator = '|';

	public static string SerializePresets(IEnumerable<ThingPresetDefinition> presets)
	{
		if (presets == null)
		{
			return string.Empty;
		}
		StringBuilder stringBuilder = new StringBuilder();
		foreach (ThingPresetDefinition preset in presets)
		{
			if (preset != null)
			{
				if (stringBuilder.Length > 0)
				{
					stringBuilder.Append('\n');
				}
				stringBuilder.Append(preset.Id ?? string.Empty);
				stringBuilder.Append('|');
				stringBuilder.Append(EncodeText(preset.Name ?? string.Empty));
				stringBuilder.Append('|');
				stringBuilder.Append(preset.Published ? "1" : "0");
				stringBuilder.Append('|');
				stringBuilder.Append(string.Join(",", (from value in preset.SelectedItemIds
					orderby value
					select value.ToString()).ToArray()));
				stringBuilder.Append('|');
				stringBuilder.Append(string.Join(",", (from value in preset.SelectedLuggageTypes
					orderby (int)value
					select value.ToString()).ToArray()));
				stringBuilder.Append('|');
				stringBuilder.Append(string.Join(",", (from value in preset.SelectedSceneTargetTypes
					orderby (int)value
					select value.ToString()).ToArray()));
			}
		}
		return stringBuilder.ToString();
	}

	public static List<ThingPresetDefinition> DeserializePresets(string payload)
	{
		List<ThingPresetDefinition> list = new List<ThingPresetDefinition>();
		if (string.IsNullOrWhiteSpace(payload))
		{
			return list;
		}
		string[] array = payload.Split(new char[1] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
		for (int i = 0; i < array.Length; i++)
		{
			string[] array2 = array[i].Split('|');
			if (array2.Length < 6)
			{
				continue;
			}
			ThingPresetDefinition thingPresetDefinition = new ThingPresetDefinition(array2[0], DecodeText(array2[1]))
			{
				Published = (array2[2] == "1")
			};
			string[] array3 = array2[3].Split(new char[3] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries);
			for (int j = 0; j < array3.Length; j++)
			{
				if (ushort.TryParse(array3[j], NumberStyles.Integer, CultureInfo.InvariantCulture, out var result))
				{
					thingPresetDefinition.SelectedItemIds.Add(result);
				}
			}
			array3 = array2[4].Split(new char[3] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries);
			for (int j = 0; j < array3.Length; j++)
			{
				if (Enum.TryParse<ThingLuggageType>(array3[j], ignoreCase: true, out var result2) && Enum.IsDefined(typeof(ThingLuggageType), result2))
				{
					thingPresetDefinition.SelectedLuggageTypes.Add(result2);
				}
			}
			array3 = array2[5].Split(new char[3] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries);
			for (int j = 0; j < array3.Length; j++)
			{
				if (Enum.TryParse<ThingSceneTargetType>(array3[j], ignoreCase: true, out var result3) && Enum.IsDefined(typeof(ThingSceneTargetType), result3))
				{
					thingPresetDefinition.SelectedSceneTargetTypes.Add(result3);
				}
			}
			list.Add(thingPresetDefinition);
		}
		return list;
	}

	private static string EncodeText(string value)
	{
		return Convert.ToBase64String(Encoding.UTF8.GetBytes(value ?? string.Empty));
	}

	private static string DecodeText(string value)
	{
		try
		{
			return Encoding.UTF8.GetString(Convert.FromBase64String(value ?? string.Empty));
		}
		catch
		{
			return value ?? string.Empty;
		}
	}
}

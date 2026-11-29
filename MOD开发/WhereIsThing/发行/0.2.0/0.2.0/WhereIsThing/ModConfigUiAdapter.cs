using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace WhereIsThing;

internal static class ModConfigUiAdapter
{
	private const string Guid = "com.github.PEAKModding.PEAKLib.ModConfig";

	private const BindingFlags Members = BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

	private static readonly HashSet<MethodBase> Patched = new HashSet<MethodBase>();

	private static readonly HashSet<string> Warnings = new HashSet<string>();

	private static readonly Dictionary<Tuple<Type, string>, MemberInfo> MemberCache = new Dictionary<Tuple<Type, string>, MemberInfo>();

	private static string _fileName;

	private static string _modName;

	private static Func<ConfigEntryBase, string> _name;

	private static Func<string, string> _token;

	private static Action<string> _warn;

	private static Type _inputCell;

	private static Type _row;

	private static Type _tab;

	private static MonoBehaviour _menu;

	private static Coroutine _refresh;

	internal static void Install(Harmony harmony, string fileName, string modName, Func<ConfigEntryBase, string> name, Func<string, string> token, Action<string> warn)
	{
		_fileName = fileName;
		_modName = modName;
		_name = name;
		_token = token;
		_warn = warn;
		if (harmony == null || !Chainloader.PluginInfos.TryGetValue("com.github.PEAKModding.PEAKLib.ModConfig", out var value) || (Object)(object)((value != null) ? value.Instance : null) == (Object)null)
		{
			return;
		}
		Assembly assembly = ((object)value.Instance).GetType().Assembly;
		foreach (Type item in from t in assembly.GetTypes()
			where t.FullName != null && t.FullName.StartsWith("PEAKLib.ModConfig.SettingOptions.BepInEx", StringComparison.Ordinal) && !t.ContainsGenericParameters && !t.IsAbstract
			select t)
		{
			Patch(harmony, DeclaredImplementation(item, "GetDisplayName", Type.EmptyTypes), "DisplayNamePostfix");
		}
		Type type = assembly.GetType("PEAKLib.ModConfig.Components.ModSettingsMenu") ?? assembly.GetType("PEAKLib.ModConfig.Components.ModdedSettingsMenu");
		if (type == null)
		{
			Warn("menu", "Unsupported ModConfig menu type.");
			return;
		}
		string[] array = new string[4] { "OnEnable", "ShowSettings", "SetSection", "UpdateSectionTabs" };
		foreach (string text in array)
		{
			Patch(harmony, DeclaredImplementation(type, text, (!(text == "SetSection") && !(text == "UpdateSectionTabs")) ? Type.EmptyTypes : new Type[1] { typeof(string) }), "MenuPostfix");
		}
		array = new string[2] { "OnDisable", "OnDestroy" };
		foreach (string name2 in array)
		{
			MethodInfo methodInfo = DeclaredImplementation(type, name2, Type.EmptyTypes);
			if (methodInfo != null)
			{
				Patch(harmony, methodInfo, "MenuClosedPostfix");
			}
		}
		_inputCell = AccessTools.TypeByName("Zorro.Settings.SettingInputUICell");
		_row = AccessTools.TypeByName("SettingsUICell");
		_tab = assembly.GetType("PEAKLib.ModConfig.Components.ModdedTABSButton");
		Type type2 = AccessTools.TypeByName("Zorro.Settings.UI.EnumSettingUI");
		Patch(harmony, DeclaredImplementation(type2, "RefreshText", Type.EmptyTypes), "ControlPostfix");
		foreach (Type item2 in from t in assembly.GetTypes()
			where _inputCell != null && _inputCell.IsAssignableFrom(t) && !t.IsAbstract
			select t)
		{
			foreach (MethodInfo item3 in from m in item2.GetMethods(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
				where m.Name == "Setup" && m.GetParameters().Length == 2
				select m)
			{
				Patch(harmony, item3, "ControlPostfix");
			}
		}
	}

	internal static MethodInfo DeclaredImplementation(Type type, string name, Type[] parameters)
	{
		while (type != null)
		{
			MethodInfo method = type.GetMethod(name, BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, parameters, null);
			if (method != null)
			{
				if (!method.ContainsGenericParameters && !method.IsAbstract)
				{
					return method;
				}
				return null;
			}
			type = type.BaseType;
		}
		return null;
	}

	private static void Patch(Harmony harmony, MethodInfo method, string callback)
	{
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		//IL_0046: Expected Obj, but got Unknown
		if (method == null)
		{
			Warn(callback, "A ModConfig hook is unavailable: " + callback);
		}
		else if (!Patched.Contains(method))
		{
			try
			{
				harmony.Patch((MethodBase)method, (HarmonyMethod)null, new HarmonyMethod(typeof(ModConfigUiAdapter), callback, (Type[])null), (HarmonyMethod)null, (HarmonyMethod)null, (HarmonyMethod)null);
				Patched.Add(method);
			}
			catch (Exception ex)
			{
				Warn(method.ToString(), "ModConfig hook skipped: " + method?.ToString() + ": " + ex.Message);
			}
		}
	}

	internal static bool Owns(ConfigEntryBase entry, string fileName)
	{
		if (((entry != null) ? entry.ConfigFile : null) != null && !string.IsNullOrEmpty(fileName))
		{
			return string.Equals(Path.GetFileName(entry.ConfigFile.ConfigFilePath), fileName, StringComparison.OrdinalIgnoreCase);
		}
		return false;
	}

	internal static ConfigEntryBase Entry(object setting)
	{
		if (setting == null)
		{
			return null;
		}
		Type[] interfaces = setting.GetType().GetInterfaces();
		for (int i = 0; i < interfaces.Length; i++)
		{
			PropertyInfo property = interfaces[i].GetProperty("ConfigBase", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			if (property != null && typeof(ConfigEntryBase).IsAssignableFrom(property.PropertyType))
			{
				object value = property.GetValue(setting, null);
				return (ConfigEntryBase)((value is ConfigEntryBase) ? value : null);
			}
		}
		object obj = Read(setting, "ConfigBase");
		return (ConfigEntryBase)((obj is ConfigEntryBase) ? obj : null);
	}

	private static void DisplayNamePostfix(object __instance, ref string __result)
	{
		try
		{
			ConfigEntryBase val = Entry(__instance);
			if (Owns(val, _fileName))
			{
				string text = _name(val);
				if (!string.IsNullOrEmpty(text))
				{
					__result = text;
				}
			}
		}
		catch (Exception ex)
		{
			Warn("name", ex.Message);
		}
	}

	private static void MenuPostfix(MonoBehaviour __instance, MethodBase __originalMethod)
	{
		if ((Object)(object)_menu != (Object)(object)__instance || __originalMethod.Name == "OnEnable")
		{
			StopRefresh();
		}
		_menu = __instance;
		RefreshVisibleUi();
	}

	private static void MenuClosedPostfix(MonoBehaviour __instance)
	{
		if (!((Object)(object)_menu != (Object)(object)__instance))
		{
			StopRefresh();
			_menu = null;
		}
	}

	internal static void RefreshVisibleUi()
	{
		if ((Object)(object)_menu == (Object)null || !((Behaviour)_menu).isActiveAndEnabled)
		{
			StopRefresh();
			_menu = null;
		}
		else if (_refresh == null)
		{
			_refresh = _menu.StartCoroutine(DeferredRefresh(_menu));
		}
	}

	private static IEnumerator DeferredRefresh(MonoBehaviour owner)
	{
		yield return null;
		try
		{
			if (!((Object)(object)owner == (Object)null) && !((Object)(object)owner != (Object)(object)_menu) && ((Behaviour)owner).isActiveAndEnabled)
			{
				RefreshMenu(owner);
			}
		}
		finally
		{
			if ((Object)(object)owner == (Object)(object)_menu)
			{
				_refresh = null;
			}
		}
	}

	private static void RefreshMenu(MonoBehaviour owner)
	{
		try
		{
			RefreshTabs(owner, "ModTabController", sections: false);
			if (SameMod(Read(owner, "selectedMod") as string, _modName))
			{
				RefreshTabs(owner, "SectionTabController", sections: true);
			}
			object obj = Read(owner, "Content");
			Transform val = (Transform)((obj is Transform) ? obj : null);
			if (!((Object)(object)val == (Object)null) && !(_inputCell == null))
			{
				Component[] componentsInChildren = ((Component)val).GetComponentsInChildren(_inputCell, false);
				for (int i = 0; i < componentsInChildren.Length; i++)
				{
					RefreshControl(componentsInChildren[i]);
				}
			}
		}
		catch (Exception ex)
		{
			Warn("menu-refresh", ex.Message);
		}
	}

	internal static bool SameMod(string category, string modName)
	{
		if (!string.IsNullOrEmpty(category) && !string.IsNullOrEmpty(modName))
		{
			return string.Equals(category.Replace(" ", ""), modName.Replace(" ", ""), StringComparison.OrdinalIgnoreCase);
		}
		return false;
	}

	private static void RefreshTabs(MonoBehaviour menu, string controllerName, bool sections)
	{
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Expected Obj, but got Unknown
		try
		{
			if (_tab == null || !(Read(Read(menu, controllerName), "Tabs") is IEnumerable enumerable))
			{
				return;
			}
			foreach (GameObject item in enumerable)
			{
				GameObject val = item;
				if (!((Object)(object)val == (Object)null))
				{
					Component component = val.GetComponent(_tab);
					string text = Read(component, "category") as string;
					if (sections || SameMod(text, _modName))
					{
						SetText(Read(component, "text"), _token(sections ? text : _modName));
					}
				}
			}
		}
		catch (Exception ex)
		{
			Warn("tabs", ex.Message);
		}
	}

	private static void ControlPostfix(Component __instance)
	{
		RefreshControl(__instance);
	}

	private static void RefreshControl(Component control)
	{
		try
		{
			if ((Object)(object)control == (Object)null || !control.gameObject.activeInHierarchy)
			{
				return;
			}
			object obj = Read(control, "KeySetting") ?? Read(control, "_listeningSetting");
			ConfigEntryBase val = Entry(obj);
			if (!Owns(val, _fileName))
			{
				return;
			}
			if (_row != null)
			{
				Component componentInParent = control.GetComponentInParent(_row);
				if ((Object)(object)componentInParent != (Object)null)
				{
					string text = _name(val);
					if (!string.IsNullOrEmpty(text))
					{
						object obj2 = Read(componentInParent, "localizedText");
						if (obj2 != null)
						{
							Write(obj2, "autoSet", false);
						}
						SetText(Read(componentInParent, "m_text"), text);
					}
				}
			}
			if (!val.SettingType.IsEnum && !(val.Description.AcceptableValues is AcceptableValueList<string>))
			{
				return;
			}
			object obj3 = Read(control, "dropdown");
			if (obj3 == null || !(Read(obj3, "options") is IList list) || !(DeclaredImplementation(obj.GetType(), "GetUnlocalizedChoices", Type.EmptyTypes)?.Invoke(obj, null) is IEnumerable<string> source))
			{
				return;
			}
			string[] array = source.ToArray();
			if (array.Length != list.Count)
			{
				return;
			}
			ApplyOptionText(list, array, _token);
			DeclaredImplementation(obj3.GetType(), "RefreshShownValue", Type.EmptyTypes)?.Invoke(obj3, null);
			if (Read(obj3, "m_Items") is IList list2 && list2.Count == array.Length)
			{
				for (int i = 0; i < list2.Count; i++)
				{
					SetText(Read(list2[i], "text"), Read(list[i], "text") as string);
				}
			}
		}
		catch (Exception ex)
		{
			Warn("control", ex.Message);
		}
	}

	internal static void ApplyOptionText(IList options, string[] raw, Func<string, string> translate)
	{
		if (options != null && raw != null && options.Count == raw.Length)
		{
			for (int i = 0; i < raw.Length; i++)
			{
				SetText(options[i], translate(raw[i]) ?? raw[i]);
			}
		}
	}

	private static void SetText(object target, string text)
	{
		if (target != null && !string.IsNullOrEmpty(text) && !object.Equals(Read(target, "text"), text))
		{
			Write(target, "text", text);
		}
	}

	private static MemberInfo Member(Type type, string name)
	{
		Tuple<Type, string> key = Tuple.Create(type, name);
		if (MemberCache.TryGetValue(key, out var value))
		{
			return value;
		}
		Type type2 = type;
		while (type2 != null)
		{
			value = (MemberInfo)(((object)type2.GetProperty(name, BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)) ?? ((object)type2.GetField(name, BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)));
			if (value != null)
			{
				break;
			}
			type2 = type2.BaseType;
		}
		MemberCache[key] = value;
		return value;
	}

	private static object Read(object target, string name)
	{
		if (target == null)
		{
			return null;
		}
		MemberInfo memberInfo = Member(target.GetType(), name);
		if (!(memberInfo is PropertyInfo propertyInfo))
		{
			return (memberInfo as FieldInfo)?.GetValue(target);
		}
		return propertyInfo.GetValue(target, null);
	}

	private static void Write(object target, string name, object value)
	{
		MemberInfo memberInfo = Member(target.GetType(), name);
		if (memberInfo is PropertyInfo propertyInfo)
		{
			propertyInfo.SetValue(target, value, null);
		}
		else if (memberInfo is FieldInfo fieldInfo)
		{
			fieldInfo.SetValue(target, value);
		}
	}

	private static void StopRefresh()
	{
		if (_refresh != null && _menu != null && (Object)(object)_menu != (Object)null)
		{
			_menu.StopCoroutine(_refresh);
		}
		_refresh = null;
	}

	internal static void Shutdown()
	{
		StopRefresh();
		_menu = null;
		Patched.Clear();
		Warnings.Clear();
		MemberCache.Clear();
		_name = null;
		_token = null;
		_warn = null;
	}

	private static void Warn(string key, string message)
	{
		if (Warnings.Add(key))
		{
			_warn?.Invoke("ModConfig localization: " + message);
		}
	}
}

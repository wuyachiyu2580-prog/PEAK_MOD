using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace WhereIsThing;

internal sealed class ThingPresetPickerWindow
{
	private const float MaxDistanceStep = 20f;

	private const float MaxDistanceMaximum = 500f;

	private TMP_FontAsset _font;

	private readonly GameObject _root;

	private readonly GameObject _cursorWindowObject;

	private readonly MenuWindow _cursorWindow;

	private readonly RectTransform _panelRect;

	private readonly RectTransform _content;

	private readonly TextMeshProUGUI _titleText;

	private readonly TextMeshProUGUI _subtitleText;

	private readonly TextMeshProUGUI _shareModeText;

	private readonly Button _shareModeButton;

	private readonly Button _newButton;

	private readonly TextMeshProUGUI _settingsTitleText;

	private readonly TextMeshProUGUI _scanModeText;

	private readonly TextMeshProUGUI _durationText;

	private readonly Button _durationMinusButton;

	private readonly Button _durationPlusButton;

	private readonly Toggle _ownerNamesToggle;

	private readonly Toggle _threatWarningsToggle;

	private Action<bool> _setThreatWarnings;

	private readonly Slider _maxDistanceSlider;

	private readonly TextMeshProUGUI _maxDistanceText;

	private readonly TextMeshProUGUI _mapScopeText;

	private ThingMapScope _mapScope;

	private Action<ThingMapScope> _setMapScope;

	private readonly Dictionary<ThingLocationScope, Toggle> _scopeToggles = new Dictionary<ThingLocationScope, Toggle>();

	private readonly List<ThingPresetDefinition> _presets = new List<ThingPresetDefinition>();

	private GameObject _renameOverlay;

	private TMP_InputField _renameInput;

	private TextMeshProUGUI _renameTitleText;

	private TextMeshProUGUI _renameErrorText;

	private Func<ThingPresetDefinition, string> _summaryProvider;

	private Action<string> _usePreset;

	private Action<string> _editPreset;

	private Action<string, string> _renamePreset;

	private Action<string> _togglePublished;

	private Action<string> _deletePreset;

	private Action _createPreset;

	private Action<ThingPresetShareMode> _setShareMode;

	private Action<ThingLocationScope, bool> _setScope;

	private Action _cycleScanMode;

	private Action<int> _adjustDisplayDuration;

	private Action<bool> _setShowOwnerNames;

	private Action<float> _setMaxDistance;

	private bool _usingFallbackPresets;

	private bool _allowEditing;

	private bool _isOpen;

	private bool _isRebuilding;

	private bool _previousCursorVisible;

	private CursorLockMode _previousCursorLockState;

	private ThingPresetShareMode _shareMode;

	private ThingLocationScope _scopes;

	private ThingScanMode _scanMode;

	private float _displayDuration;

	private float _maxDistance;

	private bool _showOwnerNames;

	private readonly HashSet<string> _activePresetIds = new HashSet<string>(StringComparer.Ordinal);

	private string _renamingPresetId;

	public bool IsOpen => _isOpen;

	public ThingPresetPickerWindow(Canvas canvas, TMP_FontAsset font)
	{
		//IL_008d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0107: Unknown result type (might be due to invalid IL or missing references)
		//IL_0121: Unknown result type (might be due to invalid IL or missing references)
		//IL_0131: Unknown result type (might be due to invalid IL or missing references)
		//IL_0141: Unknown result type (might be due to invalid IL or missing references)
		//IL_0165: Unknown result type (might be due to invalid IL or missing references)
		//IL_018a: Unknown result type (might be due to invalid IL or missing references)
		//IL_019e: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_01dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ec: Unknown result type (might be due to invalid IL or missing references)
		//IL_01fb: Unknown result type (might be due to invalid IL or missing references)
		//IL_020a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0241: Unknown result type (might be due to invalid IL or missing references)
		//IL_0250: Unknown result type (might be due to invalid IL or missing references)
		//IL_025f: Unknown result type (might be due to invalid IL or missing references)
		//IL_026e: Unknown result type (might be due to invalid IL or missing references)
		//IL_027d: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_02c5: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d0: Expected Obj, but got Unknown
		//IL_0302: Unknown result type (might be due to invalid IL or missing references)
		//IL_0311: Unknown result type (might be due to invalid IL or missing references)
		//IL_031d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0328: Expected Obj, but got Unknown
		//IL_0348: Unknown result type (might be due to invalid IL or missing references)
		//IL_0357: Unknown result type (might be due to invalid IL or missing references)
		//IL_0363: Unknown result type (might be due to invalid IL or missing references)
		//IL_036e: Expected Obj, but got Unknown
		//IL_0392: Unknown result type (might be due to invalid IL or missing references)
		//IL_03a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_03bc: Unknown result type (might be due to invalid IL or missing references)
		//IL_03d1: Unknown result type (might be due to invalid IL or missing references)
		//IL_03f5: Unknown result type (might be due to invalid IL or missing references)
		//IL_0493: Unknown result type (might be due to invalid IL or missing references)
		//IL_04ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_04c7: Unknown result type (might be due to invalid IL or missing references)
		//IL_04d7: Unknown result type (might be due to invalid IL or missing references)
		//IL_04e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_051e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0528: Expected Obj, but got Unknown
		//IL_0586: Unknown result type (might be due to invalid IL or missing references)
		//IL_0595: Unknown result type (might be due to invalid IL or missing references)
		//IL_05a4: Unknown result type (might be due to invalid IL or missing references)
		//IL_05b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_05c2: Unknown result type (might be due to invalid IL or missing references)
		//IL_05ea: Unknown result type (might be due to invalid IL or missing references)
		//IL_05f9: Unknown result type (might be due to invalid IL or missing references)
		//IL_060a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0615: Expected Obj, but got Unknown
		//IL_0636: Unknown result type (might be due to invalid IL or missing references)
		//IL_0645: Unknown result type (might be due to invalid IL or missing references)
		//IL_0651: Unknown result type (might be due to invalid IL or missing references)
		//IL_065c: Expected Obj, but got Unknown
		//IL_0687: Unknown result type (might be due to invalid IL or missing references)
		//IL_0696: Unknown result type (might be due to invalid IL or missing references)
		//IL_06a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_06b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_06c3: Unknown result type (might be due to invalid IL or missing references)
		//IL_06f0: Unknown result type (might be due to invalid IL or missing references)
		//IL_06ff: Unknown result type (might be due to invalid IL or missing references)
		//IL_070b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0716: Expected Obj, but got Unknown
		//IL_073f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0754: Unknown result type (might be due to invalid IL or missing references)
		//IL_0769: Unknown result type (might be due to invalid IL or missing references)
		//IL_077e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0792: Unknown result type (might be due to invalid IL or missing references)
		//IL_07c3: Unknown result type (might be due to invalid IL or missing references)
		//IL_07d2: Unknown result type (might be due to invalid IL or missing references)
		//IL_07e1: Unknown result type (might be due to invalid IL or missing references)
		//IL_07e6: Unknown result type (might be due to invalid IL or missing references)
		//IL_07eb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0814: Unknown result type (might be due to invalid IL or missing references)
		//IL_0823: Unknown result type (might be due to invalid IL or missing references)
		//IL_0832: Unknown result type (might be due to invalid IL or missing references)
		//IL_0841: Unknown result type (might be due to invalid IL or missing references)
		//IL_0880: Unknown result type (might be due to invalid IL or missing references)
		//IL_0895: Unknown result type (might be due to invalid IL or missing references)
		//IL_08aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_08be: Unknown result type (might be due to invalid IL or missing references)
		//IL_0991: Unknown result type (might be due to invalid IL or missing references)
		//IL_09a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_09b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_09bc: Expected Obj, but got Unknown
		//IL_09e4: Unknown result type (might be due to invalid IL or missing references)
		//IL_09e9: Unknown result type (might be due to invalid IL or missing references)
		//IL_09f0: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a01: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a26: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a2b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a2c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a33: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a3b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a50: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a64: Unknown result type (might be due to invalid IL or missing references)
		_font = font;
		_root = CreateRect("WhereIsThingPresetPickerOverlay", ((Component)canvas).transform);
		Stretch(_root.GetComponent<RectTransform>(), 0f, 0f, 0f, 0f);
		Image val = _root.AddComponent<Image>();
		((Graphic)val).color = new Color(0f, 0f, 0f, 0.54f);
		((Graphic)val).raycastTarget = true;
		_cursorWindowObject = CreateRect("WhereIsThingPresetMenuWindow", _root.transform);
		_cursorWindowObject.SetActive(false);
		_cursorWindow = _cursorWindowObject.AddComponent<MenuWindow>();
		GameObject val2 = CreateRect("PresetPickerPanel", _root.transform);
		_panelRect = val2.GetComponent<RectTransform>();
		_panelRect.anchorMin = new Vector2(0.2f, 0.14f);
		_panelRect.anchorMax = new Vector2(0.8f, 0.86f);
		_panelRect.offsetMin = Vector2.zero;
		_panelRect.offsetMax = Vector2.zero;
		((Graphic)val2.AddComponent<Image>()).color = new Color(0.075f, 0.08f, 0.075f, 0.98f);
		Outline val3 = val2.AddComponent<Outline>();
		((Shadow)val3).effectColor = new Color(0.7f, 0.66f, 0.52f, 0.75f);
		((Shadow)val3).effectDistance = new Vector2(2f, 2f);
		_titleText = CreateText(val2.transform, "Title", string.Empty, 22f, (TextAlignmentOptions)513, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(22f, -42f), new Vector2(-22f, -8f), wrap: false, autoSize: true);
		_subtitleText = CreateText(val2.transform, "Subtitle", string.Empty, 12f, (TextAlignmentOptions)513, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(22f, -72f), new Vector2(-22f, -40f), wrap: true, autoSize: true);
		_shareModeText = CreateButton(val2.transform, "ShareMode", new Vector2(22f, -88f), new Vector2(232f, 38f), string.Empty, CycleShareModeInternal);
		_shareModeButton = ((Component)_shareModeText).GetComponentInParent<Button>();
		_newButton = CreateActionButton(val2.transform, "New", ThingUi.NewPreset(), new Vector2(264f, -88f), new Vector2(150f, 38f), CreatePresetInternal, anchorRight: false);
		CreateActionButton(val2.transform, "Close", ThingUi.Close(), new Vector2(-22f, 18f), new Vector2(140f, 38f), Close, anchorRight: true);
		GameObject val4 = CreateRect("Viewport", val2.transform);
		RectTransform component = val4.GetComponent<RectTransform>();
		component.anchorMin = new Vector2(0f, 0f);
		component.anchorMax = new Vector2(1f, 1f);
		component.offsetMin = new Vector2(22f, 180f);
		component.offsetMax = new Vector2(-22f, -132f);
		((Graphic)val4.AddComponent<Image>()).color = new Color(0f, 0f, 0f, 0.18f);
		val4.AddComponent<Mask>().showMaskGraphic = false;
		GameObject val5 = CreateRect("Scroll", val4.transform);
		Stretch(val5.GetComponent<RectTransform>(), 0f, 0f, 0f, 0f);
		ScrollRect val6 = val5.AddComponent<ScrollRect>();
		val6.horizontal = false;
		val6.vertical = true;
		val6.scrollSensitivity = 72f;
		val6.movementType = (MovementType)2;
		val6.viewport = component;
		_content = CreateRect("Content", val5.transform).GetComponent<RectTransform>();
		_content.anchorMin = new Vector2(0f, 1f);
		_content.anchorMax = new Vector2(1f, 1f);
		_content.pivot = new Vector2(0.5f, 1f);
		_content.anchoredPosition = Vector2.zero;
		_content.sizeDelta = Vector2.zero;
		val6.content = _content;
		VerticalLayoutGroup val7 = ((Component)_content).gameObject.AddComponent<VerticalLayoutGroup>();
		((HorizontalOrVerticalLayoutGroup)val7).spacing = 8f;
		((LayoutGroup)val7).padding = new RectOffset(10, 10, 6, 6);
		((HorizontalOrVerticalLayoutGroup)val7).childControlWidth = true;
		((HorizontalOrVerticalLayoutGroup)val7).childControlHeight = true;
		((HorizontalOrVerticalLayoutGroup)val7).childForceExpandWidth = true;
		((HorizontalOrVerticalLayoutGroup)val7).childForceExpandHeight = false;
		ContentSizeFitter val8 = ((Component)_content).gameObject.AddComponent<ContentSizeFitter>();
		val8.horizontalFit = (FitMode)0;
		val8.verticalFit = (FitMode)2;
		_settingsTitleText = CreateText(val2.transform, "SettingsTitle", ThingUi.LocalScanSettings(), 13f, (TextAlignmentOptions)513, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(22f, 98f), new Vector2(-22f, 122f), wrap: false, autoSize: true);
		_scanModeText = CreateButton(val2.transform, "ScanMode", new Vector2(22f, 52f), new Vector2(196f, 36f), string.Empty, CycleScanModeInternal);
		_durationMinusButton = CreateActionButton(val2.transform, "DurationMinus", ThingUi.TimeMinus(), new Vector2(228f, 52f), new Vector2(36f, 36f), () =>
		{
			AdjustDurationInternal(-1);
		}, anchorRight: false);
		_durationText = CreateText(val2.transform, "DurationText", string.Empty, 13f, (TextAlignmentOptions)514, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(270f, 52f), new Vector2(350f, 88f), wrap: false, autoSize: true);
		_durationPlusButton = CreateActionButton(val2.transform, "DurationPlus", ThingUi.TimePlus(), new Vector2(358f, 52f), new Vector2(36f, 36f), () =>
		{
			AdjustDurationInternal(1);
		}, anchorRight: false);
		GameObject val9 = CreateRect("MaxDistanceRow", val2.transform);
		RectTransform component2 = val9.GetComponent<RectTransform>();
		component2.anchorMin = new Vector2(1f, 1f);
		component2.anchorMax = new Vector2(1f, 1f);
		component2.pivot = new Vector2(1f, 0.5f);
		component2.sizeDelta = new Vector2(360f, 36f);
		component2.anchoredPosition = new Vector2(-22f, 52f);
		_maxDistanceText = CreateText(val9.transform, "MaxDistanceText", string.Empty, 12f, (TextAlignmentOptions)513, new Vector2(0f, 0f), new Vector2(0f, 0.5f), new Vector2(0.3f, 1f), Vector2.zero, Vector2.zero, wrap: false, autoSize: true);
		_maxDistanceSlider = CreateSlider(val9.transform, "MaxDistanceSlider", new Vector2(0.3f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, 0f), new Vector2(-4f, 0f), SetMaxDistanceInternal);
		GameObject val10 = CreateRect("ScopeOptions", val2.transform);
		RectTransform component3 = val10.GetComponent<RectTransform>();
		component3.anchorMin = new Vector2(0f, 0f);
		component3.anchorMax = new Vector2(0.78f, 0f);
		component3.offsetMin = new Vector2(22f, 28f);
		component3.offsetMax = new Vector2(-8f, 56f);
		CreateScopeToggle(val10.transform, ThingUi.Ground(), ThingLocationScope.Ground, 0f, 0.2f);
		CreateScopeToggle(val10.transform, ThingUi.Held(), ThingLocationScope.Held, 0.2f, 0.4f);
		CreateScopeToggle(val10.transform, ThingUi.Backpack(), ThingLocationScope.Backpack, 0.4f, 0.6f);
		CreateScopeToggle(val10.transform, ThingUi.Statue(), ThingLocationScope.Statue, 0.6f, 0.8f);
		_ownerNamesToggle = CreateInlineBoolToggle(val10.transform, "OwnerNames", ThingUi.PlayerNames(), 0.8f, 1f, SetOwnerNamesInternal);
		CreateRenameDialog();
		_mapScopeText = CreateButton(val2.transform, "MapScope", new Vector2(22f, 132f), new Vector2(310f, 34f), string.Empty, () =>
		{
			_setMapScope?.Invoke((_mapScope == ThingMapScope.CurrentSegment) ? ThingMapScope.WholeMap : ThingMapScope.CurrentSegment);
		});
		RectTransform component4 = ((Component)((TMP_Text)_mapScopeText).transform.parent).GetComponent<RectTransform>();
		component4.anchorMin = (component4.anchorMax = new Vector2(0f, 0f));
		component4.anchoredPosition = new Vector2(177f, 149f);
		GameObject val12 = CreateRect("ThreatWarningRow", val2.transform);
		RectTransform component5 = val12.GetComponent<RectTransform>();
		component5.anchorMin = (component5.anchorMax = Vector2.zero);
		component5.pivot = Vector2.zero;
		component5.anchoredPosition = new Vector2(342f, 132f);
		component5.sizeDelta = new Vector2(170f, 34f);
		_threatWarningsToggle = CreateInlineBoolToggle(val12.transform, "ThreatWarnings", ThingUi.ThreatWarnings(), 0f, 1f, (bool value) =>
		{
			_setThreatWarnings?.Invoke(value);
		});
		_root.SetActive(false);
	}

	public void RefreshLanguage(TMP_FontAsset font)
	{
		if ((Object)(object)font != (Object)null)
		{
			_font = font;
		}
		TextMeshProUGUI[] componentsInChildren = _root.GetComponentsInChildren<TextMeshProUGUI>(true);
		foreach (TextMeshProUGUI val in componentsInChildren)
		{
			((TMP_Text)val).font = _font;
			string name = ((Object)((TMP_Text)val).transform.parent).name;
			switch (name)
			{
			case "New":
				((TMP_Text)val).text = ThingUi.NewPreset();
				continue;
			case "Close":
				((TMP_Text)val).text = ThingUi.Close();
				continue;
			case "OwnerNames":
				if (((Object)val).name == "Label")
				{
					((TMP_Text)val).text = ThingUi.PlayerNames();
					continue;
				}
				break;
			}
			if (name == "ThreatWarnings" && ((Object)val).name == "Label")
			{
				((TMP_Text)val).text = ThingUi.ThreatWarnings();
				continue;
			}
			switch (name)
			{
			case "Cancel":
				((TMP_Text)val).text = ThingUi.Cancel();
				break;
			case "Save":
				((TMP_Text)val).text = ThingUi.Save();
				break;
			case "NameInput":
				if (((Object)val).name == "Placeholder")
				{
					((TMP_Text)val).text = ThingUi.PresetNamePlaceholder();
				}
				break;
			}
		}
		((TMP_Text)_renameTitleText).text = ThingUi.RenamePresetTitle();
		if (!string.IsNullOrEmpty(((TMP_Text)_renameErrorText).text))
		{
			((TMP_Text)_renameErrorText).text = ThingUi.PresetNameRequired();
		}
		foreach (KeyValuePair<ThingLocationScope, Toggle> scopeToggle in _scopeToggles)
		{
			TextMeshProUGUI componentInChildren = ((Component)scopeToggle.Value).GetComponentInChildren<TextMeshProUGUI>();
			if (!((Object)(object)componentInChildren == (Object)null))
			{
				_003F val2 = componentInChildren;
				string text;
				if (scopeToggle.Key == ThingLocationScope.Ground)
				{
					text = ThingUi.Ground();
				}
				else if (scopeToggle.Key == ThingLocationScope.Held)
				{
					text = ThingUi.Held();
				}
				else
				{
					text = ((scopeToggle.Key == ThingLocationScope.Backpack) ? ThingUi.Backpack() : ThingUi.Statue());
				}
				((TMP_Text)val2).text = text;
			}
		}
		RebuildRows();
		RebuildSettings();
	}

	public void Open(IEnumerable<ThingPresetDefinition> presets, IEnumerable<string> activePresetIds, bool allowEditing, bool usingFallbackPresets, ThingPresetShareMode shareMode, ThingLocationScope scopes, ThingScanMode scanMode, float displayDurationSeconds, float maxDistance, bool showOwnerNames, Func<ThingPresetDefinition, string> summaryProvider, Action<string> usePreset, Action<string> editPreset, Action<string, string> renamePreset, Action<string> togglePublished, Action<string> deletePreset, Action createPreset, Action<ThingPresetShareMode> setShareMode, Action<ThingLocationScope, bool> setScope, Action cycleScanMode, Action<int> adjustDisplayDuration, Action<bool> setShowOwnerNames, Action<float> setMaxDistance, ThingMapScope mapScope, Action<ThingMapScope> setMapScope, bool threatWarnings, Action<bool> setThreatWarnings)
	{
		//IL_019c: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a1: Unknown result type (might be due to invalid IL or missing references)
		_presets.Clear();
		_presets.AddRange((from preset in presets ?? Enumerable.Empty<ThingPresetDefinition>()
			where preset != null
			select preset.Clone()).ToList());
		_activePresetIds.Clear();
		_activePresetIds.UnionWith(activePresetIds ?? Enumerable.Empty<string>());
		_allowEditing = allowEditing;
		_usingFallbackPresets = usingFallbackPresets;
		_shareMode = shareMode;
		_scopes = scopes;
		_scanMode = scanMode;
		_displayDuration = Mathf.Clamp(displayDurationSeconds, 2f, 60f);
		_maxDistance = Mathf.Round(Mathf.Clamp(maxDistance, 0f, 500f) / 20f) * 20f;
		_showOwnerNames = showOwnerNames;
		_summaryProvider = summaryProvider;
		_usePreset = usePreset;
		_editPreset = editPreset;
		_renamePreset = renamePreset;
		_togglePublished = togglePublished;
		_deletePreset = deletePreset;
		_createPreset = createPreset;
		_setShareMode = setShareMode;
		_setScope = setScope;
		_cycleScanMode = cycleScanMode;
		_adjustDisplayDuration = adjustDisplayDuration;
		_setShowOwnerNames = setShowOwnerNames;
		_setMaxDistance = setMaxDistance;
		_mapScope = mapScope;
		_setMapScope = setMapScope;
		_setThreatWarnings = setThreatWarnings;
		_threatWarningsToggle.SetIsOnWithoutNotify(threatWarnings);
		if (!_isOpen)
		{
			_previousCursorVisible = Cursor.visible;
			_previousCursorLockState = Cursor.lockState;
		}
		_isOpen = true;
		_root.SetActive(true);
		CloseRenameDialog();
		RegisterCursorWindow();
		MaintainCursor();
		RebuildRows();
		RebuildSettings();
	}

	public void Tick()
	{
		if (!_isOpen)
		{
			return;
		}
		MaintainCursor();
		if (Input.GetKeyDown((KeyCode)27))
		{
			if ((Object)(object)_renameOverlay != (Object)null && _renameOverlay.activeSelf)
			{
				CloseRenameDialog();
			}
			else
			{
				Close();
			}
		}
	}

	public void MaintainCursor()
	{
		if (_isOpen)
		{
			RegisterCursorWindow();
			Cursor.visible = true;
			Cursor.lockState = (CursorLockMode)0;
		}
	}

	public void Close()
	{
		if (_isOpen)
		{
			RestoreCursor();
			_isOpen = false;
			CloseRenameDialog();
			_root.SetActive(false);
			UnregisterCursorWindow();
		}
	}

	public void Dispose()
	{
		if (_isOpen)
		{
			RestoreCursor();
		}
		_isOpen = false;
		UnregisterCursorWindow();
		if ((Object)(object)_root != (Object)null)
		{
			Object.Destroy((Object)(object)_root);
		}
	}

	private void RebuildRows()
	{
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_0067: Unknown result type (might be due to invalid IL or missing references)
		//IL_0056: Unknown result type (might be due to invalid IL or missing references)
		//IL_009a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0089: Unknown result type (might be due to invalid IL or missing references)
		//IL_0180: Unknown result type (might be due to invalid IL or missing references)
		//IL_018f: Unknown result type (might be due to invalid IL or missing references)
		//IL_019e: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_01bc: Unknown result type (might be due to invalid IL or missing references)
		foreach (Transform item in (Transform)_content)
		{
			Object.Destroy((Object)(object)((Component)item).gameObject);
		}
		_panelRect.anchorMin = (_allowEditing ? new Vector2(0.16f, 0.12f) : new Vector2(0.23f, 0.16f));
		_panelRect.anchorMax = (_allowEditing ? new Vector2(0.84f, 0.88f) : new Vector2(0.77f, 0.84f));
		((TMP_Text)_titleText).text = ThingUi.PresetWindowTitle(_allowEditing);
		((TMP_Text)_subtitleText).text = ThingUi.PresetWindowSubtitle(_allowEditing, _usingFallbackPresets);
		((Component)_shareModeButton).gameObject.SetActive(_allowEditing);
		((Component)_newButton).gameObject.SetActive(_allowEditing);
		((TMP_Text)_shareModeText).text = ThingUi.ShareModeLabel(_shareMode);
		foreach (ThingPresetDefinition preset in _presets)
		{
			AddPresetRow(preset);
		}
		if (_presets.Count == 0)
		{
			CreateText((Transform)(object)_content, "Empty", ThingUi.EmptyPresets(), 14f, (TextAlignmentOptions)514, new Vector2(0f, 1f), new Vector2(0.5f, 1f), new Vector2(1f, 1f), new Vector2(12f, 0f), new Vector2(-12f, -36f), wrap: false, autoSize: true);
		}
	}

	public void RefreshSettings(ThingLocationScope scopes, ThingScanMode scanMode, float duration, float maxDistance, bool showOwnerNames, ThingMapScope mapScope, bool threatWarnings)
	{
		_scopes = scopes;
		_scanMode = scanMode;
		_displayDuration = Mathf.Clamp(duration, 2f, 60f);
		_maxDistance = Mathf.Round(Mathf.Clamp(maxDistance, 0f, 500f) / 20f) * 20f;
		_showOwnerNames = showOwnerNames;
		_mapScope = mapScope;
		_threatWarningsToggle.SetIsOnWithoutNotify(threatWarnings);
		RebuildSettings();
	}

	private void RebuildSettings()
	{
		_isRebuilding = true;
		((TMP_Text)_settingsTitleText).text = ThingUi.LocalScanSettings();
		((TMP_Text)_scanModeText).text = ThingUi.ScanModeLabel(_scanMode, _displayDuration);
		((TMP_Text)_durationText).text = $"{_displayDuration:0}s";
		bool active = _scanMode == ThingScanMode.Timed;
		((Component)_durationText).gameObject.SetActive(active);
		((Component)_durationMinusButton).gameObject.SetActive(active);
		((Component)_durationPlusButton).gameObject.SetActive(active);
		_ownerNamesToggle.isOn = _showOwnerNames;
		_maxDistanceSlider.SetValueWithoutNotify(_maxDistance / 20f);
		((TMP_Text)_maxDistanceText).text = ThingUi.MaxDistanceLabel(_maxDistance);
		((TMP_Text)_mapScopeText).text = ThingUi.MapScopeLabel(_mapScope);
		foreach (KeyValuePair<ThingLocationScope, Toggle> scopeToggle in _scopeToggles)
		{
			scopeToggle.Value.isOn = (_scopes & scopeToggle.Key) != 0;
		}
		_isRebuilding = false;
	}

	private void AddPresetRow(ThingPresetDefinition preset)
	{
		//IL_00c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_0147: Unknown result type (might be due to invalid IL or missing references)
		//IL_0152: Unknown result type (might be due to invalid IL or missing references)
		//IL_0167: Unknown result type (might be due to invalid IL or missing references)
		//IL_017f: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d8: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01fb: Unknown result type (might be due to invalid IL or missing references)
		//IL_023f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0244: Unknown result type (might be due to invalid IL or missing references)
		//IL_0249: Unknown result type (might be due to invalid IL or missing references)
		//IL_024e: Unknown result type (might be due to invalid IL or missing references)
		//IL_025d: Unknown result type (might be due to invalid IL or missing references)
		//IL_028e: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b8: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_02de: Unknown result type (might be due to invalid IL or missing references)
		//IL_034b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0355: Expected Obj, but got Unknown
		//IL_037f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0389: Expected Obj, but got Unknown
		//IL_03ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_03b8: Expected Obj, but got Unknown
		//IL_03eb: Unknown result type (might be due to invalid IL or missing references)
		//IL_03f5: Expected Obj, but got Unknown
		//IL_0414: Unknown result type (might be due to invalid IL or missing references)
		//IL_041e: Expected Obj, but got Unknown
		GameObject val = CreateRect("Preset_" + preset.Id, (Transform)(object)_content);
		LayoutElement val2 = val.AddComponent<LayoutElement>();
		bool flag = _activePresetIds.Contains(preset.Id);
		bool flag2 = ThingPresetFactory.IsBuiltInPresetId(preset.Id);
		val2.minHeight = (_allowEditing ? 82f : 70f);
		val2.preferredHeight = val2.minHeight;
		((Graphic)val.AddComponent<Image>()).color = (flag ? new Color(0.22f, 0.22f, 0.16f, 1f) : new Color(0.12f, 0.12f, 0.1f, 1f));
		int num = 1 + (_allowEditing ? 1 : 0) + ((_allowEditing && !flag2) ? 3 : 0);
		float num2 = 80f + (_allowEditing ? 60f : 0f) + ((_allowEditing && !flag2) ? 188f : 0f) + (float)Mathf.Max(0, num - 1) * 4f;
		GameObject val3 = CreateRect("Info", val.transform);
		RectTransform component = val3.GetComponent<RectTransform>();
		component.anchorMin = Vector2.zero;
		component.anchorMax = Vector2.one;
		component.offsetMin = new Vector2(24f, 8f);
		component.offsetMax = new Vector2(0f - (num2 + 32f), -8f);
		CreateText(val3.transform, "Name", (flag ? "● " : string.Empty) + ThingPresetFactory.GetDisplayName(preset), 15f, (TextAlignmentOptions)513, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -28f), Vector2.zero, wrap: false, autoSize: true);
		CreateText(val3.transform, "Summary", (_summaryProvider == null) ? string.Empty : _summaryProvider(preset), 12f, (TextAlignmentOptions)513, Vector2.zero, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(0f, -30f), wrap: true, autoSize: true);
		GameObject val4 = CreateRect("Actions", val.transform);
		RectTransform component2 = val4.GetComponent<RectTransform>();
		component2.anchorMin = new Vector2(1f, 0.5f);
		component2.anchorMax = new Vector2(1f, 0.5f);
		component2.pivot = new Vector2(1f, 0.5f);
		component2.sizeDelta = new Vector2(num2, 32f);
		component2.anchoredPosition = new Vector2(-18f, 0f);
		HorizontalLayoutGroup val5 = val4.AddComponent<HorizontalLayoutGroup>();
		((HorizontalOrVerticalLayoutGroup)val5).spacing = 4f;
		((HorizontalOrVerticalLayoutGroup)val5).childControlWidth = true;
		((HorizontalOrVerticalLayoutGroup)val5).childControlHeight = true;
		((HorizontalOrVerticalLayoutGroup)val5).childForceExpandWidth = false;
		((HorizontalOrVerticalLayoutGroup)val5).childForceExpandHeight = false;
		((LayoutGroup)val5).childAlignment = (TextAnchor)5;
		CreateLayoutButton(val4.transform, "Use", _allowEditing ? ThingUi.Enable(flag) : ThingUi.Use(flag), 80f, () =>
		{
			if (_usePreset != null)
			{
				_usePreset(preset.Id);
			}
		});
		if (!_allowEditing)
		{
			return;
		}
		CreateLayoutButton(val4.transform, "Edit", ThingUi.Edit(), 60f, () =>
		{
			if (_editPreset != null)
			{
				_editPreset(preset.Id);
			}
		});
		if (!flag2)
		{
			CreateLayoutButton(val4.transform, "Rename", ThingUi.Rename(), 68f, () =>
			{
				OpenRenameDialog(preset);
			});
			CreateLayoutButton(val4.transform, "Publish", preset.Published ? ThingUi.Hide() : ThingUi.Publish(), 60f, () =>
			{
				InvokeAndRefresh(_togglePublished, preset.Id);
			});
			CreateLayoutButton(val4.transform, "Delete", ThingUi.Delete(), 60f, () =>
			{
				InvokeAndRefresh(_deletePreset, preset.Id);
			});
		}
	}

	private void CreateRenameDialog()
	{
		//IL_005f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0096: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e4: Unknown result type (might be due to invalid IL or missing references)
		//IL_0109: Unknown result type (might be due to invalid IL or missing references)
		//IL_011d: Unknown result type (might be due to invalid IL or missing references)
		//IL_014d: Unknown result type (might be due to invalid IL or missing references)
		//IL_015c: Unknown result type (might be due to invalid IL or missing references)
		//IL_016b: Unknown result type (might be due to invalid IL or missing references)
		//IL_017a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0189: Unknown result type (might be due to invalid IL or missing references)
		//IL_01bc: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01fb: Unknown result type (might be due to invalid IL or missing references)
		//IL_020f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0233: Unknown result type (might be due to invalid IL or missing references)
		//IL_0258: Unknown result type (might be due to invalid IL or missing references)
		//IL_025d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0262: Unknown result type (might be due to invalid IL or missing references)
		//IL_0271: Unknown result type (might be due to invalid IL or missing references)
		//IL_0280: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_02c1: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_02f2: Unknown result type (might be due to invalid IL or missing references)
		//IL_037b: Unknown result type (might be due to invalid IL or missing references)
		//IL_038a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0399: Unknown result type (might be due to invalid IL or missing references)
		//IL_03a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_03b7: Unknown result type (might be due to invalid IL or missing references)
		//IL_03e2: Unknown result type (might be due to invalid IL or missing references)
		//IL_0407: Unknown result type (might be due to invalid IL or missing references)
		//IL_0416: Unknown result type (might be due to invalid IL or missing references)
		//IL_0422: Unknown result type (might be due to invalid IL or missing references)
		//IL_042d: Expected Obj, but got Unknown
		//IL_0449: Unknown result type (might be due to invalid IL or missing references)
		//IL_0458: Unknown result type (might be due to invalid IL or missing references)
		//IL_0464: Unknown result type (might be due to invalid IL or missing references)
		//IL_046f: Expected Obj, but got Unknown
		_renameOverlay = CreateRect("RenameOverlay", _root.transform);
		Stretch(_renameOverlay.GetComponent<RectTransform>(), 0f, 0f, 0f, 0f);
		Image val = _renameOverlay.AddComponent<Image>();
		((Graphic)val).color = new Color(0f, 0f, 0f, 0.68f);
		((Graphic)val).raycastTarget = true;
		GameObject val2 = CreateRect("RenamePanel", _renameOverlay.transform);
		RectTransform component = val2.GetComponent<RectTransform>();
		component.anchorMin = new Vector2(0.32f, 0.34f);
		component.anchorMax = new Vector2(0.68f, 0.66f);
		component.offsetMin = Vector2.zero;
		component.offsetMax = Vector2.zero;
		((Graphic)val2.AddComponent<Image>()).color = new Color(0.075f, 0.08f, 0.075f, 1f);
		Outline val3 = val2.AddComponent<Outline>();
		((Shadow)val3).effectColor = new Color(0.7f, 0.66f, 0.52f, 0.75f);
		((Shadow)val3).effectDistance = new Vector2(2f, 2f);
		_renameTitleText = CreateText(val2.transform, "Title", ThingUi.RenamePresetTitle(), 20f, (TextAlignmentOptions)513, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(22f, -48f), new Vector2(-22f, -10f), wrap: false, autoSize: true);
		GameObject val4 = CreateRect("NameInput", val2.transform);
		RectTransform component2 = val4.GetComponent<RectTransform>();
		component2.anchorMin = new Vector2(0f, 1f);
		component2.anchorMax = new Vector2(1f, 1f);
		component2.pivot = new Vector2(0.5f, 1f);
		component2.sizeDelta = new Vector2(-44f, 42f);
		component2.anchoredPosition = new Vector2(0f, -62f);
		((Graphic)val4.AddComponent<Image>()).color = new Color(0.03f, 0.035f, 0.03f, 1f);
		TextMeshProUGUI textComponent = CreateText(val4.transform, "Text", string.Empty, 16f, (TextAlignmentOptions)513, Vector2.zero, Vector2.zero, Vector2.one, new Vector2(12f, 0f), new Vector2(-12f, 0f), wrap: false, autoSize: true);
		TextMeshProUGUI val5 = CreateText(val4.transform, "Placeholder", ThingUi.PresetNamePlaceholder(), 16f, (TextAlignmentOptions)513, Vector2.zero, Vector2.zero, Vector2.one, new Vector2(12f, 0f), new Vector2(-12f, 0f), wrap: false, autoSize: true);
		((Graphic)val5).color = new Color(0.55f, 0.56f, 0.52f, 1f);
		_renameInput = val4.AddComponent<TMP_InputField>();
		_renameInput.textComponent = (TMP_Text)(object)textComponent;
		_renameInput.placeholder = (Graphic)(object)val5;
		_renameInput.lineType = (LineType)0;
		_renameInput.characterLimit = 24;
		((UnityEvent<string>)(object)_renameInput.onSubmit).AddListener((UnityAction<string>)delegate
		{
			ConfirmRename();
		});
		_renameErrorText = CreateText(val2.transform, "Error", string.Empty, 12f, (TextAlignmentOptions)513, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(22f, -130f), new Vector2(-22f, -106f), wrap: false, autoSize: true);
		((Graphic)_renameErrorText).color = new Color(0.95f, 0.48f, 0.4f, 1f);
		CreateActionButton(val2.transform, "Cancel", ThingUi.Cancel(), new Vector2(-152f, 18f), new Vector2(120f, 36f), CloseRenameDialog, anchorRight: true);
		CreateActionButton(val2.transform, "Save", ThingUi.Save(), new Vector2(-22f, 18f), new Vector2(120f, 36f), ConfirmRename, anchorRight: true);
		_renameOverlay.SetActive(false);
	}

	private void OpenRenameDialog(ThingPresetDefinition preset)
	{
		if (_allowEditing && preset != null && !ThingPresetFactory.IsBuiltInPresetId(preset.Id) && _renamePreset != null)
		{
			_renamingPresetId = preset.Id;
			((TMP_Text)_renameTitleText).text = ThingUi.RenamePresetTitle();
			_renameInput.text = preset.Name ?? string.Empty;
			((TMP_Text)_renameErrorText).text = string.Empty;
			_renameOverlay.SetActive(true);
			_renameOverlay.transform.SetAsLastSibling();
			_renameInput.ActivateInputField();
			_renameInput.MoveTextEnd(false);
		}
	}

	private void ConfirmRename()
	{
		if ((Object)(object)_renameOverlay == (Object)null || !_renameOverlay.activeSelf)
		{
			return;
		}
		string text = (_renameInput.text ?? string.Empty).Trim();
		if (string.IsNullOrWhiteSpace(text))
		{
			((TMP_Text)_renameErrorText).text = ThingUi.PresetNameRequired();
			_renameInput.ActivateInputField();
			return;
		}
		string renamingPresetId = _renamingPresetId;
		CloseRenameDialog();
		if (_renamePreset != null)
		{
			_renamePreset(renamingPresetId, text);
		}
	}

	private void CloseRenameDialog()
	{
		_renamingPresetId = string.Empty;
		if ((Object)(object)_renameErrorText != (Object)null)
		{
			((TMP_Text)_renameErrorText).text = string.Empty;
		}
		if ((Object)(object)_renameOverlay != (Object)null)
		{
			_renameOverlay.SetActive(false);
		}
	}

	private void InvokeAndRefresh(Action<string> action, string presetId)
	{
		action?.Invoke(presetId);
	}

	private void CreatePresetInternal()
	{
		if (_createPreset != null)
		{
			_createPreset();
		}
	}

	private void CycleShareModeInternal()
	{
		if (_allowEditing && _setShareMode != null)
		{
			ThingPresetShareMode obj = ((_shareMode == ThingPresetShareMode.Off) ? ThingPresetShareMode.BuiltInOnly : ((_shareMode == ThingPresetShareMode.BuiltInOnly) ? ThingPresetShareMode.PublishedPresets : ThingPresetShareMode.Off));
			_setShareMode(obj);
		}
	}

	private void CycleScanModeInternal()
	{
		if (_cycleScanMode != null)
		{
			_cycleScanMode();
		}
	}

	private void AdjustDurationInternal(int delta)
	{
		if (_adjustDisplayDuration != null)
		{
			_adjustDisplayDuration(delta);
		}
	}

	private void SetScopeInternal(ThingLocationScope scope, bool value)
	{
		if (!_isRebuilding && _setScope != null)
		{
			_setScope(scope, value);
		}
	}

	private void SetOwnerNamesInternal(bool value)
	{
		if (!_isRebuilding && _setShowOwnerNames != null)
		{
			_setShowOwnerNames(value);
		}
	}

	private void SetMaxDistanceInternal(float value)
	{
		if (!_isRebuilding && _setMaxDistance != null)
		{
			float num = Mathf.Round(Mathf.Clamp(value, 0f, 25f)) * 20f;
			_maxDistanceSlider.SetValueWithoutNotify(num / 20f);
			_setMaxDistance(num);
		}
	}

	private void RegisterCursorWindow()
	{
		if (!((Object)(object)_cursorWindow == (Object)null) && !MenuWindow.AllActiveWindows.Contains(_cursorWindow))
		{
			MenuWindow.AllActiveWindows.Add(_cursorWindow);
			if ((Object)(object)GUIManager.instance != (Object)null)
			{
				GUIManager.instance.UpdateWindowStatus();
			}
		}
	}

	private void UnregisterCursorWindow()
	{
		if ((Object)(object)_cursorWindow != (Object)null && MenuWindow.AllActiveWindows.Remove(_cursorWindow) && (Object)(object)GUIManager.instance != (Object)null)
		{
			GUIManager.instance.UpdateWindowStatus();
		}
	}

	private void RestoreCursor()
	{
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		Cursor.visible = _previousCursorVisible;
		Cursor.lockState = _previousCursorLockState;
	}

	private Toggle CreateScopeToggle(Transform parent, string label, ThingLocationScope scope, float anchorMinX, float anchorMaxX)
	{
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		//IL_0056: Unknown result type (might be due to invalid IL or missing references)
		//IL_006b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0075: Unknown result type (might be due to invalid IL or missing references)
		//IL_009b: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00db: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f0: Unknown result type (might be due to invalid IL or missing references)
		//IL_0104: Unknown result type (might be due to invalid IL or missing references)
		//IL_0129: Unknown result type (might be due to invalid IL or missing references)
		//IL_0184: Unknown result type (might be due to invalid IL or missing references)
		//IL_0193: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c0: Unknown result type (might be due to invalid IL or missing references)
		GameObject val = CreateRect("Scope_" + scope, parent);
		RectTransform component = val.GetComponent<RectTransform>();
		component.anchorMin = new Vector2(anchorMinX, 0f);
		component.anchorMax = new Vector2(anchorMaxX, 1f);
		component.sizeDelta = new Vector2(-8f, 0f);
		component.anchoredPosition = Vector2.zero;
		Image val2 = val.AddComponent<Image>();
		((Graphic)val2).color = new Color(0.2f, 0.2f, 0.18f, 1f);
		GameObject val3 = CreateRect("Checkmark", val.transform);
		RectTransform component2 = val3.GetComponent<RectTransform>();
		component2.anchorMin = new Vector2(0f, 0.5f);
		component2.anchorMax = new Vector2(0f, 0.5f);
		component2.sizeDelta = new Vector2(18f, 18f);
		component2.anchoredPosition = new Vector2(12f, 0f);
		Image val4 = val3.AddComponent<Image>();
		((Graphic)val4).color = new Color(0.85f, 0.72f, 0.28f, 1f);
		Toggle val5 = val.AddComponent<Toggle>();
		((Selectable)val5).targetGraphic = (Graphic)(object)val2;
		val5.graphic = (Graphic)(object)val4;
		((UnityEvent<bool>)(object)val5.onValueChanged).AddListener((UnityAction<bool>)((bool value) =>
		{
			SetScopeInternal(scope, value);
		}));
		CreateText(val.transform, "Label", label, 12f, (TextAlignmentOptions)513, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(30f, 0f), new Vector2(-4f, 0f), wrap: false, autoSize: true);
		_scopeToggles[scope] = val5;
		return val5;
	}

	private Toggle CreateInlineBoolToggle(Transform parent, string name, string label, float anchorMinX, float anchorMaxX, Action<bool> onValueChanged)
	{
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		//IL_004b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0055: Unknown result type (might be due to invalid IL or missing references)
		//IL_007b: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e4: Unknown result type (might be due to invalid IL or missing references)
		//IL_0109: Unknown result type (might be due to invalid IL or missing references)
		//IL_015f: Unknown result type (might be due to invalid IL or missing references)
		//IL_016e: Unknown result type (might be due to invalid IL or missing references)
		//IL_017d: Unknown result type (might be due to invalid IL or missing references)
		//IL_018c: Unknown result type (might be due to invalid IL or missing references)
		//IL_019b: Unknown result type (might be due to invalid IL or missing references)
		GameObject val = CreateRect(name, parent);
		RectTransform component = val.GetComponent<RectTransform>();
		component.anchorMin = new Vector2(anchorMinX, 0f);
		component.anchorMax = new Vector2(anchorMaxX, 1f);
		component.sizeDelta = new Vector2(-8f, 0f);
		component.anchoredPosition = Vector2.zero;
		Image val2 = val.AddComponent<Image>();
		((Graphic)val2).color = new Color(0.2f, 0.2f, 0.18f, 1f);
		GameObject val3 = CreateRect("Checkmark", val.transform);
		RectTransform component2 = val3.GetComponent<RectTransform>();
		component2.anchorMin = new Vector2(0f, 0.5f);
		component2.anchorMax = new Vector2(0f, 0.5f);
		component2.sizeDelta = new Vector2(18f, 18f);
		component2.anchoredPosition = new Vector2(12f, 0f);
		Image val4 = val3.AddComponent<Image>();
		((Graphic)val4).color = new Color(0.85f, 0.72f, 0.28f, 1f);
		Toggle val5 = val.AddComponent<Toggle>();
		((Selectable)val5).targetGraphic = (Graphic)(object)val2;
		val5.graphic = (Graphic)(object)val4;
		((UnityEvent<bool>)(object)val5.onValueChanged).AddListener((UnityAction<bool>)((bool value) =>
		{
			onValueChanged(value);
		}));
		CreateText(val.transform, "Label", label, 12f, (TextAlignmentOptions)513, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(30f, 0f), new Vector2(-4f, 0f), wrap: false, autoSize: true);
		return val5;
	}

	private Slider CreateSlider(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax, Action<float> onValueChanged)
	{
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
		//IL_003d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_0053: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Unknown result type (might be due to invalid IL or missing references)
		//IL_007c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e6: Unknown result type (might be due to invalid IL or missing references)
		//IL_0108: Unknown result type (might be due to invalid IL or missing references)
		//IL_0113: Unknown result type (might be due to invalid IL or missing references)
		//IL_011e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0129: Unknown result type (might be due to invalid IL or missing references)
		//IL_014c: Unknown result type (might be due to invalid IL or missing references)
		//IL_017a: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a1: Unknown result type (might be due to invalid IL or missing references)
		GameObject val = CreateRect(name, parent);
		RectTransform component = val.GetComponent<RectTransform>();
		component.anchorMin = anchorMin;
		component.anchorMax = anchorMax;
		component.offsetMin = offsetMin + new Vector2(0f, -10f);
		component.offsetMax = offsetMax + new Vector2(0f, 10f);
		((Graphic)val.AddComponent<Image>()).color = new Color(0.2f, 0.2f, 0.18f, 1f);
		GameObject val2 = CreateRect("FillArea", val.transform);
		RectTransform component2 = val2.GetComponent<RectTransform>();
		component2.anchorMin = new Vector2(0f, 0.25f);
		component2.anchorMax = new Vector2(1f, 0.75f);
		component2.offsetMin = new Vector2(8f, 0f);
		component2.offsetMax = new Vector2(-8f, 0f);
		GameObject val3 = CreateRect("Fill", val2.transform);
		RectTransform component3 = val3.GetComponent<RectTransform>();
		component3.anchorMin = Vector2.zero;
		component3.anchorMax = Vector2.one;
		component3.offsetMin = Vector2.zero;
		component3.offsetMax = Vector2.zero;
		((Graphic)val3.AddComponent<Image>()).color = new Color(0.85f, 0.72f, 0.28f, 1f);
		GameObject val4 = CreateRect("Handle", val.transform);
		RectTransform component4 = val4.GetComponent<RectTransform>();
		component4.sizeDelta = new Vector2(18f, 28f);
		Image val5 = val4.AddComponent<Image>();
		((Graphic)val5).color = new Color(0.92f, 0.9f, 0.82f, 1f);
		Slider val6 = val.AddComponent<Slider>();
		val6.minValue = 0f;
		val6.maxValue = 25f;
		val6.wholeNumbers = true;
		val6.direction = (Direction)0;
		val6.fillRect = component3;
		val6.handleRect = component4;
		((Selectable)val6).targetGraphic = (Graphic)(object)val5;
		if (onValueChanged != null)
		{
			((UnityEvent<float>)(object)val6.onValueChanged).AddListener((UnityAction<float>)((float value) =>
			{
				onValueChanged(value);
			}));
		}
		return val6;
	}

	private TextMeshProUGUI CreateLayoutButton(Transform parent, string name, string label, float preferredWidth, UnityAction action)
	{
		//IL_004f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0089: Unknown result type (might be due to invalid IL or missing references)
		//IL_0098: Unknown result type (might be due to invalid IL or missing references)
		//IL_009d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a7: Unknown result type (might be due to invalid IL or missing references)
		GameObject val = CreateRect(name, parent);
		LayoutElement val2 = val.AddComponent<LayoutElement>();
		val2.minWidth = preferredWidth;
		val2.preferredWidth = preferredWidth;
		val2.minHeight = 28f;
		val2.preferredHeight = 28f;
		Image val3 = val.AddComponent<Image>();
		((Graphic)val3).color = new Color(0.2f, 0.2f, 0.18f, 1f);
		Button val4 = val.AddComponent<Button>();
		((Selectable)val4).targetGraphic = (Graphic)(object)val3;
		((UnityEvent)val4.onClick).AddListener(action);
		return CreateText(val.transform, "Text", label, 11f, (TextAlignmentOptions)514, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.one, Vector2.zero, Vector2.zero, wrap: false, autoSize: true);
	}

	private TextMeshProUGUI CreateButton(Transform parent, string name, Vector2 position, Vector2 size, string text, UnityAction action, bool anchorRight = false)
	{
		//IL_007f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0094: Unknown result type (might be due to invalid IL or missing references)
		//IL_009f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c8: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		//IL_004c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		//IL_005a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0068: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ee: Unknown result type (might be due to invalid IL or missing references)
		//IL_0133: Unknown result type (might be due to invalid IL or missing references)
		//IL_0142: Unknown result type (might be due to invalid IL or missing references)
		//IL_0151: Unknown result type (might be due to invalid IL or missing references)
		//IL_0156: Unknown result type (might be due to invalid IL or missing references)
		//IL_015b: Unknown result type (might be due to invalid IL or missing references)
		GameObject val = CreateRect(name, parent);
		RectTransform component = val.GetComponent<RectTransform>();
		if (anchorRight)
		{
			component.anchorMin = new Vector2(1f, 1f);
			component.anchorMax = new Vector2(1f, 1f);
			component.sizeDelta = size;
			component.anchoredPosition = new Vector2(position.x + size.x, position.y - size.y * 0.5f);
		}
		else
		{
			component.anchorMin = new Vector2(0f, 1f);
			component.anchorMax = new Vector2(0f, 1f);
			component.sizeDelta = size;
			component.anchoredPosition = position + new Vector2(size.x * 0.5f, (0f - size.y) * 0.5f);
		}
		Image val2 = val.AddComponent<Image>();
		((Graphic)val2).color = new Color(0.2f, 0.2f, 0.18f, 1f);
		Button val3 = val.AddComponent<Button>();
		((Selectable)val3).targetGraphic = (Graphic)(object)val2;
		((UnityEvent)val3.onClick).AddListener(action);
		return CreateText(val.transform, "Text", text, 12f, (TextAlignmentOptions)514, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, wrap: false, autoSize: true);
	}

	private Button CreateActionButton(Transform parent, string name, string text, Vector2 position, Vector2 size, UnityAction action, bool anchorRight)
	{
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0066: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0072: Unknown result type (might be due to invalid IL or missing references)
		//IL_0079: Unknown result type (might be due to invalid IL or missing references)
		//IL_0087: Unknown result type (might be due to invalid IL or missing references)
		//IL_008e: Unknown result type (might be due to invalid IL or missing references)
		//IL_009c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f1: Unknown result type (might be due to invalid IL or missing references)
		//IL_0136: Unknown result type (might be due to invalid IL or missing references)
		//IL_0145: Unknown result type (might be due to invalid IL or missing references)
		//IL_0154: Unknown result type (might be due to invalid IL or missing references)
		//IL_0159: Unknown result type (might be due to invalid IL or missing references)
		//IL_015e: Unknown result type (might be due to invalid IL or missing references)
		GameObject val = CreateRect(name, parent);
		RectTransform component = val.GetComponent<RectTransform>();
		component.anchorMin = new Vector2(anchorRight ? 1f : 0f, anchorRight ? 0f : 1f);
		component.anchorMax = new Vector2(anchorRight ? 1f : 0f, anchorRight ? 0f : 1f);
		component.sizeDelta = size;
		if (anchorRight)
		{
			component.anchoredPosition = new Vector2(position.x - size.x * 0.5f, position.y + size.y * 0.5f);
		}
		else
		{
			component.anchoredPosition = position + new Vector2(size.x * 0.5f, (0f - size.y) * 0.5f);
		}
		Image val2 = val.AddComponent<Image>();
		((Graphic)val2).color = new Color(0.2f, 0.2f, 0.18f, 1f);
		Button val3 = val.AddComponent<Button>();
		((Selectable)val3).targetGraphic = (Graphic)(object)val2;
		((UnityEvent)val3.onClick).AddListener(action);
		CreateText(val.transform, "Text", text, 13f, (TextAlignmentOptions)514, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, wrap: false, autoSize: true);
		return val3;
	}

	private TextMeshProUGUI CreateText(Transform parent, string name, string value, float size, TextAlignmentOptions alignment, Vector2 anchorMin, Vector2 pivot, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax, bool wrap, bool autoSize)
	{
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		//IL_005e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0081: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fe: Unknown result type (might be due to invalid IL or missing references)
		GameObject val = CreateRect(name, parent);
		RectTransform component = val.GetComponent<RectTransform>();
		component.anchorMin = anchorMin;
		component.anchorMax = anchorMax;
		component.pivot = pivot;
		component.offsetMin = offsetMin;
		component.offsetMax = offsetMax;
		TextMeshProUGUI val2 = val.AddComponent<TextMeshProUGUI>();
		((TMP_Text)val2).font = _font;
		((TMP_Text)val2).fontSize = Mathf.Clamp(size, 8f, 24f);
		((TMP_Text)val2).alignment = alignment;
		((TMP_Text)val2).text = value;
		((Graphic)val2).color = new Color(0.9f, 0.88f, 0.8f, 1f);
		((Graphic)val2).raycastTarget = false;
		((TMP_Text)val2).enableAutoSizing = autoSize;
		if (autoSize)
		{
			((TMP_Text)val2).fontSizeMin = Mathf.Max(9f, size - 4f);
			((TMP_Text)val2).fontSizeMax = Mathf.Clamp(size, 9f, 24f);
		}
		((TMP_Text)val2).textWrappingMode = (TextWrappingModes)(wrap ? 1 : 0);
		((TMP_Text)val2).overflowMode = (TextOverflowModes)((!wrap) ? 1 : 3);
		((TMP_Text)val2).margin = new Vector4(4f, 0f, 4f, 0f);
		return val2;
	}

	private static GameObject CreateRect(string name, Transform parent)
	{
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_002e: Expected Obj, but got Unknown
		GameObject val = new GameObject(name, new Type[1] { typeof(RectTransform) });
		val.transform.SetParent(parent, false);
		val.layer = 5;
		return val;
	}

	private static void Stretch(RectTransform rect, float left, float bottom, float right, float top)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		rect.anchorMin = Vector2.zero;
		rect.anchorMax = Vector2.one;
		rect.offsetMin = new Vector2(left, bottom);
		rect.offsetMax = new Vector2(0f - right, 0f - top);
	}
}

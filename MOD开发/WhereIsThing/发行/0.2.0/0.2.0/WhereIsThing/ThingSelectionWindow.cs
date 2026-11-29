using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace WhereIsThing;

internal sealed class ThingSelectionWindow
{
	private const float MinCellWidth = 220f;

	private const float CellHeight = 48f;

	private const float CellSpacing = 6f;

	private TMP_FontAsset _font;

	private readonly Action<HashSet<ushort>, HashSet<ThingLuggageType>, HashSet<ThingSceneTargetType>, ThingNameLanguage> _apply;

	private readonly Action _cancel;

	private readonly GameObject _root;

	private readonly GameObject _cursorWindowObject;

	private readonly MenuWindow _cursorWindow;

	private readonly RectTransform _viewport;

	private readonly RectTransform _content;

	private readonly TextMeshProUGUI _languageButtonText;

	private readonly TextMeshProUGUI _categoryButtonText;

	private readonly TextMeshProUGUI _countText;

	private readonly TextMeshProUGUI _emptyText;

	private readonly TMP_InputField _searchInput;

	private readonly Toggle _selectedOnlyToggle;

	private readonly List<ThingTargetDefinition> _catalog = new List<ThingTargetDefinition>();

	private readonly List<ThingTargetDefinition> _visibleDefinitions = new List<ThingTargetDefinition>();

	private HashSet<ushort> _workingSelection = new HashSet<ushort>();

	private ThingNameLanguage _workingLanguage;

	private string _workingCategory = "All";

	private HashSet<ThingLuggageType> _workingLuggageTypes = new HashSet<ThingLuggageType>();

	private HashSet<ThingSceneTargetType> _workingSceneTargetTypes = new HashSet<ThingSceneTargetType>();

	private bool _selectedOnly;

	private bool _advancedLuggage;

	private readonly ThingTargetDefinition _ordinaryLuggage = ThingTargetDefinition.CreateOrdinaryLuggage();

	private bool _isOpen;

	private bool _isRebuilding;

	private float _lastListWidth = -1f;

	private bool _previousCursorVisible;

	private CursorLockMode _previousCursorLockState;

	public bool IsOpen => _isOpen;

	public ThingSelectionWindow(Canvas canvas, TMP_FontAsset font, Action<HashSet<ushort>, HashSet<ThingLuggageType>, HashSet<ThingSceneTargetType>, ThingNameLanguage> apply, Action cancel)
	{
		//IL_00ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_013d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0152: Unknown result type (might be due to invalid IL or missing references)
		//IL_015d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0167: Unknown result type (might be due to invalid IL or missing references)
		//IL_018b: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c4: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f3: Unknown result type (might be due to invalid IL or missing references)
		//IL_0202: Unknown result type (might be due to invalid IL or missing references)
		//IL_0211: Unknown result type (might be due to invalid IL or missing references)
		//IL_0220: Unknown result type (might be due to invalid IL or missing references)
		//IL_022f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0261: Unknown result type (might be due to invalid IL or missing references)
		//IL_0270: Unknown result type (might be due to invalid IL or missing references)
		//IL_027f: Unknown result type (might be due to invalid IL or missing references)
		//IL_028e: Unknown result type (might be due to invalid IL or missing references)
		//IL_029d: Unknown result type (might be due to invalid IL or missing references)
		//IL_02c1: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e1: Unknown result type (might be due to invalid IL or missing references)
		//IL_02eb: Expected Obj, but got Unknown
		//IL_0307: Unknown result type (might be due to invalid IL or missing references)
		//IL_0316: Unknown result type (might be due to invalid IL or missing references)
		//IL_0327: Unknown result type (might be due to invalid IL or missing references)
		//IL_0331: Expected Obj, but got Unknown
		//IL_034d: Unknown result type (might be due to invalid IL or missing references)
		//IL_035c: Unknown result type (might be due to invalid IL or missing references)
		//IL_03a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_03b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_03c1: Unknown result type (might be due to invalid IL or missing references)
		//IL_03d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_03df: Unknown result type (might be due to invalid IL or missing references)
		//IL_041d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0437: Unknown result type (might be due to invalid IL or missing references)
		//IL_0451: Unknown result type (might be due to invalid IL or missing references)
		//IL_046b: Unknown result type (might be due to invalid IL or missing references)
		//IL_048f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0532: Unknown result type (might be due to invalid IL or missing references)
		//IL_054c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0566: Unknown result type (might be due to invalid IL or missing references)
		//IL_0576: Unknown result type (might be due to invalid IL or missing references)
		//IL_0590: Unknown result type (might be due to invalid IL or missing references)
		//IL_05c5: Unknown result type (might be due to invalid IL or missing references)
		//IL_05cf: Expected Obj, but got Unknown
		//IL_062d: Unknown result type (might be due to invalid IL or missing references)
		//IL_063c: Unknown result type (might be due to invalid IL or missing references)
		//IL_064b: Unknown result type (might be due to invalid IL or missing references)
		//IL_065a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0669: Unknown result type (might be due to invalid IL or missing references)
		//IL_0694: Unknown result type (might be due to invalid IL or missing references)
		//IL_06b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_06c8: Unknown result type (might be due to invalid IL or missing references)
		//IL_06d4: Unknown result type (might be due to invalid IL or missing references)
		//IL_06de: Expected Obj, but got Unknown
		//IL_06fa: Unknown result type (might be due to invalid IL or missing references)
		//IL_0709: Unknown result type (might be due to invalid IL or missing references)
		//IL_0715: Unknown result type (might be due to invalid IL or missing references)
		//IL_071f: Expected Obj, but got Unknown
		//IL_073b: Unknown result type (might be due to invalid IL or missing references)
		//IL_074a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0756: Unknown result type (might be due to invalid IL or missing references)
		//IL_0760: Expected Obj, but got Unknown
		//IL_077c: Unknown result type (might be due to invalid IL or missing references)
		//IL_078b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0797: Unknown result type (might be due to invalid IL or missing references)
		//IL_07a1: Expected Obj, but got Unknown
		_font = font;
		_apply = apply;
		_cancel = cancel;
		_root = CreateRect("WhereIsThingWindowOverlay", ((Component)canvas).transform);
		Stretch(_root.GetComponent<RectTransform>(), 0f, 0f, 0f, 0f);
		Image val = _root.AddComponent<Image>();
		((Graphic)val).color = new Color(0f, 0f, 0f, 0.54f);
		((Graphic)val).raycastTarget = true;
		_cursorWindowObject = CreateRect("WhereIsThingMenuWindow", _root.transform);
		_cursorWindowObject.SetActive(false);
		_cursorWindow = _cursorWindowObject.AddComponent<MenuWindow>();
		GameObject val2 = CreateRect("ItemBrowserPanel", _root.transform);
		RectTransform component = val2.GetComponent<RectTransform>();
		component.anchorMin = new Vector2(0.06f, 0.05f);
		component.anchorMax = new Vector2(0.94f, 0.95f);
		component.offsetMin = Vector2.zero;
		component.offsetMax = Vector2.zero;
		((Graphic)val2.AddComponent<Image>()).color = new Color(0.075f, 0.08f, 0.075f, 0.98f);
		Outline val3 = val2.AddComponent<Outline>();
		((Shadow)val3).effectColor = new Color(0.7f, 0.66f, 0.52f, 0.75f);
		((Shadow)val3).effectDistance = new Vector2(2f, 2f);
		CreateText(val2.transform, "Title", ThingUi.SelectionWindowTitle(), 24f, (TextAlignmentOptions)513, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(28f, -48f), new Vector2(-28f, -10f), wrap: false, autoSize: true);
		CreateText(val2.transform, "Subtitle", ThingUi.SelectionWindowSubtitle(), 13f, (TextAlignmentOptions)513, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(28f, -74f), new Vector2(-28f, -42f), wrap: true, autoSize: true);
		_languageButtonText = CreateButton(val2.transform, "LanguageButton", new Vector2(28f, -94f), new Vector2(206f, 40f), string.Empty, CycleLanguage);
		_categoryButtonText = CreateButton(val2.transform, "CategoryButton", new Vector2(244f, -94f), new Vector2(206f, 40f), string.Empty, CycleCategory);
		_selectedOnlyToggle = CreateFilterToggle(val2.transform, ThingUi.SelectedOnly(), new Vector2(460f, -94f), new Vector2(170f, 40f));
		_searchInput = CreateSearch(val2.transform);
		_countText = CreateText(val2.transform, "Count", string.Empty, 13f, (TextAlignmentOptions)516, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-260f, -74f), new Vector2(-28f, -44f), wrap: false, autoSize: true);
		GameObject val4 = CreateRect("Viewport", val2.transform);
		_viewport = val4.GetComponent<RectTransform>();
		_viewport.anchorMin = new Vector2(0f, 0f);
		_viewport.anchorMax = new Vector2(1f, 1f);
		_viewport.offsetMin = new Vector2(28f, 78f);
		_viewport.offsetMax = new Vector2(-28f, -156f);
		((Graphic)val4.AddComponent<Image>()).color = new Color(0f, 0f, 0f, 0.18f);
		val4.AddComponent<Mask>().showMaskGraphic = false;
		GameObject val5 = CreateRect("Scroll", val4.transform);
		Stretch(val5.GetComponent<RectTransform>(), 0f, 0f, 0f, 0f);
		ScrollRect val6 = val5.AddComponent<ScrollRect>();
		val6.horizontal = false;
		val6.vertical = true;
		val6.scrollSensitivity = 36f;
		val6.movementType = (MovementType)2;
		val6.viewport = _viewport;
		_content = CreateRect("Content", val5.transform).GetComponent<RectTransform>();
		_content.anchorMin = new Vector2(0f, 1f);
		_content.anchorMax = new Vector2(1f, 1f);
		_content.pivot = new Vector2(0.5f, 1f);
		_content.anchoredPosition = Vector2.zero;
		_content.sizeDelta = new Vector2(0f, 0f);
		val6.content = _content;
		VerticalLayoutGroup val7 = ((Component)_content).gameObject.AddComponent<VerticalLayoutGroup>();
		((HorizontalOrVerticalLayoutGroup)val7).spacing = 2f;
		((LayoutGroup)val7).padding = new RectOffset(8, 8, 8, 8);
		((HorizontalOrVerticalLayoutGroup)val7).childControlWidth = true;
		((HorizontalOrVerticalLayoutGroup)val7).childControlHeight = true;
		((HorizontalOrVerticalLayoutGroup)val7).childForceExpandWidth = true;
		((HorizontalOrVerticalLayoutGroup)val7).childForceExpandHeight = false;
		ContentSizeFitter val8 = ((Component)_content).gameObject.AddComponent<ContentSizeFitter>();
		val8.horizontalFit = (FitMode)0;
		val8.verticalFit = (FitMode)2;
		_emptyText = CreateText(val2.transform, "Empty", ThingUi.NoMatchingTargets(), 16f, (TextAlignmentOptions)514, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-180f, -8f), new Vector2(180f, 30f), wrap: false, autoSize: true);
		((Graphic)_emptyText).color = new Color(0.72f, 0.72f, 0.68f, 1f);
		CreateActionButton(val2.transform, "SelectAll", ThingUi.SelectVisible(), new Vector2(28f, 22f), new Vector2(170f, 40f), SelectVisible);
		CreateActionButton(val2.transform, "Clear", ThingUi.ClearVisible(), new Vector2(208f, 22f), new Vector2(170f, 40f), ClearVisible);
		CreateActionButton(val2.transform, "Close", ThingUi.Cancel(), new Vector2(-198f, 22f), new Vector2(170f, 40f), Close);
		CreateActionButton(val2.transform, "Apply", ThingUi.Apply(), new Vector2(-28f, 22f), new Vector2(170f, 40f), Apply);
		((UnityEvent<string>)(object)_searchInput.onValueChanged).AddListener((UnityAction<string>)delegate
		{
			RebuildRows();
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
			if (((Object)val).name == "Title")
			{
				((TMP_Text)val).text = ThingUi.SelectionWindowTitle();
				continue;
			}
			if (((Object)val).name == "Subtitle")
			{
				((TMP_Text)val).text = ThingUi.SelectionWindowSubtitle();
				continue;
			}
			if (((Object)val).name == "Placeholder")
			{
				((TMP_Text)val).text = ThingUi.SearchPlaceholder();
				continue;
			}
			if (name == "SelectedOnly" && ((Object)val).name == "Label")
			{
				((TMP_Text)val).text = ThingUi.SelectedOnly();
				continue;
			}
			switch (name)
			{
			case "SelectAll":
				((TMP_Text)val).text = ThingUi.SelectVisible();
				break;
			case "Clear":
				((TMP_Text)val).text = ThingUi.ClearVisible();
				break;
			case "Close":
				((TMP_Text)val).text = ThingUi.Cancel();
				break;
			case "Apply":
				((TMP_Text)val).text = ThingUi.Apply();
				break;
			}
		}
		((TMP_Text)_emptyText).text = ThingUi.NoMatchingTargets();
		RebuildRows();
	}

	public void Open(IEnumerable<ThingTargetDefinition> catalog, IEnumerable<ushort> selected, IEnumerable<ThingLuggageType> selectedLuggageTypes, IEnumerable<ThingSceneTargetType> selectedSceneTargetTypes, ThingNameLanguage language)
	{
		//IL_00d1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d6: Unknown result type (might be due to invalid IL or missing references)
		if (!((Object)(object)_font == (Object)null))
		{
			_catalog.Clear();
			_catalog.AddRange(catalog ?? Enumerable.Empty<ThingTargetDefinition>());
			_workingSelection = new HashSet<ushort>(selected ?? Enumerable.Empty<ushort>());
			_workingLuggageTypes = new HashSet<ThingLuggageType>(selectedLuggageTypes ?? Enumerable.Empty<ThingLuggageType>());
			_workingSceneTargetTypes = new HashSet<ThingSceneTargetType>(selectedSceneTargetTypes ?? Enumerable.Empty<ThingSceneTargetType>());
			_workingLanguage = language;
			_workingCategory = "All";
			_selectedOnly = false;
			_searchInput.text = string.Empty;
			_isOpen = true;
			_lastListWidth = -1f;
			_isRebuilding = true;
			_selectedOnlyToggle.isOn = false;
			_isRebuilding = false;
			_previousCursorVisible = Cursor.visible;
			_previousCursorLockState = Cursor.lockState;
			_root.SetActive(true);
			RegisterCursorWindow();
			MaintainCursor();
			Canvas.ForceUpdateCanvases();
			RebuildRows();
		}
	}

	public void Tick()
	{
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		if (_isOpen)
		{
			MaintainCursor();
			Rect rect = _viewport.rect;
			float width = rect.width;
			if (width > 0f && Mathf.Abs(width - _lastListWidth) > 4f)
			{
				RebuildRows();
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
			CloseInternal(notifyCancel: true);
		}
	}

	public void Dispose()
	{
		if (_isOpen)
		{
			RestoreCursor();
			_isOpen = false;
		}
		UnregisterCursorWindow();
		if ((Object)(object)_root != (Object)null)
		{
			Object.Destroy((Object)(object)_root);
		}
	}

	private void Apply()
	{
		if (_apply != null)
		{
			_apply(new HashSet<ushort>(_workingSelection), new HashSet<ThingLuggageType>(_workingLuggageTypes), new HashSet<ThingSceneTargetType>(_workingSceneTargetTypes), _workingLanguage);
		}
		CloseInternal(notifyCancel: false);
	}

	private void CloseInternal(bool notifyCancel)
	{
		_isOpen = false;
		_root.SetActive(false);
		UnregisterCursorWindow();
		RestoreCursor();
		if (notifyCancel && _cancel != null)
		{
			_cancel();
		}
	}

	private void RestoreCursor()
	{
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		Cursor.visible = _previousCursorVisible;
		Cursor.lockState = _previousCursorLockState;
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

	private void CycleLanguage()
	{
		_workingLanguage = (ThingNameLanguage)((int)(_workingLanguage + 1) % 3);
		RebuildRows();
	}

	private void CycleCategory()
	{
		List<string> list = new List<string> { "All" };
		list.AddRange(_catalog.Select((ThingTargetDefinition item) => item.Category).Distinct().OrderBy((string value) => value, StringComparer.OrdinalIgnoreCase));
		int num = list.IndexOf(_workingCategory);
		_workingCategory = list[(num + 1) % list.Count];
		RebuildRows();
	}

	private void SelectVisible()
	{
		foreach (ThingTargetDefinition visibleDefinition in _visibleDefinitions)
		{
			visibleDefinition.SetSelected(_workingSelection, _workingLuggageTypes, _workingSceneTargetTypes, selected: true);
		}
		RebuildRows();
	}

	private void ClearVisible()
	{
		foreach (ThingTargetDefinition visibleDefinition in _visibleDefinitions)
		{
			visibleDefinition.SetSelected(_workingSelection, _workingLuggageTypes, _workingSceneTargetTypes, selected: false);
		}
		RebuildRows();
	}

	private void RebuildRows()
	{
		//IL_01e9: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ee: Unknown result type (might be due to invalid IL or missing references)
		if (!_isOpen || !_root.activeSelf)
		{
			return;
		}
		_isRebuilding = true;
		for (int num = ((Transform)_content).childCount - 1; num >= 0; num--)
		{
			Object.Destroy((Object)(object)((Component)((Transform)_content).GetChild(num)).gameObject);
		}
		_visibleDefinitions.Clear();
		string search = (((Object)(object)_searchInput == (Object)null) ? string.Empty : (_searchInput.text ?? string.Empty).Trim());
		List<ThingTargetDefinition> list = GetDisplayCatalog().ToList();
		List<ThingTargetDefinition> list2 = (from item in list
			where _workingCategory == "All" || item.Category == _workingCategory
			where !_selectedOnly || item.IsSelected(_workingSelection, _workingLuggageTypes, _workingSceneTargetTypes)
			where string.IsNullOrEmpty(search) || item.GetSearchText(_workingLanguage).IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0
			select item).ToList();
		foreach (IGrouping<string, ThingTargetDefinition> item in from item in list2
			group item by item.Category)
		{
			List<ThingTargetDefinition> list3 = item.OrderBy((ThingTargetDefinition item) => item.GetDisplayName(_workingLanguage), StringComparer.OrdinalIgnoreCase).ToList();
			AddCategorySection(item.Key, list3);
			_visibleDefinitions.AddRange(list3);
		}
		((Component)_emptyText).gameObject.SetActive(list2.Count == 0);
		((TMP_Text)_languageButtonText).text = ThingUi.LanguageLabel(_workingLanguage);
		((TMP_Text)_categoryButtonText).text = ThingUi.CategoryLabel(_workingCategory, _workingLanguage);
		((TMP_Text)_countText).text = ThingUi.SelectedCount(CountSelected(), list.Count);
		Rect rect = _viewport.rect;
		_lastListWidth = rect.width;
		_isRebuilding = false;
	}

	private void AddCategorySection(string category, List<ThingTargetDefinition> definitions)
	{
		//IL_009e: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f2: Unknown result type (might be due to invalid IL or missing references)
		//IL_0101: Unknown result type (might be due to invalid IL or missing references)
		//IL_0110: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c5: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e6: Unknown result type (might be due to invalid IL or missing references)
		//IL_0245: Unknown result type (might be due to invalid IL or missing references)
		//IL_0170: Unknown result type (might be due to invalid IL or missing references)
		//IL_017a: Expected Obj, but got Unknown
		GameObject val = CreateRect("CategorySection_" + category, (Transform)(object)_content);
		VerticalLayoutGroup val2 = val.AddComponent<VerticalLayoutGroup>();
		((HorizontalOrVerticalLayoutGroup)val2).spacing = 4f;
		((HorizontalOrVerticalLayoutGroup)val2).childControlWidth = true;
		((HorizontalOrVerticalLayoutGroup)val2).childControlHeight = true;
		((HorizontalOrVerticalLayoutGroup)val2).childForceExpandWidth = true;
		((HorizontalOrVerticalLayoutGroup)val2).childForceExpandHeight = false;
		ContentSizeFitter val3 = val.AddComponent<ContentSizeFitter>();
		val3.horizontalFit = (FitMode)0;
		val3.verticalFit = (FitMode)2;
		GameObject val4 = CreateRect("Header", val.transform);
		LayoutElement val5 = val4.AddComponent<LayoutElement>();
		val5.minHeight = 28f;
		val5.preferredHeight = 28f;
		Image val6 = val4.AddComponent<Image>();
		((Graphic)val6).color = new Color(0.2f, 0.19f, 0.15f, 0.9f);
		TextMeshProUGUI val7 = CreateText(val4.transform, "Text", ThingCatalog.GetCategoryDisplay(category, _workingLanguage), 15f, (TextAlignmentOptions)513, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(12f, 0f), new Vector2(-8f, 0f), wrap: false, autoSize: true);
		((TMP_Text)val7).fontStyle = (FontStyles)1;
		if (category == "Luggage")
		{
			((TMP_Text)val7).text = ((TMP_Text)val7).text + "   [" + ThingUi.AdvancedLuggage(_advancedLuggage) + "]";
			Button val8 = val4.AddComponent<Button>();
			((Selectable)val8).targetGraphic = (Graphic)(object)val6;
			((UnityEvent)val8.onClick).AddListener((UnityAction)(() =>
			{
				_advancedLuggage = !_advancedLuggage;
				RebuildRows();
			}));
		}
		GameObject val9 = CreateRect("Grid", val.transform);
		LayoutElement val10 = val9.AddComponent<LayoutElement>();
		val10.flexibleWidth = 1f;
		GridLayoutGroup val11 = val9.AddComponent<GridLayoutGroup>();
		val11.startCorner = (Corner)0;
		val11.startAxis = (Axis)0;
		((LayoutGroup)val11).childAlignment = (TextAnchor)0;
		val11.spacing = new Vector2(6f, 6f);
		val11.constraint = (Constraint)1;
		Rect rect = _viewport.rect;
		float num = Mathf.Max(320f, rect.width - 16f);
		int num2 = Mathf.Clamp(Mathf.FloorToInt((num + 6f) / 226f), 1, 6);
		float num3 = Mathf.Max(160f, (num - 6f * (float)(num2 - 1)) / (float)num2);
		val11.constraintCount = num2;
		val11.cellSize = new Vector2(num3, 48f);
		int num4 = Mathf.CeilToInt((float)definitions.Count / (float)num2);
		val10.minHeight = (float)num4 * 48f + (float)Mathf.Max(0, num4 - 1) * 6f;
		val10.preferredHeight = val10.minHeight;
		foreach (ThingTargetDefinition definition in definitions)
		{
			AddItemCell(val9.transform, definition);
		}
	}

	private void AddItemCell(Transform parent, ThingTargetDefinition definition)
	{
		//IL_0053: Unknown result type (might be due to invalid IL or missing references)
		//IL_007f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0094: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e3: Unknown result type (might be due to invalid IL or missing references)
		//IL_0139: Unknown result type (might be due to invalid IL or missing references)
		//IL_024e: Unknown result type (might be due to invalid IL or missing references)
		//IL_025d: Unknown result type (might be due to invalid IL or missing references)
		//IL_026c: Unknown result type (might be due to invalid IL or missing references)
		//IL_027b: Unknown result type (might be due to invalid IL or missing references)
		//IL_028a: Unknown result type (might be due to invalid IL or missing references)
		//IL_02aa: Unknown result type (might be due to invalid IL or missing references)
		GameObject val = CreateRect("ItemCell_" + definition.ItemId, parent);
		((Graphic)val.AddComponent<Image>()).color = new Color(0.12f, 0.13f, 0.12f, 0.9f);
		GameObject val2 = CreateRect("Toggle", val.transform);
		RectTransform component = val2.GetComponent<RectTransform>();
		component.anchorMin = new Vector2(0f, 0.5f);
		component.anchorMax = new Vector2(0f, 0.5f);
		component.sizeDelta = new Vector2(24f, 24f);
		component.anchoredPosition = new Vector2(18f, 0f);
		Image val3 = val2.AddComponent<Image>();
		((Graphic)val3).color = new Color(0.03f, 0.03f, 0.03f, 1f);
		GameObject val4 = CreateRect("Checkmark", val2.transform);
		Stretch(val4.GetComponent<RectTransform>(), 5f, 5f, 5f, 5f);
		Image val5 = val4.AddComponent<Image>();
		((Graphic)val5).color = new Color(0.85f, 0.72f, 0.28f, 1f);
		Toggle val6 = val2.AddComponent<Toggle>();
		((Selectable)val6).targetGraphic = (Graphic)(object)val3;
		val6.graphic = (Graphic)(object)val5;
		val6.isOn = definition.IsSelected(_workingSelection, _workingLuggageTypes, _workingSceneTargetTypes);
		((UnityEvent<bool>)(object)val6.onValueChanged).AddListener((UnityAction<bool>)((bool value) =>
		{
			if (!_isRebuilding)
			{
				definition.SetSelected(_workingSelection, _workingLuggageTypes, _workingSceneTargetTypes, value);
				if (_selectedOnly || definition.IsLuggageGroup)
				{
					RebuildRows();
				}
				else
				{
					((TMP_Text)_countText).text = ThingUi.SelectedCount(CountSelected(), GetDisplayCatalog().Count());
				}
			}
		}));
		string text = definition.GetDisplayName(_workingLanguage) + definition.GetVariantSuffix(_workingLanguage);
		int num = definition.SelectedLuggageCount(_workingLuggageTypes);
		if (definition.IsLuggageGroup && num > 0 && num < definition.LuggageMemberCount)
		{
			text += string.Format(ThingCatalog.UseChineseNames(_workingLanguage) ? "（已选 {0}/{1}）" : " ({0}/{1} selected)", num, definition.LuggageMemberCount);
		}
		((Graphic)CreateText(val.transform, "Name", text, 13f, (TextAlignmentOptions)513, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(52f, 4f), new Vector2(-8f, -4f), wrap: true, autoSize: true)).color = new Color(0.9f, 0.89f, 0.82f, 1f);
	}

	private int CountSelected()
	{
		return GetDisplayCatalog().Count((ThingTargetDefinition definition) => definition.IsSelected(_workingSelection, _workingLuggageTypes, _workingSceneTargetTypes));
	}

	private IEnumerable<ThingTargetDefinition> GetDisplayCatalog()
	{
		foreach (ThingTargetDefinition item in _catalog)
		{
			if (_advancedLuggage || !item.IsLuggage || !ThingCatalog.IsOrdinaryLuggageType(item.LuggageType))
			{
				yield return item;
			}
		}
		if (!_advancedLuggage)
		{
			yield return _ordinaryLuggage;
		}
	}

	private TMP_InputField CreateSearch(Transform parent)
	{
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		//IL_007f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00db: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ea: Unknown result type (might be due to invalid IL or missing references)
		//IL_011c: Unknown result type (might be due to invalid IL or missing references)
		//IL_012b: Unknown result type (might be due to invalid IL or missing references)
		//IL_013a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0149: Unknown result type (might be due to invalid IL or missing references)
		//IL_0158: Unknown result type (might be due to invalid IL or missing references)
		//IL_017a: Unknown result type (might be due to invalid IL or missing references)
		GameObject val = CreateRect("Search", parent);
		RectTransform component = val.GetComponent<RectTransform>();
		component.anchorMin = new Vector2(1f, 1f);
		component.anchorMax = new Vector2(1f, 1f);
		component.sizeDelta = new Vector2(320f, 40f);
		component.anchoredPosition = new Vector2(-188f, -114f);
		((Graphic)val.AddComponent<Image>()).color = new Color(0.03f, 0.035f, 0.03f, 1f);
		TextMeshProUGUI textComponent = CreateText(val.transform, "Text", string.Empty, 15f, (TextAlignmentOptions)513, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(12f, 0f), new Vector2(-12f, 0f), wrap: false, autoSize: true);
		TextMeshProUGUI val2 = CreateText(val.transform, "Placeholder", ThingUi.SearchPlaceholder(), 15f, (TextAlignmentOptions)513, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(12f, 0f), new Vector2(-12f, 0f), wrap: false, autoSize: true);
		((Graphic)val2).color = new Color(0.55f, 0.56f, 0.52f, 1f);
		TMP_InputField val3 = val.AddComponent<TMP_InputField>();
		val3.textComponent = (TMP_Text)(object)textComponent;
		val3.placeholder = (Graphic)(object)val2;
		val3.lineType = (LineType)0;
		val3.characterLimit = 80;
		return val3;
	}

	private Toggle CreateFilterToggle(Transform parent, string label, Vector2 position, Vector2 size)
	{
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_003d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		//IL_0052: Unknown result type (might be due to invalid IL or missing references)
		//IL_0060: Unknown result type (might be due to invalid IL or missing references)
		//IL_0065: Unknown result type (might be due to invalid IL or missing references)
		//IL_008b: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f4: Unknown result type (might be due to invalid IL or missing references)
		//IL_0119: Unknown result type (might be due to invalid IL or missing references)
		//IL_0176: Unknown result type (might be due to invalid IL or missing references)
		//IL_0185: Unknown result type (might be due to invalid IL or missing references)
		//IL_0194: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b2: Unknown result type (might be due to invalid IL or missing references)
		GameObject val = CreateRect("SelectedOnly", parent);
		RectTransform component = val.GetComponent<RectTransform>();
		component.anchorMin = new Vector2(0f, 1f);
		component.anchorMax = new Vector2(0f, 1f);
		component.sizeDelta = size;
		component.anchoredPosition = position + new Vector2(size.x * 0.5f, (0f - size.y) * 0.5f);
		Image val2 = val.AddComponent<Image>();
		((Graphic)val2).color = new Color(0.2f, 0.2f, 0.18f, 1f);
		GameObject val3 = CreateRect("Checkmark", val.transform);
		RectTransform component2 = val3.GetComponent<RectTransform>();
		component2.anchorMin = new Vector2(0f, 0.5f);
		component2.anchorMax = new Vector2(0f, 0.5f);
		component2.sizeDelta = new Vector2(20f, 20f);
		component2.anchoredPosition = new Vector2(18f, 0f);
		Image val4 = val3.AddComponent<Image>();
		((Graphic)val4).color = new Color(0.85f, 0.72f, 0.28f, 1f);
		Toggle val5 = val.AddComponent<Toggle>();
		((Selectable)val5).targetGraphic = (Graphic)(object)val2;
		val5.graphic = (Graphic)(object)val4;
		val5.isOn = false;
		((UnityEvent<bool>)(object)val5.onValueChanged).AddListener((UnityAction<bool>)((bool value) =>
		{
			if (!_isRebuilding)
			{
				_selectedOnly = value;
				RebuildRows();
			}
		}));
		CreateText(val.transform, "Label", label, 12f, (TextAlignmentOptions)513, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(36f, 0f), new Vector2(-6f, 0f), wrap: false, autoSize: true);
		return val5;
	}

	private TextMeshProUGUI CreateButton(Transform parent, string name, Vector2 position, Vector2 size, string text, UnityAction action)
	{
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Unknown result type (might be due to invalid IL or missing references)
		//IL_004e: Unknown result type (might be due to invalid IL or missing references)
		//IL_005c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0061: Unknown result type (might be due to invalid IL or missing references)
		//IL_0087: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00db: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ea: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ef: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f4: Unknown result type (might be due to invalid IL or missing references)
		GameObject val = CreateRect(name, parent);
		RectTransform component = val.GetComponent<RectTransform>();
		component.anchorMin = new Vector2(0f, 1f);
		component.anchorMax = new Vector2(0f, 1f);
		component.sizeDelta = size;
		component.anchoredPosition = position + new Vector2(size.x * 0.5f, (0f - size.y) * 0.5f);
		Image val2 = val.AddComponent<Image>();
		((Graphic)val2).color = new Color(0.2f, 0.2f, 0.18f, 1f);
		Button val3 = val.AddComponent<Button>();
		((Selectable)val3).targetGraphic = (Graphic)(object)val2;
		((UnityEvent)val3.onClick).AddListener(action);
		return CreateText(val.transform, "Text", text, 13f, (TextAlignmentOptions)514, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, wrap: false, autoSize: true);
	}

	private Button CreateActionButton(Transform parent, string name, string text, Vector2 position, Vector2 size, UnityAction action)
	{
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Unknown result type (might be due to invalid IL or missing references)
		//IL_0063: Unknown result type (might be due to invalid IL or missing references)
		//IL_006a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0071: Unknown result type (might be due to invalid IL or missing references)
		//IL_008e: Unknown result type (might be due to invalid IL or missing references)
		//IL_007f: Unknown result type (might be due to invalid IL or missing references)
		//IL_009d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d8: Unknown result type (might be due to invalid IL or missing references)
		//IL_011d: Unknown result type (might be due to invalid IL or missing references)
		//IL_012c: Unknown result type (might be due to invalid IL or missing references)
		//IL_013b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0140: Unknown result type (might be due to invalid IL or missing references)
		//IL_0145: Unknown result type (might be due to invalid IL or missing references)
		GameObject val = CreateRect(name, parent);
		RectTransform component = val.GetComponent<RectTransform>();
		component.anchorMin = new Vector2((position.x < 0f) ? 1f : 0f, 0f);
		component.anchorMax = new Vector2((position.x < 0f) ? 1f : 0f, 0f);
		component.sizeDelta = size;
		component.anchoredPosition = new Vector2(position.x + ((position.x < 0f) ? ((0f - size.x) * 0.5f) : (size.x * 0.5f)), position.y + size.y * 0.5f);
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

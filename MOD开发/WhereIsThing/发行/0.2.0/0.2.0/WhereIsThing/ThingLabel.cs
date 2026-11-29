using System;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WhereIsThing;

internal sealed class ThingLabel
{
	private readonly string _key;

	private readonly Transform _target;

	private readonly Func<Vector3> _positionProvider;

	private readonly Func<bool> _isValid;

	private readonly Func<string> _titleProvider;

	private readonly Func<string> _ownerProvider;

	private readonly GameObject _root;

	private readonly Transform _rootTransform;

	private readonly Transform _arrowTransform;

	private readonly CanvasGroup _group;

	private readonly TextMeshProUGUI _mainTitle;

	private readonly TextMeshProUGUI _mainOwner;

	private readonly TextMeshProUGUI _mainDistance;

	private readonly TextMeshProUGUI _arrow;

	private float _fontSize;

	private string _cachedTitle = string.Empty;

	private string _cachedOwner = string.Empty;

	private string _lastTitle = string.Empty;

	private string _lastOwner = string.Empty;

	private string _lastDistance = string.Empty;

	private int _lastDistanceMeters;

	private bool _contentDirty = true;

	private bool _hasTextState;

	private bool _lastPlaceAboveTarget;

	private bool _visible;

	private bool _arrowEnabled;

	private const float LabelWidth = 420f;

	private const float OwnerFontScale = 0.78f;

	private const float DistanceFontScale = 0.78f;

	private const float RowGap = 1f;

	public string Key => _key;

	public bool IsValid
	{
		get
		{
			if ((Object)(object)_target != (Object)null && _isValid != null)
			{
				return _isValid();
			}
			return false;
		}
	}

	public ThingLabel(string key, Transform canvas, Transform target, Func<string> titleProvider, Func<bool> isValid, Func<Vector3> positionProvider, Func<string> ownerProvider, TMP_FontAsset font, Material titleMaterial, Material detailMaterial, float fontSize)
	{
		//IL_008f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0099: Expected Obj, but got Unknown
		//IL_0178: Unknown result type (might be due to invalid IL or missing references)
		//IL_019c: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01cf: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d5: Expected Obj, but got Unknown
		//IL_027f: Unknown result type (might be due to invalid IL or missing references)
		//IL_02aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_02c9: Unknown result type (might be due to invalid IL or missing references)
		_key = key;
		_target = target;
		_positionProvider = positionProvider;
		_titleProvider = titleProvider;
		_ownerProvider = ownerProvider;
		_isValid = isValid;
		_fontSize = Mathf.Clamp(fontSize, 10f, 64f);
		_root = new GameObject("WhereIsThingLabel");
		_root.transform.SetParent(canvas, false);
		_root.layer = 5;
		_group = _root.AddComponent<CanvasGroup>();
		_rootTransform = _root.transform;
		_group.blocksRaycasts = false;
		_group.interactable = false;
		_group.alpha = 0f;
		_mainTitle = CreateText("MainTitle", font, titleMaterial, _fontSize);
		_mainOwner = CreateText("OwnerName", font, detailMaterial, _fontSize * 0.78f);
		_mainDistance = CreateText("Distance", font, detailMaterial, _fontSize * 0.78f);
		((Graphic)_mainTitle).color = new Color(0.875f, 0.855f, 0.761f, 1f);
		((Graphic)_mainOwner).color = new Color(0.847f, 0.788f, 0.584f, 1f);
		((Graphic)_mainDistance).color = new Color(0.784f, 0.745f, 0.6f, 1f);
		GameObject val = new GameObject("OffscreenDirection");
		val.transform.SetParent(_rootTransform, false);
		val.layer = 5;
		_arrow = val.AddComponent<TextMeshProUGUI>();
		_arrowTransform = (Transform)(object)((TMP_Text)_arrow).rectTransform;
		((TMP_Text)_arrow).font = font;
		((TMP_Text)_arrow).fontSharedMaterial = ((TMP_Asset)font).material;
		((TMP_Text)_arrow).UpdateMeshPadding();
		((TMP_Text)_arrow).text = "^";
		((TMP_Text)_arrow).alignment = (TextAlignmentOptions)514;
		((TMP_Text)_arrow).fontSize = 22f;
		((Graphic)_arrow).color = new Color(1f, 0.85f, 0.2f, 1f);
		((Graphic)_arrow).raycastTarget = false;
		((TMP_Text)_arrow).rectTransform.sizeDelta = new Vector2(18f, 18f);
		((TMP_Text)_arrow).rectTransform.anchoredPosition = new Vector2(0f, -28f);
		((Behaviour)_arrow).enabled = false;
		_root.SetActive(false);
	}

	public void ApplyStyle(TMP_FontAsset font, Material titleMaterial, Material detailMaterial, float fontSize)
	{
		if (!((Object)(object)font == (Object)null))
		{
			_fontSize = Mathf.Clamp(fontSize, 10f, 64f);
			_hasTextState = false;
			ApplyFont(_mainTitle, font, titleMaterial, _fontSize);
			ApplyFont(_mainOwner, font, detailMaterial, _fontSize * 0.78f);
			ApplyFont(_mainDistance, font, detailMaterial, _fontSize * 0.78f);
			((TMP_Text)_arrow).font = font;
			((TMP_Text)_arrow).fontSharedMaterial = ((TMP_Asset)font).material;
			((TMP_Text)_arrow).UpdateMeshPadding();
		}
	}

	public void RefreshContent()
	{
		_cachedTitle = ((_titleProvider == null) ? string.Empty : (_titleProvider() ?? string.Empty));
		_cachedOwner = ((_ownerProvider == null) ? string.Empty : (_ownerProvider() ?? string.Empty).Trim());
		_contentDirty = false;
	}

	public bool Update(Camera camera, Vector3 cameraPosition, float maxDistance, bool showOffscreen, Vector2 screenCenter, float edge, ProjectionProfiler timing = null)
	{
		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_003d: Unknown result type (might be due to invalid IL or missing references)
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		//IL_0093: Unknown result type (might be due to invalid IL or missing references)
		//IL_0094: Unknown result type (might be due to invalid IL or missing references)
		//IL_009e: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d1: Unknown result type (might be due to invalid IL or missing references)
		//IL_0107: Unknown result type (might be due to invalid IL or missing references)
		//IL_0108: Unknown result type (might be due to invalid IL or missing references)
		//IL_00de: Unknown result type (might be due to invalid IL or missing references)
		//IL_0184: Unknown result type (might be due to invalid IL or missing references)
		//IL_0190: Unknown result type (might be due to invalid IL or missing references)
		//IL_019c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00eb: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ac: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d2: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01db: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01bc: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c1: Unknown result type (might be due to invalid IL or missing references)
		//IL_0241: Unknown result type (might be due to invalid IL or missing references)
		//IL_0248: Unknown result type (might be due to invalid IL or missing references)
		//IL_0260: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)(object)camera == (Object)null)
		{
			timing?.PositionDone();
			SetVisible(visible: false);
			return true;
		}
		Vector3 val = ((_positionProvider == null) ? _target.position : _positionProvider());
		Vector3 val2 = val - cameraPosition;
		float sqrMagnitude = val2.sqrMagnitude;
		if (!ThingLabelRange.WithinSquared(sqrMagnitude, maxDistance, 10f))
		{
			timing?.PositionDone();
			SetVisible(visible: false);
			return false;
		}
		if (!ThingLabelRange.WithinSquared(sqrMagnitude, maxDistance))
		{
			timing?.PositionDone();
			SetVisible(visible: false);
			return true;
		}
		Vector3 val3 = val + Vector3.up * 0.8f;
		Vector3 val4 = camera.WorldToViewportPoint(val3);
		bool flag = val4.z > 0f;
		if (flag && val4.x >= 0f && val4.x <= 1f && val4.y >= 0f && val4.y <= 1f)
		{
			_rootTransform.position = camera.WorldToScreenPoint(val3);
			timing?.PositionDone();
			EnsureContent();
			SetText(_cachedTitle, _cachedOwner, GetDistanceText(Mathf.Sqrt(sqrMagnitude)), placeAboveTarget: true);
			if (_arrowEnabled)
			{
				((Behaviour)_arrow).enabled = (_arrowEnabled = false);
			}
			SetVisible(visible: true);
			return true;
		}
		if (!showOffscreen)
		{
			timing?.PositionDone();
			SetVisible(visible: false);
			return true;
		}
		Vector2 val5 = new Vector2(val4.x - 0.5f, val4.y - 0.5f);
		if (!flag)
		{
			val5 = -val5;
		}
		if (val5.sqrMagnitude < 0.001f)
		{
			val5 = Vector2.up;
		}
		val5.Normalize();
		_rootTransform.position = Vector2.op_Implicit(screenCenter + val5 * edge);
		timing?.PositionDone();
		SetText(string.Empty, string.Empty, GetDistanceText(Mathf.Sqrt(sqrMagnitude)), placeAboveTarget: false);
		if (!_arrowEnabled)
		{
			((Behaviour)_arrow).enabled = (_arrowEnabled = true);
		}
		_arrowTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(val5.y, val5.x) * 57.29578f - 90f);
		SetVisible(visible: true);
		return true;
	}

	public void Dispose()
	{
		if ((Object)(object)_root != (Object)null)
		{
			Object.Destroy((Object)(object)_root);
		}
	}

	private TextMeshProUGUI CreateText(string name, TMP_FontAsset font, Material material, float size)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d2: Unknown result type (might be due to invalid IL or missing references)
		GameObject val = new GameObject(name);
		val.transform.SetParent(_root.transform, false);
		val.layer = 5;
		TextMeshProUGUI val2 = val.AddComponent<TextMeshProUGUI>();
		((TMP_Text)val2).alignment = (TextAlignmentOptions)514;
		((Graphic)val2).raycastTarget = false;
		((TMP_Text)val2).overflowMode = (TextOverflowModes)1;
		((TMP_Text)val2).richText = false;
		((TMP_Text)val2).font = font;
		((TMP_Text)val2).fontSharedMaterial = material;
		((TMP_Text)val2).UpdateMeshPadding();
		((TMP_Text)val2).fontStyle = (FontStyles)0;
		((TMP_Text)val2).fontSize = Mathf.Clamp(size, 8f, 64f);
		((TMP_Text)val2).fontSizeMax = ((TMP_Text)val2).fontSize;
		((TMP_Text)val2).fontSizeMin = Mathf.Max(8f, ((TMP_Text)val2).fontSize * 0.65f);
		((TMP_Text)val2).enableAutoSizing = true;
		((TMP_Text)val2).textWrappingMode = (TextWrappingModes)0;
		((TMP_Text)val2).rectTransform.sizeDelta = new Vector2(420f, 24f);
		((TMP_Text)val2).rectTransform.anchoredPosition = Vector2.zero;
		return val2;
	}

	private static void ApplyFont(TextMeshProUGUI text, TMP_FontAsset font, Material material, float size)
	{
		((TMP_Text)text).font = font;
		((TMP_Text)text).fontSharedMaterial = material;
		((TMP_Text)text).UpdateMeshPadding();
		((TMP_Text)text).fontSize = Mathf.Clamp(size, 8f, 64f);
		((TMP_Text)text).fontSizeMax = ((TMP_Text)text).fontSize;
		((TMP_Text)text).fontSizeMin = Mathf.Max(8f, ((TMP_Text)text).fontSize * 0.65f);
	}

	private void SetVisible(bool visible)
	{
		if (_visible != visible)
		{
			_visible = visible;
			_group.alpha = (visible ? 1f : 0f);
			_root.SetActive(visible);
		}
	}

	private void SetText(string title, string owner, string distance, bool placeAboveTarget)
	{
		//IL_00cf: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fe: Unknown result type (might be due to invalid IL or missing references)
		//IL_0103: Unknown result type (might be due to invalid IL or missing references)
		//IL_0129: Unknown result type (might be due to invalid IL or missing references)
		//IL_012e: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01fd: Unknown result type (might be due to invalid IL or missing references)
		//IL_0202: Unknown result type (might be due to invalid IL or missing references)
		//IL_0221: Unknown result type (might be due to invalid IL or missing references)
		//IL_0226: Unknown result type (might be due to invalid IL or missing references)
		if (_hasTextState && string.Equals(_lastTitle, title, StringComparison.Ordinal) && string.Equals(_lastOwner, owner, StringComparison.Ordinal) && string.Equals(_lastDistance, distance, StringComparison.Ordinal) && _lastPlaceAboveTarget == placeAboveTarget)
		{
			return;
		}
		if (_hasTextState && string.Equals(_lastTitle, title, StringComparison.Ordinal) && string.Equals(_lastOwner, owner, StringComparison.Ordinal) && _lastPlaceAboveTarget == placeAboveTarget)
		{
			_lastDistance = distance;
			((TMP_Text)_mainDistance).text = distance;
			return;
		}
		_hasTextState = true;
		_lastTitle = title;
		_lastOwner = owner;
		_lastDistance = distance;
		_lastPlaceAboveTarget = placeAboveTarget;
		if (!placeAboveTarget)
		{
			SetTextPart(_mainTitle, string.Empty, enabled: false, 0f, 24f, new Vector2(0.5f, 0.5f), Vector2.zero);
			SetTextPart(_mainOwner, string.Empty, enabled: false, 0f, 24f, new Vector2(0.5f, 0.5f), Vector2.zero);
			SetTextPart(_mainDistance, distance, enabled: true, 0f, 24f, new Vector2(0.5f, 0.5f), Vector2.zero);
			return;
		}
		int num = CountLines(title);
		float height = Mathf.Max(18f, (float)num * _fontSize * 1.15f);
		float num2 = Mathf.Max(16f, _fontSize * 0.78f * 1.15f);
		float num3 = Mathf.Max(16f, _fontSize * 0.78f * 1.15f);
		float y = 0f;
		float num4 = num3 + 1f;
		float y2 = (string.IsNullOrEmpty(owner) ? num4 : (num4 + num2 + 1f));
		SetTextPart(_mainTitle, title, enabled: true, y2, height, new Vector2(0.5f, 0f), Vector2.zero);
		SetTextPart(_mainOwner, owner, !string.IsNullOrEmpty(owner), num4, num2, new Vector2(0.5f, 0f), Vector2.zero);
		SetTextPart(_mainDistance, distance, enabled: true, y, num3, new Vector2(0.5f, 0f), Vector2.zero);
	}

	private void EnsureContent()
	{
		if (_contentDirty)
		{
			RefreshContent();
		}
	}

	private string GetDistanceText(float distance)
	{
		int num = Mathf.RoundToInt(distance);
		if (num == _lastDistanceMeters && !string.IsNullOrEmpty(_lastDistance))
		{
			return _lastDistance;
		}
		_lastDistanceMeters = num;
		return num.ToString(CultureInfo.InvariantCulture) + "m";
	}

	private static void SetTextPart(TextMeshProUGUI text, string value, bool enabled, float y, float height, Vector2 pivot, Vector2 position)
	{
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		((TMP_Text)text).text = value;
		((Behaviour)text).enabled = enabled;
		((TMP_Text)text).rectTransform.sizeDelta = new Vector2(420f, height);
		((TMP_Text)text).rectTransform.pivot = pivot;
		((TMP_Text)text).rectTransform.anchoredPosition = position + new Vector2(0f, y);
	}

	private static int CountLines(string value)
	{
		int num = 1;
		if (!string.IsNullOrEmpty(value))
		{
			for (int i = 0; i < value.Length; i++)
			{
				if (value[i] == '\n')
				{
					num++;
				}
			}
		}
		return num;
	}
}

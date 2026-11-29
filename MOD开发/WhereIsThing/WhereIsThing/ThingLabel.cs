using System;
using System.Globalization;
using TMPro;
using UnityEngine;

namespace WhereIsThing
{
    internal sealed class ThingLabel
    {
        private readonly string _key;
        internal readonly int ColorId, ColorCategory;
        private readonly bool _sky;
        private int _rgb = -1;
        internal void Tint(int rgb)
        {
            if (_rgb == rgb || _root == null) return;
            _rgb = rgb;
            _arrow.color = _mainTitle.color = new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
        }
        private readonly Transform _target;
        private readonly Func<Vector3> _skyDirectionProvider;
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
        private const float SkyLabelFontScale = 3f;
        private const float RowGap = 1f;

        public ThingLabel(string key, Transform canvas, Transform target, Func<string> titleProvider, Func<bool> isValid,
            Func<Vector3> positionProvider, Func<string> ownerProvider, TMP_FontAsset font, Material titleMaterial,
            Material detailMaterial, float fontSize, int colorId, int category, bool sky,
            Func<Vector3> skyDirectionProvider = null)
        {
            ColorId = colorId; ColorCategory = category; _sky = sky;
            _key = key;
            _target = target;
            _positionProvider = positionProvider;
            _skyDirectionProvider = skyDirectionProvider;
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

            _mainTitle = CreateText("MainTitle", font, titleMaterial, GetTitleFontSize());
            _mainOwner = CreateText("OwnerName", font, detailMaterial, _fontSize * OwnerFontScale);
            _mainDistance = CreateText("Distance", font, detailMaterial, _fontSize * DistanceFontScale);
            _mainTitle.color = new Color(0.875f, 0.855f, 0.761f, 1f);
            _mainOwner.color = new Color(0.847f, 0.788f, 0.584f, 1f);
            _mainDistance.color = new Color(0.784f, 0.745f, 0.600f, 1f);

            GameObject arrowObject = new GameObject("OffscreenDirection");
            arrowObject.transform.SetParent(_rootTransform, false);
            arrowObject.layer = 5;
            _arrow = arrowObject.AddComponent<TextMeshProUGUI>();
            _arrowTransform = _arrow.rectTransform;
            _arrow.font = font;
            _arrow.fontSharedMaterial = titleMaterial;
            _arrow.UpdateMeshPadding();
            _arrow.text = "^";
            _arrow.alignment = TextAlignmentOptions.Center;
            _arrow.fontSize = _sky ? 33f : 22f;
            _arrow.color = new Color(1f, 0.85f, 0.2f, 1f);
            _arrow.raycastTarget = false;
            float arrowSize = _sky ? 27f : 18f;
            _arrow.rectTransform.sizeDelta = new Vector2(arrowSize, arrowSize);
            _arrow.rectTransform.anchoredPosition = new Vector2(0f, _sky ? -36f : -28f);
            _arrow.enabled = false;
            _root.SetActive(false);
        }

        internal System.Collections.Generic.LinkedListNode<ThingLabel> ColorNode;
        internal Transform Anchor => _target;
        internal bool IsVisible => _visible;
        internal Vector3 ScreenPosition => _rootTransform.position;
        internal float SkyCollisionRadius => _arrowEnabled
            ? _arrow.rectTransform.sizeDelta.x * 0.5f
            : _mainTitle.fontSize * 1.25f;
        public string Key { get { return _key; } }
        public bool IsValid { get { return _target != null && _isValid != null && _isValid(); } }

        internal void OffsetScreenPosition(Vector3 offset)
        {
            _rootTransform.position += offset;
        }

        public void ApplyStyle(TMP_FontAsset font, Material titleMaterial, Material detailMaterial, float fontSize)
        {
            if (font == null)
            {
                return;
            }

            _fontSize = Mathf.Clamp(fontSize, 10f, 64f);
            _hasTextState = false;
            ApplyFont(_mainTitle, font, titleMaterial, GetTitleFontSize());
            ApplyFont(_mainOwner, font, detailMaterial, _fontSize * OwnerFontScale);
            ApplyFont(_mainDistance, font, detailMaterial, _fontSize * DistanceFontScale);
            _arrow.font = font;
            _arrow.fontSharedMaterial = titleMaterial;
            _arrow.fontSize = _sky ? 33f : 22f;
            _arrow.fontSizeMax = _arrow.fontSize;
            _arrow.fontSizeMin = Mathf.Max(8f, _arrow.fontSize * 0.65f);
            _arrow.UpdateMeshPadding();
        }

        public void RefreshContent()
        {
            _cachedTitle = _titleProvider == null ? string.Empty : (_titleProvider() ?? string.Empty);
            _cachedOwner = _ownerProvider == null ? string.Empty : (_ownerProvider() ?? string.Empty).Trim();
            _contentDirty = false;
        }

        public bool Update(Camera camera, Vector3 cameraPosition, float maxDistance, bool showOffscreen,
            Vector2 screenCenter, float edge, ProjectionProfiler timing = null)
        {
            if (camera == null)
            {
                timing?.PositionDone();
                SetVisible(false);
                return true;
            }

            Vector3 skyViewport = Vector3.zero;
            bool inFront;
            float squaredDistance = 0f;
            Vector3 worldPosition = Vector3.zero;
            Vector3 viewport;
            if (_sky)
            {
                Vector3 skyDirection = _skyDirectionProvider == null ? -_target.forward : _skyDirectionProvider();
                Vector3 cameraDirection = camera.transform.InverseTransformDirection(skyDirection);
                skyViewport = SkyDirectionProjection.Project(cameraDirection, camera.fieldOfView, camera.aspect);
                inFront = cameraDirection.z > 0f;
                viewport = new Vector3(skyViewport.x, skyViewport.y, inFront ? 1f : -1f);
            }
            else
            {
                Vector3 targetPosition = _positionProvider == null ? _target.position : _positionProvider();
                squaredDistance = (targetPosition - cameraPosition).sqrMagnitude;
                if (!ThingLabelRange.WithinSquared(squaredDistance, maxDistance, 10f))
                {
                    timing?.PositionDone();
                    SetVisible(false);
                    return false;
                }
                if (!ThingLabelRange.WithinSquared(squaredDistance, maxDistance))
                {
                    timing?.PositionDone();
                    SetVisible(false);
                    return true;
                }
                worldPosition = targetPosition + Vector3.up * 0.8f;
                viewport = camera.WorldToViewportPoint(worldPosition);
                inFront = viewport.z > 0f;
            }
            bool onScreen = inFront && viewport.x >= 0f && viewport.x <= 1f && viewport.y >= 0f && viewport.y <= 1f;

            if (onScreen)
            {
                _rootTransform.position = _sky
                    ? new Vector3(skyViewport.x * Screen.width, skyViewport.y * Screen.height, 0f)
                    : camera.WorldToScreenPoint(worldPosition);
                timing?.PositionDone();
                EnsureContent();
                SetText(_cachedTitle, _cachedOwner, _sky ? string.Empty : GetDistanceText(Mathf.Sqrt(squaredDistance)), true);
                if (_arrowEnabled) _arrow.enabled = _arrowEnabled = false;
                SetVisible(true);
                return true;
            }

            if (!showOffscreen)
            {
                timing?.PositionDone();
                SetVisible(false);
                return true;
            }

            Vector2 direction = new Vector2(viewport.x - 0.5f, viewport.y - 0.5f);
            if (!inFront)
            {
                direction = -direction;
            }
            if (direction.sqrMagnitude < 0.001f)
            {
                direction = Vector2.up;
            }
            direction.Normalize();
            _rootTransform.position = screenCenter + direction * edge;
            timing?.PositionDone();
            SetText(string.Empty, string.Empty, _sky ? string.Empty : GetDistanceText(Mathf.Sqrt(squaredDistance)), false);
            if (!_arrowEnabled) _arrow.enabled = _arrowEnabled = true;
            _arrowTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f);
            SetVisible(true);
            return true;
        }

        public void Dispose()
        {
            if (_root != null)
            {
                UnityEngine.Object.Destroy(_root);
            }
        }

        private TextMeshProUGUI CreateText(string name, TMP_FontAsset font, Material material, float size)
        {
            GameObject textObject = new GameObject(name);
            textObject.transform.SetParent(_root.transform, false);
            textObject.layer = 5;
            TextMeshProUGUI text = textObject.AddComponent<TextMeshProUGUI>();
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            text.overflowMode = TextOverflowModes.Ellipsis;
            text.richText = false;
            text.font = font;
            text.fontSharedMaterial = material;
            text.UpdateMeshPadding();
            text.fontStyle = FontStyles.Normal;
            text.fontSize = Mathf.Clamp(size, 8f, _sky && name == "MainTitle" ? 128f : 64f);
            text.fontSizeMax = text.fontSize;
            text.fontSizeMin = Mathf.Max(8f, text.fontSize * 0.65f);
            text.enableAutoSizing = true;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.rectTransform.sizeDelta = new Vector2(LabelWidth, 24f);
            text.rectTransform.anchoredPosition = Vector2.zero;
            return text;
        }

        private static void ApplyFont(TextMeshProUGUI text, TMP_FontAsset font, Material material, float size)
        {
            text.font = font;
            text.fontSharedMaterial = material;
            text.UpdateMeshPadding();
            text.fontSize = Mathf.Clamp(size, 8f, size > 64f ? 128f : 64f);
            text.fontSizeMax = text.fontSize;
            text.fontSizeMin = Mathf.Max(8f, text.fontSize * 0.65f);
        }

        private void SetVisible(bool visible)
        {
            if (_visible == visible)
            {
                return;
            }

            _visible = visible;
            _group.alpha = visible ? 1f : 0f;
            _root.SetActive(visible);
        }

        private void SetText(string title, string owner, string distance, bool placeAboveTarget)
        {
            if (_hasTextState && string.Equals(_lastTitle, title, StringComparison.Ordinal) &&
                string.Equals(_lastOwner, owner, StringComparison.Ordinal) &&
                string.Equals(_lastDistance, distance, StringComparison.Ordinal) &&
                _lastPlaceAboveTarget == placeAboveTarget)
            {
                return;
            }

            if (_hasTextState && string.Equals(_lastTitle, title, StringComparison.Ordinal) &&
                string.Equals(_lastOwner, owner, StringComparison.Ordinal) && _lastPlaceAboveTarget == placeAboveTarget)
            {
                // Distance changes do not require title layout or player-name updates.
                _lastDistance = distance;
                _mainDistance.text = distance;
                return;
            }

            _hasTextState = true;
            _lastTitle = title;
            _lastOwner = owner;
            _lastDistance = distance;
            _lastPlaceAboveTarget = placeAboveTarget;
            if (!placeAboveTarget)
            {
                SetTextPart(_mainTitle, string.Empty, false, 0f, 24f, new Vector2(0.5f, 0.5f), Vector2.zero);
                SetTextPart(_mainOwner, string.Empty, false, 0f, 24f, new Vector2(0.5f, 0.5f), Vector2.zero);
                SetTextPart(_mainDistance, distance, true, 0f, 24f, new Vector2(0.5f, 0.5f), Vector2.zero);
                return;
            }

            int titleLines = CountLines(title);
            float titleHeight = Mathf.Max(18f, titleLines * GetTitleFontSize() * 1.15f);
            float ownerHeight = Mathf.Max(16f, _fontSize * OwnerFontScale * 1.15f);
            float distanceHeight = Mathf.Max(16f, _fontSize * DistanceFontScale * 1.15f);
            float distanceY = 0f;
            float ownerY = distanceHeight + RowGap;
            float titleY = string.IsNullOrEmpty(owner) ? ownerY : ownerY + ownerHeight + RowGap;

            SetTextPart(_mainTitle, title, true, titleY, titleHeight, new Vector2(0.5f, 0f), Vector2.zero);
            SetTextPart(_mainOwner, owner, !string.IsNullOrEmpty(owner), ownerY, ownerHeight, new Vector2(0.5f, 0f), Vector2.zero);
            SetTextPart(_mainDistance, distance, true, distanceY, distanceHeight, new Vector2(0.5f, 0f), Vector2.zero);
        }

        private float GetTitleFontSize()
        {
            return Mathf.Clamp(_fontSize * (_sky ? SkyLabelFontScale : 1f), 8f, _sky ? 128f : 64f);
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
            int distanceMeters = Mathf.RoundToInt(distance);
            if (distanceMeters == _lastDistanceMeters && !string.IsNullOrEmpty(_lastDistance))
            {
                return _lastDistance;
            }

            _lastDistanceMeters = distanceMeters;
            return distanceMeters.ToString(CultureInfo.InvariantCulture) + "m";
        }

        private static void SetTextPart(TextMeshProUGUI text, string value, bool enabled, float y, float height,
            Vector2 pivot, Vector2 position)
        {
            text.text = value;
            text.enabled = enabled;
            text.rectTransform.sizeDelta = new Vector2(LabelWidth, height);
            text.rectTransform.pivot = pivot;
            text.rectTransform.anchoredPosition = position + new Vector2(0f, y);
        }

        private static int CountLines(string value)
        {
            int lines = 1;
            if (!string.IsNullOrEmpty(value))
            {
                foreach (char character in value)
                {
                    if (character == '\n')
                    {
                        lines++;
                    }
                }
            }
            return lines;
        }

    }
}

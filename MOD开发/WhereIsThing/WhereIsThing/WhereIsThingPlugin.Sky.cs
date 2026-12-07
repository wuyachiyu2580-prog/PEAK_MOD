using System;
using UnityEngine;

namespace WhereIsThing
{
    public sealed partial class WhereIsThingPlugin
    {
        private const string SkyLabelKey = "sky";
        private bool _combinedSkyLabel;

        private void UpdateSkyLabels(Camera camera)
        {
            using var skyTiming = _phaseProfiler.Measure(46);
            var clock = DayNightManager.instance;
            bool showSun = false;
            bool showMoon = false;
            if (camera != null && clock != null)
            {
                // During a special-day blend the game disables both lights but keeps their directions.
                bool specialBlend = clock.specialDaySunBlend >= 0.5f;
                showSun = ShouldShowSkyLight(ThingSceneTargetType.Sun, clock.sun, specialBlend);
                showMoon = ShouldShowSkyLight(ThingSceneTargetType.Moon, clock.moon, specialBlend);
            }

            if (_phaseProfiler.Active)
                _phaseProfiler.Window.SkyMaskSeen |= 1 << ((showSun ? 1 : 0) | (showMoon ? 2 : 0));
            if (!showSun && !showMoon)
            {
                RemoveLabel(SkyLabelKey);
                return;
            }

            // The combined marker uses the sun's direction and configured color.
            var type = showSun ? ThingSceneTargetType.Sun : ThingSceneTargetType.Moon;
            Transform anchor = (showSun ? clock.sun : clock.moon).transform;
            bool combined = showSun && showMoon;
            if (_labels.TryGetValue(SkyLabelKey, out var label))
            {
                if (label.Anchor == anchor && label.ColorId == SceneColorId(type))
                {
                    if (_combinedSkyLabel != combined)
                    {
                        _combinedSkyLabel = combined;
                        label.RefreshContent();
                    }
                    return;
                }
                RemoveLabel(SkyLabelKey);
            }

            _combinedSkyLabel = combined;
            CreateSkyLabel(type, anchor);
        }

        private bool ShouldShowSkyLight(ThingSceneTargetType type, Light light, bool specialBlend)
        {
            return _selectedSceneTargetTypes.Contains(type) && light != null && (specialBlend || light.isActiveAndEnabled);
        }

        private void CreateSkyLabel(ThingSceneTargetType type, Transform target)
        {
            TfaSkyCompatibility.Refresh(DayNightManager.instance);
            Func<Vector3> skyDirectionProvider = TfaSkyCompatibility.IsAvailable
                ? (Func<Vector3>)(() => GetSkyDirection(target))
                : null;
            CreateColoredLabel(SkyLabelKey, target, () => ThingCatalog.GetSkyLabelName(type, _combinedSkyLabel, _nameLanguage.Value),
                () => target != null, null, null, SceneColorId(type), true, skyDirectionProvider);
        }

        private Vector3 GetSkyDirection(Transform target)
        {
            return TfaSkyCompatibility.AdjustDirection(DayNightManager.instance, target, -target.forward);
        }

        private void RefreshSkyLabelProjectionAfterGameUpdate()
        {
            if (!_displayActive || !_enabled.Value || _canvas == null || _labelFont == null)
            {
                return;
            }

            using var lateTiming = _phaseProfiler.Measure(47);
            TfaSkyCompatibility.Refresh(DayNightManager.instance);
            if (!TfaSkyCompatibility.IsAvailable) return;
            Camera camera = GetMainCamera();
            UpdateSkyLabels(camera);
            if (!_labels.TryGetValue(SkyLabelKey, out var label)) return;

            int width = Screen.width, height = Screen.height;
            Vector2 center = new Vector2(width * 0.5f, height * 0.5f);
            float edge = Mathf.Min(width, height) * 0.42f;
            if (!label.IsValid || !label.Update(camera, camera.transform.position, _maxDistance.Value, _showOffscreen.Value, center, edge))
            {
                RemoveLabel(SkyLabelKey);
            }
        }
    }
}

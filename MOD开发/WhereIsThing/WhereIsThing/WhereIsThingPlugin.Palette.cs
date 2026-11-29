using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using UnityEngine;
using Stopwatch = System.Diagnostics.Stopwatch;

namespace WhereIsThing
{
    public sealed partial class WhereIsThingPlugin
    {
        private readonly LabelPalette _palette = new LabelPalette();
        private readonly Dictionary<int,int> _colorAliases = new Dictionary<int,int>();
        private readonly Dictionary<int,int> _colorCategories = new Dictionary<int,int>();
        private readonly LinkedList<ThingLabel> _colorLabels = new LinkedList<ThingLabel>();
        private LinkedListNode<ThingLabel> _nextColor;
        private ConfigEntry<string> _localColors;
        private PaletteWindow _paletteWindow;
        private static int SceneColorId(ThingSceneTargetType type) => 65536 + (int)type;
        private static int LuggageColorId(ThingLuggageType type) => 131072 + (int)type;
        private static int DefinitionColorId(ThingTargetDefinition def)
        {
            if (def.IsLuggage) return LuggageColorId(def.IsLuggageGroup ? def.LuggageMembers[0] : def.LuggageType);
            if (def.IsSceneTarget) return SceneColorId(def.SceneTargetType);
            return def.ItemIds.Min(id => (int)id);
        }
        private void BindPalette()
        {
            _localColors = Config.Bind("Display", "LocalLabelColors", string.Empty, new ConfigDescription("Local label palette and overrides, managed in the preset window.", null, "Hidden"));
            _palette.Load(_localColors.Value);
        }
        private void BuildPaletteIndex()
        {
            _colorAliases.Clear(); _colorCategories.Clear();
            foreach (var def in _catalog)
            {
                int key = DefinitionColorId(def);
                _colorCategories[key] = LabelPalette.Category(def.Category);
                foreach (ushort id in def.ItemIds) _colorAliases[id] = key;
            }
        }
        private int ResolveColorIdentity(ref int id)
        {
            if (_colorAliases.TryGetValue(id, out int alias)) id = alias;
            return _colorCategories.TryGetValue(id, out int category) ? category : LabelPalette.Category("Misc");
        }
        private void CreateColoredLabel(string key, Transform target, Func<string> title, Func<bool> valid, Func<Vector3> position,
            Func<string> owner, int colorId, bool sky, Func<Vector3> skyDirectionProvider = null)
        {
            int category = ResolveColorIdentity(ref colorId);
            var label = new ThingLabel(key, _canvas.transform, target, title, valid, position, owner, _labelFont, _labelTitleMaterial, _labelDetailMaterial, _fontSize.Value, colorId, category, sky, skyDirectionProvider);
            label.Tint(_palette.Resolve(colorId, category));
            _labels.Add(key, label);
            label.ColorNode = _colorLabels.AddFirst(label);
        }
        private void ForgetLabelColor(ThingLabel label)
        {
            var node = label.ColorNode;
            if (node == null) return;
            if (node == _nextColor) _nextColor = node.Next;
            _colorLabels.Remove(node);
            label.ColorNode = null;
        }
        private void ResetPaletteBatch() { _nextColor = null; _colorLabels.Clear(); }
        private void PaletteChanged()
        {
            _nextColor = _colorLabels.First;
            if (_nextColor != null) _phaseProfiler.BeginPaletteChange();
            _localColors.Value = _palette.Save();
            if (!Config.SaveOnConfigSet) PersistConfig();
            _window?.RefreshColorSwatches();
        }
        private void PumpPaletteChanges()
        {
            if (_nextColor == null) return;
            using (_phaseProfiler.Measure(43))
            {
                long start = Stopwatch.GetTimestamp();
                for (int count = 0; _nextColor != null && count < 32; count++)
                {
                    var label = _nextColor.Value;
                    _nextColor = _nextColor.Next;
                    label.Tint(_palette.Resolve(label.ColorId, label.ColorCategory));
                    if (Stopwatch.GetTimestamp() - start >= Stopwatch.Frequency / 4000) break;
                }
                _phaseProfiler.RecordPaletteFrame(_nextColor == null);
            }
        }
        private void UpdateSkyLabels(Camera camera)
        {
            var clock = DayNightManager.instance;
            bool specialBlend = clock != null && clock.specialDaySunBlend >= 0.5f;
            UpdateSkyLabel("sky:sun", ThingSceneTargetType.Sun, camera != null && clock != null ? clock.sun : null, specialBlend);
            UpdateSkyLabel("sky:moon", ThingSceneTargetType.Moon, camera != null && clock != null ? clock.moon : null, specialBlend);
        }
        private void UpdateSkyLabel(string key, ThingSceneTargetType type, Light light, bool specialBlend)
        {
            _labels.TryGetValue(key, out var current);
            // The game disables both lights during special-day sky blending. Their
            // transforms still track celestial directions and remain valid anchors.
            bool active = _selectedSceneTargetTypes.Contains(type) && light != null && (light.isActiveAndEnabled || specialBlend);
            if (current != null && (!active || current.Anchor != light.transform)) { RemoveLabel(key); current = null; }
            if (active && current == null) CreateSkyLabel(key, type, light.transform);
        }
        private void CreateSkyLabel(string key, ThingSceneTargetType type, Transform target)
        {
            TfaSkyCompatibility.Refresh(DayNightManager.instance);
            Func<Vector3> skyDirectionProvider = TfaSkyCompatibility.IsAvailable
                ? (Func<Vector3>)(() => GetSkyDirection(target))
                : null;
            CreateColoredLabel(key, target, () => ThingCatalog.GetSceneTargetDisplayName(type, _nameLanguage.Value),
                () => target != null, null, null, SceneColorId(type), true, skyDirectionProvider);
        }
        private Vector3 GetSkyDirection(Transform target)
        {
            Vector3 direction = -target.forward;
            return TfaSkyCompatibility.AdjustDirection(DayNightManager.instance, target, direction);
        }
        private void RefreshSkyLabelProjectionAfterGameUpdate()
        {
            if (!_displayActive || !_enabled.Value || _canvas == null || _labelFont == null)
            {
                return;
            }

            Camera camera = GetMainCamera();
            if (camera == null)
            {
                return;
            }

            TfaSkyCompatibility.Refresh(DayNightManager.instance);
            if (!TfaSkyCompatibility.IsAvailable)
            {
                return;
            }

            UpdateSkyLabels(camera);
            int width = Screen.width;
            int height = Screen.height;
            Vector2 center = new Vector2(width * 0.5f, height * 0.5f);
            float edge = Mathf.Min(width, height) * 0.42f;
            Vector3 cameraPosition = camera.transform.position;
            float maxDistance = _maxDistance.Value;
            bool showOffscreen = _showOffscreen.Value;
            RefreshSkyLabelProjection("sky:sun", camera, cameraPosition, maxDistance, showOffscreen, center, edge);
            RefreshSkyLabelProjection("sky:moon", camera, cameraPosition, maxDistance, showOffscreen, center, edge);
            SeparateOverlappingSkyLabels();
        }
        private void RefreshSkyLabelProjection(string key, Camera camera, Vector3 cameraPosition, float maxDistance,
            bool showOffscreen, Vector2 center, float edge)
        {
            if (!_labels.TryGetValue(key, out var label))
            {
                return;
            }

            if (!label.IsValid || !label.Update(camera, cameraPosition, maxDistance, showOffscreen, center, edge))
            {
                RemoveLabel(key);
            }
        }
        private void SeparateOverlappingSkyLabels()
        {
            if (_canvas == null || !_labels.TryGetValue("sky:sun", out var sun) ||
                !_labels.TryGetValue("sky:moon", out var moon) || !sun.IsVisible || !moon.IsVisible)
            {
                return;
            }

            float scale = Mathf.Max(0.01f, _canvas.scaleFactor);
            float minimumSeparation = (sun.SkyCollisionRadius + moon.SkyCollisionRadius + 12f) * scale;
            if (SkyLabelLayout.TryComputeOffsets(sun.ScreenPosition, moon.ScreenPosition, minimumSeparation,
                out var sunOffset, out var moonOffset))
            {
                sun.OffsetScreenPosition(sunOffset);
                moon.OffsetScreenPosition(moonOffset);
            }
        }
        private PaletteWindow ColorWindow()
        {
            if (_paletteWindow == null) _paletteWindow = new PaletteWindow(_canvas.transform, _font, _palette, PaletteChanged);
            _paletteWindow.Owner = _window != null && _window.IsOpen ? _window.InputGroup : null;
            return _paletteWindow;
        }
        private void ClosePaletteWindow() => _paletteWindow?.Close();
        private void DisposePaletteWindow()
        {
            _paletteWindow?.Dispose();
            _paletteWindow = null;
        }
        private bool TickPaletteWindow()
        {
            if (_paletteWindow == null || !_paletteWindow.Open) return false;
            if ((!(_pickerWindow?.IsOpen ?? false) && !(_window?.IsOpen ?? false)) || Input.GetKeyDown(KeyCode.Escape) || (Input.GetKeyDown(_windowKey.Value) && IsAltHeld())) ClosePaletteWindow();
            return true;
        }
        private int[] DefinitionColorIds(ThingTargetDefinition def) => def.IsLuggageGroup ?
            def.LuggageMembers.Select(LuggageColorId).ToArray() : new[] { DefinitionColorId(def) };
        private void EditTargetColor(ThingTargetDefinition def)
        {
            ColorWindow().Edit(def.GetDisplayName(_nameLanguage.Value), LabelPalette.Category(def.Category), DefinitionColorIds(def));
        }
        private void EditCategoryColor(string category)
        {
            int categoryId = LabelPalette.Category(category);
            ColorWindow().EditCategory(ThingCatalog.GetCategoryDisplay(category, _nameLanguage.Value), categoryId);
        }
        private Color TargetColor(ThingTargetDefinition def) => PaletteWindow.ToColor(_palette.Resolve(DefinitionColorId(def), LabelPalette.Category(def.Category)));
        private Color CategoryColor(string category) => PaletteWindow.ToColor(_palette.CategoryColor(LabelPalette.Category(category)));
    }
}

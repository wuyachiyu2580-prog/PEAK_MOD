using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WhereIsThing
{
    internal sealed class PaletteWindow
    {
        private readonly TMP_FontAsset font;
        private readonly LabelPalette palette;
        private readonly Action changed;
        private readonly Func<bool> logOperations;
        private readonly Action<string> report;
        private int previewUpdates;
        private long previewTicks, peakPreviewTicks;
        private readonly RectTransform overlay, panel, canvasRect, editor;
        internal CanvasGroup Owner;
        private readonly Button[] recent = new Button[6];
        private readonly Button[] swatches = new Button[LabelPalette.Swatches.Length];
        private RectTransform selectionMark;
        private TMP_InputField hex;
        private TextMeshProUGUI heading, resetCaption;
        private readonly TextMeshProUGUI[] previewNames = new TextMeshProUGUI[3], previewArrows = new TextMeshProUGUI[3];
        private Button apply, cancel;
        private readonly Slider[] channels = new Slider[3];
        private readonly PaletteEdit edit = new PaletteEdit();
        private static readonly int[] Backdrops = { 0xDBE1E5, 0x304E3F, 0xAF502A };
        private static string T(string en, string zh) => ThingUi.IsChinese ? zh : en;
        internal static Color32 ToColor(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
        internal bool Open => overlay != null && overlay.gameObject.activeSelf;

        internal PaletteWindow(Transform canvas, TMP_FontAsset font, LabelPalette palette, Action changed, Func<bool> logOperations, Action<string> report)
        {
            this.font = font;
            this.palette = palette;
            this.changed = changed;
            this.logOperations = logOperations;
            this.report = report;
            canvasRect = (RectTransform)canvas;
            overlay = Rect(canvas, "LocalLabelColors");
            Stretch(overlay);
            overlay.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, .6f);
            panel = Rect(overlay, "Panel");
            panel.sizeDelta = new Vector2(540, 600);
            panel.gameObject.AddComponent<Image>().color = ToColor(0x272822);
            editor = Rect(panel, "Editor");
            Stretch(editor);
            BuildEditor();
            overlay.gameObject.SetActive(false);
        }

        private static RectTransform Rect(Transform parent, string name)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.gameObject.layer = 5;
            return rect;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private static RectTransform Box(Transform parent, string name, float x, float y, float width, float height)
        {
            var rect = Rect(parent, name);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
            return rect;
        }

        private TextMeshProUGUI Text(RectTransform parent, string value, float size = 16)
        {
            var rect = Rect(parent, "Text");
            Stretch(rect);
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.font = font;
            text.fontSize = size;
            text.text = value;
            text.richText = false;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            return text;
        }

        private Button Btn(RectTransform parent, string name, string value, int x, int y, int width, int height, Action click, out TextMeshProUGUI caption)
        {
            var rect = Box(parent, name, x, y, width, height);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = ToColor(0x494940);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(() => click());
            caption = value == null ? null : Text(rect, value);
            return button;
        }

        internal void EditCategory(string name, int category) => Edit(name, category, null);

        internal void Edit(string name, int category, int[] targetIds)
        {
            edit.Begin(palette, category, targetIds);
            overlay.SetAsLastSibling();
            overlay.gameObject.SetActive(true);
            if (Owner != null) Owner.interactable = false;
            UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(null);
            FitPanel();
            heading.text = name;
            foreach (var preview in previewNames) preview.text = name;
            resetCaption.text = targetIds == null ? T("Reset category", "恢复类别默认色") : T("Use category color", "跟随类别颜色");
            for (int i = 0; i < recent.Length; i++)
            {
                recent[i].gameObject.SetActive(i < palette.Recent.Count);
                if (i < palette.Recent.Count) recent[i].image.color = ToColor(palette.Recent[i]);
            }
            ShowDraft(true);
        }

        private void BuildEditor()
        {
            heading = Text(Box(editor, "Target", 14, 8, 512, 30), "", 20);
            string[] captions = { T("Snow", "雪地"), T("Forest", "林地"), T("Lava", "熔岩") };
            for (int i = 0; i < Backdrops.Length; i++)
            {
                int x = 14 + i * 172;
                Text(Box(editor, "BackdropCaption", x, 39, 166, 21), captions[i], 15);
                var tile = Box(editor, "Backdrop", x, 62, 166, 59);
                tile.gameObject.AddComponent<Image>().color = ToColor(Backdrops[i]);
                var title = previewNames[i] = Text(Box(tile, "Name", 3, 2, 160, 33), "", 21);
                title.enableAutoSizing = true;
                title.fontSizeMax = 21f;
                title.fontSizeMin = 12f;
                title.textWrappingMode = TextWrappingModes.NoWrap;
                title.overflowMode = TextOverflowModes.Ellipsis;
                previewArrows[i] = Text(Box(tile, "Arrow", 0, 33, 166, 24), "^", 22);
            }

            for (int i = 0; i < LabelPalette.Swatches.Length; i++)
            {
                int color = LabelPalette.Swatches[i];
                int row = i / LabelPalette.SwatchColumns;
                int y = 133 + row * 31 + (row > 0 ? 4 : 0) + (row == 5 ? 4 : 0);
                var button = swatches[i] = Btn(editor, "Color" + i, null, 14 + i % LabelPalette.SwatchColumns * 42, y, 37, 26, () => SetDraft(color), out _);
                button.image.color = ToColor(color);
            }

            Text(Box(editor, "RecentLabel", 14, 332, 86, 32), T("Recent", "最近使用"));
            for (int i = 0; i < recent.Length; i++)
            {
                int index = i;
                recent[i] = Btn(editor, "Recent" + i, null, 104 + i * 42, 332, 36, 30, () => SetDraft(palette.Recent[index]), out _);
            }
            BuildSelectionMark();

            var field = Box(editor, "Hex", 14, 376, 150, 36);
            field.gameObject.AddComponent<Image>().color = ToColor(0x404038);
            var inputText = Text(field, "", 18);
            hex = field.gameObject.AddComponent<TMP_InputField>();
            hex.textViewport = field;
            hex.textComponent = inputText;
            hex.characterLimit = 7;
            hex.lineType = TMP_InputField.LineType.SingleLine;
            hex.onValueChanged.AddListener(value =>
            {
                if (LabelPalette.TryRgb(value, out int rgb)) SetDraft(rgb, false);
                else apply.interactable = false;
            });
            Btn(editor, "MoreColors", T("More colors", "更多颜色"), 174, 376, 154, 36,
                () => SetFineExpanded(!fine.gameObject.activeSelf), out _);
            Btn(editor, "Reset", "", 350, 376, 174, 36, () => { edit.UseInherited(palette); ShowDraft(true); }, out resetCaption);

            fine = Box(editor, "RGB", 14, 422, 510, 92);
            fine.gameObject.SetActive(false);
            for (int i = 0; i < 3; i++)
            {
                int shift = 16 - i * 8;
                Text(Box(fine, "ChannelLabel", 0, i * 28, 34, 26), new[] { "R", "G", "B" }[i]);
                channels[i] = Channel(fine, 42, i * 28, shift);
            }
            apply = Btn(editor, "Apply", T("Apply", "应用"), 96, 520, 160, 42, Commit, out _);
            cancel = Btn(editor, "Cancel", T("Cancel", "取消"), 274, 520, 160, 42, Close, out _);
            SetFineExpanded(false);
        }

        private RectTransform fine;

        private void SetFineExpanded(bool expanded)
        {
            fine.gameObject.SetActive(expanded);
            panel.sizeDelta = new Vector2(540f, expanded ? 596f : 490f);
            float buttonTop = expanded ? 530f : 428f;
            ((RectTransform)apply.transform).anchoredPosition = new Vector2(96f, -buttonTop);
            ((RectTransform)cancel.transform).anchoredPosition = new Vector2(274f, -buttonTop);
            FitPanel();
        }

        private void FitPanel()
        {
            var size = canvasRect.rect.size;
            if (size.x <= 0f || size.y <= 0f) size = new Vector2(Screen.width, Screen.height);
            panel.localScale = Vector3.one * Mathf.Min(1f, Mathf.Min(size.x / 550f, size.y / (panel.sizeDelta.y + 10f)));
        }

        internal void SetPreviewStyle(TMP_FontAsset labelFont, Material titleMaterial)
        {
            for (int i = 0; i < previewNames.Length; i++)
            {
                ApplyPreviewStyle(previewNames[i], labelFont, titleMaterial);
                ApplyPreviewStyle(previewArrows[i], labelFont, titleMaterial);
            }
        }

        private void ApplyPreviewStyle(TextMeshProUGUI text, TMP_FontAsset labelFont, Material titleMaterial)
        {
            text.font = labelFont != null ? labelFont : font;
            if (titleMaterial != null) text.fontSharedMaterial = titleMaterial;
            else if (text.font != null) text.fontSharedMaterial = text.font.material;
            text.UpdateMeshPadding();
        }

        private void BuildSelectionMark()
        {
            // Draw one movable tick so every UI font, including CJK fonts, can display it.
            selectionMark = Rect(editor, "SelectedColor");
            selectionMark.sizeDelta = new Vector2(18, 16);
            var backing = selectionMark.gameObject.AddComponent<Image>();
            backing.color = ToColor(0x242424);
            backing.raycastTarget = false;
            AddTickStroke(-3.6f, -1.4f, 6f, -45f);
            AddTickStroke(2.1f, 0.6f, 11f, 45f);
            selectionMark.gameObject.SetActive(false);
        }

        private void AddTickStroke(float x, float y, float length, float angle)
        {
            var stroke = Rect(selectionMark, "Tick");
            stroke.sizeDelta = new Vector2(length, 2.5f);
            stroke.anchoredPosition = new Vector2(x, y);
            stroke.localRotation = Quaternion.Euler(0f, 0f, angle);
            var image = stroke.gameObject.AddComponent<Image>();
            image.color = Color.white;
            image.raycastTarget = false;
        }

        private Slider Channel(RectTransform parent, int x, int y, int shift)
        {
            var bar = Box(parent, "Slider", x, y, 448, 24);
            bar.gameObject.AddComponent<Image>().color = ToColor(0x51534A);
            var handle = Box(bar, "Handle", 0, 0, 14, 24);
            handle.pivot = new Vector2(.5f, .5f);
            var handleImage = handle.gameObject.AddComponent<Image>();
            handleImage.color = Color.white;
            var slider = bar.gameObject.AddComponent<Slider>();
            slider.handleRect = handle;
            slider.targetGraphic = handleImage;
            slider.wholeNumbers = true;
            slider.maxValue = 255;
            slider.onValueChanged.AddListener(value => SetDraft((edit.Color & ~(255 << shift)) | ((int)value << shift)));
            return slider;
        }

        private void SetDraft(int color, bool updateHex = true)
        {
            edit.Choose(color);
            ShowDraft(updateHex);
        }

        private void ShowDraft(bool updateHex)
        {
            bool measure = logOperations();
            long start = measure ? System.Diagnostics.Stopwatch.GetTimestamp() : 0;
            int color = edit.Color;
            apply.interactable = true;
            Color32 tint = ToColor(color);
            for (int i = 0; i < previewNames.Length; i++)
            {
                previewNames[i].color = tint;
                previewArrows[i].color = tint;
            }
            UpdateSelectionMark(color);
            if (updateHex) hex.SetTextWithoutNotify("#" + color.ToString("X6"));
            for (int i = 0; i < channels.Length; i++) channels[i].SetValueWithoutNotify((color >> (16 - 8 * i)) & 255);
            if (measure)
            {
                long ticks = System.Diagnostics.Stopwatch.GetTimestamp() - start;
                previewUpdates++;
                previewTicks += ticks;
                peakPreviewTicks = Math.Max(peakPreviewTicks, ticks);
            }
        }

        private void UpdateSelectionMark(int color)
        {
            int index = Array.IndexOf(LabelPalette.Swatches, color);
            Button match = index >= 0 ? swatches[index] : null;
            if (match == null)
            {
                index = palette.Recent.IndexOf(color);
                if (index >= 0) match = recent[index];
            }
            if (match != null && selectionMark.parent != match.transform)
            {
                selectionMark.SetParent(match.transform, false);
                selectionMark.anchoredPosition = Vector2.zero;
            }
            selectionMark.gameObject.SetActive(match != null);
        }

        private void Commit()
        {
            edit.Apply(palette);
            changed();
            Close();
        }

        internal void Close()
        {
            if (!Open) return;
            if (previewUpdates > 0)
            {
                double scale = 1000d / System.Diagnostics.Stopwatch.Frequency;
                report(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                    "PalettePreview endFrame={0} updates={1} totalMs={2:F4} maxMs={3:F4}",
                    Time.frameCount, previewUpdates, previewTicks * scale, peakPreviewTicks * scale));
                previewUpdates = 0;
                previewTicks = peakPreviewTicks = 0;
            }
            overlay.gameObject.SetActive(false);
            if (Owner != null) Owner.interactable = true;
            Owner = null;
        }

        internal void Dispose()
        {
            Close();
            if (overlay != null) UnityEngine.Object.Destroy(overlay.gameObject);
        }
    }
}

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
        private readonly RectTransform overlay, panel, canvasRect, editor;
        internal CanvasGroup Owner;
        private readonly Button[] recent = new Button[6];
        private TMP_InputField hex;
        private TextMeshProUGUI preview, heading, resetCaption, backgroundCaption;
        private Image previewBackground;
        private Button apply, cancel;
        private readonly Slider[] channels = new Slider[3];
        private int background;
        private readonly PaletteEdit edit = new PaletteEdit();
        private int[] ids;
        private static readonly int[] Backdrops = { 0xDBE1E5, 0x304E3F, 0xAF502A };
        private static string T(string en, string zh) => ThingUi.IsChinese ? zh : en;
        internal static Color32 ToColor(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
        internal bool Open => overlay != null && overlay.gameObject.activeSelf;

        internal PaletteWindow(Transform canvas, TMP_FontAsset font, LabelPalette palette, Action changed)
        {
            this.font = font;
            this.palette = palette;
            this.changed = changed;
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
            caption = value.Length == 0 ? null : Text(rect, value);
            return button;
        }

        internal void EditCategory(string name, int category) => Edit(name, category, null);

        internal void Edit(string name, int category, int[] targetIds)
        {
            ids = targetIds;
            edit.Begin(palette, category, targetIds);
            overlay.SetAsLastSibling();
            overlay.gameObject.SetActive(true);
            if (Owner != null) Owner.interactable = false;
            UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(null);
            var size = canvasRect.rect.size;
            if (size.x <= 0f || size.y <= 0f) size = new Vector2(Screen.width, Screen.height);
            panel.localScale = Vector3.one * Mathf.Min(1f, Mathf.Min(size.x / 550f, size.y / (panel.sizeDelta.y + 10f)));
            heading.text = name;
            preview.text = "^  " + name;
            resetCaption.text = targetIds == null ? T("Reset category", "恢复类别默认色") : T("Use category color", "跟随类别颜色");
            for (int i = 0; i < recent.Length; i++)
            {
                recent[i].gameObject.SetActive(i < palette.Recent.Count);
                if (i < palette.Recent.Count) recent[i].image.color = ToColor(palette.Recent[i]);
            }
            ShowDraft(true);
            UpdateBackground();
        }

        private void BuildEditor()
        {
            heading = Text(Box(editor, "Target", 14, 8, 512, 30), "", 20);
            var display = Box(editor, "Preview", 14, 42, 326, 44);
            previewBackground = display.gameObject.AddComponent<Image>();
            preview = Text(display, "", 20);
            preview.outlineColor = Color.black;
            preview.outlineWidth = .12f;
            Btn(editor, "Backdrop", "", 350, 42, 174, 44, () => { background = (background + 1) % 3; UpdateBackground(); }, out backgroundCaption);

            for (int i = 0; i < LabelPalette.Swatches.Length; i++)
            {
                int color = LabelPalette.Swatches[i];
                var button = Btn(editor, "Color" + i, "", 14 + i % 12 * 42, 98 + i / 12 * 31, 37, 26, () => SetDraft(color), out _);
                button.image.color = ToColor(color);
            }

            Text(Box(editor, "RecentLabel", 14, 292, 86, 32), T("Recent", "最近使用"));
            for (int i = 0; i < recent.Length; i++)
            {
                int index = i;
                recent[i] = Btn(editor, "Recent" + i, "", 104 + i * 42, 292, 36, 30, () => SetDraft(palette.Recent[index]), out _);
            }

            var field = Box(editor, "Hex", 14, 336, 150, 36);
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
            Btn(editor, "MoreColors", T("More colors", "更多颜色"), 174, 336, 154, 36,
                () => SetFineExpanded(!fine.gameObject.activeSelf), out _);
            Btn(editor, "Reset", "", 350, 336, 174, 36, () => { edit.UseInherited(palette); ShowDraft(true); }, out resetCaption);

            fine = Box(editor, "RGB", 14, 382, 510, 92);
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
            panel.sizeDelta = new Vector2(540f, expanded ? 600f : 470f);
            float buttonTop = expanded ? 520f : 390f;
            ((RectTransform)apply.transform).anchoredPosition = new Vector2(96f, -buttonTop);
            ((RectTransform)cancel.transform).anchoredPosition = new Vector2(274f, -buttonTop);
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
            int color = edit.Color;
            apply.interactable = true;
            preview.color = ToColor(color);
            if (updateHex) hex.SetTextWithoutNotify("#" + color.ToString("X6"));
            for (int i = 0; i < channels.Length; i++) channels[i].SetValueWithoutNotify((color >> (16 - 8 * i)) & 255);
        }

        private void UpdateBackground()
        {
            previewBackground.color = ToColor(Backdrops[background]);
            backgroundCaption.text = new[] { T("Snow", "雪地"), T("Forest", "林地"), T("Lava", "熔岩") }[background];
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

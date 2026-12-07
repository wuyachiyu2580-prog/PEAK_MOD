using System.Collections;
using TMPro;
using UnityEngine;

namespace WhereIsThing
{
    public sealed partial class WhereIsThingPlugin
    {
        private TextMeshProUGUI _emptyPresetHint;
        private Coroutine _hidePresetHint;

        private void ShowEmptyPresetHint()
        {
            if (_canvas == null || !EnsureLabelFont(false)) return;
            if (_emptyPresetHint == null)
            {
                var obj = new GameObject("WhereIsThingScanHint", typeof(RectTransform));
                obj.transform.SetParent(_canvas.transform, false);
                _emptyPresetHint = obj.AddComponent<TextMeshProUGUI>();
                var rect = _emptyPresetHint.rectTransform;
                rect.anchorMin = rect.anchorMax = new Vector2(.5f, .77f);
                rect.anchoredPosition = Vector2.zero;
                rect.sizeDelta = new Vector2(640f, 48f);
                _emptyPresetHint.fontSize = 25f;
                _emptyPresetHint.alignment = TextAlignmentOptions.Center;
                _emptyPresetHint.raycastTarget = false;
            }
            _emptyPresetHint.font = _labelFont;
            _emptyPresetHint.fontSharedMaterial = _labelTitleMaterial;
            _emptyPresetHint.text = ThingUi.Text("Please enable at least one preset.", "请至少开启一个预设");
            _emptyPresetHint.gameObject.SetActive(true);
            if (_hidePresetHint != null) StopCoroutine(_hidePresetHint);
            _hidePresetHint = StartCoroutine(HidePresetHintAfterDelay());
        }

        private IEnumerator HidePresetHintAfterDelay()
        {
            yield return new WaitForSecondsRealtime(2f);
            if (_emptyPresetHint != null) _emptyPresetHint.gameObject.SetActive(false);
            _hidePresetHint = null;
        }
    }
}

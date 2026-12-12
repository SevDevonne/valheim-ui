using System;
using UnityEngine;
using UnityEngine.UI;
using static ValeriusUI.NativeUI;

namespace ValeriusUI
{
    public static partial class UI
    {
        public sealed class QuantitySelector
        {
            public GameObject Root;
            public InputField Field;
            public Text Stock, Slash;
            public Button Minus, Plus;
            private int _minimum, _maximum, _value;
            private bool _enabled, _requestedEnabled, _ratioInitialized;
            public int Value => _value;
            public Action<int> Changed;
            public SliderControl LinkedSlider;

            public void SetSliderRange(int value, int minimum, int maximum, int cap, bool complete) =>
                SetSliderRange(value, minimum, maximum, minimum, cap, complete);

            public void SetSliderRange(int value, int minimum, int maximum, int selectableMinimum, int cap, bool complete)
            {
                Set(value, selectableMinimum, cap, cap > selectableMinimum);
                LinkedSlider.SetRange(Value, minimum, maximum, selectableMinimum, cap, complete);
            }

            public void SetFont(Font font)
            {
                SetInputFieldFont(Field, font);
                SetTextFont(Stock, font);
                SetTextFont(Slash, font);
                var signedDisplay = Field.GetComponent<NativeSignedInputDisplay>();
                if (signedDisplay != null)
                    SetTextFont(signedDisplay.Display, font);
                if (Stock != null)
                    CenterRatio();
            }

            public void Set(int value) => Set(value, _minimum, _maximum, _requestedEnabled, true);

            public void SetRange(int minimum, int maximum) => Set(_value, minimum, maximum, _requestedEnabled, true);

            public void SetEnabled(bool enabled) => Set(_value, _minimum, _maximum, enabled);

            public void Set(int value, int minimum, int maximum, bool enabled, bool forceText = false)
            {
                bool rangeChanged = !_ratioInitialized || _minimum != minimum || _maximum != Math.Max(minimum, maximum);
                _minimum = minimum;
                _maximum = Math.Max(minimum, maximum);
                _value = Mathf.Clamp(value, _minimum, _maximum);
                _requestedEnabled = enabled;
                _enabled = enabled && _maximum > _minimum;
                bool outside = int.TryParse(Field.text, out int typed) && (typed < _minimum || typed > _maximum);
                if (forceText || !Field.isFocused || outside || !_enabled)
                {
                    Field.SetTextWithoutNotify(_value.ToString());
                }

                Field.interactable = _enabled;
                if (Stock != null)
                {
                    Stock.text = _maximum.ToString("N0");
                    if (rangeChanged)
                        CenterRatio();
                }

                SetButtonEnabled(Minus, _enabled && _value > _minimum);
                SetButtonEnabled(Plus, _enabled && _value < _maximum);
            }

            private void CenterRatio()
            {
                _ratioInitialized = true;
                float width = ((RectTransform)Field.transform).rect.width;
                float height = ((RectTransform)Field.transform).rect.height;
                Text input = Field.textComponent;
                input.fontSize = Stock.fontSize = 16;
                input.resizeTextMinSize = Stock.resizeTextMinSize = 14;
                input.resizeTextMaxSize = Stock.resizeTextMaxSize = 16;
                // Reserve space for the full selectable range, including a sign if needed.
                // InputField.textComponent.text can contain only the currently visible substring.
                const float slashWidth = 10f, padding = 2f;
                float available = Mathf.Max(2f, width - slashWidth - 2f * padding);
                float valueWidth = Mathf.Max(10f, Mathf.Max(Measure(input, _minimum.ToString()),
                    Measure(input, _maximum.ToString())) + 4f);
                float stockWidth = Mathf.Max(10f, Measure(Stock, Stock.text) + 4f);
                if (valueWidth + stockWidth > available)
                {
                    float scale = available / (valueWidth + stockWidth);
                    valueWidth *= scale;
                    stockWidth *= scale;
                    int size = Mathf.Max(8, Mathf.FloorToInt(16f * scale));
                    input.fontSize = Stock.fontSize = size;
                    input.resizeTextMinSize = Stock.resizeTextMinSize = Mathf.Min(12, size);
                    input.resizeTextMaxSize = Stock.resizeTextMaxSize = size;
                }
                float x = (width - valueWidth - slashWidth - stockWidth) * .5f;
                SetRect(input.gameObject, new Rect(x, 0, valueWidth, height));
                if (Field.placeholder != null)
                    SetRect(Field.placeholder.gameObject, new Rect(x, 0, valueWidth, height));
                SetRect(Slash.gameObject, new Rect(x + valueWidth, 0, slashWidth, height));
                SetRect(Stock.gameObject, new Rect(x + valueWidth + slashWidth, 0, stockWidth, height));
                Field.ForceLabelUpdate();
            }

            private static float Measure(Text text, string value)
            {
                var settings = text.GetGenerationSettings(Vector2.zero);
                settings.resizeTextForBestFit = false;
                settings.horizontalOverflow = HorizontalWrapMode.Overflow;
                return Mathf.Ceil(text.cachedTextGeneratorForLayout.GetPreferredWidth(value, settings) / text.pixelsPerUnit);
            }

            public void Select(int value, bool forceText)
            {
                if (!_enabled)
                {
                    return;
                }

                Set(value, _minimum, _maximum, true, forceText);
                Changed?.Invoke(_value);
            }

            public void Edit(string raw, bool finished)
            {
                Select(int.TryParse(raw, out int value) ? value : 0, finished);
            }

            public void Step(int direction)
            {
                int target = direction < 0 ? _minimum : _maximum;
                Select(ShiftHeld ? target : _value + direction, true);
            }
        }

        public static QuantitySelector CreateSliderQuantitySelector(Transform parent, Rect sliderRect, Rect quantityRect,
            int amount, int minimum, int maximum, int selectableMaximum, bool complete,
            Func<int, string> formatCaption, Transform tooltipParent, Image artwork, Action<int> changed, bool preview = false)
        {
            QuantitySelector quantity = null;
            var slider = CreateSignedSlider(parent, value => quantity?.Select(value, true), amount, minimum, maximum,
                sliderRect, selectableMaximum: selectableMaximum, complete: complete,
                formatCaption: formatCaption, tooltipParent: tooltipParent, artwork: artwork, preview: preview);
            quantity = CreateQuantitySelector(parent, value =>
            {
                if (slider.Value != value)
                    slider.Set(value);
                changed?.Invoke(value);
            }, amount, minimum, selectableMaximum, quantityRect, enabled: selectableMaximum > minimum, preview: preview);
            quantity.LinkedSlider = slider;
            slider.Set(quantity.Value);
            return quantity;
        }

        public static QuantitySelector CreateQuantitySelector(Transform parent, Action<int> onChanged,
            int amount, int minimum, int maximum, Rect rect, bool showMaximum = false, bool enabled = true, bool preview = false, Font font = null)
        {
            const float height = 28f;
            float buttonWidth = showMaximum ? 24f : 28f;
            float gap = showMaximum ? 6f : 8f;
            float fieldWidth = rect.width - 2f * (buttonWidth + gap) - (showMaximum ? 2f : 0f);
            GameObject root = CreatePanel(parent, rect, false);
            InputField field = CreateInputField(root.transform, null, amount.ToString(),
                new Rect(buttonWidth + gap, 0, fieldWidth, height),
                showMaximum ? new Rect(2, 0, 27, height) : new Rect(2, 0, fieldWidth - 4, height),
                showMaximum ? 16 : 17,
                showMaximum ? TextAnchor.MiddleRight : TextAnchor.MiddleCenter,
                InputField.ContentType.IntegerNumber, font: font);
            GameObject surface = field.gameObject;
            field.characterLimit = showMaximum ? 5 : 9;
            var stepper = new QuantitySelector { Root = root, Field = field, Changed = onChanged };
            if (showMaximum)
            {
                stepper.Slash = CreateText(surface.transform, "/", new Rect(29, 0, 8, height), 14, font, Color.white, TextAnchor.MiddleCenter);
                stepper.Stock = CreateText(surface.transform, maximum.ToString("N0"), new Rect(38, 0, fieldWidth - 40, height), 16, font);
            }
            else
            {
                Text display = CreateText(surface.transform, "", new Rect(2, 0, fieldWidth - 4, height), 17,
                    font, Color.white, TextAnchor.MiddleCenter);
                display.supportRichText = true;
                var signedDisplay = field.gameObject.AddComponent<NativeSignedInputDisplay>();
                signedDisplay.Field = field;
                signedDisplay.Display = display;
            }
            stepper.Minus = CreateDecrementButton(root.transform, preview ? null : (Action)(() => stepper.Step(-1)), new Rect(0, 0, buttonWidth, height));
            stepper.Plus = CreateIncrementButton(root.transform, preview ? null : (Action)(() => stepper.Step(1)), new Rect(rect.width - buttonWidth, 0, buttonWidth, height));
            if (!preview)
            {
                field.onValueChanged.AddListener(raw => stepper.Edit(raw, false));
                field.onEndEdit.AddListener(raw => stepper.Edit(raw, true));
            }
            stepper.Set(amount, minimum, maximum, enabled, true);
            return stepper;
        }
    }
    public sealed class NativeSignedInputDisplay : MonoBehaviour
    {
        public InputField Field;
        public Text Display;

        private string _lastText;
        private bool? _editing;
        private RectTransform _displayRect;
        private Vector2 _basePosition;

        private void LateUpdate()
        {
            if (Field == null || Display == null)
            {
                return;
            }

            if (_displayRect == null)
            {
                _displayRect = Display.GetComponent<RectTransform>();
                if (_displayRect != null)
                {
                    _basePosition = _displayRect.anchoredPosition;
                }
            }
            bool editing = Field.isFocused;
            if (_editing != editing)
            {
                _editing = editing;
                Display.enabled = !editing;
                Field.textComponent.color = editing ? Color.white : Color.clear;
            }
            if (editing || _lastText == Field.text)
                return;

            _lastText = Field.text;
            bool parsed = int.TryParse(_lastText, out int value);
            Display.text = parsed ? UI.NativeSignedQuantity(value, true, "0") : _lastText;
            if (_displayRect != null)
                _displayRect.anchoredPosition = _basePosition + new Vector2(parsed && value < 0 ? -4f : 0f, 0f);
        }

    }
}

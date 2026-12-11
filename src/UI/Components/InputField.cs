using System;
using Jotunn.Managers;
using UnityEngine;
using UnityEngine.UI;
using static ValeriusUI.NativeUI;

namespace ValeriusUI
{

    public static partial class UI
    {
        // Keep Jötunn’s input behaviour and artwork; change only the text layout.
        public static InputField CreateInputField(Transform parent, Action<string> onChanged, string value,
            Rect rect, Rect? textRect = null, int fontSize = 16, TextAnchor alignment = TextAnchor.MiddleLeft,
            InputField.ContentType contentType = InputField.ContentType.Standard,
            Font font = null, string placeholderText = "")
        {
            GameObject go = GUIManager.Instance.CreateInputField(parent,
                new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero,
                contentType, placeholderText, fontSize, rect.width, rect.height);
            SetRect(go, rect);
            foreach (Transform child in go.GetComponentsInChildren<Transform>(true))
            {
                child.gameObject.layer = parent.gameObject.layer;
            }

            InputField field = go.GetComponent<InputField>();
            field.customCaretColor = true;
            field.caretColor = Color.white;
            field.caretWidth = 2;
            field.selectionColor = NativeWithAlpha(NativeHeadingColor, .32f);
            // Retain the native frame; use the game's focused artwork when available.
            if (field.targetGraphic is Image frame)
            {
                Sprite highlight = GUIManager.Instance.GetSprite("text_field_highlight");
                Sprite disabled = GUIManager.Instance.GetSprite("text_field_disabled");
                if (frame.sprite != null && highlight != null && disabled != null)
                {
                    var state = field.spriteState;
                    state.highlightedSprite = highlight;
                    state.selectedSprite = highlight;
                    state.pressedSprite = highlight;
                    state.disabledSprite = disabled;
                    field.spriteState = state;
                    field.transition = Selectable.Transition.SpriteSwap;
                }
            }
            ConfigureNativeInputText(field.textComponent, textRect, fontSize, font, alignment, Color.white);
            if (field.placeholder is Text placeholder)
            {
                ConfigureNativeInputText(placeholder, textRect, fontSize, font, alignment, NativeWithAlpha(NativeSecondaryText, .68f));
                placeholder.text = placeholderText;
                placeholder.fontStyle = FontStyle.Italic;
            }
            field.SetTextWithoutNotify(value ?? "");
            if (onChanged != null)
            {
                field.onValueChanged.AddListener(raw => onChanged(raw));
            }
            return field;
        }

        public static void SetInputFieldFont(InputField field, Font font)
        {
            if (field == null)
                return;
            SetTextFont(field.textComponent, font);
            if (field.placeholder is Text placeholder)
                SetTextFont(placeholder, font);
            field.ForceLabelUpdate();
        }

        public static void SetInputFieldEnabled(InputField field, bool enabled)
        {
            if (field == null)
                return;
            field.interactable = enabled;
            if (field.textComponent != null)
                field.textComponent.color = enabled ? Color.white : NativeDisabledText;
            if (field.placeholder is Text placeholder)
                placeholder.color = enabled ? NativeWithAlpha(NativeSecondaryText, .68f)
                    : NativeWithAlpha(NativeDisabledText, .65f);
        }

        private static void ConfigureNativeInputText(Text text, Rect? rect, int size,
            Font font, TextAnchor alignment, Color color)
        {
            if (rect.HasValue)
            {
                SetRect(text.gameObject, rect.Value);
            }
            SetTextFont(text, font);
            text.fontSize = size;
            ConfigureTextLayout(text, size, alignment);
            if (!rect.HasValue)
                text.resizeTextForBestFit = false;
            text.color = color;
            text.supportRichText = false;
        }
    }
}

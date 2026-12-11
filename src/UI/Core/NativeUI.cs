using System;
using System.Collections.Generic;
using System.Linq;
using Jotunn.Managers;
using UnityEngine;
using UnityEngine.UI;
using static ValeriusUI.UI;

namespace ValeriusUI
{
    // Implementation-only adapters for native/Jötunn controls and layout primitives.
    // Keep their existing layout, styling and callbacks separate from the ValeriusUI API.
    public static partial class NativeUI
    {
        public enum ButtonKind
        {
            Normal, Increase, Decrease, Primary
        }

        public static IEnumerable<Graphic> ButtonCaptions(Button button)
        {
            return button.GetComponentsInChildren<Graphic>(true)
                .Where(graphic => graphic is Text or TMPro.TMP_Text);
        }

        public static void ApplyButtonEnabled(Button button, bool enabled, bool force)
        {
            if (button == null || (!force && button.interactable == enabled))
            {
                return;
            }

            button.interactable = enabled;
            var info = button.GetComponent<NativeInfoButtonVisual>();
            if (info != null)
            {
                info.Refresh();
                return;
            }

            var appearance = button.GetComponent<ButtonCaptionStyle>();
            Color color = enabled ? (appearance != null ? appearance.EnabledColor : NativeButtonText) : NativeDisabledText;
            foreach (Graphic graphic in ButtonCaptions(button))
            {
                var pulse = graphic.GetComponent<NativePulseGraphic>();
                if (pulse != null)
                {
                    pulse.enabled = enabled;
                }
                graphic.color = color;
            }
        }

        public static Button CreateButton(Transform parent, Action onClick, string caption, Rect rect,
            bool enabled = true, Font font = null) =>
            CreateButtonCore(parent, onClick, caption, rect, enabled, false, ButtonKind.Normal, font: font);

        public static Button CreateButtonCore(Transform parent, Action onClick, string caption, Rect rect,
            bool enabled, bool repeat, ButtonKind kind, bool pulseCaption = false, Font font = null)
        {
            GameObject go = GUIManager.Instance.CreateButton(caption ?? "", parent,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero,
                rect.width, rect.height);
            SetRect(go, rect);
            Button button = go.GetComponent<Button>();
            if (font != null)
                SetButtonFont(button, font);
            // Use the native compact button artwork for +/- controls.
            if (kind == ButtonKind.Increase || kind == ButtonKind.Decrease)
                ApplySmallButtonArtwork(button);

            if (kind != ButtonKind.Normal)
            {
                go.AddComponent<ButtonCaptionStyle>().EnabledColor = kind switch
                {
                    ButtonKind.Primary => NativeHeadingColor,
                    _ => Color.white
                };
            }
            if (kind == ButtonKind.Primary && pulseCaption)
                AddCaptionPulse(button);

            ApplyButtonEnabled(button, enabled, true);
            BindButtonAction(button, onClick, repeat);
            return button;
        }

        private static void ApplySmallButtonArtwork(Button button)
        {
            if (!(button.targetGraphic is Image image))
                return;
            Sprite normal = GUIManager.Instance.GetSprite("button_small");
            Sprite highlighted = GUIManager.Instance.GetSprite("button_small_highlight");
            Sprite pressed = GUIManager.Instance.GetSprite("button_small_pressed");
            Sprite disabled = GUIManager.Instance.GetSprite("button_small_disabled");
            if (normal == null || highlighted == null || pressed == null || disabled == null)
                return;

            image.sprite = normal;
            image.type = normal.border.sqrMagnitude > 0f ? Image.Type.Sliced : Image.Type.Simple;
            image.color = Color.white;
            var state = button.spriteState;
            state.highlightedSprite = highlighted;
            state.selectedSprite = highlighted;
            state.pressedSprite = pressed;
            state.disabledSprite = disabled;
            button.spriteState = state;
            button.transition = Selectable.Transition.SpriteSwap;
        }

        private static void AddCaptionPulse(Button button)
        {
            foreach (Graphic graphic in ButtonCaptions(button))
            {
                var pulse = graphic.gameObject.AddComponent<NativePulseGraphic>();
                pulse.Target = graphic;
                pulse.BaseColor = NativeHeadingColor;
                pulse.PulseColor = Color.white;
                pulse.Speed = 1f / 1.4f;
            }
        }

        private static void BindButtonAction(Button button, Action onClick, bool repeat)
        {
            if (onClick == null)
                return;
            if (!repeat)
            {
                button.onClick.AddListener(() => onClick());
                return;
            }

            var component = button.gameObject.AddComponent<NativeRepeatButton>();
            component.Button = button;
            component.Action = onClick;
            button.onClick.AddListener(component.Click);
        }

        public static Font NativeHeadingFont()
        {
            Font font = GUIManager.Instance.NorseBold;
            return font != null ? font : GUIManager.Instance.AveriaSerifBold;
        }

        public static Font ResolveTextFont(Font font) => font ?? GUIManager.Instance.AveriaSerif;

        public static Text CreateText(Transform parent, string value, Rect rect, int size = 16,
            Font font = null, Color? tint = null, TextAnchor alignment = TextAnchor.MiddleLeft)
        {
            GameObject go = GUIManager.Instance.CreateText(value ?? "", parent,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero,
                ResolveTextFont(font),
                size, tint ?? Color.white, true, Color.black, rect.width, rect.height, false);
            SetRect(go, rect);
            Text text = go.GetComponent<Text>();
            ConfigureTextLayout(text, size, alignment);
            return text;
        }

        public static void ConfigureTextLayout(Text text, int size, TextAnchor alignment)
        {
            text.alignment = alignment;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = Mathf.Max(12, size - 2);
            text.resizeTextMaxSize = size;
            text.raycastTarget = false;
        }

        public static Image CreateImage(Transform parent, Color color, Rect rect)
        {
            Image image = CreatePanel(parent, rect, false).AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        public static Image CreateImage(Transform parent, Sprite sprite, Rect rect)
        {
            Image image = CreateImage(parent, Color.white, rect);
            image.sprite = sprite;
            image.preserveAspect = true;
            return image;
        }

        public static GameObject CreatePanel(Transform parent, Rect rect, bool background = true, Color? color = null)
        {
            GameObject go = new GameObject("UI_Group", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            go.layer = parent.gameObject.layer;
            SetRect(go, rect);
            if (background)
            {
                Image image = go.AddComponent<Image>();
                image.color = color ?? NativePanelColor;
                image.raycastTarget = false;
            }
            return go;
        }

        public static void NativeHoverLabel(Button button, Rect rect, string caption)
        {
            if (button == null || CreateTooltip(button.gameObject, caption) != null)
            {
                return;
            }

            float width = 120f;
            float x = Mathf.Clamp(rect.x + (rect.width - width) / 2f, 0f, Mathf.Max(0f, ((RectTransform)button.transform.parent).rect.width - width));
            CreateRoundedTooltip(button.gameObject, button.transform.parent, caption, new Rect(x,
                rect.y + (rect.y < 50f ? rect.height + 3f : -27f), width, 24));
        }

        // Reuse the tooltip without callbacks or cross-world caching.
        public static UITooltip CreateTooltip(GameObject target, string caption)
        {
            if (target == null || InventoryGui.instance == null)
            {
                return null;
            }

            Button craftButton = InventoryGui.instance.m_craftButton;
            UITooltip source = craftButton == null ? null : craftButton.GetComponent<UITooltip>();
            if (source == null || source.m_tooltipPrefab == null)
            {

                return null;
            }

            UITooltip tooltip = target.GetComponent<UITooltip>();
            if (tooltip == null)
            {
                tooltip = target.AddComponent<UITooltip>();
            }

            tooltip.m_tooltipPrefab = source.m_tooltipPrefab;
            SetNativeTooltipText(tooltip, caption);
            tooltip.enabled = true;
            return tooltip;
        }

        public static void SetNativeTooltipText(UITooltip tooltip, string caption)
        {
            if (tooltip != null)
            {
                tooltip.Set("", caption ?? "", null, Vector2.zero);
            }
        }
    }
}

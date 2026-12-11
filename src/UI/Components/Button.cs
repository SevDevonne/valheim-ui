using Jotunn.Managers;
using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static ValeriusUI.NativeUI;

namespace ValeriusUI
{
    public static partial class UI
    {

        public static void SetButtonEnabled(Button button, bool enabled) => ApplyButtonEnabled(button, enabled, false);

        public static void SetButtonText(Button button, string caption)
        {
            if (button == null)
            {
                return;
            }

            foreach (Graphic graphic in ButtonCaptions(button))
            {
                if (graphic is Text text)
                {
                    text.text = caption ?? "";
                }
                else if (graphic is TMPro.TMP_Text tmp)
                {
                    tmp.text = caption ?? "";
                }
            }
        }

        public static void SetButtonFont(Button button, Font font)
        {
            if (button == null)
                return;
            foreach (Graphic graphic in ButtonCaptions(button))
                if (graphic is Text text)
                    SetTextFont(text, font ?? GUIManager.Instance.AveriaSerifBold);
        }

        public static Button CreateRepeatButton(Transform parent, Action onClick, string caption, Rect rect,
            bool enabled = true, Font font = null) =>
            CreateButtonCore(parent, onClick, caption, rect, enabled, true, ButtonKind.Normal, font: font);

        public static Button CreatePrimaryButton(Transform parent, Action onClick, string caption, Rect rect,
            bool enabled = true, bool pulseCaption = false, Font font = null) =>
            CreateButtonCore(parent, onClick, caption, rect, enabled, false, ButtonKind.Primary, pulseCaption, font);

        public static Button CreateIncrementButton(Transform parent, Action onClick, Rect rect,
            bool enabled = true, bool repeat = true) =>
            CreateButtonCore(parent, onClick, "+", rect, enabled, repeat, ButtonKind.Increase);

        public static Button CreateDecrementButton(Transform parent, Action onClick, Rect rect,
            bool enabled = true, bool repeat = true) =>
            CreateButtonCore(parent, onClick, "−", rect, enabled, repeat, ButtonKind.Decrease);

        private static Sprite _refreshSprite;

        public static Button CreateResetButton(Transform parent, Action onClick, Rect rect, bool enabled = true) =>
            CreateResetButton(parent, onClick, rect, enabled, false);

        public static Button CreateRefreshButton(Transform parent, Action onClick, Rect rect, bool enabled = true) =>
            CreateResetButton(parent, onClick, rect, enabled, true);

        private static Button CreateResetButton(Transform parent, Action onClick, Rect rect, bool enabled,
            bool refresh)
        {
            Sprite sprite = NativeSprite("refresh_icon", ref _refreshSprite);
            string label = refresh ? "Refresh" : "Reset";
            string fallback = refresh ? "↻" : label;
            Button button = CreateButton(parent, onClick, sprite == null ? fallback : "", rect, enabled);

            if (button != null && sprite != null)
            {
                float size = Mathf.Min(8f, Mathf.Min(rect.width, rect.height) - 20f);
                Image icon = CreateImage(button.transform, sprite, new Rect((rect.width - size) / 2f, (rect.height - size) / 2f, size, size));
                icon.color = NativeResetTint;
            }

            if (button != null)
            {
                NativeHoverLabel(button, rect, label);
            }

            return button;
        }
    }

    public sealed class ButtonCaptionStyle : MonoBehaviour
    {
        public Color EnabledColor;
    }

    public sealed class NativeRepeatButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public Button Button;
        public Action Action;
        private bool _held, _repeated;
        private float _next;
        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left || Button == null || !Button.interactable)
            {
                return;
            }

            _held = true;
            _repeated = false;
            _next = Time.unscaledTime + .35f;
        }
        public void OnPointerUp(PointerEventData data)
        {
            _held = false;
        }
        public void OnPointerExit(PointerEventData data)
        {
            _held = false;
        }
        private void OnDisable()
        {
            _held = false;
            _repeated = false;
        }
        private void Update()
        {
            if (!_held)
            {
                return;
            }

            if (!Input.GetMouseButton(0) || Button == null || !Button.interactable)
            {
                _held = false;
                return;
            }
            if (Time.unscaledTime < _next)
            {
                return;
            }

            _repeated = true;
            _next = Time.unscaledTime + .075f;
            Action?.Invoke();
        }
        public void Click()
        {
            if (!_repeated)
            {
                Action?.Invoke();
            }

            _repeated = false;
        }
    }
}

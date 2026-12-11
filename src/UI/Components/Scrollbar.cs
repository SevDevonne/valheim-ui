using System;
using Jotunn.Managers;
using UnityEngine;
using UnityEngine.UI;
using static ValeriusUI.NativeUI;

namespace ValeriusUI
{
    public static partial class UI
    {
        public static Scrollbar CreateScrollbar(Transform parent, Action<float> onChanged, Rect rect,
            float value = 0f, float size = .25f, Scrollbar.Direction direction = Scrollbar.Direction.BottomToTop)
        {
            GameObject track = CreatePanel(parent, rect, false);

            Image trackImage = track.AddComponent<Image>();

            GameObject slide = CreatePanel(track.transform,
                new Rect(0, 0, rect.width, rect.height), false);

            RectTransform slideRect = slide.GetComponent<RectTransform>();
            slideRect.anchorMin = Vector2.zero;
            slideRect.anchorMax = Vector2.one;
            slideRect.offsetMin = slideRect.offsetMax = Vector2.zero;

            Image grip = slide.AddComponent<Image>();
            Scrollbar bar = track.AddComponent<Scrollbar>();
            bar.handleRect = slideRect;
            bar.targetGraphic = grip;
            bar.direction = direction;

            GUIManager.Instance.ApplyScrollbarStyle(bar);

            SetRect(track, rect);
            trackImage.sprite = null;
            trackImage.type = Image.Type.Simple;
            trackImage.color = NativeScrollbarTrack;
            grip.type = Image.Type.Sliced;

            bar.size = Mathf.Clamp01(size);
            bar.SetValueWithoutNotify(Mathf.Clamp01(value));
            if (onChanged != null)
                bar.onValueChanged.AddListener(v => onChanged(v));
            return bar;
        }
    }
}

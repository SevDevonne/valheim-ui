using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using static ValeriusUI.NativeUI;

namespace ValeriusUI
{
    public static partial class UI
    {
        private static readonly Dictionary<Sprite, Sprite> NativeAmberProgressSprites = new Dictionary<Sprite, Sprite>();

        private static readonly Dictionary<Sprite, Sprite> NativeNeutralProgressSprites = new Dictionary<Sprite, Sprite>();
        public sealed class ProgressBar
        {
            public GameObject Root;
            public RectTransform Fill;
            public Text Caption;
            public float Width;

            public void Set(float ratio)
            {
                // Clip the full-size artwork to keep its shading aligned.
                if (Fill != null)
                {
                    float width = Width * Mathf.Clamp01(ratio);
                    if (Fill.sizeDelta.x != width)
                        Fill.sizeDelta = new Vector2(width, Fill.sizeDelta.y);
                    if (Fill.gameObject.activeSelf != (width > 0f))
                        Fill.gameObject.SetActive(width > 0f);
                }
            }

            public void SetCompletion(float ratio, bool complete, Button action, bool enabled) =>
                SetCompletion(ratio, complete, action, enabled, false);

            public void SetCompletion(float ratio, bool complete, Button action, bool enabled, bool showProgressWhenBlocked)
            {
                bool showAction = complete && (enabled || !showProgressWhenBlocked);
                action.gameObject.SetActive(showAction);
                Root.SetActive(!showAction);
                SetButtonEnabled(action, enabled && complete);
                int percent = complete ? 100 : Mathf.Min(99, Mathf.FloorToInt(Mathf.Clamp01(ratio) * 100f));
                Set(complete ? 1f : ratio, percent + "% Complete");
            }

            public void SetFont(Font font) => SetTextFont(Caption, font);

            public void SetText(string caption)
            {
                if (Caption != null && Caption.text != caption)
                {
                    Caption.text = caption;
                }
            }

            public void Set(float ratio, string caption)
            {
                Set(ratio);
                SetText(caption);
            }
        }

        private static Sprite NativeAmberProgressSprite(Sprite source, bool neutral = false)
        {
            if (source == null)
            {
                return null;
            }

            var cache = neutral ? NativeNeutralProgressSprites : NativeAmberProgressSprites;
            if (cache.TryGetValue(source, out Sprite cached))
            {

                return cached;
            }

            Color tint = neutral ? Color.white : NativeProgressColor;
            Sprite recolored = RecolourSprite(source, neutral ? "UI_NeutralProgress" : "UI_AmberProgress", pixels =>
            {
                for (int i = 0; i < pixels.Length; i++)
                {
                    Color pixel = pixels[i];
                    float shade = Mathf.Clamp01(.36f + 1.5f * pixel.grayscale);
                    pixels[i] = new Color(tint.r * shade, tint.g * shade, tint.b * shade, pixel.a);
                }
                return true;
            }, "Could not recolour native progress artwork; using amber overlay: {0}", preserveBorder: true);
            cache[source] = recolored;
            return recolored;
        }

        public static ProgressBar CreateProgressBar(Transform parent, float ratio, Rect rect, string caption = "", Font font = null)
        {
            const float inset = 6f;
            GameObject root = CreatePanel(parent, rect, false);
            root.name = "UI_ProgressBar";
            parent = root.transform;
            rect = new Rect(0, 0, rect.width, rect.height);
            Button frame = CreateButton(parent, null, "", rect, true);
            Image frameImage = frame != null ? frame.targetGraphic as Image : null;
            if (frame != null)
            {
                frame.transition = Selectable.Transition.None;
                frame.interactable = false;
                foreach (Graphic graphic in frame.GetComponentsInChildren<Graphic>(true))
                {
                    graphic.raycastTarget = false;
                }

                if (frame.targetGraphic != null)
                {
                    frame.targetGraphic.canvasRenderer.SetColor(Color.white);
                }
            }
            float width = Mathf.Max(0f, rect.width - 2f * inset);
            float height = Mathf.Max(0f, rect.height - 2f * inset);
            var rounded = CreateRoundedSurface(parent, Color.white, new Rect(rect.x + inset, rect.y + inset, width, height));
            rounded.SetRadius(4f);
            Transform clip = rounded.transform;
            clip.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            Sprite amber = frameImage != null ? NativeAmberProgressSprite(frameImage.overrideSprite ?? frameImage.sprite) : null;
            if (amber != null)
            {
                // Resizing the sliced sprite would duplicate its rim.
                Image textured = CreatePanel(clip, new Rect(-inset, -inset, rect.width, rect.height), false).AddComponent<Image>();
                textured.sprite = amber;
                textured.type = frameImage.type;
                textured.fillCenter = frameImage.fillCenter;
                textured.preserveAspect = frameImage.preserveAspect;
                textured.pixelsPerUnitMultiplier = frameImage.pixelsPerUnitMultiplier;
                textured.color = Color.white;
                textured.raycastTarget = false;
            }
            else
            {
                CreateImage(clip, NativeWithAlpha(NativeProgressColor, NativeProgressOpacity), new Rect(0, 0, width, height));
            }
            var bar = new ProgressBar
            {
                Root = root,
                Width = width,
                Fill = clip.GetComponent<RectTransform>(),
                Caption = CreateText(parent, "", rect, 17, font, Color.white, TextAnchor.MiddleCenter)
            };
            bar.Set(ratio, caption);
            return bar;

        }

    }

}

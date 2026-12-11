using Jotunn.Managers;
using UnityEngine;
using UnityEngine.UI;
using static ValeriusUI.NativeUI;

namespace ValeriusUI
{
    public static partial class UI
    {
        public static GameObject CreateOutlinedPanel(Transform parent, Rect rect)
        {
            GameObject group = CreatePanel(parent, rect, false);
            Sprite sprite = GUIManager.Instance.GetSprite("panel_border_128");
            if (sprite != null && sprite.border.sqrMagnitude > 0f)
            {
                Image border = group.AddComponent<Image>();
                border.sprite = sprite;
                border.type = Image.Type.Sliced;
                border.fillCenter = false;
                border.color = Color.white;
                border.raycastTarget = false;
                Image highlight = CreatePanel(group.transform, new Rect(0, 0, rect.width, rect.height), false).AddComponent<Image>();
                highlight.sprite = sprite;
                highlight.type = Image.Type.Sliced;
                highlight.fillCenter = false;
                highlight.color = NativeWithAlpha(Color.white, .65f);
                highlight.raycastTarget = false;
                StretchOutline(highlight.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                return group;
            }

            const float stroke = NativeBorderWidth;
            Color gold = NativeGoldBorder;
            StretchOutline(CreateImage(group.transform, gold, new Rect()).rectTransform,
                new Vector2(0, 1), Vector2.one, new Vector2(0, -stroke), Vector2.zero);
            StretchOutline(CreateImage(group.transform, gold, new Rect()).rectTransform,
                Vector2.zero, new Vector2(1, 0), Vector2.zero, new Vector2(0, stroke));
            StretchOutline(CreateImage(group.transform, gold, new Rect()).rectTransform,
                Vector2.zero, new Vector2(0, 1), new Vector2(0, stroke), new Vector2(stroke, -stroke));
            StretchOutline(CreateImage(group.transform, gold, new Rect()).rectTransform,
                new Vector2(1, 0), Vector2.one, new Vector2(-stroke, stroke), new Vector2(0, -stroke));
            return group;
        }
        private static void StretchOutline(RectTransform rect, Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
        }
    }
}

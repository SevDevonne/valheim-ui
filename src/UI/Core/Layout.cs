using Jotunn.Managers;
using UnityEngine;
using UnityEngine.UI;
using static ValeriusUI.UI;

namespace ValeriusUI
{
    public static partial class NativeUI
    {
        public static void SetRect(GameObject element, Rect rect)
        {
            RectTransform rt = element.GetComponent<RectTransform>();

            Vector2 topLeft = new Vector2(0f, 1f);
            Vector2 position = new Vector2(rect.x, -rect.y);
            Vector2 size = new Vector2(rect.width, rect.height);
            if (rt.anchorMin != topLeft)
                rt.anchorMin = topLeft;
            if (rt.anchorMax != topLeft)
                rt.anchorMax = topLeft;
            if (rt.pivot != topLeft)
                rt.pivot = topLeft;
            if (rt.anchoredPosition != position)
                rt.anchoredPosition = position;
            if (rt.sizeDelta != size)
                rt.sizeDelta = size;
        }

        public static void AddDivider(Transform parent, float x, float y, float width)
        {
            Sprite sprite = GUIManager.Instance.GetSprite("panel_separator");
            if (sprite == null)
            {
                CreateImage(parent, NativeGoldBorder, new Rect(x, y, width, NativeBorderWidth));
                return;
            }
            Image divider = CreatePanel(parent, new Rect(x, y, width, NativeBorderWidth), false).AddComponent<Image>();
            divider.sprite = sprite;
            divider.type = Image.Type.Simple;
            divider.color = Color.white;
            divider.raycastTarget = false;
        }
    }
}


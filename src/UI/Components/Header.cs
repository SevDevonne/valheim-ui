using System;
using UnityEngine;
using UnityEngine.UI;
using static ValeriusUI.NativeUI;

namespace ValeriusUI
{
    public static partial class UI
    {
        public sealed class Header
        {
            public Button Button;
            public Text Heading;
            public NativeSortTriangle Triangle;
            public GameObject Root => Button.gameObject;

            public void SetSelected(bool selected)
            {
                Color tint = selected ? NativeHeadingColor : Color.white;
                Heading.color = tint;
                Triangle.color = tint;
            }

            public void SetAscending(bool ascending)
            {
                Triangle.Ascending = ascending;
                Triangle.SetVerticesDirty();
            }

            public void SetFont(Font font)
            {
                SetTextFont(Heading, font);
                LayoutCaption();
            }

            public void LayoutCaption()
            {
                Rect rect = ((RectTransform)Root.transform).rect;
                float available = Mathf.Max(1f, rect.width - 14f);
                SetRect(Heading.gameObject, new Rect(0, 0, available, rect.height));
                float textWidth = Mathf.Min(available, Heading.preferredWidth + 2f);
                float left = (rect.width - textWidth - 12f) / 2f;
                SetRect(Heading.gameObject, new Rect(left, 0, textWidth, rect.height));
                SetRect(Triangle.gameObject, new Rect(left + textWidth + 4f, (rect.height - 6f) / 2f, 8f, 6f));
            }

            public void SetEnabled(bool enabled) => Button.interactable = enabled;

            public void Set(bool selected, bool ascending)
            {
                SetSelected(selected);
                SetAscending(ascending);
            }
        }

        public static Header CreateHeader(Transform parent, Action onSort, string label, Rect rect, bool enabled = true, bool selected = false, bool ascending = false, Font font = null)
        {
            GameObject area = CreatePanel(parent, rect, false);
            Image surface = area.AddComponent<Image>();
            surface.color = NativeHitArea;
            Button button = area.AddComponent<Button>();
            button.targetGraphic = surface;
            button.interactable = enabled;
            button.onClick.AddListener(() => onSort?.Invoke());
            Text caption = CreateText(area.transform, label,
                new Rect(0, 0, Mathf.Max(1f, rect.width - 14f), rect.height), 16, font, Color.white, TextAnchor.MiddleCenter);
            var triangle = CreatePanel(area.transform, new Rect(0, 0, 8f, 6f), false)
                .AddComponent<NativeSortTriangle>();
            triangle.raycastTarget = false;
            var header = new Header { Button = button, Heading = caption, Triangle = triangle };
            header.LayoutCaption();
            header.Set(selected, ascending);
            return header;
        }
    }
    public sealed class NativeSortTriangle : MaskableGraphic
    {
        public bool Ascending;
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect rect = rectTransform.rect;
            float edge = Ascending ? rect.yMin : rect.yMax;
            float tip = Ascending ? rect.yMax : rect.yMin;
            mesh.AddVert(new Vector2(rect.xMin, edge), color, Vector2.zero);
            mesh.AddVert(new Vector2(rect.xMax, edge), color, Vector2.zero);
            mesh.AddVert(new Vector2(rect.center.x, tip), color, Vector2.zero);
            mesh.AddTriangle(0, 1, 2);
        }
    }
}

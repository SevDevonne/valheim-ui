using UnityEngine;
using UnityEngine.UI;
using static ValeriusUI.NativeUI;

namespace ValeriusUI
{
    public static partial class UI
    {
        public sealed class Checkmark
        {
            public GameObject Root;
            public Text Label;
            public NativeStrikethrough Strike;
            public NativeMarkerGraphic Marker;

            public void SetFont(Font font)
            {
                SetTextFont(Label, font);
                Strike.SetVerticesDirty();
            }

            public void Set(bool value)
            {
                Label.color = value ? NativeDisabledText : Color.white;
                Strike.enabled = value;
                Strike.color = Label.color;
                Strike.SetVerticesDirty();
                Color tint = value ? NativeHeadingColor : NativeInactiveMarkerColor;
                Marker.Set(tint);
            }
        }

        public static Checkmark CreateCheckmark(Transform parent, bool value, string label, Rect rect, string iconPrefab = null, Font font = null)
        {
            Transform row = CreatePanel(parent, rect, color: NativeRowColor).transform;
            if (!string.IsNullOrEmpty(iconPrefab))
            {
                CreateItemIcon(row, iconPrefab, new Rect(7, 2, 28, 28));
            }

            Text gateLabel = CreateText(row, label, new Rect(47, 0, rect.width - 105, rect.height), 17, font, value ? NativeDisabledText : Color.white);
            var marker = CreateMarker(row, value ? NativeHeadingColor : NativeInactiveMarkerColor, new Rect(rect.width - 39f + (NativeIndicatorSize - NativeMarkerSize) / 2f,
                (rect.height - NativeMarkerSize) / 2f, NativeMarkerSize, NativeMarkerSize));
            var toggle = new Checkmark { Root = row.gameObject, Label = gateLabel, Marker = marker, Strike = StrikeText(gateLabel) };
            toggle.Set(value);
            return toggle;
        }
    }
}

using System;
using UnityEngine;
using UnityEngine.UI;
using static ValeriusUI.NativeUI;

namespace ValeriusUI
{
    public static partial class UI
    {
        public static string NativeRequirementQuantity(int contributed, int required) =>
            contributed >= required ? required.ToString("N0") : contributed.ToString("N0") + " / " + required.ToString("N0");

        public static string NativeSignedQuantity(long value, bool signed = true, string format = "N0")
        {
            string digits = Math.Abs(value).ToString(format);
            return signed && value < 0
                ? "<color=#" + ColorUtility.ToHtmlStringRGB(NativeNegativeColor) + ">−</color> " + digits
                : digits;
        }

        public static void SetTextFont(Text label, Font font)
        {
            if (label != null)
                label.font = ResolveTextFont(font);
        }

        public static NativeStrikethrough StrikeText(Text label)
        {
            var go = CreatePanel(label.transform, new Rect(0, 0, 0, 0), false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = label.rectTransform.pivot;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var strike = go.AddComponent<NativeStrikethrough>();
            strike.Label = label;
            strike.color = label.color;
            strike.raycastTarget = false;
            strike.SetVerticesDirty();
            return strike;
        }

        public sealed class NativeStrikethrough : MaskableGraphic
        {
            public Text Label;

            protected override void OnPopulateMesh(VertexHelper mesh)
            {
                mesh.Clear();
                if (Label == null || Label.font == null || string.IsNullOrEmpty(Label.text))
                {
                    return;
                }

                var generator = Label.cachedTextGenerator;
                generator.Populate(Label.text, Label.GetGenerationSettings(Label.rectTransform.rect.size));
                var verts = generator.verts;
                var lines = generator.lines;
                int glyphCount = verts.Count / 4;
                if (glyphCount == 0 || lines.Count == 0 || Label.pixelsPerUnit <= 0f)
                {
                    return;
                }

                float scale = 1f / Label.pixelsPerUnit;
                Vector2 first = (Vector2)verts[0].position * scale;
                Vector2 rounding = Label.PixelAdjustPoint(first) - first;

                for (int line = 0; line < lines.Count; line++)
                {
                    int start = Mathf.Clamp(lines[line].startCharIdx, 0, glyphCount);
                    int end = line + 1 < lines.Count
                        ? Mathf.Clamp(lines[line + 1].startCharIdx, start, glyphCount) : glyphCount;
                    float left = float.PositiveInfinity, bottom = float.PositiveInfinity;
                    float right = float.NegativeInfinity, top = float.NegativeInfinity;
                    for (int glyph = start; glyph < end; glyph++)
                    {
                        float xMin = float.PositiveInfinity, yMin = float.PositiveInfinity;
                        float xMax = float.NegativeInfinity, yMax = float.NegativeInfinity;
                        for (int corner = 0; corner < 4; corner++)
                        {
                            Vector2 v = (Vector2)verts[glyph * 4 + corner].position * scale + rounding;
                            xMin = Mathf.Min(xMin, v.x);
                            xMax = Mathf.Max(xMax, v.x);
                            yMin = Mathf.Min(yMin, v.y);
                            yMax = Mathf.Max(yMax, v.y);
                        }
                        // Skip whitespace and the final empty glyph quad.
                        if (xMax - xMin < .01f || yMax - yMin < .01f)
                        {
                            continue;
                        }

                        left = Mathf.Min(left, xMin);
                        right = Mathf.Max(right, xMax);
                        bottom = Mathf.Min(bottom, yMin);
                        top = Mathf.Max(top, yMax);
                    }
                    if (!(right > left && top > bottom))
                    {
                        continue;
                    }

                    float y = Mathf.Lerp(bottom, top, .53f);
                    const float halfThickness = .75f;
                    int index = mesh.currentVertCount;
                    mesh.AddVert(new Vector2(left, y - halfThickness), color, Vector2.zero);
                    mesh.AddVert(new Vector2(left, y + halfThickness), color, Vector2.zero);
                    mesh.AddVert(new Vector2(right, y + halfThickness), color, Vector2.zero);
                    mesh.AddVert(new Vector2(right, y - halfThickness), color, Vector2.zero);
                    mesh.AddTriangle(index, index + 1, index + 2);
                    mesh.AddTriangle(index, index + 2, index + 3);
                }
            }
        }
    }

    public static partial class UI
    {
        public static void FitText(Text label, Transform panel, float width)
        {
            string fullName = label.text ?? "";
            if (fullName.Length == 0)
                return;
            label.resizeTextForBestFit = false;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.supportRichText = false;
            float fullWidth = label.preferredWidth;
            if (fullWidth <= width - 3f)
            {
                return;
            }

            int length = fullName.Length;
            do
            {
                length--;
                label.text = fullName.Substring(0, length).TrimEnd() + "…";
            } while (length > 0 && label.preferredWidth > width - 3f);

            label.raycastTarget = true;
            if (CreateTooltip(label.gameObject, fullName) != null)
            {
                return;
            }
            // Compatibility fallback stays outside the masked scroll content.

            float tipWidth = Mathf.Clamp(fullWidth + 18f, 120f, 440f);
            CreateRoundedTooltip(label.gameObject, panel, fullName, new Rect(8, 40, tipWidth, 36),
                label.rectTransform);
        }
    }
}

using System;
using UnityEngine;
using UnityEngine.UI;
using static ValeriusUI.NativeUI;

namespace ValeriusUI
{
    public static partial class UI
    {
        public static Color NativeActiveMarkerColor => NativeHeadingColor;

        public static Color NativeInactiveMarkerColor => Color.Lerp(NativeProgressTrack,
            Color.Lerp(NativeHeadingColor, NativeProgressTrack, NativeMutedMarkerBlend), .35f);

        public static NativeMarkerGraphic CreateMarker(Transform parent, Color color, Rect rect, bool outlined = true)
        {
            var disc = CreatePanel(parent, rect, false).AddComponent<NativeMarkerGraphic>();
            disc.Track = NativeProgressTrack;
            disc.Set(color);
            disc.SetOutlined(outlined);
            disc.raycastTarget = false;
            return disc;
        }

        public sealed class StepMarker
        {
            public GameObject Root;
            public NativeMarkerGraphic Marker;
            public int Step;
            public bool HighlightNext;

            public void Set(int current)
            {
                Color face = NativeInactiveMarkerColor;
                if (Step == current)
                {
                    face = NativeActiveMarkerColor;
                }
                else if (Step < current)
                {
                    face = Color.Lerp(NativeHeadingColor, NativeProgressTrack, NativeMutedMarkerBlend);
                }
                Marker.Set(face);
                Marker.SetOutlined(Step == current || (HighlightNext && Step == current + 1));
            }
        }

        public static StepMarker CreateMarker(Transform parent, int step, int current, Rect rect, bool highlightNext = false)
        {
            GameObject root = CreatePanel(parent, rect, false);
            Image hit = root.AddComponent<Image>();
            hit.color = NativeHitArea;
            var indicator = new StepMarker
            {
                Root = root,
                Step = step,
                HighlightNext = highlightNext,
                Marker = CreateMarker(root.transform, NativeInactiveMarkerColor, new Rect(0, 0, rect.width, rect.height))
            };
            indicator.Set(current);
            return indicator;
        }

        public static StepMarker[] CreateMarkerGroup(Transform parent, int count, int current, Vector2 origin,
            float pitch, Text hint, Func<int, string> label, bool highlightNext = false)
        {
            var markers = new StepMarker[count];
            for (int i = 0; i < count; i++)
            {
                int step = i + 1;
                StepMarker marker = CreateMarker(parent, step, current,
                    new Rect(origin.x + i * pitch, origin.y, NativeMarkerSize, NativeMarkerSize), highlightNext);
                if (label != null)
                    NativeMarkerTooltip(marker.Root, hint, () => label(step));
                markers[i] = marker;
            }
            return markers;
        }

        public static void NativeMarkerTooltip(GameObject marker, Text tooltip, Func<string> text)
        {
            if (CreateTooltip(marker, text()) != null)
            {
                return;
            }

            var trigger = marker.AddComponent<UnityEngine.EventSystems.EventTrigger>();
            var enter = new UnityEngine.EventSystems.EventTrigger.Entry
            {
                eventID = UnityEngine.EventSystems.EventTriggerType.PointerEnter
            };
            enter.callback.AddListener(_ => { if (tooltip != null) { tooltip.text = text(); } });
            trigger.triggers.Add(enter);
            var leave = new UnityEngine.EventSystems.EventTrigger.Entry
            {
                eventID = UnityEngine.EventSystems.EventTriggerType.PointerExit
            };
            leave.callback.AddListener(_ => { if (tooltip != null) { tooltip.text = ""; } });
            trigger.triggers.Add(leave);
        }

    }

    public sealed class NativeMarkerGraphic : MaskableGraphic
    {
        public Color Track;
        public Color Rim;
        public Color FaceInner;
        public Color FaceOuter;

        public void Set(Color value)
        {
            color = value;
            FaceInner = Color.Lerp(value, Color.white, .16f);
            FaceOuter = Color.Lerp(value, Track, .18f);
            SetVerticesDirty();
        }

        public void SetOutlined(bool outlined)
        {
            Rim = outlined ? UI.NativeGoldBorder : Track;
            SetVerticesDirty();
        }

        private const int Steps = 64;
        private static readonly Vector2[] Directions = CreateDirections();

        private static Vector2[] CreateDirections()
        {
            var directions = new Vector2[Steps];
            for (int i = 0; i < Steps; i++)
            {
                float angle = -2f * Mathf.PI * i / Steps;
                directions[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            }
            return directions;
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect rect = rectTransform.rect;
            float radius = Mathf.Min(rect.width, rect.height) * .5f;
            if (radius < 3f)
            {
                return;
            }

            const int steps = Steps;
            Vector2 center = rect.center;
            float faceRadius = radius * .54f;
            float innerRim = radius - 1.35f;
            Color faceInner = FaceInner.a > 0f ? FaceInner : Color.Lerp(color, Color.white, .16f);
            Color faceOuter = FaceOuter.a > 0f ? FaceOuter : Color.Lerp(color, Track, .18f);
            float[] radii = { faceRadius * .40f, faceRadius - .35f, faceRadius + .35f, innerRim - .35f,
                innerRim + .25f, radius - .55f, radius };
            Color rimTransparent = Rim;
            rimTransparent.a = 0f;
            Color[] colors = { faceInner, color, faceOuter, Track, Rim, Rim, rimTransparent };
            mesh.AddVert(center, faceInner, Vector2.zero);
            for (int band = 0; band < radii.Length; band++)
            {
                for (int i = 0; i < steps; i++)
                {
                    mesh.AddVert(center + Directions[i] * radii[band], colors[band], Vector2.zero);
                }
            }
            for (int i = 0; i < steps; i++)
            {
                int next = (i + 1) % steps;
                mesh.AddTriangle(0, 1 + i, 1 + next);
                for (int band = 1; band < radii.Length; band++)
                {
                    int inner = 1 + (band - 1) * steps;
                    int outer = inner + steps;
                    mesh.AddTriangle(inner + i, outer + i, outer + next);
                    mesh.AddTriangle(inner + i, outer + next, inner + next);
                }
            }
        }
    }
}

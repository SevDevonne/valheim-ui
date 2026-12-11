using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static ValeriusUI.NativeUI;

namespace ValeriusUI
{
    public static partial class UI
    {



        public static Button CreateInfoButton(Transform parent, string tooltip, Rect rect)
        {
            Button button = CreateButton(parent, null, "", rect);
            if (button == null)
            {

                return null;
            }

            Graphic original = button.targetGraphic;
            if (original != null)
            {
                original.enabled = false;
            }

            button.transition = Selectable.Transition.None;
            Navigation navigation = button.navigation;
            navigation.mode = Navigation.Mode.None;
            button.navigation = navigation;

            var disc = CreateMarker(button.transform, NativeInactiveMarkerColor, new Rect(0, 0, rect.width, rect.height), true);
            disc.Track = Color.Lerp(NativeProgressTrack, NativeInactiveMarkerColor, .22f);
            disc.FaceInner = Color.Lerp(NativeInactiveMarkerColor, Color.white, .14f);
            disc.FaceOuter = Color.Lerp(NativeInactiveMarkerColor, NativeProgressTrack, .15f);
            disc.raycastTarget = true;
            button.targetGraphic = disc;

            Text caption = CreateText(button.transform, "i", new Rect(0, 0, rect.width, rect.height), 15,
                null, NativeButtonText, TextAnchor.MiddleCenter);
            caption.fontStyle = FontStyle.Italic;
            caption.raycastTarget = false;

            var visual = button.gameObject.AddComponent<NativeInfoButtonVisual>();
            visual.Face = disc;
            visual.Caption = caption;
            if (!string.IsNullOrEmpty(tooltip))
            {
                NativeHoverLabel(button, rect, tooltip);
            }
            return button;
        }
    }

    public sealed class NativeInfoButtonVisual : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public NativeMarkerGraphic Face;
        public Text Caption;

        private static readonly Color FaceIdle = new Color(.31f, .25f, .17f, 1f);
        private static readonly Color FaceHover = new Color(.96f, .71f, .30f, 1f);
        private static readonly Color TrackColor = new Color(.16f, .14f, .12f, 1f);
        private static readonly Color RimIdle = new Color(.76f, .61f, .29f, 1f);
        private static readonly Color RimHover = new Color(.94f, .72f, .32f, 1f);
        private static readonly Color TextIdle = new Color(.88f, .85f, .78f, 1f);
        private static readonly Color TextHover = Color.white;

        private bool _hover;

        public void Refresh() => Apply(_hover);

        private void Apply(bool hover)
        {
            _hover = hover;
            Button button = GetComponent<Button>();
            bool enabled = button != null && button.interactable;
            hover &= enabled;
            if (Face != null)
            {
                Color face = hover ? FaceHover : FaceIdle;
                Face.color = face;
                Face.Track = Color.Lerp(TrackColor, face, .16f);
                Face.Rim = hover ? RimHover : RimIdle;
                Face.FaceInner = Color.Lerp(face, Color.white, hover ? .20f : .14f);
                Face.FaceOuter = Color.Lerp(face, TrackColor, hover ? .22f : .15f);
                Face.SetVerticesDirty();
            }
            if (Caption != null)
            {

                Caption.color = !enabled ? UI.NativeDisabledText : hover ? TextHover : TextIdle;
            }
        }

        public void OnPointerEnter(PointerEventData eventData) => Apply(true);
        public void OnPointerExit(PointerEventData eventData) => Apply(false);
        private void OnDisable() => Apply(false);
        private void Start() => Apply(false);
    }
}

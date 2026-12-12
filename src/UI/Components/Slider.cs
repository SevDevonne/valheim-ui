using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static ValeriusUI.NativeUI;

namespace ValeriusUI
{
    public static partial class UI
    {
        public sealed class NativeSliderSegment
        {
            public RectTransform Clip;
            public Image Artwork;
            public float Height;
            public bool Textured;

            public void Set(float start, float width, Color tint)
            {
                SetRect(Clip.gameObject, new Rect(start, 0, width, Height));
                Clip.gameObject.SetActive(width > 0f && tint.a > 0f);
                if (Textured)
                {
                    Vector2 pos = Artwork.rectTransform.anchoredPosition;
                    pos.x = -6f - start;
                    Artwork.rectTransform.anchoredPosition = pos;
                }
                else
                {
                    SetRect(Artwork.gameObject, new Rect(0, 0, width, Height));
                }

                Artwork.color = tint;
            }
        }

        private static NativeSliderSegment NativeShadedSliderSegment(Transform parent,
                    float trackWidth, float trackHeight, Image source, Sprite shade)
        {
            const float inset = 6f, artworkHeight = 43f;
            Transform clip = CreatePanel(parent, new Rect(0, 0, trackWidth, trackHeight), false).transform;
            bool textured = source != null && shade != null;
            Image image;
            if (textured)
            {
                clip.gameObject.AddComponent<RectMask2D>();
                float scaleY = trackHeight / (artworkHeight - 2f * inset);
                image = CreatePanel(clip, new Rect(-inset, -inset * scaleY,
                    trackWidth + 2f * inset, artworkHeight), false).AddComponent<Image>();
                image.sprite = shade;
                image.type = source.type;
                image.fillCenter = source.fillCenter;
                image.pixelsPerUnitMultiplier = source.pixelsPerUnitMultiplier;
                image.preserveAspect = false;
                image.rectTransform.localScale = new Vector3(1f, scaleY, 1f);
            }
            else
            {
                image = CreateImage(clip, Color.white, new Rect(0, 0, trackWidth, trackHeight));
            }

            image.raycastTarget = false;
            return new NativeSliderSegment
            {
                Clip = clip.GetComponent<RectTransform>(),
                Artwork = image,
                Height = trackHeight,
                Textured = textured
            };
        }

        public sealed class SliderControl
        {
            public Slider Slider;
            public NativeSliderSegment Base;
            public NativeSliderSegment Change, Available;
            public Image LimitMarker;
            internal NativeMarkerGraphic Thumb;
            private bool _changingRange, _requestedEnabled = true;
            public bool ChangingRange => _changingRange;
            public int Minimum, Maximum, Cap;
            public int SelectableMinimum { get; private set; }
            public bool Preview, Signed;
            public GameObject Root => Slider.gameObject;
            public int Value { get; private set; }

            public void SetEnabled(bool enabled)
            {
                _requestedEnabled = enabled;
                Slider.interactable = enabled && !Preview && Cap > SelectableMinimum;
                Color tint = Slider.interactable ? NativeActiveMarkerColor : NativeInactiveMarkerColor;
                if (Thumb != null && Thumb.color != tint)
                    Thumb.Set(tint);
            }
            public float TrackWidth, TravelInset;
            public float Position(int value) => TravelInset + (TrackWidth - 2f * TravelInset) *
                Mathf.Clamp01((value - (float)Minimum) / (Maximum - (float)Minimum));

            // Colour reaches the rim even though the thumb centre stops short.
            private float FillPosition(int value)
            {
                if (value <= Minimum)
                {
                    return 0f;
                }

                if (value >= Maximum)
                {

                    return TrackWidth;
                }

                return Position(value);
            }

            public void SetRange(int amount, int minimum, int maximum, int? selectableMaximum = null, bool complete = false) =>
                SetRange(amount, minimum, maximum, minimum, selectableMaximum ?? maximum, complete);

            // Visual bounds and selectable bounds are independent. Values remain signed adjustments.
            public void SetRange(int amount, int minimum, int maximum, int selectableMinimum, int selectableMaximum, bool complete = false)
            {
                Minimum = minimum;
                int logicalMaximum = Math.Max(minimum, maximum);
                Maximum = Math.Max(logicalMaximum, minimum + 1);
                SelectableMinimum = Mathf.Clamp(selectableMinimum, minimum, logicalMaximum);
                Cap = Mathf.Clamp(selectableMaximum, SelectableMinimum, logicalMaximum);
                _changingRange = true;
                try
                {
                    Slider.minValue = Minimum;
                    Slider.maxValue = Maximum;
                    float start = FillPosition(SelectableMinimum);
                    float end = Cap >= logicalMaximum ? TrackWidth : Position(Cap);
                    Available.Set(start, Cap > SelectableMinimum ? Mathf.Max(0f, end - start) : complete ? TrackWidth - start : 0f, NativeSliderAvailable);
                    LimitMarker.gameObject.SetActive(Cap < logicalMaximum);
                    SetRect(LimitMarker.gameObject, new Rect(end - 1f, 0, 2f, SliderTrackHeight));
                    SetEnabled(_requestedEnabled);
                    Set(amount);
                }
                finally { _changingRange = false; }
            }

            public void Set(int amount)
            {
                int value = Mathf.Clamp(amount, SelectableMinimum, Cap);
                Value = value;
                Slider.SetValueWithoutNotify(value);
                if (!Signed)
                {
                    Base.Set(0, FillPosition(value), NativeProgressColor);
                    Change.Set(0, 0, Color.clear);
                    return;
                }
                float zero = FillPosition(0);
                Base.Set(0, zero, NativeProgressColor);
                float end = FillPosition(value);
                float start = Mathf.Min(zero, end);
                float finish = Mathf.Max(zero, end);
                Color tint = Math.Sign(value) switch
                {
                    -1 => NativeSliderWithdrawal,
                    1 => NativeSliderAddition,
                    _ => Color.clear
                };

                Change.Set(start, finish - start, tint);
            }
        }

        public static SliderControl CreateSlider(Transform parent, Action<int> onChanged, int amount, int minimum, int maximum,
            Rect rect, bool preview = false) =>
            CreateSliderCore(parent, onChanged, amount, minimum, maximum, rect, false, null, false, null, null, null, preview);

        public static SliderControl CreateSignedSlider(Transform parent, Action<int> onChanged, int amount, int minimum, int maximum,
            Rect rect, int? selectableMaximum = null, bool complete = false, Func<int, string> formatCaption = null,
            Transform tooltipParent = null, Image artwork = null, bool preview = false, Font font = null) =>
            CreateSliderCore(parent, onChanged, amount, minimum, maximum, rect, true, selectableMaximum, complete,
                formatCaption, tooltipParent, artwork, preview, font);

        private static SliderControl CreateSliderCore(Transform parent, Action<int> onChanged, int amount, int minimum, int maximum,
            Rect rect, bool signed, int? selectableMaximum, bool complete, Func<int, string> formatCaption,
            Transform tooltipParent, Image artwork, bool preview, Font font = null)
        {
            int limit = Mathf.Clamp(selectableMaximum ?? maximum, minimum, Math.Max(minimum, maximum));
            GameObject root = CreatePanel(parent, rect, false);
            Image hit = root.AddComponent<Image>();
            hit.color = NativeHitArea;
            Slider slider = root.AddComponent<Slider>();
            slider.transition = Selectable.Transition.None;
            slider.direction = Slider.Direction.LeftToRight;
            slider.wholeNumbers = true;
            slider.minValue = minimum;
            int visualMax = Math.Max(maximum, minimum + 1);
            slider.maxValue = visualMax;
            slider.interactable = !preview && limit > minimum;
            var navigation = slider.navigation;
            navigation.mode = Navigation.Mode.None;
            slider.navigation = navigation;

            var control = new SliderControl
            {
                Slider = slider,
                Minimum = minimum,
                Maximum = visualMax,
                Cap = limit,
                Preview = preview,
                Signed = signed,
                TrackWidth = rect.width - 2f * SliderFrameInset,
                TravelInset = SliderTravelInset
            };
            // Use the same native button artwork as the progress bar when no override is supplied.
            Button temporary = null;
            if (artwork == null || (artwork.overrideSprite ?? artwork.sprite) == null)
            {
                temporary = CreateButton(root.transform, null, "", new Rect(0, 0, rect.width, 43f));
                artwork = temporary.targetGraphic as Image;
                temporary.gameObject.SetActive(false);
            }
            try
            {
                BuildSliderTrack(root.transform, rect, control, artwork);
            }
            finally
            {
                if (temporary != null)
                    UnityEngine.Object.Destroy(temporary.gameObject);
            }
            NativeMarkerGraphic face = BuildSliderHandle(root.transform, rect, slider);
            control.Thumb = face;
            slider.targetGraphic = hit;
            control.SetRange(amount, minimum, maximum, limit, complete);

            if (!preview)
            {
                if (tooltipParent != null)
                    AttachSliderFeedback(root, slider, face, tooltipParent, formatCaption, font);
                BindSliderValue(control, onChanged);
            }
            return control;
        }

        private const float SliderOuterHeight = 14f;
        private const float SliderFrameInset = 2f;
        private const float SliderTrackHeight = SliderOuterHeight - 2f * SliderFrameInset;
        private const float SliderTravelInset = 1f;

        private static void BuildSliderTrack(Transform root, Rect rect, SliderControl control,
            Image artwork)
        {
            float outerY = (rect.height - SliderOuterHeight) / 2f;
            Sprite shade = artwork != null ? NativeAmberProgressSprite(artwork.overrideSprite ?? artwork.sprite, neutral: true) : null;
            var rim = CreateRoundedSurface(root, NativeProgressTrack, new Rect(0, outerY, rect.width, SliderOuterHeight));
            if (shade != null)
            {
                rim.gameObject.AddComponent<Mask>().showMaskGraphic = false;
                NativeShadedSliderSegment(rim.transform, rect.width, SliderOuterHeight, artwork, shade)
                    .Set(0, rect.width, NativeProgressTrack);
            }
            Transform track = CreatePanel(root, new Rect(SliderFrameInset, outerY + SliderFrameInset,
                rect.width - 2f * SliderFrameInset, SliderTrackHeight), false).transform;
            var trackSurface = track.gameObject.AddComponent<NativeRoundedSurface>();
            trackSurface.SetRadius(2f);
            trackSurface.color = NativeSliderUnavailable;
            trackSurface.raycastTarget = false;
            track.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            if (shade != null)
            {
                NativeShadedSliderSegment(track, control.TrackWidth, SliderTrackHeight, artwork, shade)
                    .Set(0, control.TrackWidth, NativeSliderUnavailable);
            }

            control.Available = NativeShadedSliderSegment(track, control.TrackWidth, SliderTrackHeight, artwork, shade);
            control.Base = NativeShadedSliderSegment(track, control.TrackWidth, SliderTrackHeight, artwork, shade);
            control.Change = NativeShadedSliderSegment(track, control.TrackWidth, SliderTrackHeight, artwork, shade);
            control.LimitMarker = CreateImage(track, NativeOldValueColor, new Rect(0, 0, 2f, SliderTrackHeight));
        }

        private static NativeMarkerGraphic BuildSliderHandle(Transform root, Rect rect, Slider slider)
        {
            const float handleInset = SliderFrameInset + SliderTravelInset;
            Transform travel = CreatePanel(root, new Rect(handleInset, (rect.height - NativeMarkerSize) / 2f,
                rect.width - 2f * handleInset, NativeMarkerSize), false).transform;
            RectTransform handle = CreatePanel(travel, new Rect(0, 0, NativeMarkerSize, NativeMarkerSize), false).GetComponent<RectTransform>();
            // Zero vertical sizeDelta keeps the handle at its intended height.
            handle.anchorMin = Vector2.zero;
            handle.anchorMax = new Vector2(0f, 1f);
            handle.pivot = new Vector2(.5f, .5f);
            handle.sizeDelta = new Vector2(NativeMarkerSize, 0f);
            handle.anchoredPosition = Vector2.zero;
            var face = CreateMarker(handle, NativeActiveMarkerColor, new Rect(0, 0, NativeMarkerSize, NativeMarkerSize), false);
            slider.handleRect = handle;
            return face;
        }

        private static void AttachSliderFeedback(GameObject root, Slider slider, NativeMarkerGraphic face,
            Transform tooltipParent, Func<int, string> formatCaption, Font font)
        {
            const float tipWidth = 128f, tipHeight = 21f;
            GameObject tip = CreatePanel(tooltipParent, new Rect(0, 0, tipWidth, tipHeight), false);
            var background = tip.AddComponent<NativeRoundedSurface>();
            background.SetRadius(5f);
            background.SetFeather(.75f);
            background.color = NativeTooltipColor;
            background.raycastTarget = false;
            Text text = CreateText(tip.transform, "", new Rect(3, 0, tipWidth - 6, tipHeight), 16, font, Color.white, TextAnchor.MiddleCenter);
            text.resizeTextForBestFit = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            tip.SetActive(false);
            var feedback = root.AddComponent<NativeSliderFeedback>();
            feedback.Slider = slider;
            feedback.Face = face;
            feedback.Tip = tip.GetComponent<RectTransform>();
            feedback.Caption = text;
            feedback.FormatCaption = formatCaption;
            feedback.Idle = NativeProgressTrack;
            feedback.Pressed = NativeGoldBorder;
        }

        private static void BindSliderValue(SliderControl control, Action<int> onChanged)
        {
            control.Slider.onValueChanged.AddListener(raw =>
            {
                if (control.ChangingRange)
                    return;
                int previous = control.Value;
                control.Set(Mathf.RoundToInt(raw));
                if (control.Value != previous)
                {
                    onChanged?.Invoke(control.Value);
                }
            });
        }
    }
    public sealed class NativeSliderFeedback : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IBeginDragHandler, IEndDragHandler
    {
        public Slider Slider;
        public NativeMarkerGraphic Face;
        public RectTransform Tip;
        public Text Caption;
        public Func<int, string> FormatCaption;
        public Color Idle, Pressed;
        private bool _held;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left || Slider == null || !Slider.interactable)
            {
                return;
            }

            _held = true;
            Tip.SetAsLastSibling();
            Tip.gameObject.SetActive(true);
            Refresh();
        }
        public void OnBeginDrag(PointerEventData eventData)
        {
            if (_held && eventData.button == PointerEventData.InputButton.Left && Slider != null && Slider.interactable)
            {
                SetRim(Pressed);
            }
        }

        public void OnEndDrag(PointerEventData eventData) => Clear();
        public void OnPointerUp(PointerEventData eventData) => Clear();
        private void OnDisable() => Clear();
        private void OnDestroy()
        {
            if (Tip != null)
            {
                Destroy(Tip.gameObject);
            }
        }
        private void LateUpdate()
        {
            if (!_held)
            {
                return;
            }

            if (!Input.GetMouseButton(0) || Slider == null || !Slider.interactable)
            {
                Clear();
                return;
            }
            Refresh();
        }
        private void Refresh()
        {
            if (Tip == null || Slider == null || Slider.handleRect == null)
            {
                return;
            }

            int value = Mathf.RoundToInt(Slider.value);
            Caption.text = FormatCaption != null ? FormatCaption(value) : value.ToString();
            Tip.sizeDelta = new Vector2(Mathf.Ceil(Caption.preferredWidth) + 12f, Tip.sizeDelta.y);
            Caption.rectTransform.sizeDelta = new Vector2(Tip.sizeDelta.x - 6f, Tip.sizeDelta.y);
            RectTransform parent = Tip.parent as RectTransform;
            Vector3 point = parent.InverseTransformPoint(Slider.handleRect.TransformPoint(Slider.handleRect.rect.center));
            float x = Mathf.Clamp(point.x - parent.rect.xMin - Tip.rect.width / 2f, 0f, parent.rect.width - Tip.rect.width);
            Tip.anchoredPosition = new Vector2(x, point.y - parent.rect.yMax + Tip.rect.height + 12f);
        }
        private void SetRim(Color color)
        {
            if (Face == null)
            {
                return;
            }

            Face.Rim = color;
            Face.SetVerticesDirty();
        }
        private void Clear()
        {
            _held = false;
            SetRim(Idle);
            if (Tip != null)
            {

                Tip.gameObject.SetActive(false);
            }
        }
    }
}

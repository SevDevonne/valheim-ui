using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using static ValeriusUI.NativeUI;

namespace ValeriusUI
{
    using global::UnityEngine.EventSystems;

    public static partial class UI
    {
        public static ScrollView CreateScrollView(Transform parent, Rect rect,
            float contentHeight, bool backgroundVisible = true, float wheelStep = 36f,
            float maximumSpeed = 6f, bool snapToChildRows = false,
            IDictionary<string, float> positions = null, string id = null)
        {
            ScrollView scroll = CreateScrollViewCore(parent, rect, contentHeight, false, backgroundVisible, wheelStep, maximumSpeed, snapToChildRows);
            if (positions != null && id != null)
            {
                if (positions.TryGetValue(id, out float position))
                    scroll.verticalNormalizedPosition = position;
                scroll.onValueChanged.AddListener(_ => positions[id] = scroll.verticalNormalizedPosition);
            }
            return scroll;
        }

        public static ScrollView CreateHorizontalScrollView(Transform parent, Rect rect,
            float contentWidth, bool backgroundVisible = true, float wheelStep = 36f,
            float maximumSpeed = 6f, bool snapToChildColumns = false)
            => CreateScrollViewCore(parent, rect, contentWidth, true, backgroundVisible, wheelStep, maximumSpeed, snapToChildColumns);

        public static void ResizeScroll(ScrollView scroll, Rect bounds, float extent)
        {
            NativeUI.SetRect(scroll.gameObject, bounds);
            if (scroll.verticalScrollbar != null)
                NativeUI.SetRect(scroll.verticalScrollbar.gameObject, new Rect(bounds.width - 9f, 0, 9f, bounds.height));
            scroll.SetContentHeight(Mathf.Max(bounds.height, extent));
        }

        private static ScrollView CreateScrollViewCore(Transform parent, Rect rect,
            float extent, bool horizontal, bool backgroundVisible, float wheelStep,
            float maximumSpeed, bool snapToChildren)
        {
            GameObject host = CreatePanel(parent, rect, false);
            Image background = host.AddComponent<Image>();
            background.color = backgroundVisible ? NativeScrollBackground : Color.clear;
            background.raycastTarget = true;

            host.AddComponent<RectMask2D>();

            var scroll = host.AddComponent<ScrollView>();
            scroll.WheelStep = wheelStep;
            scroll.SnapToChildRows = snapToChildren;
            scroll.MaximumSpeed = maximumSpeed;
            scroll.horizontal = horizontal;
            scroll.vertical = !horizontal;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 85f;
            scroll.inertia = false;

            GameObject content = CreatePanel(host.transform,
                horizontal ? new Rect(0, 0, Mathf.Max(rect.width, extent), Mathf.Max(1f, rect.height - 8f))
                    : new Rect(0, 0, rect.width - 8f, Mathf.Max(rect.height, extent)), false);

            scroll.content = content.GetComponent<RectTransform>();
            scroll.viewport = host.GetComponent<RectTransform>();

            if (horizontal)
            {
                scroll.horizontalScrollbar = CreateScrollbar(host.transform, null,
                    new Rect(0, rect.height - 9f, rect.width, 9f), value: 0f, direction: Scrollbar.Direction.LeftToRight);
                scroll.horizontalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            }
            else
            {
                scroll.verticalScrollbar = CreateScrollbar(host.transform, null,
                    new Rect(rect.width - 9f, 0, 9f, rect.height), value: 1f);
                scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            }

            return scroll;
        }
    }

    public sealed class ScrollView : ScrollRect
    {
        public int LayoutRows<T>(IEnumerable<T> rows, Func<T, GameObject> root, Func<T, bool> visible, Rect first, float pitch)
        {
            int count = 0;
            foreach (T row in rows)
            {
                GameObject element = root(row);
                if (element == null)
                    continue;
                bool show = visible(row);
                element.SetActive(show);
                if (show)
                    NativeUI.SetRect(element, new Rect(first.x, first.y + count++ * pitch, first.width, first.height));
            }
            SetContentHeight(count * pitch + 4f);
            return count;
        }

        public const float RowHeight = 26f;
        public float WheelStep { get; set; } = RowHeight;
        public bool SnapToChildRows { get; set; }
        public float MaximumSpeed { get; set; } = 6f;

        private float SnapOffset(float goal, float range)
        {
            if (!SnapToChildRows)
            {
                return Mathf.Clamp(Mathf.Round(goal / Mathf.Max(.01f, WheelStep)) * Mathf.Max(.01f, WheelStep), 0f, range);
            }

            float nearest = 0f;
            float distance = Mathf.Abs(goal);
            float endDistance = Mathf.Abs(range - goal);
            if (endDistance < distance)
            {
                nearest = range;
                distance = endDistance;
            }
            for (int i = 0; i < content.childCount; i++)
            {
                var row = content.GetChild(i) as RectTransform;
                if (row == null || !row.gameObject.activeSelf)
                {
                    continue;
                }

                float offset = Mathf.Clamp((horizontal ? row.anchoredPosition.x : -row.anchoredPosition.y) - 4f, 0f, range);
                float error = Mathf.Abs(goal - offset);
                if (error < distance)
                {
                    nearest = offset;
                    distance = error;
                }
            }
            return nearest;
        }
        private const float BurstWindow = .20f;
        private const float SettleDelay = .18f;
        private float _lastWheel = -10f, _speed = 1f, _direction, _target, _lastApplied, _lastRange;
        private bool _wheelActive;
        private float Range => content == null || viewport == null ? 0f :
            Mathf.Max(0f, horizontal ? content.rect.width - viewport.rect.width : content.rect.height - viewport.rect.height);
        private float Offset(float range) => (horizontal ? horizontalNormalizedPosition : 1f - verticalNormalizedPosition) * range;
        private bool ScrollPositionChanged(float range, float offset) =>
            Mathf.Abs(range - _lastRange) > .1f || Mathf.Abs(offset - _lastApplied) > .25f;

        public void SetContentHeight(float height)
        {
            if (content == null || viewport == null)
            {
                return;
            }

            Vector2 size = content.sizeDelta;
            size.y = Mathf.Max(viewport.rect.height, height);
            if (content.sizeDelta != size)
                content.sizeDelta = size;
        }

        public void SetContentWidth(float width)
        {
            if (content == null || viewport == null)
                return;
            Vector2 size = content.sizeDelta;
            size.x = Mathf.Max(viewport.rect.width, width);
            if (content.sizeDelta != size)
                content.sizeDelta = size;
        }

        public void CancelWheel()
        {
            _wheelActive = false;
            _lastWheel = -10f;
            _speed = 1f;
            StopMovement();
        }

        public override void OnBeginDrag(PointerEventData eventData)
        {
            CancelWheel();
            base.OnBeginDrag(eventData);
        }

        public override void OnScroll(PointerEventData eventData)
        {
            if (!IsActive() || content == null || viewport == null)
            {
                return;
            }

            float delta = horizontal && Mathf.Abs(eventData.scrollDelta.x) > Mathf.Abs(eventData.scrollDelta.y)
                ? -eventData.scrollDelta.x : eventData.scrollDelta.y;
            float range = Range;
            if (range <= 0f || Mathf.Approximately(delta, 0f))
            {
                return;
            }

            float now = Time.unscaledTime;
            float direction = Mathf.Sign(delta);
            float current = Offset(range);
            if (_wheelActive && ScrollPositionChanged(range, current))
            {
                CancelWheel();
            }

            bool burst = now - _lastWheel <= BurstWindow && direction == _direction;
            float acceleration = MaximumSpeed > 6f ? 2.5f : .85f;
            _speed = burst ? Mathf.Min(MaximumSpeed, _speed + acceleration) : 1f;
            if (!_wheelActive || !burst)
            {
                _target = current;
            }

            _target = Mathf.Clamp(_target - direction * WheelStep * Mathf.Min(MaximumSpeed,
                _speed * Mathf.Clamp(Mathf.Abs(delta), 1f, MaximumSpeed)), 0f, range);
            _lastRange = range;
            _lastApplied = current;
            _lastWheel = now;
            _direction = direction;
            _wheelActive = true;
            StopMovement();
            eventData.Use();
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (!_wheelActive || !IsActive())
            {
                return;
            }

            float range = Range;
            if (range <= 0f)
            {
                CancelWheel();
                return;
            }
            float current = Offset(range);
            // Manual scrolling and external updates override wheel animation.
            if (ScrollPositionChanged(range, current))
            {
                CancelWheel();
                return;
            }
            bool settled = Time.unscaledTime - _lastWheel >= SettleDelay;
            float goal = _target;
            if (settled && goal > 0f && goal < range)
            {
                goal = SnapOffset(goal, range);
            }

            float next = Mathf.Lerp(current, goal, 1f - Mathf.Exp(-22f * Time.unscaledDeltaTime));
            if (Mathf.Abs(next - goal) < .1f)
            {
                next = goal;
            }

            if (horizontal)
                horizontalNormalizedPosition = next / range;
            else
                verticalNormalizedPosition = 1f - next / range;
            _lastApplied = Offset(range);
            if (settled && next == goal)
            {
                _wheelActive = false;
            }
        }

    }
}

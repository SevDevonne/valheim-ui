using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using static ValeriusUI.NativeUI;

namespace ValeriusUI
{
    public static partial class UI
    {
        // Reconcile keyed controls without replacing their parent or disturbing input.
        public static bool ReconcileRows<TKey, TRow, T>(Dictionary<TKey, TRow> rows, IReadOnlyList<T> entries,
            Func<T, TKey> key, Func<T, int, TRow> create, Action<TRow, T, int> update,
            Func<TRow, GameObject> root, Func<TRow, T, bool> reuse = null)
        {
            bool changed = false;
            var live = new HashSet<TKey>(rows.Comparer);
            for (int i = 0; i < entries.Count; i++)
            {
                T entry = entries[i];
                TKey id = key(entry);
                live.Add(id);
                if (rows.TryGetValue(id, out TRow row) && reuse != null && !reuse(row, entry))
                {
                    RemoveRow(root(row));
                    rows.Remove(id);
                }
                if (!rows.TryGetValue(id, out row))
                {
                    rows.Add(id, row = create(entry, i));
                    changed = true;
                }
                update(row, entry, i);
            }
            foreach (TKey id in rows.Keys.Where(id => !live.Contains(id)).ToArray())
            {
                RemoveRow(root(rows[id]));
                rows.Remove(id);
                changed = true;
            }
            return changed;
        }

        public static void RemoveRow(GameObject row)
        {
            row.SetActive(false);
            UnityEngine.Object.Destroy(row);
        }

        public sealed class ItemRow
        {
            public GameObject Root;
            public Image Icon, Surface;
            public Text Name, Quantity;
            private NativeStrikethrough _nameStrike, _quantityStrike;

            public void SetQuantity(string value)
            {
                if (Quantity == null)
                    return;
                value = value ?? "";
                if (Quantity.text == value)
                    return;
                Quantity.text = value;
                Quantity.alignment = value.Contains("/") ? TextAnchor.MiddleCenter : TextAnchor.MiddleRight;
                if (_quantityStrike != null)
                    _quantityStrike.SetVerticesDirty();
            }

            public void Set(string quantity, bool completed, Color tint)
            {
                SetQuantity(quantity);
                SetCompletion(completed, tint);
            }

            public void SetCompletion(bool completed, Color tint)
            {
                SetStrike(Name, completed, tint, ref _nameStrike);
                if (Quantity != null)
                    SetStrike(Quantity, completed, tint, ref _quantityStrike);
            }

            private static void SetStrike(Text text, bool completed, Color tint, ref NativeStrikethrough strike)
            {
                if (text.color != tint)
                    text.color = tint;
                if (completed && strike == null)
                    strike = StrikeText(text);
                if (strike == null)
                    return;
                if (strike.enabled != completed)
                    strike.enabled = completed;
                if (strike.color != tint)
                    strike.color = tint;
            }
            public Transform Content => Root.transform;

            public void SetDimmed(bool dimmed)
            {
                Surface.color = dimmed ? NativeDimRowColor : NativeRowColor;
                Name.color = dimmed ? NativeDisabledText : Color.white;
                if (Icon != null)
                    Icon.color = dimmed ? NativeDimIcon : Color.white;
            }
        }

        // A shared identity area with room for page-specific trailing controls.
        public static ItemRow CreateItemRowContent(Transform parent, string prefab, string name, Rect rect,
            Rect iconRect, Rect nameRect, int fontSize, Transform tooltipParent, Color? color = null,
            Font font = null, bool italic = false)
        {
            GameObject root = CreatePanel(parent, rect, color: NativeRowColor);
            Image icon = CreateItemIcon(root.transform, prefab, iconRect);
            Text label = CreateText(root.transform, name, nameRect, fontSize, font, color ?? Color.white);
            if (italic)
                label.fontStyle = FontStyle.Italic;
            FitText(label, tooltipParent, nameRect.width);
            return new ItemRow { Root = root, Surface = root.GetComponent<Image>(), Icon = icon, Name = label };
        }

        public static Transform CreateItemRow(Transform parent, string prefab, string name, string quantity, Rect rect,
            bool strikethrough = false, Color? color = null, float leftPadding = 7f, float rightPadding = 9f, Font font = null)
            => CreateItemRowHandle(parent, prefab, name, quantity, rect, strikethrough, color, leftPadding, rightPadding, font).Content;

        public static ItemRow CreateItemRowHandle(Transform parent, string prefab, string name, string quantity, Rect rect,
            bool strikethrough = false, Color? color = null, float leftPadding = 7f, float rightPadding = 9f, Font font = null)
        {
            float iconSize = Mathf.Min(31f, rect.height - 4f);
            bool narrow = rect.width < 330f;
            float quantityWidth = narrow ? 110f : 136f;
            float quantityX = rect.width - quantityWidth - rightPadding;
            float nameX = leftPadding + 40f;
            float nameWidth = Mathf.Max(1f, quantityX - nameX - (narrow ? 5f : 3f));
            ScrollRect scroll = parent.GetComponentInParent<ScrollRect>();
            ItemRow item = CreateItemRowContent(parent, prefab, name, rect,
                new Rect(leftPadding, (rect.height - iconSize) / 2f, iconSize, iconSize),
                new Rect(nameX, 0, nameWidth, rect.height), narrow ? 16 : 17,
                scroll != null ? scroll.transform.parent : parent, color, font);
            if (!string.IsNullOrEmpty(quantity))
            {
                item.Quantity = CreateText(item.Content, quantity, new Rect(quantityX, 0, quantityWidth, rect.height), narrow ? 16 : 17,
                    font, color ?? Color.white, quantity.Contains("/") ? TextAnchor.MiddleCenter : TextAnchor.MiddleRight);
            }
            item.SetCompletion(strikethrough, color ?? Color.white);
            return item;
        }

        public static ItemRow CreateConfirmationRow(Transform rows, int index, string prefab, string label, string value,
            Sprite icon = null, float width = ConfirmationRowWidth)
        {
            ItemRow row = CreateItemRowHandle(rows, prefab, label, value, ConfirmationRowRect(index, width),
                leftPadding: ConfirmationLeftPadding, rightPadding: ConfirmationRightPadding);
            if (icon != null)
                CreateImage(row.Content, icon, new Rect(ConfirmationLeftPadding, 2f, NativeItemIconSize, NativeItemIconSize));
            Text amount = row.Quantity;
            if (amount == null)
                return row;
            amount.supportRichText = true;
            amount.resizeTextForBestFit = false;
            amount.horizontalOverflow = HorizontalWrapMode.Overflow;
            amount.alignment = TextAnchor.MiddleRight;
            return row;
        }

        public static Toggle AddRowSelection(Transform row, Rect indicator, bool selected, bool enabled)
        {
            Image background = row.GetComponent<Image>();
            background.raycastTarget = true;
            CreateMarker(row, NativeInactiveMarkerColor, indicator, false);
            Toggle toggle = row.gameObject.AddComponent<Toggle>();
            toggle.targetGraphic = background;
            toggle.transition = Selectable.Transition.None;
            toggle.toggleTransition = Toggle.ToggleTransition.None;
            toggle.graphic = CreateMarker(row, NativeActiveMarkerColor, indicator);
            toggle.SetIsOnWithoutNotify(selected);
            toggle.interactable = enabled;
            var navigation = toggle.navigation;
            navigation.mode = Navigation.Mode.None;
            toggle.navigation = navigation;
            return toggle;
        }

        public sealed class ValueRow
        {
            public Transform Content;
            public GameObject Root => Content.gameObject;
            public Text Label, Current, Arrow, Next;
            public Button Info;
            public HoverHint Hint;
            public float LeftPadding, RightPadding;
            private string _value, _tooltip;
            private Vector2 _size;
            private int _fontSize;

            public void Set(string value, Rect rect, int size = 16, string tooltip = null)
            {
                SetRect(Content.gameObject, rect);
                value = value ?? "";
                tooltip = tooltip ?? "";
                if (_value == value && _tooltip == tooltip && _size == rect.size && _fontSize == size)
                    return;
                _value = value;
                _tooltip = tooltip;
                _size = rect.size;
                _fontSize = size;
                foreach (Text text in new[] { Label, Current, Arrow, Next })
                {
                    ConfigureTextLayout(text, size, text.alignment);
                    text.fontSize = size;
                }
                float right = rect.width - RightPadding, height = rect.height;
                bool hasInfo = tooltip.Length > 0;
                if (hasInfo && Info == null)
                {
                    Info = CreateInfoButton(Content, null, new Rect(0, 0, 18f, 18f));
                    if (Info != null)
                    {
                        ScrollRect scroll = Content.GetComponentInParent<ScrollRect>();
                        Transform panel = scroll != null ? scroll.transform.parent : Content.parent;
                        Hint = CreateRoundedTooltip(Info.gameObject, panel, tooltip, new Rect(0, 0, 320, 42), Info.transform as RectTransform);
                    }
                }
                if (Info != null)
                {
                    Info.gameObject.SetActive(hasInfo);
                    if (hasInfo)
                    {
                        SetRect(Info.gameObject, new Rect(right - 18f, (height - 18f) / 2f, 18f, 18f));
                        Hint?.SetText(tooltip);
                    }
                }
                if (hasInfo)
                    right -= 26f;
                float labelEnd = right;
                int arrow = value.IndexOf("→", StringComparison.Ordinal);
                Next.gameObject.SetActive(value.Length > 0);
                Current.gameObject.SetActive(arrow >= 0);
                Arrow.gameObject.SetActive(arrow >= 0);
                if (value.Length > 0)
                {
                    Next.text = arrow < 0 ? value : value.Substring(arrow + 1).Trim();
                    float nextWidth = ValueTextWidth(Next), nextLeft = right - nextWidth;
                    SetRect(Next.gameObject, new Rect(nextLeft - 4f, 0, nextWidth + 4f, height));
                    labelEnd = nextLeft - 10f;
                    if (arrow >= 0)
                    {
                        float currentRight = right - 72f;
                        Current.text = value.Substring(0, arrow).Trim();
                        float currentWidth = ValueTextWidth(Current), currentLeft = currentRight - currentWidth;
                        SetRect(Current.gameObject, new Rect(currentLeft - 4f, 0, currentWidth + 4f, height));
                        float arrowWidth = ValueTextWidth(Arrow) + 4f;
                        SetRect(Arrow.gameObject, new Rect((currentRight + nextLeft - arrowWidth) * .5f, 0, arrowWidth, height));
                        labelEnd = currentLeft - 10f;
                    }
                }
                SetRect(Label.gameObject, new Rect(LeftPadding, 0, Mathf.Max(1f, labelEnd - LeftPadding), height));
                Label.horizontalOverflow = HorizontalWrapMode.Overflow;
                Label.resizeTextForBestFit = false;
                while (Label.fontSize > Label.resizeTextMinSize && Label.preferredWidth > Label.rectTransform.rect.width)
                    Label.fontSize--;
            }
        }

        public static Transform CreateValueRow(Transform parent, string label, string value, Rect rect,
            int size = 16, string tooltip = null, float leftPadding = 12f, float rightPadding = 20f, Font font = null) =>
            CreateValueRowHandle(parent, label, value, rect, size, tooltip, leftPadding, rightPadding, font).Content;

        public static ValueRow CreateValueRowHandle(Transform parent, string label, string value, Rect rect,
            int size = 16, string tooltip = null, float leftPadding = 12f, float rightPadding = 20f, Font font = null)
        {
            Transform row = CreatePanel(parent, rect, color: NativeRowColor).transform;
            Rect initial = new Rect(0, 0, rect.width, rect.height);
            var control = new ValueRow
            {
                Content = row,
                LeftPadding = leftPadding,
                RightPadding = rightPadding,
                Label = CreateText(row, label, initial, size, font),
                Current = CreateText(row, "", initial, size, font, NativeOldValueColor, TextAnchor.MiddleRight),
                Arrow = CreateText(row, "→", initial, size, null, Color.white, TextAnchor.MiddleCenter),
                Next = CreateText(row, "", initial, size, font, Color.white, TextAnchor.MiddleRight)
            };
            control.Set(value, rect, size, tooltip);
            return control;
        }

        private static float ValueTextWidth(Text text)
        {
            text.resizeTextForBestFit = false;
            text.fontSize = text.resizeTextMaxSize;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            return Mathf.Ceil(text.preferredWidth);
        }

    }
}

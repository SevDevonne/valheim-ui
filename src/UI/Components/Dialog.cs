using System;
using System.Collections.Generic;
using Jotunn.Managers;
using UnityEngine;
using UnityEngine.UI;
using static ValeriusUI.NativeUI;

namespace ValeriusUI
{
    public static partial class UI
    {
        public sealed class Dialog
        {
            public GameObject Root;
            public Transform Content;
            public Text Title;

            public void SetTitle(string title) => Title.text = title;
            public void SetTitleFont(Font font) => SetTextFont(Title, font ?? NativeHeadingFont());
        }

        public static Dialog CreateDialog(Transform parent, string title, Rect rect,
            Rect? shade = null, bool leftAlignedTitle = false, Font font = null) =>
            CreateDialog(parent, title, rect, shade, leftAlignedTitle, font, DefaultBackgroundOpacity);

        public static Dialog CreateDialog(Transform parent, string title, Rect rect,
            Rect? shade, bool leftAlignedTitle, Font font, float backgroundOpacity)
        {
            GameObject overlayRoot = null;
            if (shade.HasValue)
            {
                Rect bounds = shade.Value;
                overlayRoot = CreatePanel(parent, bounds, false);
                Image overlay = overlayRoot.AddComponent<Image>();
                overlay.color = NativeModalShade;
                overlay.raycastTarget = true;
                parent = overlayRoot.transform;
                rect.x -= bounds.x;
                rect.y -= bounds.y;
            }
            GameObject panel = GUIManager.Instance.CreateWoodpanel(parent,
                new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero,
                rect.width, rect.height, false);
            panel.name = "UI_Dialog";
            SetRect(panel, rect);
            CreateWindowBackground(panel.transform, rect.width, rect.height, backgroundOpacity);
            Text caption = CreateText(panel.transform, title, new Rect(20, 9, rect.width - (leftAlignedTitle ? 280f : 40f), 49), 25, font ?? NativeHeadingFont(),
                NativeHeadingColor, leftAlignedTitle ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter);
            if (!leftAlignedTitle)
            {
                AddDivider(panel.transform, 22, 53, rect.width - 44);
            }
            return new Dialog
            {
                Root = overlayRoot != null ? overlayRoot : panel,
                Content = panel.transform,
                Title = caption
            };
        }

        private static Rect WindowDialogBounds(Transform root, Rect rect)
        {
            rect.y = (((RectTransform)root.parent).sizeDelta.y - rect.height) / 2f + ((RectTransform)root).anchoredPosition.y;
            return rect;
        }

        private static Rect WindowDialogShade(Transform root)
        {
            Vector2 size = ((RectTransform)root.parent).sizeDelta;
            Vector2 bodySize = ((RectTransform)root).sizeDelta;
            float topInset = -((RectTransform)root).anchoredPosition.y;
            return new Rect((bodySize.x - size.x) / 2f, -topInset, size.x, size.y);
        }

        public static void ResizeWindowDialog(Transform root, Transform content, Rect rect)
        {
            rect = WindowDialogBounds(root, rect);
            if (content.parent != root)
            {
                Rect shade = WindowDialogShade(root);
                SetRect(content.parent.gameObject, shade);
                rect.position -= shade.position;
            }
            SetRect(content.gameObject, rect);
        }

        public static Transform CreateWindowDialog(Transform root, string title, Rect rect, bool shaded,
            bool leftAlignedTitle = false) =>
            CreateWindowDialog(root, title, rect, shaded, leftAlignedTitle, DefaultBackgroundOpacity);

        public static Transform CreateWindowDialog(Transform root, string title, Rect rect, bool shaded,
            bool leftAlignedTitle, float backgroundOpacity)
        {
            rect = WindowDialogBounds(root, rect);
            Rect? shade = shaded ? WindowDialogShade(root) : (Rect?)null;
            return CreateDialog(root, title, rect, shade, leftAlignedTitle, null, backgroundOpacity).Content;
        }

        public const float ConfirmationWidth = 390f;
        public const float ConfirmationSidePadding = NativeModalPadding;
        public const float ConfirmationRowHeight = NativeRowHeight;
        public const float ConfirmationRowPitch = NativeRowPitch;
        public const float ConfirmationRowWidth = ConfirmationWidth - 2f * ConfirmationSidePadding - 18f;
        public const float ConfirmationLeftPadding = NativePanelPadding;
        public const float ConfirmationRightPadding = NativeModalPadding;
        private const float ListDialogTop = 53f + NativeBorderWidth + NativeDialogContentGap;

        private static Rect ConfirmationBounds(Transform root, float width, float height) =>
            new Rect((((RectTransform)root).sizeDelta.x - width) / 2f, 0, width, height);

        public readonly struct ConfirmationEntry
        {
            public readonly string Key, Label, Value, Prefab, Tooltip;
            public readonly Sprite Icon;
            public readonly bool Metadata;
            public ConfirmationEntry(string key, string label, string value, string prefab = null,
                string tooltip = null, Sprite icon = null, bool metadata = false)
            {
                Key = key;
                Label = label;
                Value = value;
                Prefab = prefab;
                Tooltip = tooltip;
                Icon = icon;
                Metadata = metadata;
            }
        }

        // A standard confirmation retains the dialog, scroll view and buttons; only changed rows are reconciled.
        public sealed class ListDialog
        {
            public readonly Transform Root;
            public readonly string Title;
            public readonly Button Confirm;
            public readonly Transform Content;
            private readonly ScrollView _scroll;
            public Transform Rows => _scroll.content;
            private readonly Button _cancel;
            private readonly Text _warning;
            private readonly float _width, _minimumListHeight, _maximumListHeight, _warningHeight, _rowPitch, _listTop;
            private readonly Dictionary<string, (GameObject Root, ItemRow Item, ValueRow Meta)> _rows =
                new Dictionary<string, (GameObject, ItemRow, ValueRow)>(StringComparer.Ordinal);

            public ListDialog(Transform root, string title, IReadOnlyList<ConfirmationEntry> entries,
                IDictionary<string, float> positions, bool shaded, Action cancel, Action execute, bool enabled,
                string scrollId = null, string confirmLabel = "Confirm", float width = ConfirmationWidth,
                float minimumListHeight = 68f, float maximumListHeight = 450f, string warning = null)
                : this(root, title, entries.Count, positions, shaded, cancel, execute, enabled, scrollId,
                    confirmLabel, width, minimumListHeight, maximumListHeight, ConfirmationRowPitch, ListDialogTop, false, warning)
            {
                Set(entries, enabled);
            }

            // The same retained dialog supports editable rows supplied by the caller.
            public ListDialog(Transform root, string title, int count, IDictionary<string, float> positions,
                bool shaded, Action cancel, Action execute, bool enabled, string scrollId, string confirmLabel,
                float width, float minimumListHeight, float maximumListHeight, float rowPitch, float listTop,
                bool leftAlignedTitle, string warning = null, float wheelStep = 36f)
            {
                Root = root;
                Title = title;
                _rowPitch = rowPitch;
                _listTop = listTop;
                _width = width;
                _minimumListHeight = minimumListHeight;
                _maximumListHeight = maximumListHeight;
                _warningHeight = string.IsNullOrEmpty(warning) ? 0f : 36f;
                var layout = Measure(count);
                Content = CreateWindowDialog(root, title, ConfirmationBounds(root, width, layout.Height), shaded, leftAlignedTitle);
                _scroll = CreateScrollView(Content, ListBounds(layout.List), layout.Content, false,
                    wheelStep: wheelStep, positions: positions, id: scrollId ?? "accounting_" + title);
                if (_warningHeight > 0f)
                    _warning = CreateText(Content, warning, WarningBounds(layout.Height), 16, null, NativeSecondaryText, TextAnchor.MiddleCenter);
                if (cancel == null)
                    Confirm = CreateDialogAction(Content, execute, "Okay", width, layout.Height);
                else
                {
                    Confirm = CreateDialogActions(Content, cancel, execute, confirmLabel, width, layout.Height, out Button cancelButton, enabled);
                    _cancel = cancelButton;
                }
                SetButtonEnabled(Confirm, enabled);
            }

            private (float Content, float List, float Height) Measure(int count)
            {
                float content = count * _rowPitch + 4f;
                float list = Mathf.Clamp(content, _minimumListHeight, _maximumListHeight);
                return (content, list, _listTop + list + _warningHeight + NativeDialogFooterHeight);
            }

            private Rect ListBounds(float height) => new Rect(ConfirmationSidePadding, _listTop,
                _width - 2f * ConfirmationSidePadding, height);
            private Rect WarningBounds(float height) => new Rect(ConfirmationSidePadding,
                height - NativeDialogFooterHeight - _warningHeight + 4f, _width - 2f * ConfirmationSidePadding, 32f);
            private float RowWidth => _width - 2f * ConfirmationSidePadding - 18f;

            public void Set(IReadOnlyList<ConfirmationEntry> entries, bool enabled)
            {
                var layout = Measure(entries.Count);
                ResizeWindowDialog(Root, Content, ConfirmationBounds(Root, _width, layout.Height));
                ResizeScroll(_scroll, ListBounds(layout.List), layout.Content);
                if (_warning != null)
                    SetRect(_warning.gameObject, WarningBounds(layout.Height));
                ReconcileRows(_rows, entries, entry => entry.Key, (entry, index) =>
                {
                    if (entry.Metadata)
                    {
                        ValueRow row = CreateValueRowHandle(_scroll.content, entry.Label, entry.Value,
                            ConfirmationRowRect(index, RowWidth), 17, entry.Tooltip, ConfirmationLeftPadding, ConfirmationRightPadding);
                        return (row.Root, null, row);
                    }
                    ItemRow item = CreateConfirmationRow(_scroll.content, index, entry.Prefab, entry.Label, entry.Value, entry.Icon, RowWidth);
                    return (item.Root, item, null);
                }, (row, entry, index) =>
                {
                    Rect rect = ConfirmationRowRect(index, RowWidth);
                    if (row.Meta != null)
                        row.Meta.Set(entry.Value, rect, 17, entry.Tooltip);
                    else
                    {
                        SetRect(row.Root, rect);
                        row.Item.SetQuantity(entry.Value);
                        if (row.Item.Name.text != entry.Label)
                            row.Item.Name.text = entry.Label;
                    }
                }, row => row.Root);
                if (_cancel != null)
                    SetRect(_cancel.gameObject, DialogActionBounds(_width, layout.Height, false));
                SetRect(Confirm.gameObject, DialogActionBounds(_width, layout.Height, true, _cancel == null));
                SetButtonEnabled(Confirm, enabled);
            }
        }

        public static Rect ConfirmationRowRect(int index, float width = ConfirmationRowWidth) =>
            new Rect(4f, 2f + index * ConfirmationRowPitch, width, ConfirmationRowHeight);

        public const float NativeDialogBottomPadding = 27f;
        public const float NativeDialogButtonHeight = 40f;
        public const float NativeDialogContentGap = 14f;
        public const float NativeDialogFooterHeight = NativeDialogBottomPadding + NativeDialogButtonHeight + NativeDialogContentGap;

        private static Rect DialogActionBounds(float width, float height, bool confirm, bool single = false)
        {
            float buttonWidth = single ? 240f : (width - 60f) / 2f;
            float x = single ? (width - buttonWidth) / 2f : confirm ? 40f + buttonWidth : 20f;
            return new Rect(x, height - NativeDialogBottomPadding - NativeDialogButtonHeight, buttonWidth, NativeDialogButtonHeight);
        }

        public static Button CreateDialogAction(Transform modal, Action action, string label, float width, float height, Font font = null) =>
            CreatePrimaryButton(modal, action, label, DialogActionBounds(width, height, true, true), font: font);

        public static Button CreateDialogActions(Transform modal, Action cancel, Action execute, string confirm,
            float width, float height, bool enabled = true, Font font = null) =>
            CreateDialogActions(modal, cancel, execute, confirm, width, height, out _, enabled, font);

        private static Button CreateDialogActions(Transform modal, Action cancel, Action execute, string confirm,
            float width, float height, out Button cancelButton, bool enabled = true, Font font = null)
        {
            cancelButton = CreateButton(modal, cancel, "Cancel", DialogActionBounds(width, height, false), font: font);
            return CreatePrimaryButton(modal, execute, confirm, DialogActionBounds(width, height, true), enabled, font: font);
        }
    }
}

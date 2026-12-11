using Jotunn.Managers;
using UnityEngine;
using UnityEngine.UI;
using static ValeriusUI.NativeUI;

namespace ValeriusUI
{
    public static partial class UI
    {

        public enum AmountLayout
        {
            Compact, CenteredIcon, CenteredPrefix
        }

        public sealed class Amount
        {
            public GameObject Root;
            public Image Icon;
            public Text Label;
            public Text Prefix;
            public Rect Bounds;
            public AmountLayout Layout;

            private bool _dimmed;
            private bool _hasAmount;
            private long _amount;

            public void SetFont(Font font)
            {
                SetTextFont(Label, font ?? (Layout == AmountLayout.Compact ? GUIManager.Instance.AveriaSerifBold : null));
                SetTextFont(Prefix, font);
                LayoutContent();
            }

            public void Set(long amount) => Set(amount, _dimmed);

            public void SetDimmed(bool dimmed)
            {
                _dimmed = dimmed;
                Label.color = dimmed ? NativeDisabledText : Color.white;
                if (Prefix != null)
                {
                    Prefix.color = Label.color;
                }
                if (Icon != null)
                {
                    Icon.color = dimmed ? NativeDimIcon : Color.white;
                }
            }

            public void Set(long amount, bool dimmed)
            {
                if (_hasAmount && _amount == amount)
                {
                    if (_dimmed != dimmed)
                        SetDimmed(dimmed);
                    return;
                }
                _hasAmount = true;
                _amount = amount;
                string text = NativeSignedQuantity(amount);
                if (Label.text != text)
                {
                    Label.text = text;
                }

                Label.supportRichText = true;
                SetDimmed(dimmed);
                LayoutContent();
            }

            private void LayoutContent()
            {
                if (Layout == AmountLayout.CenteredPrefix && Prefix != null)
                {
                    const float prefixGap = 8f;
                    float prefixWidth = Prefix.preferredWidth + 4f;
                    float amountWidth = Mathf.Clamp(Label.preferredWidth + 4f, 18f, Bounds.width - prefixWidth - prefixGap - 12f);
                    float left = (Bounds.width - prefixWidth - prefixGap - amountWidth) / 2f;
                    SetRect(Prefix.gameObject, new Rect(left, 0, prefixWidth, Bounds.height));
                    SetRect(Label.gameObject, new Rect(left + prefixWidth + prefixGap, 0, amountWidth, Bounds.height));
                    return;
                }
                if (Layout != AmountLayout.CenteredPrefix && Layout != AmountLayout.CenteredIcon)
                {
                    return;
                }

                const float iconSize = 28f, gap = 8f;
                float textWidth = Mathf.Min(Label.preferredWidth + 4f, Bounds.width - iconSize - gap - 8f);
                Label.resizeTextMinSize = 8;
                Label.horizontalOverflow = HorizontalWrapMode.Wrap;
                float xSingle = (Bounds.width - iconSize - gap - textWidth) / 2f;
                if (Icon != null)
                {
                    SetRect(Icon.gameObject, new Rect(xSingle, (Bounds.height - iconSize) / 2f, iconSize, iconSize));
                }

                SetRect(Label.gameObject, new Rect(xSingle + iconSize + gap, 0, textWidth, Bounds.height));
            }
        }

        public static Amount CreateAmount(Transform parent, long amount, Rect rect, string iconPrefab = null, Font font = null) =>
            CreateAmount(parent, amount, rect, AmountLayout.Compact, iconPrefab, font: font);

        public static Amount CreateIconAmount(Transform parent, long amount, string iconPrefab, Rect rect, Font font = null) =>
            CreateAmount(parent, amount, rect, AmountLayout.CenteredIcon, iconPrefab, font: font);

        public static Amount CreatePrefixedAmount(Transform parent, long amount, string prefix, Rect rect, Font font = null) =>
            CreateAmount(parent, amount, rect, AmountLayout.CenteredPrefix, prefix: prefix, font: font);

        private static Amount CreateAmount(Transform parent, long amount, Rect rect, AmountLayout layout,
            string iconPrefab = null, string prefix = null, Font font = null)
        {
            Transform group = CreatePanel(parent, rect, false).transform;
            bool compact = layout == AmountLayout.Compact;
            bool prefixed = layout == AmountLayout.CenteredPrefix;
            if (!compact)
            {

                CreateImage(group, NativeRowColor, new Rect(0, 0, rect.width, rect.height));
            }

            float size = compact ? 14f : 20f;
            float iconX = compact ? rect.width - 18f : 8f;
            float textX = compact ? 4f : 34f;
            float textWidth = compact ? rect.width - 26f : rect.width - textX - 6f;
            Image icon = prefixed ? null : CreateItemIcon(group, iconPrefab, new Rect(iconX, (rect.height - size) / 2f, size, size));
            Text prefixLabel = prefixed ? CreateText(group, prefix, new Rect(8, 0, 50, rect.height), 18, font, Color.white, TextAnchor.MiddleCenter) : null;
            Text label = CreateText(group, amount.ToString("N0"), new Rect(textX, 0, textWidth, rect.height),
                prefixed ? 18 : 16, font, Color.white, compact ? TextAnchor.MiddleRight : TextAnchor.MiddleCenter);
            if (compact)
            {
                if (icon == null)
                {
                    SetRect(label.gameObject, new Rect(4f, 0, rect.width - 8f, rect.height));
                }
                SetTextFont(label, font ?? GUIManager.Instance.AveriaSerifBold);
            }

            var badge = new Amount { Root = group.gameObject, Icon = icon, Label = label, Prefix = prefixLabel, Bounds = rect, Layout = layout };
            badge.Set(amount);
            return badge;
        }
    }
}

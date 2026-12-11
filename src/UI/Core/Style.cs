using Jotunn.Managers;
using UnityEngine;

namespace ValeriusUI
{
    public static partial class UI
    {
        public static Color NativeHeadingColor => GUIManager.Instance.ValheimOrange;
        public static readonly Color NativeRowColor = new Color(0.10f, 0.08f, 0.055f, 0.44f);
        public static readonly Color NativePanelColor = NativeWithAlpha(NativeRowColor, .56f);
        public static readonly Color NativeSelectedRowColor = NativeWithAlpha(NativeRowColor, .28f);
        public static readonly Color NativeDimRowColor = NativeWithAlpha(NativeRowColor, .20f);
        public static readonly Color NativeGoldBorder = new Color(.94f, .72f, .32f, 1f);
        public static readonly Color NativeNegativeColor = new Color(1f, .50f, .42f);
        public static readonly Color NativePositiveColor = new Color(.74f, .88f, .64f);
        public static readonly Color NativeProgressColor = new Color(.90f, .64f, .23f, 1f);
        public static readonly Color NativeProgressTrack = new Color(.16f, .14f, .12f, 1f);
        public static readonly Color NativeDisabledText = new Color(.53f, .51f, .48f);
        public static readonly Color NativeButtonText = new Color(.88f, .85f, .78f);
        public static readonly Color NativeResetTint = new Color(.88f, .82f, .72f, .82f);
        private static readonly Color NativeTooltipColor = new Color(.12f, .09f, .06f, .97f);
        public static readonly Color NativeSecondaryText = new Color(.80f, .76f, .70f);
        public static readonly Color NativeOldValueColor = new Color(.72f, .69f, .63f);
        public static readonly Color NativeDimIcon = new Color(.57f, .57f, .57f, .8f);
        private static readonly Color NativeScrollBackground = new Color(0.07f, 0.055f, 0.045f, 0.30f);
        public static readonly Color NativeGridLine = new Color(.57f, .47f, .37f, .18f);
        public static readonly Color NativeModalShade = new Color(0, 0, 0, .90f);
        public static readonly Color NativeHitArea = new Color(0f, 0f, 0f, .01f);

        private static readonly Color NativeSliderWithdrawal = new Color(.68f, .36f, .24f, 1f);
        private static readonly Color NativeSliderAddition = new Color(.47f, .52f, .34f, 1f);
        private static readonly Color NativeSliderAvailable = new Color(.36f, .23f, .085f, 1f);
        private static readonly Color NativeSliderUnavailable = new Color(.12f, .105f, .09f, 1f);
        private static readonly Color NativeScrollbarTrack = new Color(.12f, .08f, .045f, .72f);
        public const float NativeIndicatorSize = 24f;
        public const float NativeMarkerSize = 21f;
        public const float NativeBorderWidth = 1.5f;
        private const float NativeProgressOpacity = .40f;
        public const float NativeMutedMarkerBlend = .22f;

        public const float NativeRowGap = 4f;
        public const float NativeRowHeight = 32f;
        public const float NativeRowPitch = NativeRowHeight + NativeRowGap;
        public const float NativeLargeRowHeight = 36f;
        public const float NativeActionHeight = 43f;
        public const float NativePanelPadding = 12f;
        public const float NativeModalPadding = 20f;
        public const float NativeItemIconSize = 28f;
        public const float NativeMarkerPitch = 33f;
        public static Color NativeWithAlpha(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }
    }
}

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static ValeriusUI.NativeUI;

namespace ValeriusUI
{
    public static partial class UI
    {
        public static void SetTooltipText(GameObject target, string caption)
        {
            if (target == null)
            {
                return;
            }
            SetNativeTooltipText(target.GetComponent<UITooltip>(), caption);
            target.GetComponent<HoverHint>()?.SetText(caption);
        }

        public static HoverHint CreateRoundedTooltip(GameObject target, Transform panel, string caption, Rect rect,
            RectTransform anchor = null, Font font = null)
        {
            GameObject tip = CreateRoundedSurface(panel, NativeTooltipColor, rect).gameObject;
            Text label = CreateText(tip.transform, caption,
                new Rect(3, 0, rect.width - 6, rect.height), 14, font, Color.white, TextAnchor.MiddleCenter);
            label.supportRichText = false;
            tip.SetActive(false);
            var hint = target.AddComponent<HoverHint>();
            hint.Tip = tip;
            hint.Anchor = anchor;
            hint.Label = label;
            return hint;
        }
    }

    public sealed class HoverHint : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public GameObject Tip;
        public RectTransform Anchor;
        public Text Label;

        public void SetText(string caption) => Label.text = caption;
        public void SetFont(Font font) => UI.SetTextFont(Label, font);

        // Place tooltips outside the scroll mask.
        private void PositionTip()
        {
            if (Anchor == null || Tip == null)
            {
                return;
            }

            var tip = Tip.GetComponent<RectTransform>();
            var panel = tip.parent as RectTransform;
            if (panel == null)
            {
                return;
            }

            Vector3 local = panel.InverseTransformPoint(Anchor.TransformPoint(Vector3.zero));
            float x = Mathf.Clamp(local.x, 8f, Mathf.Max(8f, panel.rect.width - tip.rect.width - 8f));
            float y = Mathf.Clamp(local.y + 3f + tip.rect.height, -panel.rect.height + tip.rect.height, 0f);
            tip.anchoredPosition = new Vector2(x, y);
        }

        private void LateUpdate()
        {
            if (Tip != null && Tip.activeSelf)
            {
                PositionTip();
            }
        }
        public void OnPointerEnter(PointerEventData eventData)
        {
            if (Tip != null)
            {
                PositionTip();
                Tip.transform.SetAsLastSibling();
                Tip.SetActive(true);
            }
        }
        public void OnPointerExit(PointerEventData eventData)
        {
            if (Tip != null)
            {
                Tip.SetActive(false);
            }
        }
        private void OnDisable()
        {
            if (Tip != null)
            {

                Tip.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            if (Tip != null)
            {
                Destroy(Tip);
            }
        }
    }
}

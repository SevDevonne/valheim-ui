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
        private static Sprite _tabNormal, _tabActive, _tabHover, _tabDisabled;
        private static bool _missingTabUnderlineLogged;

        private sealed class Tab
        {
            public Button Button;
            public Sprite Normal, Active, Hover, Disabled;
            public GameObject Underline;
            private bool _selected;

            public GameObject Root => Button.gameObject;

            public bool Selected => _selected;

            public void SetText(string text) => SetButtonText(Button, text);
            public void SetFont(Font font) => SetButtonFont(Button, font);

            public void SetSelected(bool selected)
            {
                _selected = selected;
                if (Underline != null)
                    Underline.SetActive(selected);
                if (Button == null)
                {
                    return;
                }
                if (Button.targetGraphic is Image target && Normal != null && Active != null)
                {
                    target.sprite = selected ? Active : Normal;
                    target.type = Image.Type.Sliced;
                    target.color = Color.white;
                    Button.transition = Selectable.Transition.SpriteSwap;
                    var state = Button.spriteState;
                    state.highlightedSprite = selected ? Active : Hover ?? Normal;
                    state.pressedSprite = Active;
                    state.disabledSprite = Disabled ?? Normal;
                    Button.spriteState = state;
                }
                UpdateCaption();
            }

            public void SetEnabled(bool enabled)
            {
                if (Button == null)
                {
                    return;
                }
                Button.interactable = enabled;
                UpdateCaption();
            }

            private void UpdateCaption()
            {
                Color tint = !Button.interactable ? NativeDisabledText : _selected ? NativeHeadingColor : NativeButtonText;
                foreach (Graphic caption in ButtonCaptions(Button))
                {
                    caption.color = tint;
                }
            }
        }

        public sealed class TabGroup
        {
            public GameObject Root { get; }
            private readonly bool _underline;
            private readonly List<Tab> _tabs = new List<Tab>();
            public int SelectedIndex { get; private set; } = -1;

            public TabGroup(GameObject root, bool underline)
            {
                Root = root;
                _underline = underline;
            }

            public int Add(string label, Rect rect, Action onSelect = null, bool enabled = true, Font font = null)
            {
                int index = _tabs.Count;
                var tab = CreateTab(Root.transform, () =>
                {
                    if (!_tabs[index].Button.interactable)
                        return;
                    SetSelected(index);
                    onSelect?.Invoke();
                }, label, rect, enabled: enabled, underline: _underline, font: font);
                _tabs.Add(tab);
                if (SelectedIndex < 0 && enabled)
                    SetSelected(index);
                return index;
            }

            public void SetSelected(int index)
            {
                if (index < 0 || index >= _tabs.Count || !_tabs[index].Button.interactable)
                    return;
                SelectedIndex = index;
                for (int i = 0; i < _tabs.Count; i++)
                    _tabs[i].SetSelected(i == index);
            }

            public void SetEnabled(int index, bool enabled)
            {
                if (index < 0 || index >= _tabs.Count)
                    return;
                _tabs[index].SetEnabled(enabled);
                if (!enabled && SelectedIndex == index)
                {
                    _tabs[index].SetSelected(false);
                    SelectedIndex = -1;
                }
                if (SelectedIndex < 0)
                {
                    for (int i = 0; i < _tabs.Count; i++)
                    {
                        if (!_tabs[i].Button.interactable)
                            continue;
                        SetSelected(i);
                        break;
                    }
                }
            }

            public void SetText(int index, string label) => _tabs[index].SetText(label);
            public void SetFont(int index, Font font) => _tabs[index].SetFont(font);
        }

        public static TabGroup CreateTabGroup(Transform parent, Rect rect, bool underline = false) =>
            new TabGroup(CreatePanel(parent, rect, false), underline);

        private static Tab CreateTab(Transform parent, Action onSelect, string label, Rect rect, bool selected = false, bool enabled = true, bool underline = false, Font font = null)
        {
            Button button = CreateButton(parent, onSelect, label, rect, font: font);
            var tab = new Tab
            {
                Button = button,
                Normal = ResolveTabSprite("button_tab", ref _tabNormal),
                Active = ResolveTabSprite("button_tab_selected", ref _tabActive),
                Hover = ResolveTabSprite("button_tab_hover", ref _tabHover),
                Disabled = ResolveTabSprite("button_tab_disabled", ref _tabDisabled)
            };
            if (underline)
            {
                tab.Underline = CreateTabUnderline(button, rect);
            }
            tab.SetSelected(selected);
            tab.SetEnabled(enabled);
            return tab;
        }

        // Hud and TabHandler both display a native "Selected" child. Inspect that
        // artwork rather than approximating it with an unrelated separator.
        private static GameObject CreateTabUnderline(Button button, Rect rect)
        {
            // The hammer menu is the closest match to the original Valerius tab design.
            if (Hud.instance != null && Hud.instance.m_pieceCategoryTabs != null)
            {
                foreach (GameObject source in Hud.instance.m_pieceCategoryTabs)
                {
                    if (source == null)
                        continue;
                    GameObject strip = CopyTabUnderline(source.transform as RectTransform, button.transform, rect);
                    if (strip != null)
                        return strip;
                }
            }
            foreach (TabHandler handler in Resources.FindObjectsOfTypeAll<TabHandler>())
            {
                if (handler == null || handler.m_tabs == null)
                    continue;
                foreach (TabHandler.Tab nativeTab in handler.m_tabs)
                {
                    if (nativeTab == null || nativeTab.m_button == null)
                        continue;
                    GameObject strip = CopyTabUnderline(nativeTab.m_button.transform as RectTransform, button.transform, rect);
                    if (strip != null)
                        return strip;
                }
            }
            // The selected tab sprite remains active even if a separate native strip
            // is unavailable. Do not invent an underline or modify the source HUD.
            if (!_missingTabUnderlineLogged)
            {
                _missingTabUnderlineLogged = true;
                UiLog.LogWarning("No separate native tab underline found; using the native selected tab sprite.");
            }
            return null;
        }

        private static GameObject CopyTabUnderline(RectTransform source, Transform parent, Rect rect)
        {
            Transform selected = source == null ? null : source.Find("Selected");
            if (selected == null || source.rect.width <= 0f || source.rect.height <= 0f)
                return null;
            var corners = new Vector3[4];
            foreach (Image image in selected.GetComponentsInChildren<Image>(true))
            {
                if (image == null || !image.enabled || image.color.a <= 0f)
                    continue;
                image.rectTransform.GetWorldCorners(corners);
                Bounds bounds = new Bounds(source.InverseTransformPoint(corners[0]), Vector3.zero);
                for (int i = 1; i < corners.Length; i++)
                    bounds.Encapsulate(source.InverseTransformPoint(corners[i]));
                // Accept a thin horizontal selection graphic at or just below the bottom edge.
                if (bounds.size.x < source.rect.width * .5f || bounds.size.y <= 0f ||
                    bounds.size.y > source.rect.height * .35f || bounds.center.y > source.rect.center.y ||
                    bounds.center.y < source.rect.yMin - source.rect.height * .5f)
                    continue;
                Rect target = new Rect(
                    (bounds.min.x - source.rect.xMin) / source.rect.width * rect.width,
                    (source.rect.yMax - bounds.max.y) / source.rect.height * rect.height,
                    bounds.size.x / source.rect.width * rect.width,
                    bounds.size.y / source.rect.height * rect.height);
                Sprite sprite = image.overrideSprite ?? image.sprite;
                Image strip = sprite != null ? CreateImage(parent, sprite, target) : CreateImage(parent, image.color, target);
                strip.type = image.type;
                strip.preserveAspect = image.preserveAspect;
                strip.fillCenter = image.fillCenter;
                strip.color = image.color;
                strip.pixelsPerUnitMultiplier = image.pixelsPerUnitMultiplier;
                strip.raycastTarget = false;
                return strip.gameObject;
            }
            return null;
        }

        private static Sprite ResolveTabSprite(string name, ref Sprite cached)
        {
            if (cached == null)
            {
                cached = GUIManager.Instance.GetSprite(name);
                if (cached == null)
                {
                    NativeSprite(name, ref cached);
                }
            }
            return cached;
        }
    }
}

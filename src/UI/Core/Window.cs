using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Jotunn.Managers;
using static ValeriusUI.UI;

namespace ValeriusUI
{
    public static partial class NativeUI
    {
        public const float DefaultBackgroundOpacity = 0.44f;

        public sealed class Window
        {
            public GameObject Root, Page, Overlay;
            private GameObject _backdrop;
            private Image _backgroundFill;
            private float _backgroundOpacity = DefaultBackgroundOpacity;
            private readonly float _width, _height, _inset;
            public Window(float width, float height, float inset) { _width = width; _height = height; _inset = inset; }
            public bool Visible => Root != null && Root.activeSelf;
            // Opacity of the inset tint, not the wooden frame or its controls.
            public float BackgroundOpacity
            {
                get => _backgroundOpacity;
                set
                {
                    _backgroundOpacity = Mathf.Clamp01(value);
                    if (_backgroundFill != null)
                        _backgroundFill.color = NativeWithAlpha(_backgroundFill.color, _backgroundOpacity);
                }
            }
            private readonly Dictionary<int, (Action<Transform> Build, Action Refresh, Action Clear,
                Func<Vector2> Size, Action Tick, Action Frame, Func<int> Availability)> _pages =
                new Dictionary<int, (Action<Transform>, Action, Action, Func<Vector2>, Action, Action, Func<int>)>();
            private int? _activePage;
            private string _pageIdentity;
            private int _pageVariant, _availability;
            private bool _pageInvalidated;
            private float _nextTick;

            public void RegisterPage(int key, Action<Transform> build, Action refresh, Action clear,
                Func<Vector2> size, Action tick = null, Action frame = null, Func<int> availability = null) =>
                _pages.Add(key, (build, refresh, clear, size, tick, frame, availability));

            public void InvalidatePage() => _pageInvalidated = true;
            public bool NeedsPage(int key, string identity, int variant) => Page == null || _pageInvalidated ||
                _activePage != key || _pageIdentity != identity || _pageVariant != variant;
            public Vector2 PageSize(int key) => _pages[key].Size();

            public void RefreshPage(int key, string identity, int variant, bool ready)
            {
                var page = _pages[key];
                if (NeedsPage(key, identity, variant))
                {
                    ClearActivePage();
                    page.Build(MountPage());
                    _activePage = key;
                    _pageIdentity = identity;
                    _pageVariant = variant;
                    _pageInvalidated = false;
                }
                else if (ready)
                    page.Refresh?.Invoke();
            }

            private void ClearActivePage()
            {
                if (_activePage.HasValue)
                    _pages[_activePage.Value].Clear?.Invoke();
                _activePage = null;
            }

            public void RefreshFrame()
            {
                if (_activePage.HasValue)
                    _pages[_activePage.Value].Frame?.Invoke();
            }

            public bool Tick(float interval)
            {
                if (Time.unscaledTime < _nextTick)
                    return false;
                _nextTick = Time.unscaledTime + interval;
                if (_activePage.HasValue)
                    _pages[_activePage.Value].Tick?.Invoke();
                return true;
            }

            public bool ObserveAvailability()
            {
                int current = _activePage.HasValue ? _pages[_activePage.Value].Availability?.Invoke() ?? 0 : 0;
                bool changed = current != _availability;
                _availability = current;
                return changed;
            }


            public bool Show(bool visible, string name, Vector2 size)
            {
                bool changed = Visible != visible;
                if (visible && changed)
                    InvalidatePage();
                if (visible && Root == null)
                    Root = CreateWindow(GUIManager.CustomGUIFront.transform, name, size);
                if (Root != null && Root.activeSelf != visible)
                    Root.SetActive(visible);
                return changed;
            }

            public void SetSize(Vector2 size, bool background)
            {
                RectTransform bounds = Root.GetComponent<RectTransform>();
                if (bounds.sizeDelta != size)
                    bounds.sizeDelta = size;
                if (!background)
                { DestroyPanel(ref _backdrop); _backgroundFill = null; return; }
                if (_backdrop == null)
                {
                    _backdrop = GUIManager.Instance.CreateWoodpanel(Root.transform,
                        new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, size.x, size.y, false);
                    _backdrop.transform.SetAsFirstSibling();
                    _backgroundFill = CreateWindowBackground(_backdrop.transform, size.x, size.y, BackgroundOpacity);
                }
                _backdrop.GetComponent<RectTransform>().sizeDelta = size;
            }

            public Transform MountPage()
            {
                DestroyPanel(ref Page);
                Page = CreateWindowContent(Root, "Page", _width, _height, _inset);
                if (Overlay != null)
                    Overlay.transform.SetAsLastSibling();
                return Page.transform;
            }

            public Transform MountOverlay()
            {
                CloseOverlay();
                Overlay = CreateWindowContent(Root, "Overlay", _width, _height, _inset);
                return Overlay.transform;
            }

            public void CloseOverlay() => DestroyPanel(ref Overlay);
            public void Fit(float scale, Vector2 margin) => FitWindow(Root, scale, margin);
            public void Reset()
            {
                ClearActivePage();
                DestroyPanel(ref Root);
                Page = Overlay = _backdrop = null;
                _backgroundFill = null;
                _nextTick = 0f;
                _availability = 0;
            }
        }

        public static void DestroyPanel(ref GameObject panel)
        {
            if (panel != null)
            {
                panel.SetActive(false);
                UnityEngine.Object.Destroy(panel);
            }
            panel = null;
        }

        public static Image CreateWindowBackground(Transform parent, float width, float height) =>
            CreateWindowBackground(parent, width, height, DefaultBackgroundOpacity);

        public static Image CreateWindowBackground(Transform parent, float width, float height, float opacity)
        {
            const float inset = NativePanelPadding;
            Image image = CreateImage(parent, NativeWithAlpha(NativeRowColor, Mathf.Clamp01(opacity)),
                new Rect(inset, inset, width - 2f * inset, height - 2f * inset));
            RectTransform bounds = image.rectTransform;
            bounds.anchorMin = Vector2.zero;
            bounds.anchorMax = Vector2.one;
            bounds.offsetMin = new Vector2(inset, inset);
            bounds.offsetMax = new Vector2(-inset, -inset);
            return image;
        }

        private static void FitWindow(GameObject root, float maxScale = 1f, Vector2? padding = null)
        {
            if (root == null)
            {
                return;
            }

            RectTransform rect = root.GetComponent<RectTransform>();
            RectTransform parent = rect.parent as RectTransform;
            if (parent == null || parent.rect.width <= 0f || parent.rect.height <= 0f)
            {
                return;
            }

            Vector2 margin = padding ?? Vector2.zero;
            float scale = Mathf.Min(maxScale, Mathf.Min(parent.rect.width / (rect.rect.width + margin.x),
                parent.rect.height / (rect.rect.height + margin.y)));
            Vector3 target = Vector3.one * scale;
            if (rect.localScale != target)
            {
                rect.localScale = target;
            }
        }

        private static GameObject CreateWindowContent(GameObject root, string name, float width, float height, float topInset)
        {
            GameObject body = CreatePanel(root.transform, new Rect(0f, 0f, width, height), false);
            body.name = name;
            RectTransform rect = body.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, -topInset);
            return body;
        }

        private static GameObject CreateWindow(Transform parent, string name, Vector2 size)
        {
            GameObject root = new GameObject(name, typeof(RectTransform));
            root.layer = parent.gameObject.layer;
            root.transform.SetParent(parent, false);
            RectTransform rect = root.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = size;
            return root;
        }
    }
}

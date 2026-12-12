using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Jotunn.Managers;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static ValeriusUI.UI;
using Object = UnityEngine.Object;
using static ValeriusUI.NativeUI;

namespace ValeriusUI
{
    // The gallery renders the same factories used by consumers, without opening a mod's UI.
    internal sealed class ComponentGallery : MonoBehaviour
    {
        private const int Padding = 12;
        private const int CaptureScale = 4;
        private const int OutputScale = 2;
        private const int CaptureLayer = 31;
        private static readonly Color Background = new Color(.105f, .105f, .105f, 1f);
        private static readonly Action Click = () => { };
        private static readonly Action<int> ChangeNumber = _ => { };
        private const string ExampleItem = "Coins";
        private const BindingFlags InstanceFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private const BindingFlags StaticFlags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        private sealed class Sample
        {
            internal string Path;
            internal int Width, Height;
            internal Action<Transform, Rect> Build;
            internal bool NativeTooltip;
            internal Action<Transform> Prepare;
            internal bool FocusInput => Path == "Controls/InputField/Focused";
            internal bool Animated => Path == "Controls/Button/Primary_Pulse";
            internal bool Crop => Path.StartsWith("Overlays/Tooltip/", StringComparison.Ordinal);
        }

        private bool _running;
        private CaptureStage _stage;
        private UITooltip _nativeTooltip;

        internal static void RegisterCommands(GameObject host, Action<string> log)
        {
            new Terminal.ConsoleCommand("valerius_ui_gallery",
                "Export all ValeriusUI components and variants to PNG. Close F5 console to start.",
                (Terminal.ConsoleEvent)Open);
            new Terminal.ConsoleCommand("yamm_ui_gallery",
                "Alias for valerius_ui_gallery.", (Terminal.ConsoleEvent)Open);

            void Open(Terminal.ConsoleEventArgs args)
            {
                if (GUIManager.IsHeadless() || GUIManager.Instance == null || GUIManager.CustomGUIFront == null ||
                    ObjectDB.instance == null || InventoryGui.instance == null)
                {
                    args.Context.AddString("Load a world and wait for UI assets before exporting the component gallery.");
                    return;
                }
                var gallery = host.GetComponent<ComponentGallery>() ?? host.AddComponent<ComponentGallery>();
                string folder = Path.Combine(BepInEx.Paths.ConfigPath, "ValeriusUI", "Gallery",
                    DateTime.Now.ToString("yyyyMMdd_HHmmss_fff"));
                if (!gallery.BeginExport(folder, message =>
                {
                    log(message);
                    global::Console.instance?.AddString(message);
                }))
                {
                    args.Context.AddString("A component gallery export is already running.");
                    return;
                }
                args.Context.AddString("Close the console with F5 to export ValeriusUI component PNGs. Keep the world loaded until the completion message.");
            }
        }

        internal bool BeginExport(string folder, Action<string> report)
        {
            if (_running)
                return false;
            _running = true;
            StartCoroutine(Export(folder, report));
            return true;
        }

        private static List<Sample> Samples()
        {
            var samples = new List<Sample>();
            void Add(string path, int width, int height, Action<Transform, Rect> build, bool nativeTooltip = false, Action<Transform> prepare = null)
            {
                samples.Add(new Sample { Path = path, Width = width, Height = height, Build = build, NativeTooltip = nativeTooltip, Prepare = prepare });
            }

            Add("Controls/Button/Primary", 200, 40, (p, r) => CreatePrimaryButton(p, Click, "Confirm", r));
            Add("Controls/Button/Primary_Pulse", 200, 40, (p, r) => CreatePrimaryButton(p, Click, "Confirm", r, pulseCaption: true));
            Add("Controls/Button/Increment", 32, 28, (p, r) => CreateIncrementButton(p, Click, r));
            Add("Controls/Button/Increment_Disabled", 32, 28, (p, r) => CreateIncrementButton(p, Click, r, enabled: false));
            Add("Controls/Button/Decrement", 32, 28, (p, r) => CreateDecrementButton(p, Click, r));
            Add("Controls/Button/Decrement_Disabled", 32, 28, (p, r) => CreateDecrementButton(p, Click, r, enabled: false));
            Add("Controls/Button/Reset", 48, 32, (p, r) => CreateResetButton(p, Click, r));
            Add("Controls/InfoButton/Default", 22, 22, (p, r) => CreateInfoButton(p, "More information", r));
            Add("Controls/InfoButton/Hover", 22, 22, (p, r) =>
                CreateInfoButton(p, null, r), prepare: p =>
                p.GetComponentInChildren<NativeInfoButtonVisual>().OnPointerEnter(null));
            Add("Controls/InfoButton/Disabled", 22, 22, (p, r) => SetButtonEnabled(CreateInfoButton(p, null, r), false));

            Add("Feedback/ProgressBar/Default", 260, 40, (p, r) => CreateProgressBar(p, .75f, r));
            Add("Feedback/ProgressBar/WithCaption", 260, 40, (p, r) => CreateProgressBar(p, .75f, r, "75%"));
            Add("Feedback/ProgressBar/EmptyWithCaption", 260, 40, (p, r) => CreateProgressBar(p, 0f, r, "0%"));
            Add("Controls/SignedSlider/Positive", 240, 30, (p, r) => CreateSignedSlider(p, ChangeNumber, 30, -100, 100, r));
            Add("Controls/SignedSlider/Negative", 240, 30, (p, r) => CreateSignedSlider(p, ChangeNumber, -30, -100, 100, r));
            Add("Controls/Slider/Default", 240, 30, (p, r) => CreateSlider(p, ChangeNumber, 40, 0, 100, r));
            Add("Controls/Slider/Disabled", 240, 30, (p, r) => CreateSlider(p, ChangeNumber, 40, 0, 100, r).SetEnabled(false));
            Add("Controls/SignedSlider/Locked", 240, 30, (p, r) =>
                CreateSignedSlider(p, ChangeNumber, 0, -100, 0, r).SetRange(0, -100, 0, 0, 0, complete: true));
            Add("Controls/SignedSlider/Limited", 240, 30, (p, r) => CreateSignedSlider(p, ChangeNumber, 30, -100, 100, r, selectableMaximum: 55));
            Add("Controls/SignedSlider/ValueTooltip", 240, 72, (p, r) =>
                CreateSignedSlider(p, ChangeNumber, 40, -100, 100, new Rect(0, 40, r.width, 30),
                    formatCaption: value => value + " / 100", tooltipParent: p), prepare: p =>
            {
                var feedback = p.GetComponentInChildren<NativeSliderFeedback>();
                var pointer = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
                feedback.OnPointerDown(pointer);
                feedback.OnBeginDrag(pointer);
            });
            Add("Controls/InputField/Focused", 220, 36, (p, r) => CreateInputField(p, null, "Example text", r),
                prepare: p =>
                {
                    InputField field = p.GetComponentInChildren<InputField>();
                    field.caretBlinkRate = 0f;
                    field.Select();
                    field.ActivateInputField();
                });
            Add("Controls/InputField/CustomTextBounds", 220, 40, (p, r) => CreateInputField(p, null, "Centered", r,
                textRect: new Rect(4, 0, 212, 40), fontSize: 18, alignment: TextAnchor.MiddleCenter));
            Add("Controls/InputField/Placeholder", 220, 36, (p, r) => CreateInputField(p, null, "", r, placeholderText: "Search items…"));
            Add("Controls/InputField/Disabled", 220, 36, (p, r) => SetInputFieldEnabled(CreateInputField(p, null, "Example text", r), false));
            Add("Controls/QuantitySelector/Default", 180, 28, (p, r) => CreateQuantitySelector(p, ChangeNumber, 25, 0, 100, r));
            Add("Controls/QuantitySelector/WithMaximum", 180, 28, (p, r) => CreateQuantitySelector(p, ChangeNumber, 25, 0, 100, r, showMaximum: true));
            Add("Controls/QuantitySelector/Signed", 180, 28, (p, r) => CreateQuantitySelector(p, ChangeNumber, -25, -100, 100, r));
            Add("Controls/QuantitySelector/Disabled", 180, 28, (p, r) => CreateQuantitySelector(p, ChangeNumber, 25, 0, 100, r, enabled: false));


            Add("Controls/Checkmark/Inactive", 200, 30, (p, r) => CreateCheckmark(p, false, "Requirement", r));
            Add("Controls/Checkmark/Active", 200, 30, (p, r) => CreateCheckmark(p, true, "Requirement", r));
            Add("Controls/Checkmark/ActiveIcon", 200, 30, (p, r) => CreateCheckmark(p, true, "Requirement", r, ExampleItem));
            Add("Controls/Checkmark/InactiveIcon", 200, 30, (p, r) => CreateCheckmark(p, false, "Requirement", r, ExampleItem));

            Add("Navigation/TabGroup/Default", 368, 40, (p, r) => BuildTabGroup(p, r, false));
            Add("Navigation/TabGroup/Underline", 368, 56, (p, r) => BuildTabGroup(p, r, true));
            Add("Layout/Header/Unselected", 180, 30, (p, r) => CreateHeader(p, Click, "Name", r));
            Add("Layout/Header/Ascending", 180, 30, (p, r) => CreateHeader(p, Click, "Name", r, selected: true, ascending: true));
            Add("Layout/Header/Descending", 180, 30, (p, r) => CreateHeader(p, Click, "Name", r, selected: true, ascending: false));
            Add("Layout/Header/Disabled", 180, 30, (p, r) => CreateHeader(p, Click, "Name", r, enabled: false));
            Add("Layout/Panel/Outlined", 240, 100, (p, r) => CreateOutlinedPanel(p, r));
            Add("Layout/Row/Item", 360, 36, (p, r) => CreateItemRow(p, ExampleItem, "Coins", "25 / 100", r));
            Add("Layout/Row/StruckItem", 360, 36, (p, r) => CreateItemRow(p, ExampleItem, "Coins", "100 / 100", r, strikethrough: true));
            Add("Layout/Row/Value", 360, 36, (p, r) => CreateValueRow(p, "Value", "25", r));
            Add("Layout/Row/Comparison", 360, 36, (p, r) => CreateValueRow(p, "Value", "10 → 20", r));
            Add("Layout/ScrollView/Default", 280, 140, (p, r) => BuildScroll(p, r, true));
            Add("Layout/ScrollView/Horizontal", 280, 140, BuildHorizontalScroll);

            Add("Typography/Text/Strikethrough", 240, 32, (p, r) => StrikeText(CreateText(p, "Completed requirement", r)));
            Add("Typography/Amount/Compact", 180, 36, (p, r) => CreateAmount(p, 250, r));
            Add("Typography/Amount/CompactIcon", 180, 36, (p, r) => CreateAmount(p, 250, r, ExampleItem));
            Add("Typography/Amount/CenteredIcon", 220, 40, (p, r) => CreateIconAmount(p, 1250, ExampleItem, r));
            Add("Typography/Amount/CenteredPrefix", 220, 40, (p, r) => CreatePrefixedAmount(p, 1250, "Total:", r));
            Add("Typography/Amount/CompactSigned", 180, 36, (p, r) => CreateAmount(p, -250, r));
            Add("Typography/Amount/CompactIconSigned", 180, 36, (p, r) => CreateAmount(p, -250, r, ExampleItem));
            Add("Typography/Amount/CenteredIconDimmed", 220, 40, (p, r) => CreateIconAmount(p, 1250, ExampleItem, r).SetDimmed(true));
            Add("Typography/Amount/CenteredPrefixDimmed", 220, 40, (p, r) => CreatePrefixedAmount(p, 1250, "Total:", r).SetDimmed(true));

            Add("Graphics/Image/ItemIcon", 48, 48, (p, r) =>
            {
                if (CreateItemIcon(p, ExampleItem, r) == null)
                    throw new InvalidOperationException("Item icon is not available.");
            });
            Add("Graphics/Marker/Plain", 28, 28, (p, r) => CreateMarker(p, NativeActiveMarkerColor, r, outlined: false));
            Add("Graphics/Marker/Outlined", 28, 28, (p, r) => CreateMarker(p, NativeActiveMarkerColor, r));
            Add("Graphics/Marker/Muted", 28, 28, (p, r) => CreateMarker(p, NativeInactiveMarkerColor, r, outlined: false));
            Add("Graphics/Marker/MutedOutlined", 28, 28, (p, r) => CreateMarker(p, NativeInactiveMarkerColor, r, outlined: true));
            Add("Overlays/Dialog/Default", 400, 106, (p, r) => CreateDialog(p, "Dialog", r));
            Add("Overlays/Dialog/LeftAligned", 400, 106, (p, r) => CreateDialog(p, "Dialog", r, leftAlignedTitle: true));
            Add("Overlays/Dialog/SingleAction", 400, 146, (p, r) =>
                CreateDialogAction(CreateDialog(p, "Dialog", r).Content, Click, "Confirm", r.width, r.height));
            Add("Overlays/Dialog/DualAction", 400, 146, (p, r) =>
                CreateDialogActions(CreateDialog(p, "Dialog", r).Content, Click, Click, "Confirm", r.width, r.height));
            Add("Overlays/Notification/Default", 560, 90, (p, r) =>
                SetRect(CreateNotification(p, "Notification", "Example notification text").Root, r));
            Add("Overlays/Tooltip/Rounded_Fixed", 210, 32, (p, r) => BuildRoundedTooltip(p, r));
            return samples;
        }

        private static void BuildTabGroup(Transform parent, Rect rect, bool underline)
        {
            var group = CreateTabGroup(parent, rect, underline);
            group.Add("Overview", new Rect(0, 0, 116, 40), Click);
            group.Add("Trading", new Rect(126, 0, 116, 40), Click);
            group.Add("Locked", new Rect(252, 0, 116, 40), Click, enabled: false);
            group.SetSelected(1);
        }

        private static void BuildScroll(Transform parent, Rect rect, bool snap, bool background = true)
        {
            ScrollView scroll = CreateScrollView(parent, rect, 6 * 36f, backgroundVisible: background, snapToChildRows: snap);
            for (int i = 0; i < 6; i++)
                CreateValueRow(scroll.content, "Row " + (i + 1), ((i + 1) * 10).ToString(), new Rect(3, i * 36, rect.width - 18, 32));
            scroll.verticalNormalizedPosition = 1f;
        }

        private static void BuildHorizontalScroll(Transform parent, Rect rect)
        {
            ScrollView scroll = CreateHorizontalScrollView(parent, rect, 6 * 152f, wheelStep: 152f, snapToChildColumns: true);
            for (int i = 0; i < 6; i++)
                CreateValueRow(scroll.content, "Item", ((i + 1) * 10).ToString(), new Rect(4 + i * 152f, 4, 148, rect.height - 20));
            scroll.horizontalNormalizedPosition = 0f;
        }

        private static void BuildRoundedTooltip(Transform parent, Rect rect)
        {
            // The target remains active so the real HoverHint retains its visible state.
            // A CanvasGroup hides only the trigger, not the tooltip sibling.
            Button target = CreateButton(parent, Click, "Hover", new Rect(0, 0, 140, 36));
            HoverHint hint = CreateRoundedTooltip(target.gameObject, parent, "Example tooltip", rect);
            target.gameObject.AddComponent<CanvasGroup>().alpha = 0f;
            hint.OnPointerEnter(null);
        }

        private IEnumerator Export(string folder, Action<string> report)
        {
            int saved = 0;
            var failures = new List<string>();
            var remaining = new HashSet<string>(StringComparer.Ordinal);
            List<Sample> samples = null;
            bool cancelled = false;
            GameObject priorSelection = null;
            bool restoreSelection = false;
            try
            {
                while (global::Console.IsVisible())
                    yield return null;
                if (!Try(() => Directory.CreateDirectory(folder), out string error))
                {
                    report("Component export failed: " + error);
                    yield break;
                }
                // All icon-based examples use the same vanilla item. Do not silently export blank icons.
                if (!Try(() =>
                {
                    GameObject item = ObjectDB.instance == null ? null : ObjectDB.instance.GetItemPrefab(ExampleItem);
                    if (item == null || item.GetComponent<ItemDrop>()?.m_itemData?.GetIcon() == null)
                        throw new InvalidOperationException("The example item icon is not loaded. Enter a world and try again.");
                }, out error))
                {
                    report("Component export failed: " + error);
                    yield break;
                }
                samples = Samples();
                foreach (Sample sample in samples)
                    remaining.Add(FileName(sample));
                report($"Exporting {samples.Count} component PNGs to {folder}. Keep the world loaded until the completion message.");
                foreach (Sample sample in samples)
                {
                    if (GUIManager.IsHeadless() || ObjectDB.instance == null)
                    {
                        cancelled = true;
                        break;
                    }
                    error = null;
                    restoreSelection = sample.FocusInput;
                    if (restoreSelection)
                        priorSelection = EventSystem.current == null ? null : EventSystem.current.currentSelectedGameObject;
                    Try(() => BuildSample(sample), out error);

                    if (error == null)
                    {
                        // Start, LateUpdate, font atlas generation, and UI layouts must run before capture.
                        yield return new WaitForSecondsRealtime(.18f);
                        yield return new WaitForEndOfFrame();
                        if (restoreSelection)
                        {
                            Try(PrepareFocusedInput, out error);
                            yield return null;
                            yield return new WaitForEndOfFrame();
                        }
                        if (error == null && sample.NativeTooltip)
                        {
                            Try(() => CaptureNativeTooltip(sample), out error);
                            yield return null;
                            yield return new WaitForEndOfFrame();
                        }
                    }
                    string fileName = FileName(sample);
                    if (error == null && Try(() => SaveSample(sample, Path.Combine(folder, fileName)), out error))
                    {
                        saved++;
                        remaining.Remove(fileName);
                    }
                    else if (error != null)
                    {
                        failures.Add(fileName + ": " + error);
                        report("Component export skipped " + failures[failures.Count - 1]);
                    }
                    if (restoreSelection)
                    {
                        RestoreInputSelection(priorSelection);
                        restoreSelection = false;
                    }
                    DisposeStage();
                    yield return null;
                }
            }
            finally
            {
                try
                {
                    if (restoreSelection)
                        RestoreInputSelection(priorSelection);
                    HideNativeTooltip();
                    DisposeStage();
                }
                finally
                {
                    _running = false;
                    if (samples != null)
                        ReportExport(folder, report, samples, remaining, failures, saved, cancelled);
                }
            }
        }

        private void BuildSample(Sample sample)
        {
            _stage = new CaptureStage(transform, sample.Width, sample.Height);
            sample.Build(_stage.Content, new Rect(0, 0, sample.Width, sample.Height));
            SetLayer(_stage.Content);
            if (sample.FocusInput)
                sample.Prepare?.Invoke(_stage.Content);
        }

        private InputField GetFocusedInput()
        {
            InputField field = _stage.Content.GetComponentInChildren<InputField>();
            if (!field.isFocused)
                throw new InvalidOperationException("Input field could not receive focus.");
            return field;
        }

        private void PrepareFocusedInput()
        {
            InputField field = GetFocusedInput();
            field.MoveTextEnd(false);
            field.ForceLabelUpdate();
            Canvas.ForceUpdateCanvases();
        }

        private void CaptureNativeTooltip(Sample sample)
        {
            // Copy synchronously before LateUpdate can dismiss the simulated hover.
            try
            {
                if (BeginNativeTooltip(_stage.Content))
                    CopyNativeTooltip(_stage.Content, sample.Width, sample.Height);
            }
            finally { HideNativeTooltip(); }
        }

        private void SaveSample(Sample sample, string path)
        {
            if (sample.FocusInput)
                GetFocusedInput();
            else
                sample.Prepare?.Invoke(_stage.Content);

            if (sample.Animated)
                _stage.SavePulse(path);
            else
                _stage.Save(path, crop: sample.Crop);
        }

        private static void ReportExport(string folder, Action<string> report, List<Sample> samples,
            HashSet<string> remaining, List<string> failures, int saved, bool cancelled)
        {
            // A completion marker is written only after every expected PNG exists.
            foreach (Sample sample in samples)
            {
                string name = FileName(sample);
                if (!File.Exists(Path.Combine(folder, name)))
                    remaining.Add(name);
            }
            if (remaining.Count == 0 && failures.Count == 0)
            {
                if (Try(() => File.WriteAllLines(Path.Combine(folder, "ExportComplete.txt"),
                    samples.ConvertAll(FileName)), out string manifestError))
                    report($"ValeriusUI gallery complete: {saved}/{samples.Count} PNGs in {folder}");
                else
                    report("Gallery PNGs saved, but the completion marker could not be written: " + manifestError);
                return;
            }

            failures.Insert(0, $"Incomplete export: {saved}/{samples.Count} PNGs saved.");
            if (cancelled)
                failures.Add("Export interrupted because the world or UI is no longer available.");
            foreach (Sample sample in samples)
                if (remaining.Contains(FileName(sample)))
                    failures.Add("Missing: " + FileName(sample));
            if (!Try(() => File.WriteAllLines(Path.Combine(folder, "ExportErrors.txt"), failures), out string logError))
                report("Could not write ExportErrors.txt: " + logError);
            report($"ValeriusUI gallery incomplete: {saved}/{samples.Count} PNGs in {folder}. See ExportErrors.txt.");
        }

        private static string FileName(Sample sample) => sample.Path.Replace('/', '_').ToLowerInvariant() + ".png";

        private void RestoreInputSelection(GameObject previous)
        {
            Try(() =>
            {
                InputField field = _stage?.Content?.GetComponentInChildren<InputField>();
                if (field != null)
                    field.DeactivateInputField();
                if (EventSystem.current != null)
                    EventSystem.current.SetSelectedGameObject(previous);
            }, out _);
        }

        private static bool Try(Action action, out string error)
        {
            try
            { action(); error = null; return true; }
            catch (Exception ex) { error = ex.GetBaseException().Message; return false; }
        }

        private bool BeginNativeTooltip(Transform parent)
        {
            // Fitted text already owns its tooltip, created by FitText().
            _nativeTooltip = parent.GetComponentInChildren<UITooltip>();
            if (_nativeTooltip == null)
            {
                HoverHint fallback = parent.GetComponentInChildren<HoverHint>();
                if (fallback != null)
                {
                    fallback.OnPointerEnter(null);
                    return false;
                }
            }
            if (_nativeTooltip == null)
                throw new InvalidOperationException("Native tooltip assets are not available.");
            MethodInfo hover = typeof(UITooltip).GetMethod("OnHoverStart", InstanceFlags, null, new[] { typeof(GameObject) }, null);
            if (hover == null)
                throw new MissingMethodException("UITooltip.OnHoverStart(GameObject)");
            hover.Invoke(_nativeTooltip, new object[] { _nativeTooltip.gameObject });
            return true;
        }

        private void CopyNativeTooltip(Transform parent, int width, int height)
        {
            Type type = typeof(UITooltip);
            FieldInfo current = type.GetField("m_current", StaticFlags);
            FieldInfo popup = type.GetField("m_tooltip", StaticFlags);
            if (current == null || popup == null)
                throw new MissingFieldException("UITooltip native popup fields");
            if (current.GetValue(null) as UITooltip != _nativeTooltip)
                throw new InvalidOperationException("OnHoverStart did not select the gallery tooltip.");
            GameObject original = popup.GetValue(null) as GameObject;
            if (original == null)
                throw new InvalidOperationException("OnHoverStart did not create a native tooltip popup.");

            // Bypass the hover delay only for this export. No frame is yielded while
            // the original popup is active; the caller hides it in its finally block.
            original.SetActive(true);
            RectTransform source = original.transform as RectTransform;
            if (source == null)
                throw new InvalidOperationException("Native tooltip has no RectTransform.");
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(source);
            Canvas.ForceUpdateCanvases();
            Vector2 size = source.rect.size;
            if (size.x <= 0f || size.y <= 0f)
                throw new InvalidOperationException("Native tooltip has empty layout bounds.");

            GameObject clone = Object.Instantiate(original, parent, false);
            clone.SetActive(true);
            const float top = 40f;
            SetRect(clone, new Rect(4, top, size.x, size.y));
            float scale = Mathf.Min(1f, (width - 8f) / size.x, (height - top - 4f) / size.y);
            clone.transform.localScale = Vector3.one * scale;
            SetLayer(clone.transform);
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)clone.transform);
            Canvas.ForceUpdateCanvases();
        }

        private void HideNativeTooltip()
        {
            if (_nativeTooltip == null)
                return;
            Try(() =>
            {
                Type type = typeof(UITooltip);
                if (type.GetField("m_current", StaticFlags)?.GetValue(null) as UITooltip == _nativeTooltip)
                    type.GetMethod("HideTooltip", StaticFlags, null, Type.EmptyTypes, null)?.Invoke(null, null);
            }, out _);
            _nativeTooltip = null;
        }

        private static void SetLayer(Transform root)
        {
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
                child.gameObject.layer = CaptureLayer;
        }

        private void DisposeStage()
        {
            _stage?.Dispose();
            _stage = null;
        }

        private void OnDestroy()
        {
            HideNativeTooltip();
            DisposeStage();
        }

        // Trim unused capture space without resizing the rendered artwork.
        private static Texture2D CropBackground(Texture2D source)
        {
            Color32[] pixels = source.GetPixels32();
            int width = source.width, height = source.height;
            Color32 bg = pixels[0];
            int left = width, right = -1, bottom = height, top = -1;
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    Color32 c = pixels[y * width + x];
                    if (Math.Abs(c.r - bg.r) + Math.Abs(c.g - bg.g) + Math.Abs(c.b - bg.b) < 12)
                        continue;
                    left = Math.Min(left, x);
                    right = Math.Max(right, x);
                    bottom = Math.Min(bottom, y);
                    top = Math.Max(top, y);
                }
            if (right < left)
            { left = bottom = 0; right = width - 1; top = height - 1; }
            const int margin = 12;
            left = Math.Max(0, left - margin);
            right = Math.Min(width - 1, right + margin);
            bottom = Math.Max(0, bottom - margin);
            top = Math.Min(height - 1, top + margin);
            int w = right - left + 1, h = top - bottom + 1;
            var result = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var trimmed = new Color32[w * h];
            for (int y = 0; y < h; y++)
                Array.Copy(pixels, (bottom + y) * width + left, trimmed, y * w, w);
            result.SetPixels32(trimmed);
            result.Apply(false, false);
            return result;
        }

        // APNG retains the exact Unity-rendered RGB frames (no GIF palette loss).
        private static byte[] EncodeAnimatedPng(List<byte[]> frames, int delayMs)
        {
            if (frames.Count == 0)
                throw new ArgumentException("No animation frames.");
            using (var output = new MemoryStream())
            {
                byte[] first = frames[0];
                output.Write(first, 0, 8);
                int width = ReadInt(first, 16), height = ReadInt(first, 20), sequence = 0;
                WriteChunk(output, "IHDR", Slice(first, 16, 13));
                WriteChunk(output, "acTL", Integers(frames.Count, 0));
                for (int offset = 33; offset < first.Length;)
                {
                    int length = ReadInt(first, offset);
                    string kind = System.Text.Encoding.ASCII.GetString(first, offset + 4, 4);
                    if (kind == "IDAT" || kind == "IEND")
                        break;
                    WriteChunk(output, kind, Slice(first, offset + 8, length));
                    offset += length + 12;
                }
                for (int i = 0; i < frames.Count; i++)
                {
                    byte[] png = frames[i];
                    if (ReadInt(png, 16) != width || ReadInt(png, 20) != height)
                        throw new InvalidOperationException("Animation dimensions changed.");
                    var control = new byte[26];
                    Array.Copy(Integers(sequence++, width, height, 0, 0), control, 20);
                    control[20] = (byte)(delayMs >> 8);
                    control[21] = (byte)delayMs;
                    control[22] = 3;
                    control[23] = 232; // denominator 1000
                    WriteChunk(output, "fcTL", control);
                    for (int offset = 33; offset < png.Length;)
                    {
                        int length = ReadInt(png, offset);
                        string kind = System.Text.Encoding.ASCII.GetString(png, offset + 4, 4);
                        if (kind == "IEND")
                            break;
                        if (kind == "IDAT")
                        {
                            byte[] data = Slice(png, offset + 8, length);
                            if (i == 0)
                                WriteChunk(output, "IDAT", data);
                            else
                            {
                                var framed = new byte[length + 4];
                                Array.Copy(Integers(sequence++), framed, 4);
                                Array.Copy(data, 0, framed, 4, length);
                                WriteChunk(output, "fdAT", framed);
                            }
                        }
                        offset += length + 12;
                    }
                }
                WriteChunk(output, "IEND", new byte[0]);
                return output.ToArray();
            }
        }

        private static int ReadInt(byte[] data, int offset) =>
            (data[offset] << 24) | (data[offset + 1] << 16) | (data[offset + 2] << 8) | data[offset + 3];

        private static byte[] Slice(byte[] data, int start, int length)
        {
            var result = new byte[length];
            Array.Copy(data, start, result, 0, length);
            return result;
        }

        private static byte[] Integers(params int[] values)
        {
            var result = new byte[values.Length * 4];
            for (int i = 0; i < values.Length; i++)
                for (int b = 0; b < 4; b++)
                    result[i * 4 + b] = (byte)(values[i] >> (24 - b * 8));
            return result;
        }

        private static void WriteChunk(Stream output, string kind, byte[] data)
        {
            byte[] type = System.Text.Encoding.ASCII.GetBytes(kind);
            byte[] length = Integers(data.Length);
            output.Write(length, 0, 4);
            output.Write(type, 0, 4);
            output.Write(data, 0, data.Length);
            uint crc = 0xffffffffu;
            foreach (byte b in type)
                crc = CrcByte(crc, b);
            foreach (byte b in data)
                crc = CrcByte(crc, b);
            byte[] checksum = Integers(unchecked((int)~crc));
            output.Write(checksum, 0, 4);
        }

        private static uint CrcByte(uint crc, byte value)
        {
            crc ^= value;
            for (int i = 0; i < 8; i++)
                crc = (crc >> 1) ^ ((crc & 1) != 0 ? 0xedb88320u : 0u);
            return crc;
        }

        private sealed class CaptureStage : IDisposable
        {
            private GameObject _rig;
            private Camera _camera;
            private RenderTexture _texture;
            internal Transform Content { get; private set; }

            internal CaptureStage(Transform owner, int width, int height)
            {
                try
                {
                    int w = width + Padding * 2, h = height + Padding * 2;
                    _rig = new GameObject("ValeriusUI_Capture");
                    _rig.transform.SetParent(owner, false);
                    // Keep the world-space canvas out of the game view, independent of screen resolution.
                    _rig.transform.position = new Vector3(0, -10000, 0);
                    _rig.transform.rotation = Quaternion.identity;
                    var cameraObject = new GameObject("Camera", typeof(Camera));
                    cameraObject.transform.SetParent(_rig.transform, false);
                    cameraObject.transform.localPosition = new Vector3(0, 0, -2);
                    _camera = cameraObject.GetComponent<Camera>();
                    _camera.enabled = false;
                    _camera.orthographic = true;
                    _camera.orthographicSize = h * .005f;
                    _camera.aspect = (float)w / h;
                    _camera.nearClipPlane = .01f;
                    _camera.farClipPlane = 4f;
                    _camera.clearFlags = CameraClearFlags.SolidColor;
                    _camera.backgroundColor = Background;
                    _camera.cullingMask = 1 << CaptureLayer;
                    _camera.allowHDR = false;
                    _camera.allowMSAA = false;
                    _texture = new RenderTexture(w * CaptureScale, h * CaptureScale, 24, RenderTextureFormat.ARGB32);
                    _texture.filterMode = FilterMode.Bilinear;
                    if (!_texture.Create())
                        throw new InvalidOperationException("Could not create capture render texture.");
                    _camera.targetTexture = _texture;

                    var canvasObject = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas));
                    canvasObject.layer = CaptureLayer;
                    canvasObject.transform.SetParent(_rig.transform, false);
                    RectTransform canvasRect = canvasObject.GetComponent<RectTransform>();
                    canvasRect.anchorMin = canvasRect.anchorMax = canvasRect.pivot = new Vector2(.5f, .5f);
                    canvasRect.sizeDelta = new Vector2(w, h);
                    canvasRect.localPosition = Vector3.zero;
                    canvasRect.localScale = Vector3.one * .01f;
                    Canvas canvas = canvasObject.GetComponent<Canvas>();
                    canvas.renderMode = RenderMode.WorldSpace;
                    canvas.worldCamera = _camera;
                    // Use the same sprite-to-layout conversion as the live Jotunn UI.
                    // CaptureScale only controls rasterization; it must not alter sliced borders.
                    Canvas liveCanvas = GUIManager.CustomGUIFront == null
                        ? null : GUIManager.CustomGUIFront.GetComponent<Canvas>();
                    canvas.referencePixelsPerUnit = liveCanvas != null ? liveCanvas.referencePixelsPerUnit : 50f;
                    canvas.additionalShaderChannels = liveCanvas != null ? liveCanvas.additionalShaderChannels :
                        AdditionalCanvasShaderChannels.TexCoord1 | AdditionalCanvasShaderChannels.Normal | AdditionalCanvasShaderChannels.Tangent;
                    // Match dynamic font rasterization to the actual render target density.
                    // World-space canvases do not derive this from the camera resolution.
                    canvas.scaleFactor = CaptureScale;
                    Content = CreatePanel(canvasRect, new Rect(Padding, Padding, width, height), false).transform;
                }
                catch { Dispose(); throw; }
            }

            internal void Save(string path, bool crop = false)
            {
                File.WriteAllBytes(path, CapturePng(crop));
            }

            internal void SavePulse(string path)
            {
                var pulses = Content.GetComponentsInChildren<NativePulseGraphic>();
                if (pulses.Length == 0)
                    throw new InvalidOperationException("Pulse animation is missing.");
                const int frames = 14;
                var images = new List<byte[]>(frames);
                foreach (var pulse in pulses)
                    pulse.enabled = false;
                for (int i = 0; i < frames; i++)
                {
                    foreach (var pulse in pulses)
                        pulse.ApplyAt(i * .1f);
                    images.Add(CapturePng(false));
                }
                File.WriteAllBytes(path, EncodeAnimatedPng(images, 100));
            }

            private byte[] CapturePng(bool crop)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)Content);
                Canvas.ForceUpdateCanvases();
                SetLayer(Content);
                RenderTexture previous = RenderTexture.active;
                Texture2D image = null;
                RenderTexture output = null;
                try
                {
                    _camera.Render();
                    // An exact 2:1 bilinear reduction averages four rendered samples per output pixel.
                    int width = _texture.width * OutputScale / CaptureScale;
                    int height = _texture.height * OutputScale / CaptureScale;
                    output = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32);
                    UnityEngine.Graphics.Blit(_texture, output);
                    RenderTexture.active = output;
                    image = new Texture2D(width, height, TextureFormat.RGB24, false);
                    image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                    image.Apply(false, false);
                    if (!crop)
                        return image.EncodeToPNG();
                    Texture2D cropped = CropBackground(image);
                    try
                    { return cropped.EncodeToPNG(); }
                    finally { Object.Destroy(cropped); }
                }
                finally
                {
                    RenderTexture.active = previous;
                    if (image != null)
                        Object.Destroy(image);
                    if (output != null)
                        RenderTexture.ReleaseTemporary(output);
                }
            }

            public void Dispose()
            {
                if (_camera != null)
                    _camera.targetTexture = null;
                if (_rig != null)
                { _rig.SetActive(false); Object.Destroy(_rig); }
                if (_texture != null)
                { _texture.Release(); Object.Destroy(_texture); }
                _rig = null;
                _camera = null;
                _texture = null;
            }
        }
    }
}

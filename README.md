# Valerius UI Components

A developer library of reusable Valheim UI components, not an interface overhaul. Custom components and extensions to [Jötunn](https://valheim-modding.github.io/Jotunn/tutorials/gui.html). Previews are rendered using the actual component factories.

[Controls](#controls) · [Navigation](#navigation) · [Layout](#layout) · [Display](#display) · [Feedback](#feedback)

<details>
<summary>Using the API</summary>

Reference `ValeriusUIComponents.dll` and declare `[BepInDependency(ValeriusUI.UIComponentsPlugin.Guid, "1.0.0")]`. The existing `ValeriusUI` namespace and component factories are unchanged. No vanilla interface is replaced.

For a custom window, register input handling only if needed:

```csharp
IDisposable input = UI.RegisterWindowInput(() => isOpen, () => guardCamera, CloseWindow);
// Dispose when the consumer is destroyed.
input.Dispose();
```

Input guards affect the game only while a registered consumer requests them. Escape closes the last registered open window. The component gallery remains available with `valerius_ui_gallery` (and the legacy `yamm_ui_gallery` alias).

```csharp
// Create once.
var progress = UI.CreateProgressBar(parent, 0f, new Rect(12, 20, 240, 40));

// Update the existing component when data changes.
progress.Set(.75f, "75%");
```

All factories belong to `UI`. Rectangles use top-left-relative coordinates. Retain the returned component and call its update methods when data changes. Each API section lists creation signatures and update examples separately. Use the no-notify setters on native input controls when changing values programmatically. Use `Root` or `gameObject` to hide or destroy components. Fonts use Jötunn's `GUIManager.Instance.AveriaSerif`, `AveriaSerifBold`, `Norse`, or `NorseBold`, or another Unity `Font`. Use [Jötunn's GUI API](https://valheim-modding.github.io/Jotunn/api/Jotunn.Managers.GUIManager.html) for ordinary controls.

</details>

## Controls

### Button extensions

<table>
  <tr>
    <td align="center" valign="middle"><img src="docs/gallery/controls_button_primary.png" alt="Primary" width="224"><br><sub>Primary</sub></td>
    <td align="center" valign="middle"><img src="docs/gallery/controls_button_primary_pulse.png" alt="Pulsing primary" width="224"><br><sub>Pulsing primary</sub></td>
  </tr>
</table>
<table>
  <tr>
    <td align="center" valign="middle"><img src="docs/gallery/controls_button_increment.png" alt="Increment" width="56"><br><sub>Increment</sub></td>
    <td align="center" valign="middle"><img src="docs/gallery/controls_button_decrement.png" alt="Decrement" width="56"><br><sub>Decrement</sub></td>
    <td align="center" valign="middle"><img src="docs/gallery/controls_button_increment_disabled.png" alt="Increment disabled" width="56"><br><sub>Increment disabled</sub></td>
    <td align="center" valign="middle"><img src="docs/gallery/controls_button_decrement_disabled.png" alt="Decrement disabled" width="56"><br><sub>Decrement disabled</sub></td>
    <td align="center" valign="middle"><img src="docs/gallery/controls_button_reset.png" alt="Reset / refresh" width="72"><br><sub>Reset / refresh</sub></td>
  </tr>
</table>

<details>
<summary>API</summary>

Buttons with custom states or repeat behaviour. Reset and refresh share artwork.

**Creation**

```csharp
Button CreatePrimaryButton(Transform parent, Action onClick, string caption, Rect rect, bool enabled = true, bool pulseCaption = false, Font font = null);
Button CreateIncrementButton(Transform parent, Action onClick, Rect rect, bool enabled = true, bool repeat = true);
Button CreateDecrementButton(Transform parent, Action onClick, Rect rect, bool enabled = true, bool repeat = true);
Button CreateResetButton(Transform parent, Action onClick, Rect rect, bool enabled = true);
Button CreateRefreshButton(Transform parent, Action onClick, Rect rect, bool enabled = true);
Button CreateRepeatButton(Transform parent, Action onClick, string caption, Rect rect, bool enabled = true, Font font = null);
```

**Updating**

```csharp
UI.SetButtonEnabled(button, enabled);
UI.SetButtonText(button, caption);
UI.SetButtonFont(button, font);
```

Increment/decrement repeat by default; disabling a primary button stops its pulse.

</details>

### Info button

<table>
  <tr>
    <td align="center" valign="middle"><img src="docs/gallery/controls_infobutton_default.png" alt="Default" width="46"><br><sub>Default</sub></td>
    <td align="center" valign="middle"><img src="docs/gallery/controls_infobutton_hover.png" alt="Hover" width="46"><br><sub>Hover</sub></td>
    <td align="center" valign="middle"><img src="docs/gallery/controls_infobutton_disabled.png" alt="Disabled" width="46"><br><sub>Disabled</sub></td>
  </tr>
</table>

<details>
<summary>API</summary>

Information icon with optional tooltip.

**Creation**

```csharp
Button CreateInfoButton(Transform parent, string tooltip, Rect rect);
```

**Updating**

```csharp
UI.SetButtonEnabled(button, enabled);
UI.SetTooltipText(button.gameObject, caption);
```

</details>

### Quantity selector

<table>
  <tr>
    <td align="center" valign="middle"><img src="docs/gallery/controls_quantityselector_default.png" alt="Default" width="170"><br><sub>Default</sub></td>
    <td align="center" valign="middle"><img src="docs/gallery/controls_quantityselector_withmaximum.png" alt="With maximum" width="170"><br><sub>With maximum</sub></td>
    <td align="center" valign="middle"><img src="docs/gallery/controls_quantityselector_signed.png" alt="Signed" width="170"><br><sub>Signed</sub></td>
    <td align="center" valign="middle"><img src="docs/gallery/controls_quantityselector_disabled.png" alt="Disabled" width="170"><br><sub>Disabled</sub></td>
  </tr>
</table>

<details>
<summary>API</summary>

Editable bounded integer with repeating step buttons; optional maximum display.

**Creation**

```csharp
UI.QuantitySelector CreateQuantitySelector(Transform parent, Action<int> onChanged, int amount, int minimum, int maximum, Rect rect, bool showMaximum = false, bool enabled = true, bool preview = false, Font font = null);
UI.QuantitySelector CreateSliderQuantitySelector(Transform parent, Rect sliderRect, Rect quantityRect, int amount, int minimum, int maximum, int selectableMaximum, bool complete, Func<int, string> formatCaption, Transform tooltipParent, Image artwork, Action<int> changed, bool preview = false);
```

**Updating**

```csharp
quantity.Set(value);
quantity.SetRange(minimum, maximum);
quantity.SetEnabled(enabled);
quantity.SetFont(font);
int current = quantity.Value;
```

For a linked slider and quantity selector, update both with either overload:

```csharp
quantity.SetSliderRange(value, minimum, maximum, cap, complete);
quantity.SetSliderRange(value, minimum, maximum, selectableMinimum, cap, complete);
```

The second overload keeps the slider's visual bounds independent of the editable quantity bounds. The quantity and slider value are clamped to the selectable range; equal selectable bounds disable interaction. Preview suppresses callbacks.

</details>

### Checkmark

<table>
  <tr>
    <td align="center" valign="middle"><img src="docs/gallery/controls_checkmark_inactive.png" alt="Inactive" width="170"><br><sub>Inactive</sub></td>
    <td align="center" valign="middle"><img src="docs/gallery/controls_checkmark_active.png" alt="Active" width="170"><br><sub>Active</sub></td>
    <td align="center" valign="middle"><img src="docs/gallery/controls_checkmark_inactiveicon.png" alt="Inactive with icon" width="170"><br><sub>Inactive with icon</sub></td>
    <td align="center" valign="middle"><img src="docs/gallery/controls_checkmark_activeicon.png" alt="Active with icon" width="170"><br><sub>Active with icon</sub></td>
  </tr>
</table>

<details>
<summary>API</summary>

Read-only requirement state, with optional icon and completed-label strikethrough.

**Creation**

```csharp
UI.Checkmark CreateCheckmark(Transform parent, bool value, string label, Rect rect, string iconPrefab = null, Font font = null);
```

**Updating**

```csharp
checkmark.Set(value);
checkmark.SetFont(font);
```

</details>

### Marker

<table>
  <tr>
    <td align="center" valign="middle"><img src="docs/gallery/graphics_marker_plain.png" alt="Plain" width="52"><br><sub>Plain</sub></td>
    <td align="center" valign="middle"><img src="docs/gallery/graphics_marker_outlined.png" alt="Outlined" width="52"><br><sub>Outlined</sub></td>
    <td align="center" valign="middle"><img src="docs/gallery/graphics_marker_muted.png" alt="Muted" width="52"><br><sub>Muted</sub></td>
    <td align="center" valign="middle"><img src="docs/gallery/graphics_marker_mutedoutlined.png" alt="Muted outlined" width="52"><br><sub>Muted outlined</sub></td>
  </tr>
</table>

<details>
<summary>API</summary>

Plain or outlined markers in any colour; progression overload selects the appropriate style.

**Creation**

```csharp
NativeMarkerGraphic CreateMarker(Transform parent, Color color, Rect rect, bool outlined = true);
UI.StepMarker CreateMarker(Transform parent, int step, int current, Rect rect, bool highlightNext = false);
```

**Updating**

```csharp
marker.Set(color);
marker.SetOutlined(outlined);
step.Set(current);
```

</details>

### Progress bar

<table>
  <tr>
    <td align="center" valign="middle"><img src="docs/gallery/feedback_progressbar_default.png" alt="Default" width="212"><br><sub>Default</sub></td>
    <td align="center" valign="middle"><img src="docs/gallery/feedback_progressbar_withcaption.png" alt="With caption" width="212"><br><sub>With caption</sub></td>
    <td align="center" valign="middle"><img src="docs/gallery/feedback_progressbar_emptywithcaption.png" alt="Empty with caption" width="212"><br><sub>Empty with caption</sub></td>
  </tr>
</table>

<details>
<summary>API</summary>

Textured progress fill with optional caption; ratio clamped to 0–1.

**Creation**

```csharp
UI.ProgressBar CreateProgressBar(Transform parent, float ratio, Rect rect, string caption = "", Font font = null);
```

**Updating**

```csharp
progress.Set(ratio);
progress.Set(ratio, caption);
progress.SetText(caption);
progress.SetFont(font);
progress.SetCompletion(ratio, complete, action, enabled);
progress.SetCompletion(ratio, complete, action, enabled, showProgressWhenBlocked: true);
```

`SetCompletion` switches from the progress bar to an action button when complete. The `enabled` argument controls the action's availability. With `showProgressWhenBlocked: true`, a completed but blocked action instead displays the full progress bar. The default overload preserves the original behaviour of showing the disabled action button.

</details>

### Slider

<table>
  <tr>
    <td align="center" valign="middle"><img src="docs/gallery/controls_slider_default.png" alt="Default" width="264"><br><sub>Default</sub></td>
    <td align="center" valign="middle"><img src="docs/gallery/controls_signedslider_positive.png" alt="Positive" width="264"><br><sub>Positive adjustment</sub></td>
  </tr>
  <tr>
    <td align="center" valign="middle"><img src="docs/gallery/controls_signedslider_negative.png" alt="Negative" width="264"><br><sub>Negative adjustment</sub></td>
    <td align="center" valign="middle"><img src="docs/gallery/controls_signedslider_limited.png" alt="Limited" width="264"><br><sub>Limited available range</sub></td>
  </tr>
  <tr>
    <td align="center" valign="middle" colspan="2"><img src="docs/gallery/controls_signedslider_valuetooltip.png" alt="Value tooltip" width="264"><br><sub>Value while dragging</sub></td>
  </tr>
</table>

<details>
<summary>API</summary>

Textured integer sliders, including signed adjustments and optional selection limits.

**Creation**

```csharp
UI.SliderControl CreateSlider(Transform parent, Action<int> onChanged, int amount, int minimum, int maximum, Rect rect, bool preview = false);
UI.SliderControl CreateSignedSlider(Transform parent, Action<int> onChanged, int amount, int minimum, int maximum, Rect rect, int? selectableMaximum = null, bool complete = false, Func<int, string> formatCaption = null, Transform tooltipParent = null, Image artwork = null, bool preview = false, Font font = null);
```

**Updating**

```csharp
slider.Set(amount);
slider.SetRange(amount, minimum, maximum, selectableMaximum, complete);
slider.SetRange(amount, minimum, maximum, selectableMinimum, selectableMaximum, complete);
slider.SetEnabled(enabled);
int current = slider.Value;
int lowerLimit = slider.SelectableMinimum;
```

`SetRange` updates the visual bounds and available range without invoking callbacks. The second overload allows independent lower and upper selectable bounds; values are clamped to those bounds while thumb positions are calculated from the visual range. `SelectableMinimum` exposes the lower selectable bound. The original overload uses the visual minimum as the selectable minimum.

`SetEnabled(false)`, preview mode, and a locked selectable range disable interaction and display the muted marker as the thumb, without changing the value or track colours. Re-enabling an editable slider restores the active marker. `tooltipParent` enables the drag tooltip; `artwork` overrides the track texture. Preview is read-only.

</details>

### Input field extensions

<table>
  <tr>
    <td align="center" valign="middle"><img src="docs/gallery/controls_inputfield_focused.png" alt="Focused" width="170"><br><sub>Focused</sub></td>
    <td align="center" valign="middle"><img src="docs/gallery/controls_inputfield_placeholder.png" alt="Placeholder" width="170"><br><sub>Placeholder</sub></td>
    <td align="center" valign="middle"><img src="docs/gallery/controls_inputfield_disabled.png" alt="Disabled" width="170"><br><sub>Disabled</sub></td>
    <td align="center" valign="middle"><img src="docs/gallery/controls_inputfield_customtextbounds.png" alt="Centered" width="170"><br><sub>Centered</sub></td>
  </tr>
</table>

<details>
<summary>API</summary>

Custom text bounds, font, placeholder, caret, and disabled styling.

**Creation**

```csharp
InputField CreateInputField(Transform parent, Action<string> onChanged, string value, Rect rect, Rect? textRect = null, int fontSize = 16, TextAnchor alignment = TextAnchor.MiddleLeft, InputField.ContentType contentType = InputField.ContentType.Standard, Font font = null, string placeholderText = "");
```

**Updating**

```csharp
field.SetTextWithoutNotify(value);
UI.SetInputFieldEnabled(field, enabled);
UI.SetInputFieldFont(field, font);
field.ActivateInputField();
string current = field.text;
```

</details>

## Navigation

### Tab group

<table>
  <tr>
    <td align="center" valign="middle"><img src="docs/gallery/navigation_tabgroup_default.png" alt="Tab group" width="280"><br><sub>Default</sub></td>
    <td align="center" valign="middle"><img src="docs/gallery/navigation_tabgroup_underline.png" alt="Underlined selection" width="280"><br><sub>Underlined selection</sub></td>
  </tr>
</table>

<details>
<summary>API</summary>

Mutually exclusive tabs with optional underline; first enabled tab is selected automatically.

**Creation**

```csharp
UI.TabGroup CreateTabGroup(Transform parent, Rect rect, bool underline = false);
int Add(string label, Rect rect, Action onSelect = null, bool enabled = true, Font font = null);
```

**Updating**

```csharp
tabs.SetSelected(index);
tabs.SetEnabled(index, enabled);
tabs.SetText(index, label);
tabs.SetFont(index, font);
int current = tabs.SelectedIndex;
```

Use `tabs.Add(...)` to add a tab. Tab rectangles are group-relative.

</details>

### Scrolling

<table>
  <tr>
    <td align="center" valign="middle"><img src="docs/gallery/layout_scrollview_default.png" alt="Vertical" width="260"><br><sub>Vertical</sub></td>
    <td align="center" valign="middle"><img src="docs/gallery/layout_scrollview_horizontal.png" alt="Horizontal" width="260"><br><sub>Horizontal</sub></td>
  </tr>
</table>

<details>
<summary>API</summary>

Vertical and horizontal scroll views with accelerated wheel scrolling, optional snapping, and integrated auto-hiding scrollbars.

**Creation**

```csharp
ScrollView CreateScrollView(Transform parent, Rect rect, float contentHeight, bool backgroundVisible = true, float wheelStep = 36f, float maximumSpeed = 6f, bool snapToChildRows = false, IDictionary<string, float> positions = null, string id = null);
ScrollView CreateHorizontalScrollView(Transform parent, Rect rect, float contentWidth, bool backgroundVisible = true, float wheelStep = 36f, float maximumSpeed = 6f, bool snapToChildColumns = false);
Scrollbar CreateScrollbar(Transform parent, Action<float> onChanged, Rect rect, float value = 0f, float size = .25f, Scrollbar.Direction direction = Scrollbar.Direction.BottomToTop);
```

**Updating**

```csharp
scroll.SetContentHeight(height);
scroll.SetContentWidth(width);
scroll.CancelWheel();
scroll.verticalNormalizedPosition = 1f;
scroll.horizontalNormalizedPosition = 0f;
```

Use `scroll.content` as the content parent. Resize along the relevant orientation. For a standalone scrollbar, use `scrollbar.SetValueWithoutNotify(value)`, `scrollbar.size`, and `scrollbar.interactable`.

</details>

## Layout

### Outlined panel

<table>
  <tr>
    <td align="center" valign="middle"><img src="docs/gallery/layout_panel_outlined.png" alt="Outlined" width="210"><br><sub>Outlined</sub></td>
  </tr>
</table>

<details>
<summary>API</summary>

Custom double-layer native border.

**Creation**

```csharp
GameObject CreateOutlinedPanel(Transform parent, Rect rect);
```

**Updating**

```csharp
UI.SetRect(panel, rect);
```

Children do not reflow automatically.

</details>

### Sortable header

<table>
  <tr>
    <td align="center" valign="middle"><img src="docs/gallery/layout_header_unselected.png" alt="Unselected" width="170"><br><sub>Unselected</sub></td>
    <td align="center" valign="middle"><img src="docs/gallery/layout_header_ascending.png" alt="Ascending" width="170"><br><sub>Ascending</sub></td>
    <td align="center" valign="middle"><img src="docs/gallery/layout_header_descending.png" alt="Descending" width="170"><br><sub>Descending</sub></td>
    <td align="center" valign="middle"><img src="docs/gallery/layout_header_disabled.png" alt="Disabled" width="170"><br><sub>Disabled</sub></td>
  </tr>
</table>

<details>
<summary>API</summary>

Selectable column header with ascending or descending indicator. Sorting is caller-controlled.

**Creation**

```csharp
UI.Header CreateHeader(Transform parent, Action onSort, string label, Rect rect, bool enabled = true, bool selected = false, bool ascending = false, Font font = null);
```

**Updating**

```csharp
header.SetSelected(selected);
header.SetAscending(ascending);
header.Set(selected, ascending);
header.SetEnabled(enabled);
header.SetFont(font);
```

</details>

### Row

<table>
  <tr>
    <td align="center" valign="middle"><img src="docs/gallery/layout_row_item.png" alt="Item" width="384"><br><sub>Item</sub></td>
    <td align="center" valign="middle"><img src="docs/gallery/layout_row_struckitem.png" alt="Strikethrough" width="384"><br><sub>Strikethrough</sub></td>
  </tr>
  <tr>
    <td align="center" valign="middle"><img src="docs/gallery/layout_row_value.png" alt="Value" width="384"><br><sub>Value</sub></td>
    <td align="center" valign="middle"><img src="docs/gallery/layout_row_comparison.png" alt="Comparison" width="384"><br><sub>Comparison</sub></td>
  </tr>
</table>

<details>
<summary>API</summary>

Item rows with quantity and optional strikethrough; value rows with optional comparison and tooltip.

**Creation**

```csharp
Transform CreateItemRow(Transform parent, string prefab, string name, string quantity, Rect rect, bool strikethrough = false, Color? color = null, float leftPadding = 7f, float rightPadding = 9f, Font font = null);
Transform CreateValueRow(Transform parent, string label, string value, Rect rect, int size = 16, string tooltip = null, float leftPadding = 12f, float rightPadding = 20f, Font font = null);
UI.ItemRow CreateItemRowHandle(Transform parent, string prefab, string name, string quantity, Rect rect, bool strikethrough = false, Color? color = null, float leftPadding = 7f, float rightPadding = 9f, Font font = null);
UI.ValueRow CreateValueRowHandle(Transform parent, string label, string value, Rect rect, int size = 16, string tooltip = null, float leftPadding = 12f, float rightPadding = 20f, Font font = null);
```

**Updating**

```csharp
row.SetQuantity(quantity);
row.SetCompletion(completed, tint);
row.SetDimmed(dimmed);
UI.SetRect(row.Root, rect);
valueRow.Set(value, rect, size, tooltip);
```

Use the handle factories for retained updates. Item rows need a nonempty initial quantity to display a quantity label.

</details>

## Display

### Amount

<table>
  <tr>
    <td align="center" valign="middle"><img src="docs/gallery/typography_amount_compact.png" alt="Compact" width="170"><br><sub>Compact</sub></td>
    <td align="center" valign="middle"><img src="docs/gallery/typography_amount_compacticon.png" alt="Compact icon" width="170"><br><sub>Compact icon</sub></td>
    <td align="center" valign="middle"><img src="docs/gallery/typography_amount_compactsigned.png" alt="Signed compact" width="170"><br><sub>Signed compact</sub></td>
    <td align="center" valign="middle"><img src="docs/gallery/typography_amount_compacticonsigned.png" alt="Signed compact icon" width="170"><br><sub>Signed compact icon</sub></td>
  </tr>
  <tr>
    <td align="center" valign="middle"><img src="docs/gallery/typography_amount_centeredicon.png" alt="Centered icon" width="170"><br><sub>Centered icon</sub></td>
    <td align="center" valign="middle"><img src="docs/gallery/typography_amount_centeredprefix.png" alt="Centered prefix" width="170"><br><sub>Centered prefix</sub></td>
    <td align="center" valign="middle"><img src="docs/gallery/typography_amount_centeredicondimmed.png" alt="Dimmed centered icon" width="170"><br><sub>Dimmed centered icon</sub></td>
    <td align="center" valign="middle"><img src="docs/gallery/typography_amount_centeredprefixdimmed.png" alt="Dimmed centered prefix" width="170"><br><sub>Dimmed centered prefix</sub></td>
  </tr>
</table>

<details>
<summary>API</summary>

Formatted compact, icon, or prefix amounts, with signed values and optional dimming.

**Creation**

```csharp
UI.Amount CreateAmount(Transform parent, long amount, Rect rect, string iconPrefab = null, Font font = null);
UI.Amount CreateIconAmount(Transform parent, long amount, string iconPrefab, Rect rect, Font font = null);
UI.Amount CreatePrefixedAmount(Transform parent, long amount, string prefix, Rect rect, Font font = null);
```

**Updating**

```csharp
amount.Set(value);
amount.Set(value, dimmed);
amount.SetDimmed(dimmed);
amount.SetFont(font);
```

</details>

### Item icon

<table>
  <tr>
    <td align="center" valign="middle"><img src="docs/gallery/graphics_image_itemicon.png" alt="Item icon" width="72"><br><sub>Item icon (prefab)</sub></td>
  </tr>
</table>

<details>
<summary>API</summary>

Inventory icon resolved from a registered prefab; returns `null` when unavailable.

**Creation**

```csharp
Image CreateItemIcon(Transform parent, string prefabName, Rect rect);
```

**Updating**

```csharp
image.sprite = sprite;
image.color = color;
UI.SetRect(image.gameObject, rect);
```

</details>

### Strikethrough

<table>
  <tr>
    <td align="center" valign="middle"><img src="docs/gallery/typography_text_strikethrough.png" alt="Strikethrough" width="240"><br><sub>Strikethrough</sub></td>
  </tr>
</table>

<details>
<summary>API</summary>

Glyph-aligned strikethrough on an existing Unity `Text`.

**Creation**

```csharp
UI.NativeStrikethrough StrikeText(Text label);
void SetTextFont(Text label, Font font);
```

**Updating**

```csharp
strike.enabled = enabled;
UI.SetTextFont(label, font);
```

A null font resets the font.

</details>

## Feedback

### Rounded tooltip

<table>
  <tr>
    <td align="center" valign="middle"><img src="docs/gallery/overlays_tooltip_rounded_fixed.png" alt="Rounded fixed" width="172"><br><sub>Rounded</sub></td>
  </tr>
</table>

<details>
<summary>API</summary>

Tooltip outside the scroll mask, optionally anchored to a target.

**Creation**

```csharp
HoverHint CreateRoundedTooltip(GameObject target, Transform panel, string caption, Rect rect, RectTransform anchor = null, Font font = null);
```

**Updating**

```csharp
hint.SetText(caption);
hint.SetFont(font);
UI.SetTooltipText(target, caption);
```

</details>

### Notification

<table>
  <tr>
    <td align="center" valign="middle"><img src="docs/gallery/overlays_notification_default.png" alt="Notification" width="300"><br><sub>Notification</sub></td>
  </tr>
</table>

<details>
<summary>API</summary>

Title and detail with independently configurable fonts. Timing is caller-controlled.

**Creation**

```csharp
UI.Notification CreateNotification(Transform parent, string title, string detail, Font titleFont = null, Font detailFont = null);
```

**Updating**

```csharp
notice.SetTitle(title);
notice.SetText(detail);
notice.SetTitleFont(font);
notice.SetDetailFont(font);
```

</details>

### Dialog

<table>
  <tr>
    <td align="center" valign="middle"><img src="docs/gallery/overlays_dialog_default.png" alt="Default" width="280"><br><sub>Default</sub></td>
    <td align="center" valign="middle"><img src="docs/gallery/overlays_dialog_singleaction.png" alt="Single action" width="280"><br><sub>Single action</sub></td>
  </tr>
  <tr>
    <td align="center" valign="middle"><img src="docs/gallery/overlays_dialog_dualaction.png" alt="Dual action" width="280"><br><sub>Dual action</sub></td>
    <td align="center" valign="middle"><img src="docs/gallery/overlays_dialog_leftaligned.png" alt="Left-aligned" width="280"><br><sub>Left-aligned</sub></td>
  </tr>
</table>

<details>
<summary>API</summary>

Native wood panel with optional modal shade, title alignment, and one or two action buttons.

**Creation**

```csharp
UI.Dialog CreateDialog(Transform parent, string title, Rect rect, Rect? shade = null, bool leftAlignedTitle = false, Font font = null);
Button CreateDialogAction(Transform modal, Action action, string label, float width, float height, Font font = null);
Button CreateDialogActions(Transform modal, Action cancel, Action execute, string confirm, float width, float height, bool enabled = true, Font font = null);
```

**Updating**

```csharp
dialog.SetTitle(title);
dialog.SetTitleFont(font);
UI.SetButtonEnabled(button, enabled);
```

Use `dialog.Content` as the content parent. Action factories return the action or confirm button.

For a scrollable confirmation with item and metadata rows, create a retained `UI.ListDialog`. The same component also supports editable rows through its row-count constructor; `Content`, `Rows`, and `Confirm` expose the existing header, scroll content, and action button for custom controls. Row keys must be unique within the list. The component owns its layout, action buttons, and row reconciliation.

**Creation**

```csharp
var entries = new[]
{
    new UI.ConfirmationEntry("coins", "Coins", "100", "Coins"),
    new UI.ConfirmationEntry("tier", "Tier", "II", metadata: true)
};
var confirmation = new UI.ListDialog(root, "Confirm", entries, positions, true, cancel, execute, enabled);
```

**Updating**

```csharp
confirmation.Set(updatedEntries, enabled);
```

Keep the same instance while the dialog is open. Updates retain the scroll view and buttons, reconcile rows by key, and resize the list as needed.

</details>

## Window lifecycle

The existing `NativeUI.Window` supports registered pages without requiring an application-specific rendering controller. Each page supplies its creation, update, cleanup, and size callbacks. Optional frame, timed, and availability callbacks support retained controls.

**Creation**

```csharp
var window = new NativeUI.Window(860f, 680f, 10f);
window.RegisterPage(1, build, refresh, clear, size, tick: updateTimers);
```

**Updating**

```csharp
window.Show(visible, "ExampleWindow", initialSize);
// Call only while visible, when state or navigation requires an update.
window.SetSize(window.PageSize(pageId), true); // Optional: set window.BackgroundOpacity (0–1) before this call.
window.RefreshPage(pageId, identity, variant, ready);
window.RefreshFrame();
window.Tick(0.35f);
```

The page identity and variant represent navigation or presentation context, not ordinary data revisions. `RefreshPage` mounts controls only for a changed page or context; otherwise it invokes the registered update callback. `InvalidatePage` forces a new mount when needed. `Reset` clears the active page and destroys the window while preserving registrations.

## Source code & issues

[GitHub repository](https://github.com/SevDevonne/valerius-ui) · [Bug reports and suggestions](https://github.com/SevDevonne/valerius-ui/issues)

## Changelog

### 1.0.0

- Initial release.

## AI declaration

Artificial intelligence was used to assist in developing this mod. Suggestions and generated code were reviewed and tested by a questionably competent human.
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
    <td align="center" valign="middle"><img src="https://github.com/user-attachments/assets/12816e44-8798-4326-9dac-684192018527" alt="Primary" width="224"><br><sub>Primary</sub></td>
    <td align="center" valign="middle"><img src="https://github.com/user-attachments/assets/cfab7280-d2d0-44e4-b057-0f014244816f" alt="Pulsing primary" width="224"><br><sub>Pulsing primary</sub></td>
  </tr>
</table>
<table>
  <tr>
    <td align="center" valign="middle"><img src="https://github.com/user-attachments/assets/0d26ce9a-aaf5-4c6a-84da-a28144b3ca68" alt="Increment" width="56"><br><sub>Increment</sub></td>
    <td align="center" valign="middle"><img src="https://github.com/user-attachments/assets/c5b2e1fb-e317-43aa-a2ce-80ef491c142d" alt="Decrement" width="56"><br><sub>Decrement</sub></td>
    <td align="center" valign="middle"><img src="https://github.com/user-attachments/assets/22ff7cdd-160a-4145-9859-bbc0b58726bb" alt="Increment disabled" width="56"><br><sub>Increment disabled</sub></td>
    <td align="center" valign="middle"><img src="https://github.com/user-attachments/assets/94678f61-9835-49bb-877e-52ddfcff8606" alt="Decrement disabled" width="56"><br><sub>Decrement disabled</sub></td>
    <td align="center" valign="middle"><img src="https://github.com/user-attachments/assets/8dd66911-46b6-478a-aa49-027e01eb2600" alt="Reset / refresh" width="72"><br><sub>Reset / refresh</sub></td>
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
    <td align="center" valign="middle"><img src="https://github.com/user-attachments/assets/b8130398-40fb-4320-ac13-36da8fc167f8" alt="Default" width="46"><br><sub>Default</sub></td>
    <td align="center" valign="middle"><img src="https://github.com/user-attachments/assets/b94ab2f2-160f-426c-b689-5dc4bfd298de" alt="Hover" width="46"><br><sub>Hover</sub></td>
    <td align="center" valign="middle"><img src="https://github.com/user-attachments/assets/848d6ac6-1d30-4d9e-b990-20e792bec979" alt="Disabled" width="46"><br><sub>Disabled</sub></td>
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
    <td align="center" valign="middle"><img src="https://github.com/user-attachments/assets/f249c6a9-0cdf-41e0-99d8-84b7629dfa12" alt="Default" width="170"><br><sub>Default</sub></td>
    <td align="center" valign="middle"><img src="https://github.com/user-attachments/assets/9ca486a2-ebce-4f79-9ff0-4594ac7234bb" alt="With maximum" width="170"><br><sub>With maximum</sub></td>
    <td align="center" valign="middle"><img src="https://github.com/user-attachments/assets/b5fae345-13e6-4f79-a6a9-a362fdb3473f" alt="Signed" width="170"><br><sub>Signed</sub></td>
    <td align="center" valign="middle"><img src="https://github.com/user-attachments/assets/693bfaa6-9db6-4e18-a1e5-34f97d4b1d4a" alt="Disabled" width="170"><br><sub>Disabled</sub></td>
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

For a linked slider and quantity selector, update both with `quantity.SetSliderRange(value, minimum, maximum, cap, complete)`. Preview suppresses callbacks.

</details>

### Checkmark

<table>
  <tr>
    <td align="center" valign="middle"><img src="https://github.com/user-attachments/assets/76782b0f-7c81-4ddb-b415-90b5c1565941" alt="Inactive" width="170"><br><sub>Inactive</sub></td>
    <td align="center" valign="middle"><img src="https://github.com/user-attachments/assets/7b8f1d11-199b-4eb9-a36e-2a6a7643038e" alt="Active" width="170"><br><sub>Active</sub></td>
    <td align="center" valign="middle"><img src="https://github.com/user-attachments/assets/a1f31337-e234-4080-ad36-0c9ab903b4c1" alt="Inactive with icon" width="170"><br><sub>Inactive with icon</sub></td>
    <td align="center" valign="middle"><img src="https://github.com/user-attachments/assets/291b38b4-0afc-418d-a084-dfe8990f6823" alt="Active with icon" width="170"><br><sub>Active with icon</sub></td>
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
    <td align="center" valign="middle"><img src="https://github.com/user-attachments/assets/f96119ad-ef2d-461d-b5f4-4aaa521e452b" alt="Plain" width="52"><br><sub>Plain</sub></td>
    <td align="center" valign="middle"><img src="https://github.com/user-attachments/assets/5c35d520-013a-4d14-9581-d6845820cbee" alt="Outlined" width="52"><br><sub>Outlined</sub></td>
    <td align="center" valign="middle"><img src="https://github.com/user-attachments/assets/da5fc961-2db6-4934-b91c-e4dd252c55ef" alt="Muted" width="52"><br><sub>Muted</sub></td>
    <td align="center" valign="middle"><img src="https://github.com/user-attachments/assets/c48e84c8-f5ab-42af-860b-7282660bd93b" alt="Muted outlined" width="52"><br><sub>Muted outlined</sub></td>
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
    <td align="center" valign="middle"><img src="https://github.com/user-attachments/assets/7fd311e1-f286-4c43-89f4-f2aee95a1f5a" alt="Default" width="212"><br><sub>Default</sub></td>
    <td align="center" valign="middle"><img src="https://github.com/user-attachments/assets/4c470946-1e09-45a5-86a0-ea22cab1a6fd" alt="With caption" width="212"><br><sub>With caption</sub></td>
    <td align="center" valign="middle"><img src="https://github.com/user-attachments/assets/c3c90710-4aad-4112-9a54-6f0598efe2f7" alt="Empty with caption" width="212"><br><sub>Empty with caption</sub></td>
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
```

</details>

### Slider

<table>
  <tr>
    <td align="center" valign="middle"><img src="https://github.com/user-attachments/assets/a678529a-a0f1-433b-99a7-cb429a80d576" alt="Default" width="264"><br><sub>Default</sub></td>
    <td align="center" valign="middle"><img src="https://github.com/user-attachments/assets/e7938395-d300-485b-b9cc-4ce771225b66" alt="Positive" width="264"><br><sub>Positive adjustment</sub></td>
  </tr>
  <tr>
    <td align="center" valign="middle"><img src="https://github.com/user-attachments/assets/c19971d7-4d07-4d7f-beca-f505469ccbd7" alt="Negative" width="264"><br><sub>Negative adjustment</sub></td>
    <td align="center" valign="middle"><img src="https://github.com/user-attachments/assets/d8b882fb-8a51-4472-9842-79b244ef9b5c" alt="Limited" width="264"><br><sub>Limited available range</sub></td>
  </tr>
  <tr>
    <td align="center" valign="middle" colspan="2"><img src="https://github.com/user-attachments/assets/964b7fff-9964-44c1-88db-04e22cb23ddc" alt="Value tooltip" width="264"><br><sub>Value while dragging</sub></td>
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
slider.SetEnabled(enabled);
int current = slider.Value;
```

`SetRange` updates the bounds and available range without invoking callbacks. `selectableMaximum` limits travel; `tooltipParent` enables the drag tooltip; `artwork` overrides the track texture. Preview is read-only.

</details>

### Input field extensions

<table>
  <tr>
    <td align="center" valign="middle"><img src="https://github.com/user-attachments/assets/2997c376-3aa7-4956-90e3-182801f676d8" alt="Focused" width="170"><br><sub>Focused</sub></td>
    <td align="center" valign="middle"><img src="https://github.com/user-attachments/assets/b8741ac0-e802-4022-9182-f69abfc5a936" alt="Placeholder" width="170"><br><sub>Placeholder</sub></td>
    <td align="center" valign="middle"><img src="https://github.com/user-attachments/assets/1579ed06-62f3-4a72-9a05-5326d2d7d3b9" alt="Disabled" width="170"><br><sub>Disabled</sub></td>
    <td align="center" valign="middle"><img src="https://github.com/user-attachments/assets/409a15cb-967f-4688-881e-4ae379f9d5aa" alt="Centered" width="170"><br><sub>Centered</sub></td>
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
    <td align="center" valign="middle"><img src="https://github.com/user-attachments/assets/09320ddd-67fa-4954-9f8e-e370570ab555" alt="Tab group" width="280"><br><sub>Default</sub></td>
    <td align="center" valign="middle"><img src="https://github.com/user-attachments/assets/fb97b77f-489f-419e-a0a7-cd8587ab4845" alt="Underlined selection" width="280"><br><sub>Underlined selection</sub></td>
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
    <td align="center" valign="middle"><img src="https://github.com/user-attachments/assets/368e07e6-4e52-4b35-b020-a0571bcbc47c" alt="Vertical" width="260"><br><sub>Vertical</sub></td>
    <td align="center" valign="middle"><img src="https://github.com/user-attachments/assets/ce1a1cdf-8cb3-4561-aa2a-75d4cd4bcbc0" alt="Horizontal" width="260"><br><sub>Horizontal</sub></td>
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
    <td align="center" valign="middle"><img src="https://github.com/user-attachments/assets/5e717ea5-7d88-4c41-878a-f3f0ce192118" alt="Outlined" width="210"><br><sub>Outlined</sub></td>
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
    <td align="center" valign="middle"><img src="https://github.com/user-attachments/assets/287e8142-4842-4276-920a-b9ade905a025" alt="Unselected" width="170"><br><sub>Unselected</sub></td>
    <td align="center" valign="middle"><img src="https://github.com/user-attachments/assets/96cf6c09-c156-4621-a094-214c7e7dffba" alt="Ascending" width="170"><br><sub>Ascending</sub></td>
    <td align="center" valign="middle"><img src="https://github.com/user-attachments/assets/9bb4b21d-b5be-494d-a719-e8b81ef3ae1f" alt="Descending" width="170"><br><sub>Descending</sub></td>
    <td align="center" valign="middle"><img src="https://github.com/user-attachments/assets/afd373a2-9421-4ecf-b887-37a48d88a51b" alt="Disabled" width="170"><br><sub>Disabled</sub></td>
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
    <td align="center" valign="middle"><img src="https://github.com/user-attachments/assets/cd76189e-baf7-4205-bf12-5b2e79ba8715" alt="Item" width="384"><br><sub>Item</sub></td>
    <td align="center" valign="middle"><img src="https://github.com/user-attachments/assets/eb6bbcc8-70df-4a90-b1a7-16df01c3ac1d" alt="Strikethrough" width="384"><br><sub>Strikethrough</sub></td>
  </tr>
  <tr>
    <td align="center" valign="middle"><img src="https://github.com/user-attachments/assets/3a92096e-2a70-4969-afce-7327af87a584" alt="Value" width="384"><br><sub>Value</sub></td>
    <td align="center" valign="middle"><img src="https://github.com/user-attachments/assets/21c30896-20ce-4755-b6f5-9cfa869363ad" alt="Comparison" width="384"><br><sub>Comparison</sub></td>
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
    <td align="center" valign="middle"><img src="https://github.com/user-attachments/assets/ed7d71d6-2415-49b6-ad45-976b9753a1a0" alt="Compact" width="170"><br><sub>Compact</sub></td>
    <td align="center" valign="middle"><img src="https://github.com/user-attachments/assets/2ea9b924-1987-418d-a950-e9ab68e52c68" alt="Compact icon" width="170"><br><sub>Compact icon</sub></td>
    <td align="center" valign="middle"><img src="https://github.com/user-attachments/assets/a6aaad84-1aba-4795-bc3b-bfb1640fafab" alt="Signed compact" width="170"><br><sub>Signed compact</sub></td>
    <td align="center" valign="middle"><img src="https://github.com/user-attachments/assets/ec4493ee-724c-46f3-8ec8-b4d6d7b063e9" alt="Signed compact icon" width="170"><br><sub>Signed compact icon</sub></td>
  </tr>
  <tr>
    <td align="center" valign="middle"><img src="https://github.com/user-attachments/assets/4d03808d-9a88-4c79-a5a5-3c6597f50a8f" alt="Centered icon" width="170"><br><sub>Centered icon</sub></td>
    <td align="center" valign="middle"><img src="https://github.com/user-attachments/assets/a3d2cb32-9323-4a67-aae5-b5625dbf3459" alt="Centered prefix" width="170"><br><sub>Centered prefix</sub></td>
    <td align="center" valign="middle"><img src="https://github.com/user-attachments/assets/e1b99cd3-1ff0-4546-8553-94ae061488b5" alt="Dimmed centered icon" width="170"><br><sub>Dimmed centered icon</sub></td>
    <td align="center" valign="middle"><img src="https://github.com/user-attachments/assets/99816d95-0bae-40e2-9755-087d0ba6287b" alt="Dimmed centered prefix" width="170"><br><sub>Dimmed centered prefix</sub></td>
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
    <td align="center" valign="middle"><img src="https://github.com/user-attachments/assets/b7beb904-9191-46c2-a08b-bc6b497b39c4" alt="Item icon" width="72"><br><sub>Item icon (prefab)</sub></td>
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
    <td align="center" valign="middle"><img src="https://github.com/user-attachments/assets/18f4dd44-0b5c-4b18-b92e-8101768be1ac" alt="Strikethrough" width="240"><br><sub>Strikethrough</sub></td>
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
    <td align="center" valign="middle"><img src="https://github.com/user-attachments/assets/2c2ff6c8-2d6f-4f66-8a85-b280d6c84a08" alt="Rounded fixed" width="172"><br><sub>Rounded</sub></td>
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
    <td align="center" valign="middle"><img src="https://github.com/user-attachments/assets/ffa5c670-f9ca-42a5-bad8-60f63f0cc856" alt="Notification" width="300"><br><sub>Notification</sub></td>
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
    <td align="center" valign="middle"><img src="https://github.com/user-attachments/assets/ce9d2e58-4abe-4fc8-91c5-00b92312b269" alt="Default" width="280"><br><sub>Default</sub></td>
    <td align="center" valign="middle"><img src="https://github.com/user-attachments/assets/7d2989f6-2fed-44ff-8ba2-057383259ed3" alt="Single action" width="280"><br><sub>Single action</sub></td>
  </tr>
  <tr>
    <td align="center" valign="middle"><img src="https://github.com/user-attachments/assets/fa794dea-6aa5-4f99-8f69-245daa558053" alt="Dual action" width="280"><br><sub>Dual action</sub></td>
    <td align="center" valign="middle"><img src="https://github.com/user-attachments/assets/381631ad-4fa5-4c8a-910c-835f5591f778" alt="Left-aligned" width="280"><br><sub>Left-aligned</sub></td>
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
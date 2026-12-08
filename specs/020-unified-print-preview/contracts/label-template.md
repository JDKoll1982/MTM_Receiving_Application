# Contract: label template

The shape every label layout implements, so the preview, the direct-print path and the regression pack all read one thing (FR-020, FR-023, FR-074).

## Shape

Each label is a static template class under `Module_LabelPrinting/Labels/<Name>/`, following the shape `Label_ReceivingTemplate` already has:

```csharp
public static class Label_ReceivingMiniTemplate
{
    public const string LabelKey = "…";
    public const string LabelName = "…";
    public static Model_LabelLayout Create(Model_ReceivingLabelContent tag);
    public static Model_LabelPage Page { get; }
}
```

Drawing is millimetre-exact through `Helper_LabelPageRenderer`, which stays the single renderer. No template draws its own page setup, picks its own paper, or applies a printer setting: paper, tray, orientation and copies come from the print setup, and the printable area comes from the printer.

## Rules a template must hold to

- **Geometry is data, not a guess.** Every offset, height and font size is a named constant in millimetres, as `Label_ReceivingTemplate` already does. A revision changes them together and bumps `TemplateRevision` in `LabelCatalog`.
- **The receiving tag is the reference.** `Label_ReceivingTemplate` is not edited for this feature. Its geometry, lot-marking position, blue created-by line, scrap line, part-type caption, and barcode content and symbol are the six named attributes the printed tag is checked against (FR-021, SC-003).
- **One layout, one print.** The preview and the printer both call the same `Create` and the same renderer, so a template cannot produce a preview page and a different printed page (FR-078).
- **No LABELVIEW.** A label with a native template never launches LABELVIEW; a label without one offers the fallback by name through the print control, and the catalogue says which state it is in (FR-023, FR-077).
- **One page per tag, in the order supplied.** Copies multiply the pages; they never reorder them (FR-025, FR-024).

## What each template ships with

- A fixed sample payload, prefixed `TEST-`, held with the template's tests.
- A fixture asserting page size, orientation, element bounds and the encoded barcode value.
- A reference rendering, compared pixel for pixel, produced from the renderer before the layout is changed.
- A physical acceptance line for each printer, driver and media combination: correct tray, no clipped edges, readable text, a scannable barcode, the right copy count, cut lines where they exist (FR-075).

A template is `IsNativeReady` only when the first three exist; its LABELVIEW fallback is retired only when the fourth is recorded and the owner signs off (FR-077, SC-018).

## The five new layouts

Authored from the decoded definitions under `docs/labelview/`, in this order: receiving mini label, master label, dunnage and mini dunnage together, then the Volvo label. The Volvo label uses a different data source, so its data mapping is verified on its own before its layout is compared.

## What the tests code against

`MethodName_ShouldResult_WhenCondition` over the sample payload: page dimensions in millimetres, orientation, each element's bounds, the encoded barcode string, and equality with the stored reference rendering. The renderer's printable-area fit is covered directly, because that is where a clipping regression hides.

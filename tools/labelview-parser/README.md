# labelview-parser

Reads a TEKLYNX LABELVIEW 2022 `.lbl` file and emits a renderer-neutral JSON description of the
label: size, printer, data sources, variables, the data-entry form, and every graphical object with
its exact box.

The MTM application currently shells out to LABELVIEW to print. This tool is the first step toward
generating those labels itself: it extracts what the label actually contains, so a native renderer
can be written against a document instead of against LABELVIEW.

How the decoded files were turned into C# templates, what that process gets wrong, and the checklist
it should be run with are in
[`docs/labelview/Label-Reverse-Engineering-Process.md`](../../docs/labelview/Label-Reverse-Engineering-Process.md).
Read it before rebuilding a label: a red rectangle in a `.variant-*.png` is this parser marking the
controls a scenario touches, not part of the label.

## Run

```powershell
# decode every label into docs/labelview/decryption_notes/<LabelName>/
dotnet run --project tools/labelview-parser -- "docs/labelview/label_files" --validate

# print the JSON for one label to the console
dotnet run --project tools/labelview-parser -- "docs/labelview/label_files/4x6_Landscape/Expo - Mini RECV Label - App ver. 1.0.lbl" --print

# regression checks over the six committed labels
dotnet run --project tools/labelview-parser -- --self-test
```

By default every label gets its own folder under `docs/labelview/decryption_notes/<LabelName>`
holding three files:

| File | Contents |
| --- | --- |
| `<LabelName>.json` | The full machine-readable document. |
| `<LabelName>.md` | Human-readable decryption notes: streams, size, printer, data sources, variables, form, object table, validation, preview. |
| `<LabelName>.preview.png` | The label's embedded preview exactly as LABELVIEW renders it, with no parser markup. |
| `<LabelName>.controls.png` | The same preview with every parsed control frame outlined, one colour per kind. |
| `<LabelName>.variants.md` | The print scenarios the label can produce, with a render of each. |

| Option | Effect |
| --- | --- |
| `--out <dir>` | Write flat `.json` files into `<dir>` instead of per-label notes folders. |
| `--notes-root <dir>` | Change the decryption-notes root (default `docs/labelview/decryption_notes`). |
| `--print` | Print the JSON to stdout instead of writing files. |
| `--preview` | With `--out`, also write a `.preview.png`. |
| `--validate` | Check every box against the label bounds and the preview's ink, and record the result in the JSON and the notes. |
| `--compact` | Minified JSON. |
| `--self-test` | Assert known values for the six committed labels. |

Exit codes: `0` success, `1` usage error, `2` a label failed to parse or a validation error was
raised.

## What is inside a `.lbl`
A `.lbl` is an OLE2 compound file (the `D0 CF 11 E0` signature). The reader uses no third-party
package; `Cfb/CompoundFile.cs` implements the parts of the container format that are needed.

| Stream | Contents |
| --- | --- |
| `Format` | Label size, closing the stream as two 32-bit values in **hundredths of a millimetre**. `15240 x 10160` = 6 x 4 inches, `27940 x 21590` = 11 x 8.5 inches. |
| `Printer` | Target printer name, driver and address. |
| `Contents`, `Database` | ODBC DSN and the `SELECT` the label runs. |
| `Form` | XML holding the data-entry dialog; `XAMLMarkup` contains the WPF controls with `VariableName`. |
| `Variables` | Variable records: name, formula name, and the sample values used at design time. |
| `Objects` | One `CDocObjectProperty` record per graphical object. |
| `SummaryInformation` | A rendered thumbnail of the finished label, as a metafile blit of a DIB. |

Strings are `FF FE FF`, a length (one byte, or two bytes when the first byte is `FE`/`FF`), then
UTF-16 code units. Object records are introduced by `FF FF 01 00`, a 16-bit length, and an ASCII
class name.

### Object geometry

Inside a `CDocObjectProperty` record, properties are `01 80`, a 32-bit index, a 32-bit identifier,
then a payload. The geometry lives in five indexed properties, each carrying a 32-bit value at
payload offset 14:

| Index | Meaning |
| --- | --- |
| `0x05` | Rotation in tenths of a degree (900 = 90 degrees). |
| `0x0A` | Alignment. `value % 3` is horizontal: 0 left, 1 centre, 2 right. A value of 3 or more also vertically centres the text. |
| `0x0D` | Box width along the object's own axis. |
| `0x0E` | Box height across that axis. |
| `0x0F` | Anchor X, interpreted through the alignment: left edge, centre, or right edge. |
| `0x10` | Anchor Y: top edge, or the centre line when vertically centred. |

For 90 and 270 degree objects the width runs along the rotated axis, so the on-page box is
`(x, y - width)` to `(x + height, y)` for 90 degrees.

Records also contain a three-point rectangle (`anchor, corner, opposite corner`) which is attached
as `corners` when it agrees with the computed box. It carries the rotation basis explicitly and is
useful as a cross-check.

### Variables and formulas

The `Variables` stream is a run of records. Two markers identify them, independent of the layout
LABELVIEW chooses:

| Marker | Meaning |
| --- | --- |
| a name followed by `<id> 01 00 <size>` | a variable field (`po_number`, `vendor_name`, …) |
| a name followed by `64 00 00 00 00 00 FF FF` | a formula instance (`POFiller`, `PONumber`, …) |

Each formula stores three design-time sample values. The expression itself carries no owner id, so it
is matched to the formula whose sample it can actually produce:

| Signal | Weight | Why |
| --- | --- | --- |
| a shared numeric suffix with a variable it reads | 10 | `udc_string_1` reads `udc_name_1` and `udc_value_1` |
| a literal at the start of the sample | 8 | LABELVIEW captions are prefixes (`"PO Number: " & …`) |
| a literal found inside the sample | its length | `" Specifications"` proves `SpecHeaderFormula` |
| a value of a variable it reads, found in the sample | longest value | the sample is one rendering of the expression |
| a literal inside the formula name | 15 | `"This MUST be transfered…"` ← `RCK25Formula` |
| a variable it reads normalised to the formula name | 20 | `{part_id}` ← `PartID` |

The two name-based signals only apply to formulas with **no** samples: once a formula has samples the
values outrank a name coincidence (`PONumber` reads `po_number`, but it is not the owner of a
value-only expression).

Two rules stop a long expression from being claimed by a formula it cannot produce:

- a formula whose samples all share a caption prefix (`PO Number: `) only accepts an expression whose
  own literals start with that prefix, or end the expression and finish the prefix
  (`{part_type} & " ID"` for the sample `Coil ID`);
- an expression is never assigned to a formula it reads through `{…}`, because a formula cannot feed
  itself.

Assignment is greedy by score, so an expression that matched any formula is never re-pointed at a
neighbouring one. Only expressions that matched nothing fall back to the nearest unassigned formula
in the same record, which is what LABELVIEW's own declaration order implies.

Expressions use LABELVIEW's formula language:

- `{name}` reads a variable,
- `"text" & {name}` concatenates,
- `if(condition, then, else)`, `find(text, search, 1)`, `search(...)`, `value(...)`, `or(...)`,
  `Ceil(...)` are the functions seen in these labels.

This matters because the sample `Content` of an object is the value LABELVIEW last rendered, which
can include text the formula added. In the 11 x 8.5 dunnage label the `po_number` variable holds
`Customer Supplied`, while `POFiller` turns it into `PO-Customer Supplied` and `PONumber` renders
`PO Number: PO-Customer Supplied`:

```text
POFiller  = if(find({po_number} , "Return", 1) , {po_number} , if(find({po_number} , "PO-", 1) , {po_number} , "PO-" & {po_number} ) )
PONumber  = "PO Number: " & {POFiller}
```

`objects[].formulaExpression` and `objects[].inputSamples` expose exactly that distinction, and the
notes list every formula with its expression and references. Coverage after the scoring rules above:
Volvo 6/6, Mini RECV 12/12, Receiving 1.1 24/32, Receiving Master 10/15, Dunnage 22/43, Mini Dunnage
19/41. The remaining formulas either declare no expression at all (`udc_name_*` are constants) or
share a name with a sibling whose samples are identical (`VendorName` / `VendorNameFormula`).

## Output shape

```jsonc
{
  "source": "…\\Expo - Mini RECV Label - App ver. 1.0.lbl",
  "labelViewVersion": "LABELVIEW 2022 - Pro",
  "size": { "unit": "0.01 mm", "width": 15240, "height": 10160, "widthInches": 6, "heightInches": 4 },
  "printer": { "name": "\\\\mtmanu-dc01\\Zebra 07 GK420d", "driver": "Zebra  ZP 450-200 dpi" },
  "dataSources": [ { "name": "Receiving Application", "connectionString": "Type=ODBC;DSN=…", "query": "SELECT …" } ],
  "variables": [ { "name": "po_number", "formula": "POFiller", "samples": ["073284"] } ],
  "form": { "title": "Form", "fields": [ { "variable": "quantity", "label": "Quantity: ", "tabIndex": 1 } ] },
  "objects": [
    {
      "name": "QuantityText",
      "kind": "text",
      "content": "Quantity: 1250",
      "variable": "QuantityFormula",
      "rotationDegrees": 0,
      "horizontalAlignment": "left",
      "verticallyCentered": false,
      "box": { "left": 310, "top": 3764, "right": 14930, "bottom": 4625, "width": 14620, "height": 861 },
      "corners": { "left": 310, "top": 3764, "right": 14930, "bottom": 4625 }
    }
  ]
}
```

`kind` is `text`, `image`, `line` or `barcode`. `content` is the sample the designer last previewed;
`variable` is the binding the label will resolve at print time.

## Mock previews

Each label folder also gets one render per print scenario, plus `<LabelName>.variants.md` describing
them, and `<LabelName>.controls.png`: every parsed control frame outlined with one colour per type
(text blue, bar code green, image orange, line purple) with a legend, so the decoded object list can
be checked against the artwork. The controls map is a separate file — `<LabelName>.preview.png` stays
exactly as LABELVIEW rendered it. A re-run deletes everything the previous run wrote for that label
before writing again, so a removed variant never lingers.

The base layer of every render is the label's own embedded preview: it is the only place the real
font face, logos, rules and object frames exist, because LABELVIEW keeps the typeface in a shared
`CsFont` prototype and the per-object style in a nested record this parser does not decode yet. Only
the data-bearing text is erased and redrawn, so a variant shows the true layout carrying different
values.

Placement is reproduced from the design, not guessed from the stored alignment: the design's own ink
box decides where the text sits. Ink centred in the frame stays centred, ink flush to one edge is
anchored to that edge, so a rebuilt value grows from the same side the designer's text did. When a
control resolves to no text its design ink is left alone — erasing a caption the parser could not
read looks worse than keeping the sample.

Two selection rules keep alternate layouts from overprinting each other:

- a `Narrow…` control only steps aside when its wide counterpart actually prints, because on some
  labels the wide box is the empty alternate and the narrow one carries the value;
- controls whose frames overlap are treated as alternates and only the one that resolves to text
  prints; the rest are listed under **Suppressed objects** in the notes.

Mock values come from the label first, then from a name table (`part_id`, `po_number`, `vendor_name`,
…). A name nothing can be inferred for stays empty rather than printing placeholder noise. The
default scenario picks the branch values that fill the controls the designer actually inked, and
leaves quiet the controls the design does not show, so the default render looks like the artwork —
`Wide-QuantityLabel` needs `RequiresLotMark = "1"` to print its caption, while the value beside it
prints on the other branch.

Bar codes keep their design-time graphic; the symbology is not decoded, so an invented one would look
more authoritative than it is.

## Fonts, colour and insets

- The typeface is decoded from the file: the shared `CsFont` prototype carries it (`fontFamily`).
- Cap height, colour, bold and underline are **measured from the label's embedded preview**
  (`Render/FontProbe.cs`) instead of decoded, because LABELVIEW stores the per-object style in a
  nested record this parser does not read. They appear per object as `textColor`, `bold`,
  `underlined` and `capHeightPixels`.
- Cap height is measured to the row most letters stand on, so a descender (`Empty`, `Type`) does not
  make the text render too large.
- Bold is the median stroke thickness against the cap height, measured on the dark core of the ink so
  antialiasing does not make small regular text look bold. Underline and page rules are separated from
  glyphs by their shape: a line is one long unbroken run below the middle of the text with a gap above
  it, while a row of glyphs shows several short runs.
- `rotationDegrees` is decoded from the object's property block and the mock render honours 90°/270°.
- `measuredInset` is the design-time gap between each object's frame and its own text, in
  millimetres. It is measured, not decoded: the declared padding/margins live in that same nested
  record.
- LABELVIEW's **Fit to frame** shrinks text that would overflow. The renderer treats the design size as
  the ceiling and shrinks only as far as the space the anchor leaves — a right-aligned value that
  grows leftwards is limited by the frame's left edge, not by the frame's full width.

## Validation

`--validate` does two independent checks:

- the box must sit inside the label, otherwise it is reported as a warning (LABELVIEW keeps
  off-page objects). Two of the committed labels contain legacy objects from the full-size layout on
  a 6 x 4 page: Mini Dunnage still carries the 11 x 8.5 "Not Inventoried" texts at y 15037, and the
  11 x 8.5 Dunnage rules overrun its own width by 61 units. Both are the label's own content, not a
  decode error — the Mini labels print on 6 x 4 in landscape and the rest on 11 x 8.5 in landscape,
  which `--self-test` pins per family;
- for text and barcode objects with sample content, the embedded preview must contain ink inside
  the predicted box. A miss is an `error`, because that means the geometry decode is wrong. The
  check retries on a light threshold so the faded "MASTER LABEL" watermark is not reported.

`--self-test` pins the decode for the 6 x 4 receiving label (size, 15 objects, 7 form fields,
`QuantityText` at `310,3764,14930,4625`, the 90 degree `QFCode` at `14577,282,15014,2256`, the logo
path, the separator line), confirms all six labels parse with a decoded preview, pins the formula
attribution cases (`RCK25Formula`, the PO caption/filler split, `SpecHeaderFormula`, `PartID`) so a
scoring change cannot silently re-point them, and pins the render rules that are easy to regress: a
caption that spells a variable name keeps its own text, the receiving caption carries its flag
expression and prints in the default render, and the Volvo company header survives even though the
parser cannot read its text. 84 assertions.

## Known limits

- The per-object style lives in a nested record that is not decoded yet. Cap height, colour, bold and
  underline are measured from the embedded preview instead.
- **Italic is not detected.** The preview is too small to separate a slanted stem from the shape of
  the letters, so text that LABELVIEW prints in italic comes out upright (`Location: …` and
  `Label Created By: …` on the 11 x 8.5 receiving label). The JSON reports `italic` as `false` rather
  than guessing.
- The object `kind` for barcodes is inferred from the object name; bar symbology and check-digit
  settings are not decoded.
- `Variables` is reconstructed from `01 80` record boundaries plus name/sample shape, not from a
  documented schema.

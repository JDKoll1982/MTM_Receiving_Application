<!--
[DOC-META-START]
- File Name: Label-Reverse-Engineering-Process.md
- Description: Review of the process used to reverse-engineer the LABELVIEW labels into native C# templates, plus the re-derivation of the 6 x 4 mini receiving label under the corrected process.
- Last Updated: 2026-12-11
- Quick TOC:
  - Line 20: ## The process as built
  - Line 34: ## What the process gets right
  - Line 44: ## Where it failed, with evidence
  - Line 66: ## The process, corrected
  - Line 78: ## The mini receiving label, re-derived
  - Line 96: ## Open items for the owner
- Critical Notes: A red rectangle in a `.variant-*.png` is the parser marking which controls a scenario touches, not label artwork.
[DOC-META-END]
-->

# Label Reverse-Engineering Process

Last Updated: 2026-12-11

The application prints six LABELVIEW labels from C# templates. This document reviews how each label was
turned from a `.lbl` file into a template, where that process produced the wrong answer, and what the
process looks like after the corrections found on 2026-12-11. It closes with the mini receiving label,
re-derived from its own file under the corrected process.

## The process as built

1. Decode the file. `tools/labelview-parser` reads the OLE2 `.lbl`: the page size (`Format`), the target
   printer, the ODBC query, the data-entry form, the variable and formula records, and one
   `CDocObjectProperty` record per graphical object with its exact box in hundredths of a millimetre,
   its rotation and its alignment.
2. Produce evidence per label, under `docs/labelview/decryption_notes/<LabelName>/`:
   - `<LabelName>.json` and `.md`: the control table, the formulas with their expressions, the form,
     and the validation result;
   - `.preview.png`: the label's embedded LABELVIEW render, untouched;
   - `.controls.png`: the same preview with every decoded frame outlined, one colour per kind;
   - `.variants.md` and one render per branch the expressions test for.
3. Rebuild a template: one C# class per label, each control as a `Model_LabelElement` on the decoded
   frame in millimetres, each expression re-expressed as a method, cap heights and colours measured from
   the preview at a fixed pixel scale.
4. Verify: unit tests pin frames, colours, underlines and literals; `--validate` checks every box
   against the page and the preview's ink; `--self-test` pins the decode itself (84 assertions over the
   six committed labels); a few labels compare a rendered band's ink profile against a crop of the
   designer's own preview.

## What the process gets right

- **The file states the geometry.** Frames, rotation and alignment come from the label, not from an
  eyeballed screenshot, so a rebuilt control lands where the design put it even when the decoded
  rendering looked odd.
- **The preview is preserved as evidence.** Per-object style lives in a nested record the parser does
  not decode, so cap height, colour, weight and underline are measured from LABELVIEW's own render and
  the notes say so.
- **Branches are enumerated, not guessed.** Every `{variable} = "literal"` and `find({variable}, …)` in
  the expressions becomes a variant with its own render, which is how `RCK25`, `Old` package types and
  `Customer Supplied` orders were found.
- **Validation is independent of the rebuilt code.** Ink-inside-the-box is a check the C# template
  cannot satisfy by agreeing with itself.
- **Declared differences are written down.** Where the file cannot be reproduced (the vendor field, the
  italic face, the bar symbology), the note names the gap instead of inventing an answer.

## Where it failed, with evidence

1. **An undecoded binding was answered by assumption instead of by the preview.** The mini label's
   `Text9` has no variable and no formula, and its rebuild would not compile without a value, so it was
   bound to the part type. The label's own preview prints `GENFOAM3` — a part number — in that band.
   The 6 x 4 tag carries no bar code, so it was printing with no part identifier at all.
2. **A parser annotation was mistaken for the label's artwork.** The RCK25 variant render shows a red
   rectangle around the warning, and the template cites it as "the label's own rendering". It is
   `LabelRenderer.MarkParticipatingControls`, which draws `220,20,20` boxes to show which controls the
   scenario touches; `PrintVariants` and the README describe it. The embedded preview never shows it,
   because it is not part of the label.
3. **A rule was read from the sample instead of the expression.** The mini label's PO caption was
   rebuilt as "contains `PO-`", while the design tests `value({po_number}) = 0`. On a non-numeric order
   such as `Customer Supplied` the two disagree, and the rebuild invented a prefix the design never
   printed.
4. **A difference recorded as impossible was in fact implementable.** The 11 x 8.5 receiving label's
   `WeldCheck` was documented as "a share this application does not have" and left printing the logo,
   so a welded coil's tag said nothing about welding. The graphic was one file on that share; the list
   was already in MySQL. The same gap is still open on the mini receiving tag, whose file defines no
   weld control at all.
5. **Validation was recorded as not run.** The mini label's notes said "Not run" from the day they were
   written. Run on 2026-12-11 the same decode reports 15 objects, 0 errors, 0 warnings, which means the
   geometry was right all along and nobody had checked.
6. **A stale remark outlived the code.** The mini template said the renderer cannot rotate text, while
   `Model_LabelElement.RotationDegrees` and the render both support it and the revision stamp was
   already passing 90 degrees. A future editor reading the remark would have removed working code.

## The process, corrected

1. **Decode with `--validate` and never record "Not run".** A decode that has not been checked against
   the preview is a draft.
2. **Read the preview as evidence.** When a control has no decoded binding, the preview's ink is the
   primary evidence for what the band prints. Say what it shows in the template, next to the control.
3. **Separate label artwork from parser annotation.** Only `.preview.png` and `.controls.png` show the
   design. A red rectangle in `.variant-*.png` marks the controls a scenario touches.
4. **Re-derive rules from the expression, not the sample.** Every `if`, `find` and `value` branch
   becomes a branch in the template and a test with the value that separates it.
5. **Re-run the process when the file changes.** Design-time samples move even when the geometry does
   not, so decode again and diff the notes before trusting an old one.
6. **Check "fit to frame" controls with the same string.** A control whose string is longer than the
   designer's shrinks, so an ink-profile comparison against a crop must render the same value the crop
   shows.
7. **Record each difference with its evidence and an owner sign-off item.** Never let a difference
   contradict a neighbouring label without saying so.

## The mini receiving label, re-derived

Decoded from `docs/labelview/label_files/4x6_Landscape/Expo - Mini RECV Label - App ver. 1.0.lbl` on
2026-12-11: 6 x 4 inches, 15 objects, 7 form fields, validation clean.

| Control | Design | Evidence | Template |
| --- | --- | --- | --- |
| `Text9` | 6.405, 2.815, 133.35 x 31.75 mm, centred, black, 63 px cap, fit to frame | Binding not decoded; the preview prints `GENFOAM3`, a part number | Prints `PartId` |
| `QuantityText` | `if({RCK25Formula} = "", if({unit_of_measure} = "LBS", "Weight: " & {quantity}, "Quantity: " & {quantity}), "")` | Formula decoded | `Weight:` in LBS, else `Quantity:`, empty for RCK25 |
| `POText` | `if(value({po_number}) = 0, "PO Number: " & {po_number}, "PO Number: " & {POFiller})` | Formula decoded | Numeric and non-zero takes `PO-`; anything else prints as stored |
| `HeatText` | `if({RCK25Formula} = "", "Lot / Heat : " & {heat}, "")` | Formula decoded | Same, empty for RCK25 |
| `RCKFormula` | `if({part_id} = "RCK25", "This MUST be transfered to WC in Visual", "")`, box over the three rows, 106 px cap | Formula decoded; red border is parser annotation | Warning text; border kept as an owner item |
| `DescriptionText` | `"Description: " & {part_description}` | Decoded | Same |
| `Text12`, `Text14`, `Text13`, `Text11`, `Text20`, `Text16` | Location, vendor, package, employee, label number, date, in `#55A5EB` | Decoded, colour measured | Same, in the caption blue |
| `LowLine` | 0, 82.55 to 152.4 | Decoded | Same |
| `QFCode - DONT DELETE` | `QF840-3-2 Rev. A.`, 90 degrees, underlined, `#55A5EB` | Decoded | Same, rotation honoured |
| `Image1` | 120.47, 84.1, 29.72 x 16.21 mm | Decoded | Company logo |

## Open items for the owner

- **The RCK25 red box.** No decoded border and no preview showing one; the only sample is the parser's
  annotation. It is kept because the application already prints it. Keep or drop it?
- **A weld notice on the mini receiving tag.** The 11 x 8.5 receiving tag and the master tag now print
  the welder and **Requires Welding** for a part on the welded-coil list. The mini tag's file defines no weld
  control, so a welded coil's miniature prints nothing about welding. Adding one is a design change.
- **The dunnage tag.** Its file defines no weld control either; the control named `WeldImage` is the
  logo. Left as designed.

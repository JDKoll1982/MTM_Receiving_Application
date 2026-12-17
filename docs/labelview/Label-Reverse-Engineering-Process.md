<!--
[DOC-META-START]
- File Name: Label-Reverse-Engineering-Process.md
- Description: Current process for structurally parsing LABELVIEW .lbl files, validating the evidence, and rebuilding the labels as native C# templates. Clarifies the distinction between parsing, runtime LABELVIEW fallback, and sensitive-settings encryption.
- Last Updated: 2026-12-17
- Critical Notes: `decryption_notes` is a legacy directory name. The current parser does not decrypt password-protected LABELVIEW files or bypass LABELVIEW protection.
[DOC-META-END]
-->

# Label Reverse-Engineering Process

Last Updated: 2026-12-17

This document describes how the MTM Receiving Application repository currently inspects LABELVIEW
2022 `.lbl` files, what evidence the parser produces, and how that evidence is used to maintain native
C# label templates.

**Terminology:** the existing output path `docs/labelview/decryption_notes` is retained because tools,
tests, and links already depend on it. The name is historical. The current process is a **structural
parse/decode of supported OLE2 and TEKLYNX records**. It is not password decryption, password recovery,
cryptographic decryption, or a protection bypass. Use *parse*, *decode*, and *parser notes* when
explaining what the tool does.

## Current behavior: three separate paths

### 1. Developer-time `.lbl` parsing

`tools/labelview-parser` is a standalone .NET 10 console tool. It reads the six committed source files
under `docs/labelview/label_files` and extracts the structures that the current reader understands.
It uses the repository's own Compound File Binary (OLE2/CFB) reader and TEKLYNX serialization readers.
It does not automate LABELVIEW, execute a label's ODBC query, connect to the databases named in the
file, or modify the source `.lbl`.

The parser is a **developer-time reverse-engineering tool**, not part of the application's runtime
printing path. Its output is evidence for the native template implementation and its tests.

### 2. Runtime native printing

Supported labels print through native C# templates under `Module_LabelPrinting/Labels`. The printing
service creates `Model_LabelLayout` pages from application data and sends them through the shared
print-preview and print services. The parser is not called when an operator prints a native label.

At the time of this review, `Module_Shared/Settings/LabelCatalog.cs` marks all six decoded label
families as native-ready. Its per-label LABELVIEW fallback flags are:

| Label family | Native template ready | LABELVIEW fallback offered |
| --- | --- | --- |
| Receiving | Yes | No |
| Mini Receiving | Yes | Yes |
| Receiving Master | Yes | Yes |
| Dunnage | Yes | Yes |
| Mini Dunnage | Yes | Yes |
| Volvo | Yes | Yes |

Mini Part Labels and Lot Code Cards are additional native layouts created by the application. They
were not reverse-engineered from a `.lbl` file and have no LABELVIEW fallback in the current catalogue.

### 3. Opening an original LABELVIEW file

When a LABELVIEW fallback or label-file action is used, the application resolves the label path from
the configured footer button first, then the user-scoped setting, then the system-scoped setting. It
validates that the target exists and has a `.lbl` extension. `Service_LabelViewLauncher` resolves a
valid saved or default `LV.exe` path and opens the `.lbl` through the Windows shell. It does not call
`tools/labelview-parser` and does not decrypt the file.

### Settings encryption is a separate feature

`Service_SettingsEncryptionService` protects **sensitive application settings**, not LABELVIEW files.
It uses AES-256 for setting values and protects the key files with Windows DPAPI in the current
Windows-user scope. The settings key ring supports archived key versions so values encrypted before a
rotation can remain readable.

The LABELVIEW executable-path and label-file-path entries in
`Module_Settings.Core/Defaults/settings.manifest.json` are marked `isSensitive: false`; those values
are not passed through the settings decryption service. Do not describe the AES/DPAPI settings
mechanism as a `.lbl` decryption capability.

## What the parser actually does

1. **Reads the file as an OLE2 compound document.** `CompoundFile` checks the eight-byte CFB
   signature (`D0 CF 11 E0 A1 B1 1A E1`), reads the sector and mini-sector sizes, allocation tables,
   directory entries, and reconstructs regular-sector or mini-sector stream chains.
2. **Decodes TEKLYNX serialization primitives.** `TeklynxArchive` reads supported `FF FE FF`
   length-prefixed UTF-16LE strings, `FF FF 01 00` class tags, and `01 80` property entries.
3. **Builds a label model from named streams.** `LabelViewReader` reads the page dimensions from
   `Format`; printer strings from `Printer`; query and connection text from `Contents` and `Database`;
   variable and formula records from `Variables`; XML and nested XAML form fields from `Form`; and
   graphical controls from `Objects`.
4. **Reconstructs variable/formula ownership.** Formula expressions do not carry a direct owner id
   that this parser can use. The reader uses evidence such as expression literals, referenced
   variable samples, common caption prefixes, matching numeric suffixes, and record distance to pair
   expressions with formula records. Only expressions with no evidence-backed candidate use the
   positional fallback. Treat uncertain pairings as assumptions, not facts.
5. **Reconstructs object geometry.** Supported properties provide rotation, alignment, width, height,
   and anchor coordinates. The parser calculates a page rectangle, including the rotated 90/270-degree
   cases, and cross-checks it against rectangle-corner data when that data agrees.
6. **Extracts the embedded preview.** `SummaryInformation` may contain the rendered label thumbnail.
   The `.preview.png` is source evidence and remains unannotated.
7. **Produces control maps and mock variants.** The controls map overlays decoded frames on the preview.
   Variant renders use mock data to exercise selected branches found in expressions. Red outlines in a
   `.variant-*.png` identify controls participating in that test scenario; they are parser annotations,
   not label artwork.
8. **Validates and regression-tests separately.** `--validate` compares frames with label bounds and
   sampled text/barcode content with preview ink. `--self-test` pins known facts about the committed
   files and render behavior. One does not replace the other.

## Run the current parser

Run from the repository root:

```powershell
# Decode all committed labels, validate frames/preview ink, and regenerate the dossiers
 dotnet run --project tools/labelview-parser -- "docs/labelview/label_files" --validate

# Print the structured JSON for one file
 dotnet run --project tools/labelview-parser -- "docs/labelview/label_files/4x6_Landscape/Expo - Mini RECV Label - App ver. 1.0.lbl" --print

# Run the parser regression suite over the six committed source files
 dotnet run --project tools/labelview-parser -- --self-test
```

The tool targets .NET 10 and has no third-party package reference. It accepts a file or directory and
supports `--out`, `--notes-root`, `--no-variants`, `--print`, `--preview`, `--validate`, `--compact`,
and `--self-test`; see `tools/labelview-parser/README.md` for the full option list.

## Evidence produced per label

The default run writes one folder under `docs/labelview/decryption_notes/<LabelName>/`:

| Output | Meaning |
| --- | --- |
| `<LabelName>.json` | Complete machine-readable model, with optional validation/style metadata. |
| `<LabelName>.md` | Human-readable inventory of streams, data sources, variables, formulas, form fields, objects, and validation. |
| `<LabelName>.preview.png` | Embedded LABELVIEW preview, unmodified by parser annotations. |
| `<LabelName>.controls.png` | Preview with decoded control frames outlined by kind. |
| `<LabelName>.variants.md` | Branch scenarios and resolved text values for the mock renders. |
| `<LabelName>.variant-*.png` | One mock-data rendering per discovered scenario (up to the renderer's configured limit). |

These are generated files. Re-run the parser to refresh them; do not hand-edit generated values that a
future parser run will overwrite.

## Validation status in the committed dossiers

Snapshot of the six per-label Markdown reports inspected on 2026-12-17:

| Label | Objects checked | Errors | Warnings | Status |
| --- | ---: | ---: | ---: | --- |
| Expo - Dunnage Label App ver 1.0 | 21 | 0 | 2 | Validated; two page-edge line warnings. |
| Expo - Mini Dunnage Label App ver 1.0 | 23 | 0 | 5 | Validated; includes legacy full-size objects outside the 6 x 4 sheet and one clipped object. |
| Expo - Mini RECV Label - App ver. 1.0 | 15 | 0 | 0 | Validated. |
| Expo - Receiving Label App ver 1.1 | — | — | — | **Not run; pending.** |
| Expo - Receiving Master Label App ver 1.0 | — | — | — | **Not run; pending.** |
| Expo - Volvo Label App ver 1.1 | 16 | 0 | 0 | Validated. |

The two pending dossiers must be regenerated with `--validate` before their geometry is described as
independently checked. Warning counts are not automatically parser failures: inspect the warning,
source preview, and intended print behavior to decide whether an off-page or clipped object is
intentional legacy artwork or a template defect. The self-test passing does not change a dossier's
`Not run` status.

## Rebuilding a native template: corrected workflow

1. **Parse and validate the source.** Run the parser with `--validate`. Keep the source `.lbl` read-only.
   If the file cannot be structurally decoded, record the exact failure and obtain an authorized,
   readable source/export from the label owner. Do not attempt to bypass a password or infer scrambled
   values.
2. **Read the original preview first.** A sample `Content` value is the last design-time preview value,
   not guaranteed live print data. If a binding is missing or ambiguous, the embedded preview is
   evidence for what the control visibly contains.
3. **Separate source art from parser annotations.** `.preview.png` is the untouched embedded preview;
   `.controls.png` and the red frames in `.variant-*.png` are parser-generated overlays.
4. **Implement formula branches from expressions.** Reproduce each meaningful `if`, `find`, `search`,
   `value`, and other supported expression branch in the C# template, with tests for boundary values.
   Do not infer a rule from one sample if the expression says something different.
5. **Reconstruct geometry from decoded frames.** Use the exact box, anchor, alignment, and rotation data
   in millimetres. Do not position controls by eyeballing the screenshot alone.
6. **Measure only what the file does not expose.** Current parser output measures cap height, colour,
   bold and underline from the preview because per-object style data is in a nested record the parser
   does not decode. Italic is not reliably detected. Barcode kind is inferred partly from object naming;
   symbology and check-digit parameters are not decoded.
7. **Render and compare.** Use the native renderer's preview and the same label data used by the test.
   Compare text, frame edges, line positions, colour, and barcode placement against the embedded
   LABELVIEW preview.
8. **Record every assumption.** Add unresolved bindings, inferred barcode details, intentional geometry
   differences, and owner sign-off items to the label's catalogue entry and tests.
9. **Re-run validation after source changes.** A changed `.lbl` invalidates old evidence. Re-run parser,
   inspect generated diffs, run self-test, and update the dossier.

## Lessons from the previous reverse-engineering pass

The 2026-12-11 correction identified several ways a plausible template can still be wrong:

- An undecoded mini-label binding was assigned by assumption even though the embedded preview showed a
  part number. The preview was the correct evidence for the printed content.
- Red rectangles in variant renders were mistaken for source label art. They are added by
  `LabelRenderer.MarkParticipatingControls` to show which controls a scenario touches.
- A PO caption rule was inferred from a sample instead of the formula. The mini receiving formula uses
  `value({po_number}) = 0`, which differs from a simple `PO-` substring test for values such as
  `Customer Supplied`.
- A welded-coil warning was treated as impossible despite a shared image and existing list data. The
  Receiving and Master templates now have explicit handling; the mini receiving `.lbl` itself defines
  no weld control, so adding one there remains a design change.
- Validation had been left at `Not run` even though it could be executed. A dossier without validation
  must remain visibly pending.
- A stale note claimed rotated text was unsupported even though `Model_LabelElement.RotationDegrees`
  and the renderer support it. Always check the current implementation before preserving old remarks.

## Mini receiving label: re-derived facts

Decoded from `docs/labelview/label_files/4x6_Landscape/Expo - Mini RECV Label - App ver. 1.0.lbl`:
6 x 4 inches, 15 objects, 7 form fields. The current committed dossier reports 15 objects checked,
0 errors, and 0 warnings.

| Control | Design / expression | Evidence and native-template treatment |
| --- | --- | --- |
| `Text9` | 6.405, 2.815, 133.35 x 31.75 mm, centered, black, 63 px cap, fit to frame | No binding decoded; original preview prints `GENFOAM3` in this band. Native template prints the part id. |
| `QuantityText` | `if({RCK25Formula} = "", if({unit_of_measure} = "LBS", "Weight: " & {quantity}, "Quantity: " & {quantity}), "")` | LBS prints Weight; other units print Quantity; RCK25 hides this line. |
| `POText` | `if(value({po_number}) = 0, "PO Number: " & {po_number}, "PO Number: " & {POFiller})` | Rule is numeric/non-zero, not simply whether the text contains `PO-`. |
| `HeatText` | `if({RCK25Formula} = "", "Lot / Heat : " & {heat}, "")` | Hidden for RCK25. |
| `RCKFormula` | `if({part_id} = "RCK25", "This MUST be transfered to WC in Visual", "")` | Warning expression decoded; the red border seen in variant art is parser annotation, not established source border artwork. |
| `DescriptionText` | `"Description: " & {part_description}` | Expression decoded. |
| `Text12`, `Text14`, `Text13`, `Text11`, `Text20`, `Text16` | Location, vendor, package, employee, label number, date | Decoded; caption blue measured from preview. |
| `LowLine` | Horizontal line at y = 82.55 mm | Geometry decoded. |
| `QFCode - DONT DELETE` | `QF840-3-2 Rev. A.`, rotated 90 degrees, underlined | Geometry and rotation decoded; underline measured from preview. |
| `Image1` | 120.47, 84.1, 29.72 x 16.21 mm | Company logo image path decoded. |

## Security and known limitations

- Some `.lbl` files may contain internal ODBC connection strings, SQL text, paths, and design-time
  samples. The parser writes connection text into JSON and Markdown; treat those outputs as sensitive
  and redact before external sharing. The parser does not execute the SQL.
- The parser does not decode password protection, recover passwords, or establish a definitive
  protection state from a `General` stream byte. No protection-flag check is implemented or validated.
- Per-object font style is not fully decoded. Cap height, colour, bold and underline are measured from
  the embedded preview; italic is not reliably detected and should not be guessed.
- Barcode symbology and check-digit settings are not decoded. Do not claim Code 128, Data Matrix, or
  another symbology from parser output alone; any native-template choice must be recorded as an
  implementation assumption and verified against a physical sample.
- Formula-to-owner mapping is heuristic because the serialization does not expose a direct owner id
  that this parser uses. Keep ambiguous mappings explicit.
- The parser is not a LabelView SDK/COM bridge, does not launch LabelView, and does not save changes to
  the source `.lbl`.

## Open items for the owner

- **The RCK25 red box on the mini receiving label.** The parser has no decoded border or source preview
  evidence for it; the red outline in a variant is parser annotation. The current native template
  carries the red box forward from the earlier rendering. Retain or remove it only with owner review.
- **A weld notice on the mini receiving tag.** The main receiving and master tags carry the welded-coil
  notice. The mini receiving file defines no weld control; adding one is a design change.
- **The dunnage tag.** Its file defines no weld control. `WeldImage` is the logo, not a weld-warning
  image.

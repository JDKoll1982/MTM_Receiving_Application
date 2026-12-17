# labelview-parser

`labelview-parser` is a developer-time parser for TEKLYNX LABELVIEW 2022 `.lbl` files. It reads the
OLE2/CFB container and supported TEKLYNX records, then emits a renderer-neutral JSON description of
the label: dimensions, printer metadata, data-source text, variables/formulas, form fields, and
parsed graphical objects with their calculated frames.

**This tool parses and structurally decodes supported records; it does not decrypt password-protected
LABELVIEW files, recover passwords, or bypass file protection.** The existing output directory name
`docs/labelview/decryption_notes` is retained for compatibility and is historical terminology.

The parser is not part of the runtime label-printing path. Native C# templates under
`Module_LabelPrinting/Labels` are used to render and print supported labels. Where the catalogue still
offers a LABELVIEW fallback, the application validates the configured `.lbl` path and opens it through
the Windows shell/LabelView. The runtime does not invoke this parser to print or decrypt labels.

How parser evidence is converted into native templates, including the correction history and
validation status, is documented in
[`docs/labelview/Label-Reverse-Engineering-Process.md`](../../docs/labelview/Label-Reverse-Engineering-Process.md).

## Run

Run these commands from the repository root:

```powershell
# Parse every committed source label, validate geometry and preview ink, and write per-label notes
 dotnet run --project tools/labelview-parser -- "docs/labelview/label_files" --validate

# Print the structured JSON for one label to the console
 dotnet run --project tools/labelview-parser -- "docs/labelview/label_files/4x6_Landscape/Expo - Mini RECV Label - App ver. 1.0.lbl" --print

# Run regression checks against the six committed source labels
 dotnet run --project tools/labelview-parser -- --self-test
```

The project targets .NET 10 and has no third-party package reference. The CFB and TEKLYNX readers
needed for this supported subset are implemented in this project.

## Output

By default, each input gets a folder under `docs/labelview/decryption_notes/<LabelName>/`:

| File | Contents |
| --- | --- |
| `<LabelName>.json` | Full machine-readable model, including optional validation and measured-style data. |
| `<LabelName>.md` | Stream inventory, data sources, variables, formulas, form, object frames, validation, and preview references. |
| `<LabelName>.preview.png` | Embedded LABELVIEW preview, unannotated. |
| `<LabelName>.controls.png` | Same preview with decoded frames outlined by object kind. |
| `<LabelName>.variants.md` | Mock scenarios discovered from selected formula comparisons/searches and their resolved output. |
| `<LabelName>.variant-*.png` | Render for each selected mock scenario. |

The `decryption_notes` path is a legacy name; these are parser notes, not a decrypted copy of the
source label. A re-run removes generated output files for that label before writing current output so
stale variants do not remain.

## Options

| Option | Effect |
| --- | --- |
| `--out <dir>` | Write flat `.json` files into `<dir>` instead of per-label notes folders. |
| `--notes-root <dir>` | Change the notes root (default `docs/labelview/decryption_notes`). |
| `--no-variants` | Skip mock-data variant renders and their Markdown summary. |
| `--print` | Print JSON to standard output instead of writing notes. |
| `--preview` | With `--out`, also write a `.preview.png` extracted from the embedded thumbnail. |
| `--validate` | Check object frames against page bounds and sampled text/barcode ink against the embedded preview. Record results in JSON and Markdown. |
| `--compact` | Emit minified JSON. |
| `--self-test [folder]` | Run regression checks against `.lbl` files in the supplied folder; defaults to `docs/labelview/label_files`. |
| `-h`, `--help` | Show usage. |

Exit codes: `0` for success, `1` for usage/input error, and `2` when a file fails to parse or validation
reports errors. Warnings do not by themselves make validation fail.

## What the parser reads

The input is expected to be an OLE2 Compound File Binary (CFB) document. The parser currently reads
these streams when present:

| Stream | Current use |
| --- | --- |
| `Format` | Label dimensions, read from the supported size fields in hundredths of a millimetre. |
| `Printer` | Length-prefixed strings used to identify printer name and selected driver/address metadata. |
| `Contents`, `Database` | Length-prefixed strings; `SELECT` text is associated heuristically with preceding connection/name strings. |
| `Variables` | Variable names, sample values, formula records, expression text, and formula references. |
| `Form` | XML root properties and nested `XAMLMarkup` form controls that expose a `VariableName`. |
| `Objects` | `CDocObjectProperty` records, names, strings, supported geometry properties, inferred control kind, and variable/formula association. |
| `SummaryInformation` | Embedded label preview thumbnail, when the stored representation can be extracted. |

The parser also inventories other named streams in the notes, but listing a stream is not the same as
fully decoding its contents. Streams without a current reader are reported as not decoded.

## Serialization and geometry implemented here

- CFB parsing is implemented in `Cfb/CompoundFile.cs`; it checks the CFB signature and reconstructs
  stream chains using the header's FAT/DIFAT and mini-stream structures.
- `TeklynxArchive` reads the `FF FE FF` marker followed by a one-byte string length, or a 16-bit
  little-endian length when the marker byte is `FE`/`FF`; string content is UTF-16LE.
- Class tags use `FF FF 01 00`, a 16-bit little-endian class-name length, and an ASCII class name.
- Supported object property entries begin with `01 80`. The parser checks the payload shape and reads
  a 32-bit little-endian value at payload offset 14 for properties it knows.
- Geometry properties used by the reader are `0x05` rotation (tenths of a degree), `0x0A` alignment,
  `0x0D` width, `0x0E` height, `0x0F` anchor X, and `0x10` anchor Y. Coordinates are hundredths of a
  millimetre. Rotation at 90/270 degrees uses a rotated-axis box calculation.
- The `Format` reader first checks the final eight bytes as width/height, then tries the supported
  repeated width/height pattern elsewhere in the stream. The result is accepted only when dimensions
  fall within the parser's configured plausible range.

These are implementation details verified against the committed sample set, not a complete public
specification of every LABELVIEW version or stream format.

## Variables and formula association

The `Variables` reader divides the stream into chunks at the supported record marker and interprets
length-prefixed strings using the field/formula/expression markers observed in the committed files.
It collects sample values and extracts `{variable}` references from expressions.

LABELVIEW's stored expression does not expose a direct owner id used by this implementation. The
reader scores candidate formula records using evidence such as:

- a shared numeric suffix between a formula name and a referenced variable;
- literal prefixes and literal fragments that appear in the formula's samples;
- sample values from variables referenced by the expression;
- formula-name similarity for formulas that have no design-time samples;
- common sample caption prefixes and whether an expression refers back to itself.

Assignment is greedy by score and then by sample-content and record-distance evidence. Only expressions
that have no evidenced candidate use the positional fallback to a nearby unassigned formula. Treat
these links as inferred when samples or ownership evidence are incomplete. Do not silently turn an
unresolved binding into a claimed fact.

## Mock variants and previews

`Render/PrintVariants.cs` discovers up to eight scenarios from selected expression patterns, including
`{variable} = "literal"`, `<>`, `find(...)`, and `search(...)`. It creates a default scenario and branch
scenarios from mock inputs. This is a branch-coverage aid, not proof that every runtime value or every
possible formula path has been discovered.

The original `.preview.png` is extracted without parser markings. `.controls.png` adds a color-coded
frame map. Variant images use the embedded preview as the base art, redraw supported data-bearing text,
and add red rectangles around controls participating in the tested scenario. Those red rectangles are
annotations and are not part of the LABELVIEW design.

The parser can measure text colour, cap height, bold, and underline from the preview, but it does not
fully decode the nested per-object style record. Italic is not reliably detected. Barcode symbology and
check-digit settings are not decoded; the `barcode` kind is inferred partly from object naming.

## Validation and regression tests

`--validate` performs two checks:

1. It checks whether decoded object boxes are inside the label. Off-page or clipped frames are reported
   as warnings because a legacy file may intentionally contain objects outside the active sheet.
2. For text/barcode objects with sample content, it checks whether the embedded preview contains ink
   inside the predicted frame. A miss is an error; the ink threshold is retried more lightly for faint
   content.

`--self-test` is a separate regression suite for the six committed `.lbl` files. It pins dimensions,
object counts and selected coordinates, formula attribution cases, preview availability, and mock
render behavior (84 assertions in the current committed suite at the time of this documentation
review). A passing self-test does not replace per-label `--validate`; the two existing dossiers marked
`Not run` remain pending until the validation command is run and those dossiers regenerated.

## Security and hard limitations

- There is no password prompt, password-recovery code, decryption key, cryptographic routine, or
  protection bypass for `.lbl` files. The parser cannot decrypt a protected label. If required records
  cannot be read or appear obfuscated, stop and request an authorized unprotected file/export from the
  label owner. Do not infer scrambled values.
- The parser extracts SQL and connection-string text; it does not execute a query, connect to an ODBC
  DSN, or need database credentials to parse the file.
- Generated JSON/Markdown may contain connection strings, internal SQL, network paths, printer names,
  and design-time values. Treat it as sensitive internal material; redact it before external sharing.
- Do not use a `General` stream byte as a definitive password-protection detector. This parser does not
  implement or validate a protection-flag rule.
- The source `.lbl` is read-only. The parser does not save changes to it or generate a replacement
  LABELVIEW document.

For the full workflow, correction history, current runtime distinction, and label-by-label validation
snapshot, see [`docs/labelview/Label-Reverse-Engineering-Process.md`](../../docs/labelview/Label-Reverse-Engineering-Process.md).

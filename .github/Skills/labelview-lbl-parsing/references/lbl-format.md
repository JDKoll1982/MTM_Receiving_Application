<!--
[DOC-META-START]
- File Name: lbl-format.md
- Description: Project-specific reference for the OLE2/TEKLYNX records currently decoded by tools/labelview-parser. This is not a complete LABELVIEW file specification and does not describe password decryption.
- Last Updated: 2026-12-17
- Critical Notes: The parser performs structural decoding of supported records only; it does not decrypt protected .lbl files or validate a General-stream protection flag.
[DOC-META-END]
-->

# TEKLYNX LABELVIEW 2022 `.lbl` — Current Parser Reference

This is a description of the serialization subset implemented by this repository's
`tools/labelview-parser`. It is not a complete LABELVIEW specification and should not be generalized
to every LABELVIEW version, every stream, or every protected file.

**This is parsing/decoding, not password decryption.** The current parser does not contain a password
prompt, password-recovery routine, cryptographic `.lbl` decryption, or protection bypass. If a
protected label does not expose readable records to the parser, obtain an authorized readable source
or export from the label owner. Do not guess at unreadable values.

## 1. Container format

The parser expects a Microsoft Compound File Binary (CFB/OLE2) document. The first eight bytes must
match:

```text
D0 CF 11 E0 A1 B1 1A E1
```

`Cfb/CompoundFile.cs` implements the subset of CFB needed by the reader:

- Reads sector and mini-sector sizes, the mini-stream cutoff, FAT and DIFAT metadata, and the mini-FAT.
- Reconstructs directory entries from 128-byte records.
- Reads normal streams through regular-sector allocation chains and small streams through the
  root-entry mini-stream and mini-FAT.
- Preserves the source bytes and does not write back to the `.lbl` file.

Do not assume every directory entry or stream is decoded merely because the CFB reader can enumerate
it. The label reader consumes only the streams and structures listed below.

## 2. TEKLYNX serialization primitives

`Teklynx/TeklynxArchive.cs` contains the low-level record readers used by the application parser.

### Length-prefixed strings

The supported string marker is `FF FE FF`. It is followed by a length and UTF-16LE characters:

- For lengths below `0xFE`, the length is a single byte.
- `0xFE` or `0xFF` indicates that the actual length follows as a 16-bit little-endian value.
- The length counts UTF-16 code units; the reader consumes two bytes per character.

The reader advances past the decoded string. When a marker or length is malformed, it advances beyond
the marker and continues searching rather than treating arbitrary bytes as text.

### Class tags

The class marker is `FF FF 01 00`, followed by a 16-bit little-endian class-name length and an ASCII
class name. The parser uses class tags to find supported records such as `CDocObjectProperty` and
`CsFont`.

### Object property entries

Within an object property record, the parser searches for entries beginning `01 80`. It reads a
32-bit little-endian property index and a 32-bit little-endian size/identifier, then checks a supported
payload shape before accepting the entry. For properties used by geometry, the 32-bit integer is read
at payload offset 14. This is the parser's observed record layout; it should not be treated as a
complete property schema.

## 3. Streams consumed by `LabelViewReader`

| Stream | What the current code reads | Important limitation |
| --- | --- | --- |
| `Format` | Label width and height. It first checks the final eight bytes as two 32-bit little-endian values, then scans for a repeated width/height pattern. | Values are accepted only within a configured plausible range. Units are hundredths of a millimetre. |
| `Printer` | Length-prefixed strings. The first non-empty string is used as the name; driver/address fields are selected by string heuristics. | Not a full printer-driver schema or language decoder. |
| `Contents`, `Database` | Length-prefixed strings; `SELECT` text is extracted and associated with preceding name/ODBC-like strings. | The query is not run. Connection-string association is heuristic. |
| `Variables` | Field names, formula names, design-time samples, expressions and `{variable}` references. | Record ownership is partly inferred because expressions do not expose the direct owner id consumed by this reader. |
| `Form` | Finds UTF-16 XML, parses the document, then parses nested `XAMLMarkup` and controls with `VariableName`. | A malformed XML/XAML block can leave only partial form metadata or no fields. |
| `Objects` | Reads `CDocObjectProperty` blocks, associated strings, supported geometry, probable object kind, sample content, variable/formula association and optional rectangle corners. | Some object-kind/binding decisions are heuristic; not every nested style/property record is decoded. |
| `SummaryInformation` | Attempts to extract the embedded LABELVIEW preview thumbnail. | Preview availability/format depends on the file's embedded content. |

Other streams can appear in the inventory written to Markdown. An inventory row is not proof that
the stream's semantics have been decoded. Streams that have no reader are reported as not decoded.

## 4. Dimensions and object geometry

The parser's internal `LabelSize` and `LabelBox` values are in the source's hundredths-of-a-millimetre
coordinate system. Examples:

| Raw dimensions | Physical size |
| --- | --- |
| `15240 x 10160` | 152.4 x 101.6 mm = 6 x 4 inches |
| `27940 x 21590` | 279.4 x 215.9 mm = 11 x 8.5 inches |

The current geometry properties read from `CDocObjectProperty` payloads are:

| Index | Current interpretation |
| --- | --- |
| `0x05` | Rotation in tenths of a degree (900 = 90 degrees). |
| `0x0A` | Alignment. `value % 3`: 0 left, 1 center, 2 right. A value of 3 or more also means vertically centered. |
| `0x0D` | Width along the object's own axis. |
| `0x0E` | Height across that axis. |
| `0x0F` | Anchor X, interpreted using horizontal alignment. |
| `0x10` | Anchor Y, interpreted using vertical alignment. |

For unrotated objects, horizontal alignment determines whether the anchor is the left edge, center,
or right edge. For 90- and 270-degree objects, the parser applies the rotated-axis calculation because
the stored width runs along the rotated axis. The reader also scans for a three-point rectangle and
attaches it as `corners` when it is close enough to the calculated frame.

## 5. Variables, samples and formula association

The reader splits the `Variables` stream around the observed `01 80 00 00 00 00` record marker and
parses length-prefixed strings in each chunk. It recognizes:

- A field-name pattern followed by the observed field marker (`<id> 01 00 <size>`).
- A formula-instance name followed by `64 00 00 00 00 00 FF FF`.
- Expression strings that contain `{...}` references, start with `if(`, or look like a quoted
  concatenation.
- Up to three distinct sample values in the corresponding field/formula sample lists.

The expression itself does not carry a direct owner id consumed by the parser. `LabelViewReader`
therefore scores candidate formula owners using:

1. A matching numeric suffix between a formula name and a variable it references.
2. String literals at the start of or inside the formula's design-time samples.
3. Values sampled from variables referenced by the expression that appear inside the target formula's
   samples.
4. Formula-name similarity for formulas without samples.
5. Prefix consistency for captions and a rejection rule for self-referencing formulas.

Candidates are assigned in score/content/distance order. Only an expression with no candidate at all
falls back to a nearby unassigned formula based on record position. That fallback and any ambiguous
matches must be treated as inferred. Do not silently assert a formula binding where the evidence is
weak.

The parser extracts brace references such as `{po_number}`. The expressions observed in the committed
labels include concatenation (`&`), `if`, `find`, `search`, `value`, `or`, and `Ceil`. This list describes
what was encountered; it is not a claim that the parser implements every LABELVIEW formula function.

## 6. Form and object interpretation

### Form

The reader searches the `Form` stream for UTF-16 XML, parses its root properties, and then parses the
`XAMLMarkup` value when present. It records controls with a non-empty `VariableName`, including the
control name, label, element type, tab index, and optional canvas position/size.

### Objects

The object reader finds class tags and processes `CDocObjectProperty` sections. It reads the first
non-empty string as the object name and filters known image-dialog strings. Current object-kind
classification is partly heuristic:

- An image path with a recognized image extension is classified as `image`.
- A name containing `barcode` or `bar code` is classified as `barcode`.
- A name beginning `line`, or a very wide/thin object matching the current rule, is classified as `line`.
- Remaining objects are classified as `text`.

Variable binding uses the recognized variable-name set plus observed object-string patterns. The reader
also uses known sample tokens to avoid mistaking a static caption (for example, a caption `Quantity`)
for a binding to a separate `Quantity` variable. If no variable is found, it may associate a formula
whose normalized name matches the object name.

Consequently, object names, control kinds and binding attribution can require visual verification. The
JSON's `content` field is a design-time sample or static text extracted from the source; it is not
necessarily a live runtime value.

## 7. Embedded preview, measured style and variants

The parser tries to extract the embedded thumbnail from `SummaryInformation`. The preview image is
kept as source evidence. It then creates:

- `*.controls.png`: source preview plus parser-drawn control frames (one color per object kind).
- `*.variant-*.png`: mock-data rendering for selected branches. Red frames identify controls that
  participate in that variant; they are not source label artwork.
- `*.variants.md`: baseline mock values, measured style, input overrides, and resolved object text.

`PrintVariants` currently discovers selected `{variable} = "literal"`, `<>`, `find(...)`, and
`search(...)` patterns, emits a default scenario, chooses one high-priority branch value per variable,
and may add a contrast case. It is limited to eight variants. It is a practical branch exploration aid,
not exhaustive formula path analysis.

The shared `CsFont` prototype is used to extract a font-family name when readable. Per-object style is
stored in nested records that the parser does not fully decode. Cap height, color, bold and underline
are measured from the embedded preview. Italic is not reliably detected. Barcode symbology and
check-digit settings are not decoded; the object kind is only inferred partly from the control name.

## 8. Validation

`--validate` checks two independent things:

1. **Geometry against the sheet.** Empty frames are errors. Frames fully outside or clipped by the
   sheet are warnings, because source labels can contain legacy/off-page objects.
2. **Sampled text/barcode ink against the preview.** If a text/barcode object has sample content, the
   embedded preview should show ink inside the predicted box. A miss is an error. The validator retries
   a lighter threshold for faint print such as a watermark.

`--self-test` is a separate regression suite. It pins known dimensions, object counts, selected object
frames, formula-attribution cases, preview extraction, and mock-render behavior for the six committed
samples. A passing self-test does not mean every label dossier has been run through `--validate`.

## 9. Security and unsupported cases

- The parser has no `.lbl` password handling, decryption key, password recovery, or bypass capability.
- No implemented or verified rule uses byte 4 of the `General` stream to detect protection. Do not
  use that older claim as a protection detector.
- Data-source extraction does not execute SQL or access an ODBC source.
- Connection strings may include usernames, passwords, DSNs, and network details. The current
  generated JSON and Markdown can include those strings. Treat outputs as sensitive and redact before
  external sharing.
- If a stream is missing, malformed, protected, or uses an unsupported structure, report that the
  parser could not decode it. Do not invent replacement values or claim successful decryption.
- The source file is read-only; the parser does not write a modified `.lbl` or a LabelView-compatible
  replacement.

## 10. References

- Parser implementation: `tools/labelview-parser/Cfb/CompoundFile.cs`,
  `tools/labelview-parser/Teklynx/TeklynxArchive.cs`, and
  `tools/labelview-parser/LabelView/LabelViewReader.cs`.
- Output generation: `tools/labelview-parser/NotesWriter.cs`.
- Mock branches: `tools/labelview-parser/Render/PrintVariants.cs`.
- Runtime native/fallback catalogue: `Module_Shared/Settings/LabelCatalog.cs`.

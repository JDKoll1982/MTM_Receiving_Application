# Data model: Unified Print Preview

Five things carry this feature: a catalogue entry that says what a print type is, a label entry that says how far that label has moved off LABELVIEW, a setup that says where a job goes, a document and its options that say what the pages are, and a job result that says what happened. Nothing here is a database table. The only durable store is the settings core, keyed by print type and operator; everything else exists for the length of one print.

## Print type

`Model_PrintTypeDefinition`, defined once in `PrintTypeCatalog` and read by every surface, the `Printing` page and the tests (FR-033).

| Field | Type | Notes |
|---|---|---|
| `Key` | string | Stable identifier: `normal-labels`, `mini-labels`, `normal-print-paper`. Settings keys are built from it. |
| `DisplayName` | string | The operator's name, exactly `normal labels`, `mini labels`, `normal print paper` (FR-034). |
| `Shape` | enum `Enum_PrintTypeShape` | `Label` or `Table`. The type decides whether the column list, sort, corrections and `Export to Excel` may exist at all (FR-030), and it is never inferred from content. Whether they are actually offered on a table type is the document's answer, below. |
| `DefaultPaperName` | string | Applied when nothing is saved. Letter for the paper type; the label stock for labels. |
| `DefaultLandscape` | bool | Landscape for the label stock, portrait for `normal print paper`. |
| `UsesTray` | bool | False for `mini labels`, so a saved tray is ignored rather than applied (FR-035). |
| `OffersColour` | bool | True everywhere; carried so a print type can refuse the choice without a code change. |
| `DefaultCopies` | int | 1. |
| `MaximumCopies` | int | 50, matching `Model_PrintSetup.MaximumCopies` (FR-024). |

Relationships: one print type has many label entries; one print type has one setup per operator; one print type produces many jobs.

Validation: the spec requires at least three entries, and the three named ones must exist; a surface may only name a key that exists; `Shape` decides what may be offered, so a label type with table controls is a defect rather than a configuration.

## Label entry

`Model_LabelDefinition`, defined once in `LabelCatalog` (FR-076, FR-077).

| Field | Type | Notes |
|---|---|---|
| `LabelKey` | string | Existing convention, for example `Receiving`, which `Label_ReceivingTemplate.LabelKey` already holds. |
| `LabelName` | string | For example `Expo - Receiving Label App ver 1.1`, already carried by the template. |
| `PrintTypeKey` | string | Which print type the label prints as. Resolves the setup and the shape. |
| `TemplateRevision` | string | Bumped when the native layout changes; recorded in the job log (FR-073). |
| `IsNativeReady` | bool | True once the in-app layout exists and passes its checks. |
| `OffersLabelViewFallback` | bool | True until the label is signed off; the print control names the fallback while it is (FR-054, FR-077). |
| `VerificationFixture` | string | The fixture that proves the label, for example `LabelReceivingTemplateTests`. |

The six entries are `Receiving`, the receiving mini label, the master label, the dunnage label, the mini dunnage label and the Volvo label. Conversion order follows the spec: mini receiving, master, dunnage and mini dunnage together, then Volvo.

Transitions, per label: native layout authored, then `TemplateRevision` set and `IsNativeReady` true, then data, visual and physical checks pass, then the owner signs off, then `OffersLabelViewFallback` goes false. A label never moves backwards through that sequence without a fresh revision.

## Print setup

The payload stored for one print type and one operator. It extends `Model_PrintSetup`, which already carries the printer, orientation, paper name and size, tray name and raw kind, copies and the DEVMODE block.

| Field | Type | Notes |
|---|---|---|
| `PrinterName` | string | The chosen printer, saved even when it is not the machine default. |
| `Landscape` | bool | The orientation in force. |
| `PaperName`, `PaperWidthMm`, `PaperHeightMm` | string, float, float | The saved paper. Checked against what the printer offers before it is applied. |
| `PaperSourceName`, `PaperSourceRawKind` | string, int | The saved tray. Ignored for a print type whose `UsesTray` is false. |
| `Copies` | int | Clamped 1..50 through `ResolveCopies`. |
| `DevMode` | string (base64) | The printer's own settings block, applied to the job only. |
| `SavedAt` | `DateTimeOffset?` | **New.** UTC, written on every save. The mirror merge compares it (FR-038). |

Relationships: one setup belongs to exactly one print type and one operator (FR-036); the local mirror holds one copy of the same payload per operator and print type.

Validation: an unreadable or older-version payload is treated as no setup and printing proceeds on defaults (FR-045); a setup is applied whole or not at all (FR-063); a setup never writes the printer's saved defaults (FR-040); when both copies exist the newer `SavedAt` wins and is written back to both (FR-038).

Stored shape: settings category `Printing`, key `{printTypeKey}.PrintSetup`, value the payload's JSON, per user, through `sp_SettingsCore_User_Upsert` on write and `sp_SettingsCore_User_GetByCategory` on read. No new procedure and no schema change (FR-046).

Migration source: settings category `LabelPrinting`, keys `{LabelKey}.PrintSetup`, read once per operator, mapped through `LabelCatalog` to a print type, written only when the target has no newer value, and never deleted (FR-044, FR-049).

## Print document

`Model_PrintDocument` is what a surface hands over. The preview and the printer both read this one object (FR-003, FR-078).

| Field | Type | Notes |
|---|---|---|
| `Kind` | `Enum_PrintDocumentKind` | `Label` or `Table`, taken from the print type and never guessed from the content (FR-030). |
| `Title` | string | Shown in the window title and the job summary (FR-015). |
| `Pages` | `IReadOnlyList<Model_LabelLayout>` | Label documents only, already built by the label's template, in the order the surface supplied the tags (FR-025). |
| `Blocks` | `IReadOnlyList<Model_PrintBlock>` | Table documents only: the body, in the author's order. |
| `PrintTypeKey` | string | Ties the document to its catalogue entry and its setup. |

## Print block

`Model_PrintBlock` is one piece of a table-shaped body. The renderer flows the blocks down the page in the order given, so a surface never places content at a coordinate.

| Field | Type | Notes |
|---|---|---|
| `Kind` | enum `Enum_PrintBlockKind` | `Text`, `Image` or `Table`. |
| `StartsNewPage` | bool | A cover, a contents page or a section begins on its own page. |
| `Text` | string? | `Text` blocks. A line is drawn whole or moved to the next page, never split. |
| `Style` | enum `Enum_PrintTextStyle` | `Title`, `Subtitle` or `Body`. Sizes come from `TypeRamp.xaml` values, expressed in millimetres. |
| `Image` | `byte[]?`, `float WidthMm`, `string? Caption` | `Image` blocks, as PNG drawn at the given width and scaled to keep its aspect ratio. The receiving analytics chart and the dunnage book cover logo and photos arrive this way. |
| `Columns`, `Rows`, `Footer` | `Model_PrintColumn` list, string row list, string? | `Table` blocks. A table splits between rows, and its header repeats on each page it continues onto. The footer belongs to the block, not to the document: it prints on the pages that block occupies. |

Fifteen of the eighteen surfaces are label documents or single-table documents; the remaining three are composed reports. Six of the nine table-shaped surfaces hand over one `Table` block. The other three carry more: the end-of-day report puts stored photos on its pages, the dunnage book is a cover, a contents page and card sections, and the receiving analytics report is a chart image and four summary lines with no table at all. One body shape serves all of them, so there is still one renderer and one preview.

Validation: a document with no label pages and no blocks is refused before the window opens (FR-018); previewing or printing never mutates the blocks (FR-052); a master label saves its rows before any page is built (FR-053); the column controls, the sort and `Export to Excel` act on the document's `Table` blocks and are absent when it has none, while a label print type never shows them whatever the document holds (FR-030, SC-004).

## Print column

`Model_PrintColumn` is one column of a table block. Its `Key` is the string the options name, so a visible column, a sort and an export row all refer to the same identifier.

| Field | Type | Notes |
|---|---|---|
| `Key` | string | Stable within the document. `VisibleColumns` and `SortColumnKey` hold these keys, never the header text. |
| `Header` | string | The heading printed on every page the table continues onto. |
| `WidthMm` | float | 0 means the renderer shares the remaining width; a set width is honoured and never shrunk below what keeps the header readable. |
| `AlignRight` | bool | Numeric columns print right-aligned; everything else prints left. |

## Print options

`Model_PrintOptions` is the operator's layer over a document. Absent options mean the document's own, so a job with no options is exactly what the surface produced.

| Field | Type | Notes |
|---|---|---|
| `VisibleColumns` | `IReadOnlyList<string>` | Column keys in on-screen order. Empty means all. At least one always remains (FR-031). |
| `SortColumnKey` | string? | Must be a visible column; falls back to the first visible one when hidden (FR-027). |
| `SortDescending` | bool | Direction of the sort. |
| `IncludeCorrectionsColumn` | bool | Appends one empty column for handwritten notes (FR-028). |
| `CorrectionsColumnWidthMm` | float | Kept so a portrait page still fits. |
| `Landscape` | bool | Opens on the save's value (FR-007). |
| `Grayscale` | bool | Colour or grayscale (FR-008). |
| `PageRange` | `Model_PrintPageRange` | Kind (`All`, `Current`, `Custom`), first and last. |
| `PrinterName` | string | Resolved from the setup, changeable in the preview. |
| `Copies` | int | From the setup, 1..50. |

Validation: a custom range whose last page precedes its first, or exceeds the page count, is refused with the reason (FR-009); the page count is recalculated when columns or sort change it and the shown page is clamped into the new count (FR-019); `Export to Excel` with no rows shown is refused rather than writing an empty workbook.

Which answer decides whether the table controls exist is split in two, and the split is the contract rather than a detail. The **print type** decides whether they may exist: on a label type they never appear, 0% of the catalogue (FR-030, SC-004). The **document** decides whether they are offered on a table type: the column list, the sort, the corrections option and `Export to Excel` appear only when the body holds at least one table block, so the receiving analytics report opens the same window with a chart and four lines and no column list at all.

State transitions of the page count: recalculated on a column visibility change, a column move, a sort change, a corrections change, an orientation change, and a printer change that alters the printable area. The shown page is clamped after each.

## Job result and identifier

`Model_PrintJobResult` is returned by the preview and by the direct-print path, so one shape describes every outcome (FR-056, FR-059).

| Field | Type | Notes |
|---|---|---|
| `JobId` | string | **The identifier.** One per submitted job, also written to the structured log (FR-073). Present on failures too, so a refused job can be found in the log. |
| `Outcome` | enum `Enum_PrintJobOutcome` | `Sent`, `Cancelled`, `Refused`, `Failed`. `Sent` means the spooler accepted the job, never that paper came out (FR-072). |
| `PrintTypeKey` | string | Which print type printed. |
| `LabelKey`, `TemplateRevision` | string, string? | Null for table documents. |
| `PrinterName` | string | Named in the strip (FR-011, FR-059). |
| `Copies`, `PageCount` | int, int | Shown in the summary and named in the strip. |
| `OperatorId` | int | From the session. |
| `Message` | string? | The reason on `Refused` and `Failed`; the diagnostic text behind `Details`. |
| `SentAt` | `DateTimeOffset?` | Set only on `Sent`. |

Job summary, `Model_PrintJobSummary`: count, printer, paper, orientation and copies, rendered as one line before the job is sent (FR-066).

Result strip wording: `Sent 12 labels to Receiving Printer`, with `Print again` and `Details`. A refused or failed job names the setting or printer that failed and offers another attempt; nothing claims a physical print.

## Supporting types

- `Model_PrinterCapabilities`: printer name, `IsValid`, offered paper sizes, offered paper sources, whether colour is offered. Produced by `IService_SharedPrinterCapabilities`.
- `Model_PrintResolution`: whether the saved setup applies, the list of failing settings, the paper and tray that were resolved, and whether the DEVMODE applied. A resolution that is not applicable stops the job (FR-062).
- `Model_PrintPreviewRequest`: the document, the print type key, the owner window handle, the retained job data and the cancellation token. This is what a surface hands the launcher.
- `Model_PrintDialogChoice`: unchanged, now used only by the `Print setup` exception path.

<!--
[DOC-META-START]
- File Name: Change-Log.md
- Description: Dated log of changes made in this module.
- Last Updated: 2026-12-10
- Quick TOC:
  - Line 18-81: ## 2026-12-10 - The preview opens on a broken printer, and a repeat outlives a failure
  - Line 82-114: ## 2026-12-10 - The preview states its outcome, and the table controls are reachable
  - Line 115-139: ## 2026-12-10 - What the shared print stack settled, and what it deliberately did not do
  - Line 140-150: ## 2026-12-08 - Document orientation, uncalled HTML builders, and a label layout holds its own size
  - Line 151-162: ## 2026-12-08 - Shared print stack
  - Line 171-176: ## 2026-12-04 - Shared date range controls
[DOC-META-END]
-->

# Change Log

## 2026-12-10 - The preview opens on a broken printer, and a repeat outlives a failure

- **A wrong printer no longer keeps the preview shut.** `ShowCoreAsync` used to run the whole validator
  before the window existed, so a first run with no saved setup, a stale saved printer, or a machine with
  no printer was refused away instead of shown. The validator now answers two questions rather than one:
  `FindDocumentRefusal` is the print type's own rules, which the operator cannot fix in the window, and
  `FindPrinterRefusal` is the printer alone. Only the first stops the job. The launcher resolves a usable
  printer from the installed ones for the render, drops the saved driver block when the printer changed
  because that block describes the printer that is gone, and opens the window on it. `FindRefusal` still
  composes both, which is what the direct path without a preview needs.
- **The navigation buttons grey out at the ends of a job.** `GoToFirst`, `GoToPrevious`, `GoToNext` and
  `GoToLast` now carry `CanExecute` and are told when the page changes, so First and Previous are disabled
  on the first page and Next and Last on the last (US1/AC2).
- **The preview centres on its owner.** `ShowWindowAsync` places the window over the middle of the window
  that asked for it, using the handle the request already carried for the print setup dialog (FR-015). A
  caller with no owner handle leaves the placement to Windows.
- **The preview renders off the UI thread.** The first render runs on a worker with the job's own token, so
  opening it never freezes the calling window, and every redraw does the same with the pages replaced back
  on the thread that asked. A redraw the operator has moved past, or a job cancelled underneath it, is
  abandoned rather than replacing the pages on screen (FR-069).
- **`Print again` survives a failure, and every host has a repeat path.** The strip offers the repeat after
  a job that failed, not only after one that went out, because that is the moment an operator wants it, and
  it always re-sends the retained request rather than building a new one. The three hosts whose own path
  prints labels (`ViewModel_Receiving_Workflow`, `ViewModel_Reprint_ModuleBase` and its three pages, and
  `ViewModel_Shared_MasterLabelDialog`) now feed the strip the request they used, or a delegate that
  repeats the snapshot the label service kept through the new
  `IService_LabelPrinting.PrintRetainedJobAsync`. No repeat reads a queue again (FR-057, FR-058, FR-071).
- **`Reconfigure` and `Use printer defaults` exist where the refusal names them.** A saved setup that no
  longer applies is tagged `RecommendsReconfigure` on the result, and the strip shows both answers:
  reconfigure runs the surface's print action again, and the defaults write the print type's own setup
  through `ApplyDefaultsAsync` (FR-062).
- **The legacy per-label setups are moved for real.** `MigrateLegacySetupsAsync` had no caller, so FR-044
  never ran. It is now tried from the first read of an operator's print settings, once per session in
  memory and once per operator through the seeded `Printing.Migration.Completed` guard. A migration that
  cannot run never fails the read it rode in on.
- **`Test print` proves the row the operator is looking at.** `PrintOnePageAsync` takes the setup instead of
  re-reading the store, so a printer chosen in the row and not yet saved is the one the test page goes to
  (FR-042, US7/AC2).
- **`PrintLabelsNativelyCommand` is gone.** Nothing had bound it since the Shift-click path left in US9.
  The five tests behind it now drive the control's own print action, which is the path an operator takes.
- Files: `Module_Shared/Services/Service_SharedPrintPreviewLauncher.cs`,
  `Module_Shared/Services/Service_SharedPrintJobValidator.cs`,
  `Module_Shared/Services/Service_SharedPrintSettings.cs`,
  `Module_Shared/Services/Service_SharedPrintTestPage.cs`,
  `Module_Shared/Contracts/IService_SharedPrintTestPage.cs`,
  `Module_LabelPrinting/Contracts/IService_LabelPrinting.cs`,
  `Module_LabelPrinting/Services/Service_LabelPrinting.cs`,
  `Module_Shared/ViewModels/ViewModel_Shared_PrintPreview.cs`,
  `Module_Shared/ViewModels/ViewModel_Shared_PrintControl.cs`,
  `Module_Shared/ViewModels/ViewModel_Shared_MasterLabelDialog.cs`,
  `Module_Shared/Models/Printing/Model_PrintJobResult.cs`,
  `Module_Shared/Views/View_Shared_PrintPreviewWindow.xaml` and its code-behind,
  `Module_Shared/Views/Controls/Control_Shared_PrintControl.xaml` and its code-behind,
  `Module_Receiving/ViewModels/ViewModel_Receiving_Workflow.cs`,
  `Module_Reprint/ViewModels/ViewModel_Reprint_ModuleBase.cs` and its three pages,
  `Module_Settings.Core/ViewModels/ViewModel_Settings_Printing.cs`.
- **The result strip is on every surface that has a print action of its own.** Nine report surfaces now
  host the one control and feed it the request they send: the delivery schedule, the receiving analytics,
  lot marking, the material availability board, the two material availability dialogs, the end-of-day
  report and the batch report. Each does the same three things: it holds a `PrintControl` built with
  `ViewModel_Shared_PrintControl.ForSurface`, it sends through `PrintControl.SendAndReportAsync(request)`
  so the strip keeps the request a repeat re-sends rather than re-running the query behind it, and it shows
  the control where its print button was. The control's own action runs that surface's print, so the
  button is never inert. Each surface keeps its own status sentence as well; the strip is an addition, not
  a replacement. Two surfaces are exempt and named: `Dialog_DunnageBookPreview` and
  `Dialog_Receiving_BatchReport` print from a modal dialog's primary button, so a strip inside the dialog
  would either duplicate the accept action or be gone by the time it had something to report; both keep
  their existing reporting and their document is unchanged.
- Feature: `specs/020-unified-print-preview` (T134, T135, T136–T142).

## 2026-12-10 - The preview states its outcome, and the table controls are reachable

- **The preview no longer closes on the Print click.** `ViewModel_Shared_PrintPreview.PrintAsync` saves the
  setup, sends the job through the launcher's `SendJob`, and then leaves the window open with the outcome in
  the strip: `Sent 3 pages to Receiving Printer`, or the failure with its reason. The accent button reads
  `Print` until a job actually goes out and `Close` once it has, so a failed send is retried from the same
  button rather than by reopening the preview. Dismissing is `Dismiss()`, which answers `WasPrinted`, so a
  window closed after a successful send is never reported as a cancellation. The launcher returns
  `viewModel.LastResult ?? Cancel(result)`: the sentence the operator read and the entry in the log are the
  same object (FR-011).
- **A preview with no printer says so instead of failing at the spooler.** `IsPrinterMissing` is true only
  when the caller listed the printers and the list was empty; a preview whose caller listed none is in an
  unknown state, not a broken one, which is what a test or a bare preview is. `CanPrint` follows it, and the
  reason sits under the printer row in caution colour. A saved printer the machine no longer has is replaced
  by the machine default with the swap named on screen (FR-006, spec Edge Cases).
- **The result strip's three actions are reachable.** `Print again` repeats the retained job, `Details` opens
  the diagnostic sentence, and the single-label replacement prints one label of a multi-label job. Each is
  offered only when it can work: repeat after a job that went out, replacement when the retained job has more
  than one page. A window whose controls exist but cannot be reached is not a delivered surface (FR-011).
- **The table shaping is bound, and only where it belongs.** The preview window hosts the visible-column list
  with its ticks and `Move up` / `Move down`, the sort column and direction, the corrections column, the page
  count that follows each change, and `Export to Excel` through the same options that draw the pages. The
  window binds to the preview view model's own members rather than through the table's optional parent, so a
  label job binds to one empty list instead of a missing one. The panel shows only when the print type is
  table-shaped **and** the document filled the table slot, which is what keeps a chart-and-summary report of
  the same print type free of columns it has none of (FR-026 … FR-031, SC-004).
- Files: `Module_Shared/ViewModels/ViewModel_Shared_PrintPreview.cs`,
  `Module_Shared/ViewModels/ViewModel_Shared_PrintControl.cs`,
  `Module_Shared/Views/View_Shared_PrintPreviewWindow.xaml` and its code-behind,
  `Module_Shared/Views/Controls/Control_Shared_PrintControl.xaml` and its code-behind,
  `Module_Shared/Services/Service_SharedPrintPreviewLauncher.cs`.
- Feature: `specs/020-unified-print-preview` (T128–T131).

## 2026-12-10 - What the shared print stack settled, and what it deliberately did not do

- **The mediator deviation is waived, with a name and a date.** The four contracts a view model consumes
  directly, `IService_SharedPrintSettings`, `IService_SharedPrinterCapabilities`,
  `IService_SharedPrintJobValidator` and `IService_SharedPrintExcelExporter`, are plain services rather than
  MediatR handlers. The reason is in `plan.md` and holds: a preview window keeps state across many operator
  actions and a print job is one long cancellable operation, so a handler per action would put window state
  in the request pipeline without ever owning the `PrintDocument`. Owner: the repository maintainer
  (`JDKoll1982`). Expiry: **2027-06-30**, or earlier if the print stack moves onto handlers, re-checked at the
  next constitution audit. Settings persistence did not need the waiver: it still goes through
  `GetSettingQuery` and `SetSettingCommand`, which reuses `sp_SettingsCore_User_Upsert` and
  `sp_SettingsCore_User_GetByCategory`.
- **The mirror is a cache, never a store of record.** `Helper_SharedPrintSetupMirror` writes the operator's
  last-used setup to a local JSON file so a preview opens fast and a shop PC keeps each operator's own
  choice. The MySQL settings row is authoritative; the mirror carries `SavedAt` only so the newer copy can win
  and be written back to both. Losing the mirror costs one round trip, nothing else.
- **One dependency was added:** `ClosedXML`, for the Excel export the print control offers. WebView2 ships with
  Windows App SDK and is **not** the printing path: no print surface renders through a browser any more, and
  `Helper_PrintDocumentHtml` and `Helper_HtmlReportExport` were deleted once the grep showed no caller.
  The PDF export goes through QuestPDF, which the application already referenced, rendering the same block
  body the preview draws and the printer receives.
- **No stored procedure was added or edited, and no schema changed**, in MySQL or in SQL Server. Settings
  writes reuse the two existing procedures above; Infor Visual stayed read-only.
- Feature: `specs/020-unified-print-preview` (T123).

## 2026-12-08 - Document orientation, uncalled HTML builders, and a label layout holds its own size

- `Model_PrintDocument` gained an optional `PreferLandscape`, meaning what the report reads best as rather than what it must be. A surface that prints fine either way leaves it null.
- `IService_SharedPrintSettings.GetForJobAsync(printTypeKey, preferredLandscape)` is now what a job reads its setup through. A saved setup always wins, because the operator's own choice outranks the author's (FR-007). Only an unsaved setup defers to the document, and only when the document says something.
- That refines the spec's "Letter portrait when nothing is saved" assumption to **the document's preference, portrait by default**. The print type's own `DefaultLandscape` still decides for a document that says nothing.
- Landscape is now asked for by three documents that cannot hold their columns in portrait: the **delivery schedule** (13 columns), the **material availability transaction sheet** (13 columns, eight of them blank for the operator to write into) and, once it exists, any table of the same width. The **batch report was checked and does not need it**: its widest table is five columns, two of them flexible, and it reads properly in portrait.
- This fixes trimmed PO numbers and dates on the delivery schedule honestly, instead of leaving an operator to discover that they must widen the page themselves.
- **Known residue for the deletion pass, now paid.** `IService_Tool_MaterialAvailabilityBoard.FormatBoardForPrintAsync` and its implementation built an HTML report nothing called; both went in the polish pass, with the sixteen tests that described them, once a grep confirmed no caller.
- **Reading of a scope-count requirement.** FR-067 asks each surface to name the scope its print action uses, with the count beside the name; it does not ask for one panel aggregating every scope. `Model_ReceivingQueueScopeCounts` holds `This receipt`, `Selected reprint batch` and `Shared receiving queue` as three separate named counts with no total, and each surface shows the ones it can vouch for. A single panel showing all three would make the receiving module read the reprint module's queue, which the module boundaries push against and nothing in the spec requires. If a combined panel is ever wanted, it is its own small feature.
- Feature: `specs/020-unified-print-preview` (US11 and the US6 follow-ups).

## 2026-12-08 - Shared print stack

- Added the one print-type catalogue (`PrintTypeCatalog`) and the per-label lifecycle catalogue (`LabelCatalog`), with `normal labels`, `mini labels` and `normal print paper` as the only three print types and six label entries.
- Added the print models: `Model_PrintTypeDefinition`, `Model_LabelDefinition`, `Model_PrintDocument` (label pages or an ordered body of text, image and table blocks), `Model_PrintBlock`, `Model_PrintColumn`, `Model_PrintOptions`, `Model_PrintPageRange`, `Model_PrintPreviewRequest`, `Model_PrintJobResult`, `Model_PrintJobSummary`, `Model_PrinterCapabilities` and `Model_PrintResolution`. `Model_PrintSetup` gained `SavedAt` (UTC) and its remark now describes print types rather than a label, a card sheet or an overlay.
- Added the four shared contracts and their implementations: `Service_SharedPrintSettings` (one store keyed by print type and operator, with a local JSON mirror carrying `SavedAt` so the newer copy wins and is written back to both), `Service_SharedPrinterCapabilities` (the one owner of installed printers, offered paper and trays, resolution, and applying a setup to one job), `Service_SharedPrintJobValidator` (the print type's rules plus the printer's health, answering with the failing check named and never throwing) and `Service_SharedPrintJobLogger` (one structured entry per job).
- Added `PrintValidationRules`, the one rule table with an entry per print type: required part number per tag, barcode values Code 128 can encode, the copies ceiling, table rows and document title, and a printer that reports no printable area. Optional label fields are never refused.
- Added `Helper_SharedPrintSetupMirror` and `Helper_SharedPrintResultText` (a result reads as sent, never as printed).
- `Helper_PrinterDevMode.TryApply` now refuses a block that is not structurally a `DEVMODE` or that names another printer, which its own remark already promised; `SetHdevmode` accepts such a buffer without complaint.
- Settings writes reuse `sp_SettingsCore_User_Upsert` through `IService_SettingsCoreFacade`; no stored procedure was added and no schema changed. The `Printing` settings category, its three print-type keys and the migration guard are seeded in `settings.manifest.json`.
- **Legacy setup migration decision.** The settings registry only accepts keys the manifest declares, so the one-time migration could not read anything: `GetSettingAsync("LabelPrinting", …)` answered `Unknown setting` and every operator's saved printer would have been silently ignored. The manifest now declares the `LabelPrinting` category with one `<LabelKey>.PrintSetup` key per label (`Receiving`, `ReceivingMini`, `Master`, `Dunnage`, `DunnageMini`, `Volvo`), so the migration reads the real rows and moves each to its print type. Nothing is deleted, no table, column or procedure changed, and a target that already holds a newer value still wins. A key with no stored row reads its empty default, which the migration treats as "nothing to move".
- Feature: `specs/020-unified-print-preview` (Foundational phase, T004–T027).

## 2026-12-07 - Shared master label dialog

- One `View_Shared_MasterLabelDialog` serves Receiving, Dunnage and Volvo. It is a `DevWinUI.WindowedContentDialog` whose surface is a `ContentTemplate` over `ViewModel_Shared_MasterLabelDialog`, because the dialog root is not a `FrameworkElement` and page-root `x:Bind` is rejected there.
- Row selection uses one `DevWinUI.CheckBoxWithDescriptionControl` per source row, each pending label is a `DevWinUI.Card` with a remove action, `Save & Print` is a `DevWinUI.ProgressButton` with a `DevWinUI.LoadingIndicator`, and results surface through `DevWinUI.GrowlHost`.
- Piece quantity is a read-only total of the rows' `WeightQuantity`. There is no quantity input, and the pipe lot string and the newline row text never reach the visual tree; they exist for LabelView only.
- Label indices count up from 1 per session and never renumber. Removing a card releases its rows.
- Feature: `specs/019-master-label-print`.

## 2026-12-04 - Shared date range controls

- Added `Views/Controls/Control_Shared_DateRangeRow`, the one date range row in the app: an optional caption above each box, two boxes that stretch to the width they are given, and a `to` connector centred in the auto middle column with equal gaps either side.
- Added `Views/Controls/Control_Shared_DateRangeFlyout`, the one popup body that hosts that row, plus an optional preset area, an optional footer note, the apply action, and an optional secondary action.
- Each page keeps its own shortcuts through `PresetContent`, so no filter lost a preset; the page code-behind only closes the flyout on `Applied` or `SecondaryClicked`.

## 2026-12-01 - Private field naming

- Renamed 4 private fields to the repo naming rule: `_camelCase` for an instance field, `s_camelCase` for a static field.
- Source: `convention-violations.json` rules `naming.static-field-s` and `naming.private-field-underscore`, applied by spec `008-convention-naming-fields`.
- Behaviour unchanged. Build and test suite green after the rename.

## 2026-12-01 - File-scoped namespaces

- Converted 5 files to the file-scoped namespace form (`namespace X;`) and de-indented each body by one level.
- Whitespace and the namespace declaration only. No type, member, using, or preprocessor directive changed; each conversion was proven by comparing the whitespace-free token stream before and after.
- Source: `convention-violations.json` rule `layout.file-scoped-namespace`, applied by spec `009-convention-file-scoped-namespaces`. No accepted deviations.

## 2026-12-01 - One padding-rule parser and a canonical lookup value

- Added `Model_SharedLookupPrefixPaddingRule.ParseMany`, the single reader of the stored part-number padding rules. It replaces three view-level copies across Receiving and Scanner.
- Added `Model_SharedLookupValidationResult.CanonicalValue`, the "resolved unless blank, else formatted, trimmed" rule the lookup controls had duplicated.
- Source: `convention-violations.json` rule `mvvm.thin-codebehind`, applied by spec `012-convention-codebehind-thinning`.

## 2026-12-01 - Convention remediation (specs 008, 009, 011, 012, 014, 015)

- `xaml.spacing-scale`: 30 finding(s) resolved.
- `xaml.no-raw-fontsize`: 12 finding(s) resolved.
- `layout.file-scoped-namespace`: 5 finding(s) resolved.
- `mvvm.thin-codebehind`: 5 finding(s) resolved.
- `naming.static-field-s`: 4 finding(s) resolved.
- `async.no-async-void`: 1 finding(s) resolved.

- Spacing and text sizes now come from `Module_Core/Themes/TypeRamp.xaml` and
  `Module_Core/Themes/Spacing.xaml`; colours from `OverlayScrims.xaml`, `ChartPalette.xaml`, or
  `LabelArtworkPalette.xaml`. No page in this module carries a numeric size, an off-scale spacing
  value, or a colour literal.
- See `Documentation/AI-Handoff/Guardrails.md` in this module for the do and do-not list, and
  `docs/development/Application-Conventions.md` for the reasoning.

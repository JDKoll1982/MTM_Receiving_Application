<!--
[DOC-META-START]
- File Name: Change-Log.md
- Description: Dated log of changes made in this module.
- Last Updated: 2026-12-07
- Quick TOC:
  - Line 18-25: ## 2026-12-07 - Edit Mode saves only the rows that changed
  - Line 26-31: ## 2026-12-07 - Print Label and Print Mini Label at the end of the workflow
  - Line 32-37: ## 2026-12-07 - Edit Mode crash fixed: the page checkbox left the grid header
  - Line 38-44: ## 2026-12-07 - Optional Print Labels button on the finish page
  - Line 36-46: ## 2026-12-05 - Reconciliation acknowledgement gate and the batch window below 900 pixels
  - Line 41-49: ## 2026-12-04 - Batch skid edit and batch report
  - Line 50-56: ## 2026-12-04 - Date range flyout on the shared control
[DOC-META-END]
-->

# Change Log

## 2026-12-07 - Print Master Label

- New `Print Master Label` action on the completion label panel. It opens the shared master label dialog with the signed-in operator's current Receiving rows, after resolving the master label path (footer button, user key, system fallback).
- `ResetLabelDataAsync` now clears that operator's Receiving master labels after the label queue clear succeeds; its clear-everything form clears every operator's Receiving master rows. The existing Admin/Developer gate is unchanged.
- Feature: `specs/019-master-label-print`.
## 2026-12-07 - Edit Mode saves only the rows that changed

- Opening Edit Mode and pressing Save used to send every row on screen to `sp_Receiving_LabelData_Update` / `sp_Receiving_Load_Update`, so an untouched page rewrote the whole table.
- Each loaded row is now snapshotted from the fields the update procedures write. A save sends only rows whose snapshot moved, rows a batch apply marked pending, and new rows; deletes still send only the rows removed.
- A save with nothing changed reports `No changes to save.` and writes nothing. A value changed and then changed back counts as unchanged.
- The Reprint handoff now names the rows that were actually written instead of the whole filtered list.
- Tests: one edited row out of three is the only one sent, an untouched page writes nothing, and a reverted edit writes nothing.

## 2026-12-07 - Print Label and Print Mini Label at the end of the workflow

- The finish page now offers `Print Label` and `Print Mini Label` side by side, both gated on `CanPrintLabels` so they appear once the save has queued labels.
- `Print Mini Label` resolves through the same three stores as the main label: the operator's Mini Receiving footer button, `Receiving.UserLabels/MiniReceivingLabelPath`, then `Receiving.Labels.MiniReceivingLabelPath`. It previously read the system key alone, which no screen writes, so it always redirected to settings.
- `IService_ReceivingLabelPathResolver` gained `ResolveMiniAsync()`.

## 2026-12-07 - Edit Mode crash fixed: the page checkbox left the grid header

- Opening Edit Mode crashed the app with `System.NotSupportedException: Content does not support UIElement; use ContentTemplate instead.` The toolkit `DataGrid` (`CommunityToolkit.WinUI.UI.Controls` 7.1.2) assigns every column header to a `ContentControl.Content`, and WinUI 3 refuses a `UIElement` there, so the header `CheckBox` threw the first time the grid applied its template.
- The page-level tick now sits in the footer beside the pagination controls and still selects only the visible page. The checkbox column keeps an empty, unsortable header.
- No view model or test change was needed: the same `IsPageSelectionChecked` and `SelectPageAccessibleText` members serve the new position.

## 2026-12-07 - Optional Print Labels button on the finish page

- The Receiving finish page now offers a `Print Labels` button. It is optional: the labels are already queued by the time it appears, and pressing it only opens the receiving label file in LabelView so the operator can print.
- The button appears when the finish page has queued labels (`CanPrintLabels` is the complete page plus `LabelQueueSuccess`). A save whose label queue failed leaves it hidden.
- Path resolution now lives in one shared service, `Service_ReceivingLabelPathResolver`: the operator's Receiving button path, then `Receiving.UserLabels/ReceivingLabelPath`, then `Receiving.Labels.ReceivingLabelPath`. Reprint Labels and the finish page both use it, so the two cannot disagree about which file to print.
- A missing LabelView executable or label file opens the LabelView settings page instead of failing silently.
- Tests: four resolver cases, the finish-page command's open and redirect paths, and two visibility cases; the full suite is green.

## 2026-12-05 - Reconciliation acknowledgement gate and the batch window below 900 pixels

- FR-018: Save and Finish now refuses to reach storage while the selection sits outside tolerance and the acknowledgement is unticked. The check runs before any write, so no source mode (memory, label queue or history) can persist an unacknowledged out-of-tolerance batch.
- FR-017: the acknowledgement is dropped when the set of ticked skids changes, even if the totals happen to land on the same value, and it survives a refresh that leaves the comparison untouched. Select-all-matching and Clear Selection now recompute the comparison, which they never did because those rows raise no row-level change.
- FR-035: the batch window's preview lists every field, and `Only the fields that change` (on by default) trims it to the ones that move.
- FR-036: every finding shows the skids it affects, not only the sentence.
- FR-037: Apply is disabled while a blocking finding stands, and stays enabled behind the acknowledgement for a confirmation finding.
- FR-065: the batch window's field row reflows below a 900 pixel window width, stacking the toggle, the current value, the operation and the new value instead of squeezing them into fixed columns.
- The batch report and the Reprint banner name the operator, and the remaining operator-facing messages in the batch window and the hand-off come from settings keys.
- `CoreWebView2.PrintToPdfAsync` exists in the pinned Windows SDK projection and compiles with `Environment.CreatePrintSettings()`; the solution builds against it. Its runtime behaviour was not exercised in this environment, and a failed save falls back to a message that points at the print page's own Save as PDF.

## 2026-12-04 - Batch skid edit and batch report

- Edit Mode gained a selection bar (count, combined total, distinct parts and locations), a reconciliation strip with the configurable `BatchEdit.ReconciliationTolerance`, and a `Batch Edit` window that previews and applies field changes across the selection in memory only.
- A successful save publishes a session-only batch handoff to Reprint Labels: id `B-YYYYMMDD-NNN`, source and target part, skids and load identifiers, locations, selected and expected totals, variance, operator, and source mode. A failed save publishes nothing; a short save reports how many rows did not save and leaves those rows marked.
- The batch report reuses `Model_FormattedReportDocument` through the new `Service_ReceivingBatchReport` and is shown in `Dialog_Receiving_BatchReport` with print and Save as PDF.
- `Helper_PrintDocumentHtml` moved from `Module_ShipRec_Tools/Helpers` to `Module_Core/Helpers`, so one copy of the page CSS and print script serves every report; its five call sites were re-pointed.
- Save log lines now carry the batch id, so one batch's sequence can be followed in the log.
- Both open decisions were approved by the receiving owner on 2026-12-05: OD-002 (one change to `sp_Receiving_History_GetForReprint`, no schema change) and OD-003 (tolerance of 25, absolute, in the selected skids' unit, configurable).

## 2026-12-04 - Date range flyout on the shared control

- The filter-date flyout in `View_Receiving_EditMode` now hosts `Control_Shared_DateRangeFlyout` instead of its own copy of the pickers.
- The five preset buttons moved into `PresetContent` and sit in an `Auto`/`*` grid, so the row spans the popup edge to edge while each button keeps its natural width.
- The start and end boxes now stretch to the popup width and line up with the preset row and the `Apply Date Range` button; `to` stays centred between them.
- Behaviour unchanged: the same commands, labels, active-button backgrounds, and placeholders are bound, and the flyout still closes when a range is applied.

## 2026-12-01 - Private field naming

- Renamed 25 private fields to the repo naming rule: `_camelCase` for an instance field, `s_camelCase` for a static field.
- Source: `convention-violations.json` rules `naming.static-field-s` and `naming.private-field-underscore`, applied by spec `008-convention-naming-fields`.
- Behaviour unchanged. Build and test suite green after the rename.

## 2026-12-01 - File-scoped namespaces

- Converted 41 files to the file-scoped namespace form (`namespace X;`) and de-indented each body by one level.
- Whitespace and the namespace declaration only. No type, member, using, or preprocessor directive changed; each conversion was proven by comparing the whitespace-free token stream before and after.
- Source: `convention-violations.json` rule `layout.file-scoped-namespace`, applied by spec `009-convention-file-scoped-namespaces`. No accepted deviations.

## 2026-12-01 - Removed three dead members

- Deleted `ViewModel_Receiving_EditMode.CanReprintFromHistory` and `TryLoadFromDefaultLabelDataAsync`, neither of which had a caller.
- Deleted the `_currentLabelDataPath` field, which only the removed method read.
- Deleted `ViewModel_Settings_Receiving_UserPreferences.ReplaceVendorVariableMappings` and `DeserializeVendorVariableMappings`, plus `CreateDefaultVendorVariableMapping` which only the latter used.
- Source: `cleanup-findings.json` `unused-member` rows, applied by spec `010-convention-dead-code-removal`.

## 2026-12-01 - Six async void conversions - Module_Receiving part

- Converted `ViewModel_Receiving_POEntry.InitializeAsync` from `async void` to `async Task`. Its one caller is the constructor, which now discards explicitly with `_ = InitializeAsync();`; the method keeps its own `catch`, so nothing escapes to the synchronization context.
- Source: `convention-violations.json` rule `async.no-async-void`, applied by spec `011-convention-async-void`.

## 2026-12-01 - Part-number rules moved out of view code

- Moved the canonical PO-number rule out of `View_Receiving_ManualEntry` into `Helper_ReceivingPoNumber.FormatCanonical`, with tests for the zero-padding, the `PO-`/`PO` prefix, the blanket `B` suffix, and the unrecognised shapes.
- Moved the part-padding settings load out of `View_Receiving_EditMode`, `View_Receiving_POEntry` and `View_Receiving_ManualEntry` into the view models, which now call the one shared parser.
- Replaced the duplicated "resolved value unless blank, else formatted, trimmed" rule in the edit-mode lookup handlers with `Model_SharedLookupValidationResult.CanonicalValue`.
- Source: `convention-violations.json` rule `mvvm.thin-codebehind`, applied by spec `012-convention-codebehind-thinning`.


## 2026-12-01 - Convention remediation (specs 008, 009, 011, 012, 014, 015, 016)

- `xaml.spacing-scale`: 92 finding(s) resolved.
- `xaml.no-raw-fontsize`: 49 finding(s) resolved.
- `layout.file-scoped-namespace`: 41 finding(s) resolved.
- `naming.static-field-s`: 25 finding(s) resolved.
- `mvvm.thin-codebehind`: 14 finding(s) resolved.
- `async.no-async-void`: 2 finding(s) resolved.
- `xaml.themeresource-colours`: 1 finding(s) resolved.

- Spacing and text sizes now come from `Module_Core/Themes/TypeRamp.xaml` and
  `Module_Core/Themes/Spacing.xaml`; colours from `OverlayScrims.xaml`, `ChartPalette.xaml`, or
  `LabelArtworkPalette.xaml`. No page in this module carries a numeric size, an off-scale spacing
  value, or a colour literal.
- See `Documentation/AI-Handoff/Guardrails.md` in this module for the do and do-not list, and
  `docs/development/Application-Conventions.md` for the reasoning.

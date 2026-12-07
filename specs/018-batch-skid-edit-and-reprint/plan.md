# Implementation Plan: Batch Skid Edit and Batch Reprint

## Scale note

This change reaches twenty-eight files across five areas: Receiving Edit Mode, the new batch edit
window, the Reprint module, the shared reprint models in Module_Core, and one stored procedure.
Watch three seams in particular: the boundary where selection stops and pending change begins, the
boundary where in-memory apply stops and `SaveAsync` starts, and the boundary where a batch is handed
to Reprint and the history query can no longer find it.

## Summary

A receiving operator gathers several skids, checks the total against the transfer paperwork, changes
the same fields across all of them in memory, and then hands the saved batch to Reprint Labels for a
one-click reprint and a printable record. Selection stays on `Model_ReceivingLoad.IsSelected` and the
batch window writes only into rows already held in memory, so `SaveAsync` persists exactly what it
persists today and no stored write happens before Save and Finish. Reprint gains a session-only batch
handoff, two recency filters, and the Location and Heat/Lot columns, all of which ride on one approved
change to `sp_Receiving_History_GetForReprint` with no schema change. The batch report reuses
`Model_FormattedReportDocument` and the existing WebView2 preview path for printing and PDF, so no
new package enters the build.

## Project Structure

```text
Module_Receiving/
  Views/View_Receiving_EditMode.xaml            selection bar, page checkbox in the footer, Extended grid
  Views/View_Receiving_EditMode.xaml.cs         hosts the batch edit and report dialogs
  ViewModels/ViewModel_Receiving_EditMode.cs    selection truth, reconciliation, handoff on save
  ViewModels/ViewModel_Receiving_BatchEdit.cs   dialog state, field toggles, findings, apply
  Dialogs/Dialog_Receiving_BatchEdit.xaml       modal overlay declared by the spec
  Dialogs/Dialog_Receiving_BatchReport.xaml     WebView2 preview with print and PDF
  Models/Model_ReceivingBatchEditField.cs       one row per editable field
  Models/Model_ReceivingBatchFinding.cs         one validation finding with its severity
  Models/Model_ReceivingBatchEditResult.cs      applied rows, per-skid before and after
  Helpers/Helper_ReceivingBatchId.cs            B-YYYYMMDD-NNN minting
  Contracts/IService_ReceivingBatchReport.cs    report document and PDF contract
  Services/Service_ReceivingBatchReport.cs      builds the document from the handoff
  Settings/ReceivingSettingsKeys.cs             tolerance key plus batch and report UiText keys
  Settings/ReceivingSettingsDefaults.cs         tolerance default of 25
  Data/Dao_ReceivingLoad.cs                     maps the new reprint columns
Module_Reprint/
  ViewModels/ViewModel_Reprint_ModuleBase.cs    recency filters, batch filter, banner, queue loop
  ViewModels/ViewModel_Reprint_Receiving.cs     Location and Heat/Lot search options
  Views/View_Reprint_ModulePage.xaml            batch banner and Print Batch footer
  Views/View_Reprint_ModulePage.xaml.cs         confirmation, progress, summary, retry
  Settings/ReprintSettingsKeys.cs               batch and confirmation UiText keys
Module_Core/
  Models/Reprint/Model_ReprintBatchHandoff.cs   session-only batch reference
  Models/Reprint/Model_ReprintHistoryRow.cs     gains Location, HeatLot, QueuedBy, QueuedAt
  Contracts/Services/IService_ReprintBatchHandoff.cs   Set, Current, HandoffChanged, Clear
  Services/Service_ReprintBatchHandoff.cs       singleton session holder
  Helpers/Helper_PrintDocumentHtml.cs           moved here from Module_ShipRec_Tools
Database/Database_Deployment/Sql_Files/StoredProcedures/Receiving/
  sp_Receiving_History_GetForReprint.sql        Location, location search, write time, queue owner
Infrastructure/DependencyInjection/
  ModuleServicesExtensions.cs                   registrations for the new services and view models
MTM_Receiving_Application.Tests/Unit/
  Module_Receiving/BatchEdit/                   field application, findings, reconciliation, ids
  Module_Reprint/BatchHandoff/                  batch filter, recency, queue bucketing
```

**Structure Decision**: everything lands in the module that already owns the surface. Shared reprint
state goes to `Module_Core` because `Module_Reprint` already depends on `Module_Receiving`, so putting
the handoff there would invert that direction. `Helper_PrintDocumentHtml` moves to `Module_Core`
because it depends only on `Model_FormattedReportDocument` and both ShipRec Tools and Receiving need
it.

## Call paths

```calls selection and the summary bar
  EditModeDataGrid @ Module_Receiving/Views/View_Receiving_EditMode.xaml:385
~   Load_PropertyChanged @ Module_Receiving/ViewModels/ViewModel_Receiving_EditMode.cs:1243
~   FilterAndPaginate @ Module_Receiving/ViewModels/ViewModel_Receiving_EditMode.cs:1481
+   RecomputeSelectionSummary @ Module_Receiving/ViewModels/ViewModel_Receiving_EditMode.cs:1481
+   ShowBatchEditDialogAsync @ Module_Receiving/Views/View_Receiving_EditMode.xaml.cs:318
```
note: selection is read from `IsSelected` on every row in the full load collection, never from the grid.

```calls apply in memory, then save
+ ViewModel_Receiving_BatchEdit.ApplyAsync **new** @ Module_Receiving/ViewModels/ViewModel_Receiving_BatchEdit.cs
+   ResolvePartAsync @ Module_Core/Contracts/Services/IService_InforVisual.cs:37
+   IsRestrictedPart @ Module_Receiving/Contracts/IService_QualityHoldWarning.cs:26
~   SaveAsync @ Module_Receiving/ViewModels/ViewModel_Receiving_EditMode.cs:2110
+   Set **new** @ Module_Core/Contracts/Services/IService_ReprintBatchHandoff.cs
```
note: `SaveAsync` keeps its source-mode meaning; only the returned count is compared against the request.

```calls reprint batch filter, then queue
  View_Reprint_ModulePage @ Module_Reprint/Views/View_Reprint_ModulePage.xaml.cs:20
~   BuildSearchByOptions @ Module_Reprint/ViewModels/ViewModel_Reprint_Receiving.cs:41
+   ApplyBatchFilter @ Module_Reprint/ViewModels/ViewModel_Reprint_ModuleBase.cs:245
~   ReprintAsync @ Module_Reprint/ViewModels/ViewModel_Reprint_ModuleBase.cs:245
~   MapReprintHistoryRow @ Module_Receiving/Data/Dao_ReceivingLoad.cs:460
~   sp_Receiving_History_GetForReprint @ Database/Database_Deployment/Sql_Files/StoredProcedures/Receiving/sp_Receiving_History_GetForReprint.sql:1
```
note: the procedure change is gated on owner approval; nothing else in this path touches storage.

## States

```states a batch from tick to queued
Selecting: Skids are ticked and the bar shows count and total. (start) shows receiving
Editing: The batch window is open and findings are running. shows batchedit
Applied: Changes sit on the in-memory rows and nothing is stored.
Saved: Rows are persisted and the handoff now holds the batch.
Partial save: Fewer rows persisted than requested and the rest stay marked. (final)
Queued: Every label was queued and the label opened. (final)
Queue partial: Some rows queued and the failed rows stay ticked for retry.
Cleared: The selection or the applied change is dropped with no write. (final)
Selecting -> Editing: Batch Edit...
Editing -> Applied: Apply
Editing -> Cleared: Cancel
Applied -> Saved: Save and Finish
Applied -> Cleared: refresh or reload
Saved -> Partial save: Save returns fewer rows
Saved -> Queued: Print Batch
Saved -> Queue partial: Print Batch that fails a row
Queue partial -> Queue partial: retry the failed rows
grid:
Selecting | Editing | Applied | Saved
Partial save | Queued | Queue partial | Cleared
. | . | . | .
```
note: clearing the selection from any state after Applied is the same discard, so it is drawn once.

## Screens

```screen receiving Receiving Edit Mode
title: Receiving · Edit Mode
row:
  text: 3 skids selected · 136,500 lb (new) (1)
  field: Expected total (new) (2)
  chip: Short by 18,040 lb (new) (3)
  button: Batch Edit… (new)
  button: Print Report (new)
  button: Reprint Labels (new)
  button: Clear (new)
row:
  field: Grid accepts a ticked run and single toggles (changed) (4)
  field: Header checkbox marks the visible page only (changed)
  list: Mixed values read as (mixed — 3 values), blank reads as (blank) (new) (5)
```
1: **Announced.** The count and total are announced when the count changes.
2: **Never rewritten.** The app never changes the typed expected total.
3: **One warning.** Out of tolerance reads the same until it is acknowledged.
4: **Distinct rows.** A selected row and a pending change row are never styled alike.
5: **Exact strings.** These are the spec's literals, read from settings keys.

```screen batchedit Batch Edit
title: Batch Edit (new)
row:
  text: Applying to Memory, Current Labels, or History (new) (1)
  list: Part ID | Heat / Lot | Location | Weight / Quantity | Packages per load | Package type | PO number | User-set variable | Customer variable (new) (2)
row:
  text: Validation pane lists every finding and names its rows (new) (3)
  list: Preview shows every before and after value per skid (new)
  button: Apply to 3 skids (new) (4)
  button: Cancel (new)
```
1: **Named source.** The line repeats the Edit Mode source so the operator knows what is overwritten.
2: **Toggles.** Each field carries its own apply toggle; PO number starts off.
3: **Severity first.** Block disables Apply; Confirm gates it behind one acknowledgement.
4: **Keyboard.** The whole window is operable without a pointer and fits under 900 pixels.

## Constitution Check

Phase 0 gate and Phase 1 re-check, against `.specify/memory/constitution.md` version 1.0.0.

| Principle | Assessment | Why |
| --- | --- | --- |
| I. MVVM and View Purity | PASS | The new dialog and report views use compiled bindings only, the view models are partial and inherit `ViewModel_Shared_Base`, and code-behind is limited to hosting `ContentDialog` and WebView2, which is the existing pattern in `Dialog_DunnageBookPreview`. |
| II. Data Access Integrity | PASS | The only storage change is the approved `sp_Receiving_History_GetForReprint` edit. Reads of Infor Visual go through the read-only `IService_InforVisual`, and `Dao_ReceivingLoad` stays instance-based returning `Model_Dao_Result`. |
| III. CQRS + Mediator First | JUSTIFIED VIOLATION | The batch apply and save path continues through the existing service and `SaveAsync` path rather than a new MediatR command. See Complexity Tracking. |
| IV. Dependency Injection and Modular Boundaries | PASS | New services and view models register in `Infrastructure/DependencyInjection/ModuleServicesExtensions.cs`; shared reprint state sits in `Module_Core` so `Module_Reprint` keeps its existing one-way dependency on `Module_Receiving`. |
| V. Validation, Errors, and Structured Logging | PASS | Findings carry the severity model from `Proposed_Validation_Safeguards.md`, escalate through `IService_ErrorHandler`, and log with the batch id. Findings are row-set findings, not command input, so FluentValidation is not the right tool here. |
| VI. Security and Session Discipline | PASS | Ownership visibility rules are untouched and re-checked at apply. No secret or connection string is added. Infor Visual remains read-only. |
| VII. Library-First Reuse | PASS | No new package. The work reuses `Control_Shared_TypedLookupTextBox`, `IService_InforVisual`, `IService_QualityHoldWarning`, `Model_FormattedReportDocument` and WebView2's own PDF export. |

### Complexity Tracking

| Violation | Why needed | Simpler alternative rejected |
| --- | --- | --- |
| Batch apply and save do not become a MediatR command | FR-041 requires the batch save to be the same save the app already uses, with unchanged source-mode meaning, so a command and handler would become a second save path beside `SaveAsync` and the two would drift. | A `SaveBatchCommand` wrapping `SaveAsync` was rejected: it adds a layer with one caller and a second definition of what saving means in each source mode. |

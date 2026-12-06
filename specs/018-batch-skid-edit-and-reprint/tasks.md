# Tasks: Batch Skid Edit and Batch Reprint

**Spec**: `specs/018-batch-skid-edit-and-reprint/spec.md`

**Plan**: `specs/018-batch-skid-edit-and-reprint/plan.md`

## Scale note

This change reaches 28 files across five areas: Receiving Edit Mode, the new batch edit window, the
Reprint module, the shared reprint models in `Module_Core`, and one stored procedure. Watch three
seams as you read: where selection stops and pending change begins, where in-memory apply stops and
`SaveAsync` starts, and where a saved batch is handed to Reprint and the history query can no longer
find it.

## File ownership

Every path below appears in exactly one phase. Two files carry a requirement from a neighbouring
story, and the task that owns them says so: `View_Reprint_ModulePage.xaml` (US4) also lands the
Location and Heat/Lot columns of FR-051, and `ViewModel_Receiving_EditMode.cs` (US1) declares the
partial seams that US3, US4 and US6 implement in their own files.

| Phase | Paths |
| --- | --- |
| Setup | none (records only) |
| Foundational | `Module_Core/Models/Reprint/Model_ReprintBatchHandoff.cs`, `Module_Core/Contracts/Services/IService_ReprintBatchHandoff.cs`, `Module_Core/Services/Service_ReprintBatchHandoff.cs`, `Module_Core/Models/Reprint/Model_ReprintHistoryRow.cs`, `Module_Reprint/Models/Model_ReprintSelectableRow.cs`, `Module_Receiving/Models/Model_ReceivingBatchEditField.cs`, `Module_Receiving/Models/Model_ReceivingBatchFinding.cs`, `Module_Receiving/Models/Model_ReceivingBatchEditResult.cs`, `Module_Receiving/Models/Model_ReceivingBatchRowPreview.cs`, `Module_Receiving/Models/Model_ReceivingBatchSelectionSummary.cs`, `Module_Receiving/Models/Model_ReceivingBatchReconciliation.cs`, `Module_Receiving/Helpers/Helper_ReceivingBatchSelection.cs`, `Module_Receiving/Helpers/Helper_ReceivingBatchReconciliation.cs`, `Module_Receiving/Helpers/Helper_ReceivingBatchId.cs`, `Module_Receiving/Settings/ReceivingSettingsKeys.cs`, `Module_Receiving/Settings/ReceivingSettingsDefaults.cs`, `Module_Reprint/Settings/ReprintSettingsKeys.cs`, `Infrastructure/DependencyInjection/ModuleServicesExtensions.cs`, plus retirement of `Module_Receiving/Models/Model_EditModeBatchField.cs` and `Module_Receiving/Helpers/Helper_ReceivingEditModeBatchValue.cs` |
| US2 | `Module_Receiving/Helpers/Helper_ReceivingBatchAcknowledgement.cs`, `Module_Receiving/ViewModels/ViewModel_Receiving_EditMode.Reconciliation.cs`, `Module_Receiving/Views/Control_Receiving_ReconciliationStrip.xaml` and `.xaml.cs` |
| US1 | `Module_Receiving/Models/Model_ReceivingLoad.cs`, `Module_Receiving/ViewModels/ViewModel_Receiving_EditMode.cs`, `Module_Receiving/ViewModels/ViewModel_Receiving_EditMode.Selection.cs`, `Module_Receiving/Views/View_Receiving_EditMode.xaml` and `.xaml.cs`, `Module_Receiving/Dialogs/Dialog_Receiving_SelectAllMatching.xaml` and `.xaml.cs` |
| US3 | `Module_Receiving/ViewModels/ViewModel_Receiving_BatchEdit.cs`, `Module_Receiving/ViewModels/ViewModel_Receiving_EditMode.BatchEditDialog.cs`, `Module_Receiving/Dialogs/Dialog_Receiving_BatchEdit.xaml` and `.xaml.cs` |
| US4 | `Module_Receiving/ViewModels/ViewModel_Receiving_EditMode.BatchHandoff.cs`, `Module_Reprint/ViewModels/ViewModel_Reprint_ModuleBase.cs`, `Module_Reprint/Views/View_Reprint_ModulePage.xaml` and `.xaml.cs` |
| US5 | `Database/Database_Deployment/Sql_Files/StoredProcedures/Receiving/sp_Receiving_History_GetForReprint.sql`, `Module_Receiving/Data/Dao_ReceivingLoad.cs`, `Module_Reprint/ViewModels/ViewModel_Reprint_Receiving.cs`, `Module_Reprint/ViewModels/ViewModel_Reprint_ModuleBase.Recency.cs` |
| US6 | `Module_Core/Helpers/Helper_PrintDocumentHtml.cs`, the five `Module_ShipRec_Tools` call sites, `Module_Receiving/Contracts/IService_ReceivingBatchReport.cs`, `Module_Receiving/Services/Service_ReceivingBatchReport.cs`, `Module_Receiving/ViewModels/ViewModel_Receiving_BatchReport.cs`, `Module_Receiving/ViewModels/ViewModel_Receiving_EditMode.BatchReport.cs`, `Module_Receiving/Dialogs/Dialog_Receiving_BatchReport.xaml` and `.xaml.cs` |
| Polish | `docs/features/receiving/batch-skid-editing-and-label-reprints.md`, `Module_Receiving/Documentation/`, `Module_Reprint/Documentation/`, `docs/development/App-Wide-View-Modal-Audit-Checklist.md` |

## Blocking gates

- **OD-002 (T001) is APPROVED by the receiving owner** (recorded 2026-12-05). The approval covers one
  change to `sp_Receiving_History_GetForReprint.sql` only: the `location` projection, the
  `location` search branch, the `receiving_history.created_at` projection for recency, and the queue
  row's `user_id` and `created_at` projected as `queued_by` and `queued_at`. No schema change, no
  other procedure, and no new parameter, index or table is approved. Nothing else in this feature
  touches storage.
- **OD-003 (T002) is CONFIRMED by the receiving owner** (recorded 2026-12-05). The reconciliation
  tolerance ships as 25, absolute, in the selected skids' weight or quantity unit, behind
  `ReceivingSettingsKeys.BatchEdit.ReconciliationTolerance`, and stays configurable.
- **Plan risk 3** (`CoreWebView2.PrintToPdfAsync`) is verified at the first build in T054; the
  fallback is the print page's own Save as PDF.

## Phase 1: Setup

- [x] **T001** [GATE] Obtain and record explicit owner approval for the single stored procedure change to
      `sp_Receiving_History_GetForReprint`: the Location projection, the `location` search branch, the
      history write time, and the queue owner and time. Blocks T045. Nothing else may be blocked on it and
      no other procedure may change. · spec Open Decisions, OD-002 (record only, no code)

- [x] **T002** [GATE] Record that the reconciliation tolerance ships as the configurable setting
      `ReceivingSettingsKeys.BatchEdit.ReconciliationTolerance` with default `25` in the selected skids'
      weight or quantity unit, compared on the absolute variance, and that OD-003 stays open pending the
      receiving owner's confirmation of the value and unit.
      · spec Open Decisions, OD-003 (record only, no code)

- [x] **T003** Read `docs/specs/BatchSkidEdit_UX_Specification.md`,
      `docs/specs/BatchReprint_Automation_Spec.md`, `Module_Receiving/Proposed_UI_Changes.xaml.md` and
      `Module_Shared/Proposed_Validation_Safeguards.md` against `spec.md`. If any literal, editable field,
      severity or source-mode name disagrees with the spec, stop and record a concern instead of
      implementing the disagreement. · no code file (decision only)

## Phase 2: Foundational

Blocks every story. No user-story work begins until this phase is done.

**Wave 1 — independent (different files):**

- [x] **T004** [P] Add `Module_Core/Models/Reprint/Model_ReprintBatchHandoff.cs` with the pinned members
      `BatchId`, `SourceModule`, `SourcePartId`, `TargetPartId`, `AffectedHistoryIds`, `AffectedLocations`,
      `SelectedTotal`, `ExpectedTotal`, `Variance`, `CreatedUtc`, `CreatedByUserId`, plus `AffectedLoadIds`
      (FR-044) and `SourceMode` (FR-059) beside them. Rename and recase nothing.
      · `Module_Core/Models/Reprint/Model_ReprintBatchHandoff.cs`

- [x] **T005** [P] Add `Module_Core/Contracts/Services/IService_ReprintBatchHandoff.cs` with exactly `Set`,
      `Current`, `HandoffChanged` and `Clear`.
      · `Module_Core/Contracts/Services/IService_ReprintBatchHandoff.cs`

- [x] **T006** [P] Implement `Module_Core/Services/Service_ReprintBatchHandoff.cs` as a session-only,
      thread-safe holder: `Current` is the most recent batch, a second `Set` replaces it, `Clear` empties
      it, and nothing is persisted (FR-045, FR-046).
      · `Module_Core/Services/Service_ReprintBatchHandoff.cs`

- [x] **T007** [P] Add the tolerance key and every operator-facing string this feature needs to
      `ReceivingSettingsKeys.UiText` and `ReceivingSettingsDefaults.StringDefaults`: the bar, the
      reconciliation strip, the batch window, the Print Batch confirmation and the report. Add
      `ReceivingSettingsKeys.BatchEdit.ReconciliationTolerance` with default `25`. Use the spec's exact
      literals `Batch Edit…`, `Print Report`, `Reprint Labels`, `Clear`, `Expected total`,
      `does not balance`, `(mixed — 3 values)`, `(blank)`, `Nothing Entered`, and the three source-mode
      names (FR-061).
      · `Module_Receiving/Settings/ReceivingSettingsKeys.cs`, `Module_Receiving/Settings/ReceivingSettingsDefaults.cs`

- [x] **T008** [P] Add the Reprint string keys and defaults for `Current batch (3)`,
      `Recently modified · 24h`, `Recently modified · 7d`, `Clear batch filter`, `Print Batch (3)`, the
      queued, already-queued and failed summary labels, and the queue-anyway action (FR-061).
      · `Module_Reprint/Settings/ReprintSettingsKeys.cs`

- [x] **T009** [P] Make `Model_ReceivingBatchEditField` the single field catalogue: one row per field with
      `FieldKey` (PartId, HeatLot, Location, WeightQuantity, PackagesPerLoad, PackageType, PoNumber,
      UserSetVariable, CustomerVariable), `Header`, `IsOverridden`, `Operation` (Set, Add, Subtract,
      ScaleBy, Distribute), `OperationValue`, `CurrentValueText`, `DistinctValueCount`, `NewValueText`,
      `IsValidationInProgress` and `Findings`. Fold the type-read logic of
      `Helper_ReceivingEditModeBatchValue` into it, re-point the existing batch panel in
      `ViewModel_Receiving_EditMode`, then delete `Model_EditModeBatchField.cs` and
      `Helper_ReceivingEditModeBatchValue.cs` so two field catalogues never coexist. PO number starts off
      (FR-024, FR-026, FR-034). · `Module_Receiving/Models/Model_ReceivingBatchEditField.cs`
      (retires `Model_EditModeBatchField.cs` and `Helper_ReceivingEditModeBatchValue.cs`)

- [x] **T010** [P] Add `Module_Receiving/Models/Model_ReceivingBatchFinding.cs` with `Severity` (Block,
      Confirm, Warn, Info), `FieldKey`, `MessageKey`, `Message`, `AffectedLoadNumbers` and `IsAcknowledged`
      (FR-036, FR-037). · `Module_Receiving/Models/Model_ReceivingBatchFinding.cs`

- [x] **T011** [P] Add `Model_ReceivingBatchEditResult.cs` (applied rows, per-skid before and after) and
      `Model_ReceivingBatchRowPreview.cs` (`LoadNumber`, `Location`, one change entry per overridden field
      with before, after and whether it changes) so preview and apply share one evaluation (FR-035).
      · `Module_Receiving/Models/Model_ReceivingBatchEditResult.cs`,
      `Module_Receiving/Models/Model_ReceivingBatchRowPreview.cs`

- [x] **T012** [P] Add `Model_ReceivingBatchSelectionSummary.cs` (count, combined total, distinct parts,
      distinct locations, distinct-value counts per field) and the pure `Helper_ReceivingBatchSelection.cs`
      that builds it from the full load collection, so off-page selections count and a zero-weight skid
      contributes zero (FR-002, FR-010, FR-011).
      · `Module_Receiving/Models/Model_ReceivingBatchSelectionSummary.cs`,
      `Module_Receiving/Helpers/Helper_ReceivingBatchSelection.cs`

- [x] **T013** [P] Add `Model_ReceivingBatchReconciliation.cs` (`SelectedTotal`, `ExpectedTotal`,
      `Variance`, `BalanceState`, `Tolerance`, `IsAcknowledged`) and the pure
      `Helper_ReceivingBatchReconciliation.cs` that computes `SelectedTotal - ExpectedTotal`, reads Neutral
      with no expected total, and reads WithinTolerance on the boundary (FR-015 to FR-017, FR-021).
      · `Module_Receiving/Models/Model_ReceivingBatchReconciliation.cs`,
      `Module_Receiving/Helpers/Helper_ReceivingBatchReconciliation.cs`

- [x] **T014** [P] Add `Module_Receiving/Helpers/Helper_ReceivingBatchId.cs` formatting `B-YYYYMMDD-NNN`
      from a local date and a session-wide daily counter that restarts when the date changes.
      · `Module_Receiving/Helpers/Helper_ReceivingBatchId.cs`

- [x] **T015** [P] Extend `Model_ReprintHistoryRow` with `Location`, `HeatLot`, `QueuedBy` and `QueuedAt`,
      leaving `HistoryId`, `RecordDate`, `Part`, `Quantity`, `Reference`, `HeatShapeCode`,
      `HeatColorCode` and `AlreadyQueued` unchanged. Add the matching passthroughs plus
      `ShowLocationColumn` and `ShowHeatLotColumn` to `Model_ReprintSelectableRow` without touching
      `CanSelect`. · `Module_Core/Models/Reprint/Model_ReprintHistoryRow.cs`,
      `Module_Reprint/Models/Model_ReprintSelectableRow.cs`

**⟶ Wait for Wave 1 to finish, then:**

- [x] **T016** Register `IService_ReprintBatchHandoff` as a singleton in
      `Infrastructure/DependencyInjection/ModuleServicesExtensions.cs`. This is the only composition-root
      edit for the feature: every other new type is built by its single caller from dependencies already
      registered. · `Infrastructure/DependencyInjection/ModuleServicesExtensions.cs`

- [x] **T017** [P] Unit-test the foundational pure helpers: `Helper_ReceivingBatchId` (pattern, day
      rollover, uniqueness), `Helper_ReceivingBatchSelection` (count, total, distinct parts and locations,
      zero-weight skid, off-page rows) and `Helper_ReceivingBatchReconciliation` (signed variance, neutral,
      within tolerance, exactly on tolerance). Names read `Method_ShouldResult_WhenCondition`.
      · `MTM_Receiving_Application.Tests/Unit/Module_Receiving/Helpers/Helper_ReceivingBatchIdTests.cs`,
      `.../Helper_ReceivingBatchSelectionTests.cs`, `.../Helper_ReceivingBatchReconciliationTests.cs`

- [x] **T018** [P] Unit-test `Service_ReprintBatchHandoff`: `Current` is empty at start, `Set` raises
      `HandoffChanged`, a second `Set` replaces the first, and `Clear` empties it (FR-045).
      · `MTM_Receiving_Application.Tests/Unit/Module_Core/Services/Service_ReprintBatchHandoffTests.cs`

## Phase 3: User Story 2 - Check the selection against the paperwork (P1)

Files: `Module_Receiving/Helpers/Helper_ReceivingBatchAcknowledgement.cs`,
`Module_Receiving/ViewModels/ViewModel_Receiving_EditMode.Reconciliation.cs`,
`Module_Receiving/Views/Control_Receiving_ReconciliationStrip.xaml` and `.xaml.cs`

Ordered before US1 because the strip is a self-contained control that US1's selection bar hosts, and a
bar cannot reference a control that does not exist yet. Both stories are P1, so this is a
file-dependency ordering, not a priority change.

### Tests

**Wave 1 — independent (different files):**

- [x] **T019** [P] [US2] Unit-test reconciliation through the view model's public surface: entering an
      expected total surfaces selected total, expected total, signed variance and balance state before the
      operator leaves the field (FR-015); zero variance reads Balanced; a variance inside tolerance and one
      exactly on the tolerance read WithinTolerance and block nothing (FR-017); an outside-tolerance value
      reads Over or Short and demands one acknowledgement (FR-018); no expected total reads Neutral and
      blocks nothing (FR-016); the entered expected total is never rewritten when the selection changes
      (FR-019) and the acknowledgement is discarded when the selection or the total changes.
      · `MTM_Receiving_Application.Tests/Unit/Module_Receiving/ViewModels/ViewModel_Receiving_EditModeReconciliationTests.cs`

- [x] **T020** [P] [US2] Unit-test `Helper_ReceivingBatchAcknowledgement`: one acknowledgement clears every
      Confirm finding of the batch; a Block finding survives acknowledgement and still blocks; a selection
      change or an expected-total change discards the acknowledgement (FR-018, FR-020, FR-037).
      · `MTM_Receiving_Application.Tests/Unit/Module_Receiving/Helpers/Helper_ReceivingBatchAcknowledgementTests.cs`

**⟶ Wait for Wave 1 to fail, then:**

### Implementation

**Wave 1 — independent (different files):**

- [x] **T021** [P] [US2] Add `Helper_ReceivingBatchAcknowledgement.cs`: holds which Confirm findings have
      been acknowledged for one batch, is invalidated by a selection or expected-total change, and never
      downgrades a Block. · `Module_Receiving/Helpers/Helper_ReceivingBatchAcknowledgement.cs`

**⟶ Wait for Wave 1 to finish, then:**

- [x] **T022** [US2] Add `ViewModel_Receiving_EditMode.Reconciliation.cs` as a partial of the existing view
      model: expose the `Reconciliation` state built by `Helper_ReceivingBatchReconciliation` from the
      full load collection, accept the expected total as text without rewriting it, recompute on every
      selection change, read the tolerance through `IService_ReceivingSettings.GetIntAsync`, and discard
      the acknowledgement on any change (FR-014 to FR-021).
      · `Module_Receiving/ViewModels/ViewModel_Receiving_EditMode.Reconciliation.cs`

**⟶ Wait for T022 to finish, then:**

- [x] **T023** [US2] Build `Control_Receiving_ReconciliationStrip.xaml` and its code-behind: expected total
      field, selected total, signed variance, balance chip, the outside-tolerance warning and its single
      acknowledgement, all text from settings keys, compiled bindings only, announced when the balance
      state changes, controls named for a screen reader and at least 40 pixels tall (FR-015, FR-018,
      FR-065). · `Module_Receiving/Views/Control_Receiving_ReconciliationStrip.xaml`,
      `Module_Receiving/Views/Control_Receiving_ReconciliationStrip.xaml.cs`

**Checkpoint**: reconciliation state, its rules and its strip are complete and independently verified.
The strip is hosted by the selection bar in US1, and its acknowledgement gates apply in the batch
window in US3.

## Phase 4: User Story 1 - Select many skids and see what the selection holds (P1)

Files: `Module_Receiving/Models/Model_ReceivingLoad.cs`,
`Module_Receiving/ViewModels/ViewModel_Receiving_EditMode.cs`,
`Module_Receiving/ViewModels/ViewModel_Receiving_EditMode.Selection.cs`,
`Module_Receiving/Views/View_Receiving_EditMode.xaml` and `.xaml.cs`,
`Module_Receiving/Dialogs/Dialog_Receiving_SelectAllMatching.xaml` and `.xaml.cs`

### Tests

**Wave 1 — independent (different files):**

- [x] **T024** [P] [US1] Unit-test selection mechanics: `IsSelected` survives paging forward and back and
      the count still includes off-page rows (FR-002); the header checkbox marks the visible page only
      (FR-003); a filter change clears a now-hidden selection instead of changing it invisibly (FR-008); a
      refresh or reload clears the selection (FR-006); removing a selected skid removes it from the
      selection (FR-007); a row owned by another user is neither visible nor selectable (FR-005).
      · `MTM_Receiving_Application.Tests/Unit/Module_Receiving/ViewModels/ViewModel_Receiving_EditModeSelectionTests.cs`

- [x] **T025** [P] [US1] Unit-test the summary surface: the bar appears with one or more selected skids
      (FR-009); it shows the count and combined weight, with a zero-weight skid counted and contributing
      zero (FR-010); distinct parts and locations render as the value when there is one and as a count
      when there are several (FR-011); the select-all-matching action states how many rows it will add
      before it adds them (FR-003, FR-004); a selected row and a pending-change row are distinct states
      (FR-013). · `MTM_Receiving_Application.Tests/Unit/Module_Receiving/ViewModels/ViewModel_Receiving_EditModeSelectionSummaryTests.cs`

**⟶ Wait for Wave 1 to fail, then:**

### Implementation

**Wave 1 — independent (different files):**

- [x] **T026** [P] [US1] Add `HasPendingBatchChange` to `Model_ReceivingLoad` as memory-only state, set by
      Apply and cleared only on a row the save actually persisted. Leave `IsSelected` as the only
      selection truth. · `Module_Receiving/Models/Model_ReceivingLoad.cs`

- [x] **T027** [P] [US1] Add `ViewModel_Receiving_EditMode.Selection.cs` as a partial: read selection from
      the full load collection, expose the `SelectionSummary` from `Helper_ReceivingBatchSelection`, expose
      the select-all-matching count and the clear-selection action, and keep every entry point writing
      `IsSelected` through this one routine (FR-001 to FR-004, FR-009 to FR-012).
      · `Module_Receiving/ViewModels/ViewModel_Receiving_EditMode.Selection.cs`

- [x] **T028** [P] [US1] Build `Dialog_Receiving_SelectAllMatching.xaml` and its code-behind: states the
      number of rows the action will add, names the current filter, and confirms or cancels, with all text
      from settings keys (FR-003, FR-004).
      · `Module_Receiving/Dialogs/Dialog_Receiving_SelectAllMatching.xaml`,
      `Module_Receiving/Dialogs/Dialog_Receiving_SelectAllMatching.xaml.cs`

**⟶ Wait for Wave 1 to finish, then:**

- [x] **T029** [US1] Edit `ViewModel_Receiving_EditMode.cs`: call the selection summary from the existing
      `Load_PropertyChanged` hook, clear the selection on refresh, reload and filter change, and declare
      the three partial seams later phases implement, each with a `partial void` declaration and one call
      site: `OnBatchEditRequested()` (US3), `OnBatchSaveCompleted(...)` (US4, called after `SaveAsync`
      returns) and `OnPrintReportRequested()` (US6). Accept `IService_ReprintBatchHandoff` in the
      constructor and hold it in a field the save seam uses. Keep `SaveAsync`'s source-mode meaning
      unchanged. · `Module_Receiving/ViewModels/ViewModel_Receiving_EditMode.cs`

**⟶ Wait for T029 to finish, then:**

- [x] **T030** [US1] Edit `View_Receiving_EditMode.xaml` and its code-behind: `EditModeDataGrid` becomes
      `SelectionMode="Extended"`; the header checkbox marks the visible page only; shift-click and
      ctrl-click end up writing `IsSelected`; a selection bar sits between the toolbar and the grid and
      hosts `Control_Receiving_ReconciliationStrip`; the bar carries `Batch Edit…`, `Print Report`,
      `Reprint Labels`, `Remove` and `Clear`, disabling any that cannot safely apply; the
      pending-change row style differs from the selected row style; the count is announced when it
      changes. Code-behind holds only the generic dialog presenter and the grid selection mirror, no
      business logic (FR-001 to FR-013, FR-065).
      · `Module_Receiving/Views/View_Receiving_EditMode.xaml`,
      `Module_Receiving/Views/View_Receiving_EditMode.xaml.cs`

**Checkpoint**: an operator can tick skids across pages, read a truthful count, total, parts and
locations, and reach the reconciliation strip and the batch actions. US1 is independently testable.

## Phase 5: User Story 3 - Change the same fields across the selection in one reviewed action (P1)

Files: `Module_Receiving/ViewModels/ViewModel_Receiving_BatchEdit.cs`,
`Module_Receiving/ViewModels/ViewModel_Receiving_EditMode.BatchEditDialog.cs`,
`Module_Receiving/Dialogs/Dialog_Receiving_BatchEdit.xaml` and `.xaml.cs`

### Tests

**Wave 1 — independent (different files):**

- [x] **T031** [P] [US3] Unit-test field application: the window offers exactly the nine fields of FR-024
      with the PO number toggle off by default (FR-034); an untoggled field leaves every skid's own value
      intact (FR-023); a shared value renders as itself, disagreement renders as `(mixed — 3 values)` and
      blank renders as `(blank)` (FR-026); set, add, subtract, scale and distribute behave as named,
      distribute shows its per-row arithmetic and blocks a remainder that cannot be placed (FR-027,
      FR-028); a change that would drive a row negative is blocked and the affected skids are named
      (FR-029). · `MTM_Receiving_Application.Tests/Unit/Module_Receiving/ViewModels/ViewModel_Receiving_BatchEditFieldTests.cs`

- [x] **T032** [P] [US3] Unit-test validation and severity: a part with no exact match blocks apply
      (FR-031); an approximate match requires one explicit confirmation and never applies silently
      (FR-032); a restricted part requires one acknowledgement (FR-033); every finding names its skids and
      all findings are listed, not just the first (FR-036); one Block disables Apply while Confirm leaves
      it enabled behind the acknowledgement (FR-037); an empty selection cannot apply (FR-040); a lookup
      that cannot reach its data source surfaces an error with a retry and never defaults to valid
      (FR-063); a result that arrives after its field changed is discarded (FR-062).
      · `MTM_Receiving_Application.Tests/Unit/Module_Receiving/ViewModels/ViewModel_Receiving_BatchEditValidationTests.cs`

- [x] **T033** [P] [US3] Unit-test the reviewed action: a part change re-derives description, unit of
      measure, part type and quality hold per skid rather than copying the first skid (FR-030); the
      preview lists every before and after value per skid and field, with the changed-only option
      (FR-035); Apply writes only into the rows held in memory and records the batch id in its log lines
      (FR-038, FR-064); Cancel leaves every row untouched (FR-039).
      · `MTM_Receiving_Application.Tests/Unit/Module_Receiving/ViewModels/ViewModel_Receiving_BatchEditPreviewTests.cs`

**⟶ Wait for Wave 1 to fail, then:**

### Implementation

**Wave 1 — independent (different files):**

- [x] **T034** [P] [US3] Add `ViewModel_Receiving_BatchEdit.cs`: hold the field rows, the mixed and blank
      text, the operations, the per-field busies, the findings reduced to Block, Confirm, Warn and Info,
      the preview built from the same evaluation Apply uses, and `ApplyAsync` that mutates the selected
      `Model_ReceivingLoad` instances and sets `HasPendingBatchChange`, calling
      `IService_InforVisual.GetPartByIDAsync`, `FuzzySearchPartsAsync` and
      `IService_QualityHoldWarning.IsRestrictedPart` once per batch (FR-022 to FR-040, FR-062, FR-063).
      · `Module_Receiving/ViewModels/ViewModel_Receiving_BatchEdit.cs`

**⟶ Wait for Wave 1 to finish, then:**

- [x] **T035** [P] [US3] Add `ViewModel_Receiving_EditMode.BatchEditDialog.cs` implementing the seam
      declared in T029: build the batch view model from dependencies the Edit Mode view model already
      holds, hand its dialog to the presenter, and on a successful apply refresh the selection summary and
      leave the rows marked pending (FR-038, FR-039).
      · `Module_Receiving/ViewModels/ViewModel_Receiving_EditMode.BatchEditDialog.cs`

- [x] **T036** [P] [US3] Build `Dialog_Receiving_BatchEdit.xaml` and its code-behind: the `Batch Edit`
      title, the source line naming `Memory`, `Current Labels` or `History` (FR-025), the nine field rows
      with their toggles, the validation pane, the preview, `Apply to 3 skids` and `Cancel`, and the
      blocking and confirming states wired to the acknowledgement from US2. Operable end to end by
      keyboard, controls named for a screen reader, hit targets at least 40 pixels, and a layout that
      adapts below a 900 pixel width (FR-022, FR-035, FR-037, FR-065).
      · `Module_Receiving/Dialogs/Dialog_Receiving_BatchEdit.xaml`,
      `Module_Receiving/Dialogs/Dialog_Receiving_BatchEdit.xaml.cs`

**Checkpoint**: an operator can open the window on a selection, change one field across every skid in
memory, read the findings and preview, and apply with nothing stored. US3 is independently testable.

## Phase 6: User Story 4 - Reprint exactly the batch just saved (P1)

Files: `Module_Receiving/ViewModels/ViewModel_Receiving_EditMode.BatchHandoff.cs`,
`Module_Reprint/ViewModels/ViewModel_Reprint_ModuleBase.cs`,
`Module_Reprint/Views/View_Reprint_ModulePage.xaml` and `.xaml.cs`

### Tests

**Wave 1 — independent (different files):**

- [x] **T037** [P] [US4] Unit-test the handoff: a successful save publishes one batch with the id, source
      and target part, affected skids and their load identifiers, locations, selected total, expected total
      and variance when entered, timestamp and operator (FR-044); a failed save publishes nothing, and a
      save returning fewer rows than requested reports how many did not save and leaves those rows marked
      (FR-042, FR-043); the handoff lives only for the session and needs no schema (FR-045, FR-046); saving
      never prints (FR-057); every batch log line carries the batch id (FR-064).
      · `MTM_Receiving_Application.Tests/Unit/Module_Receiving/ViewModels/ViewModel_Receiving_EditModeBatchHandoffTests.cs`

- [x] **T038** [P] [US4] Unit-test the Reprint batch path: activation on a handoff applies the batch filter,
      ticks the affected rows with no search, and shows the banner with id, both parts, operator, skid
      count and reconciliation (FR-047, FR-048); the batch filter is default, clearable and explains the
      parts and operator on demand (FR-049); a batch with no history row yet keeps the banner and falls
      back to the 24-hour filter instead of showing an empty grid; the confirmation carries parts,
      locations, totals, expected total, variance and `does not balance` (FR-053); the summary reports
      queued, already queued and failed separately and never says printed (FR-054, FR-058); an
      already-queued-only batch offers the explicit queue-anyway action while `CanSelect` stays false; a
      partial failure keeps failed rows ticked and offers a retry for just those rows (FR-055); queueing
      continues past a single failure and reports progress (FR-056).
      · `MTM_Receiving_Application.Tests/Unit/Module_Reprint/ViewModels/ViewModel_Reprint_BatchTests.cs`

**⟶ Wait for Wave 1 to fail, then:**

### Implementation

**Wave 1 — independent (different files):**

- [x] **T039** [P] [US4] Add `ViewModel_Receiving_EditMode.BatchHandoff.cs` implementing the save seam
      declared in T029: mint the id with `Helper_ReceivingBatchId`, build the handoff from the rows the save
      actually persisted, set `AffectedLoadIds` and `SourceMode`, publish through
      `IService_ReprintBatchHandoff.Set`, and on a short count report the difference and keep the
      unpersisted rows marked. Do not change what saving means in any source mode (FR-041 to FR-046).
      · `Module_Receiving/ViewModels/ViewModel_Receiving_EditMode.BatchHandoff.cs`

- [x] **T040** [P] [US4] Edit `ViewModel_Reprint_ModuleBase.cs`: read the handoff on activation, apply the
      batch filter, tick the affected rows as they materialise, skip the usual selection reset only for the
      batch filter, expose the banner state, add one explicit queue-anyway path that passes already-queued
      rows to the existing queueing loop without changing `CanSelect`, and report queued, already queued
      and failed with a retry of just the failed rows (FR-047 to FR-049, FR-053 to FR-056, FR-058).
      · `Module_Reprint/ViewModels/ViewModel_Reprint_ModuleBase.cs`

**⟶ Wait for Wave 1 to finish, then:**

- [x] **T041** [P] [US4] Edit `View_Reprint_ModulePage.xaml`: the batch banner, `Clear batch filter`, the
      `Print Batch (3)` footer whose count tracks the batch, the confirmation content with the
      `does not balance` note, and the Location and Heat/Lot columns required by FR-051, bound to the
      visibility flags added in T015. · `Module_Reprint/Views/View_Reprint_ModulePage.xaml`

- [x] **T042** [P] [US4] Edit `View_Reprint_ModulePage.xaml.cs`: open the confirmation, show queueing
      progress without blocking the window, present the queued, already-queued and failed summary, offer
      the retry for failed rows, report an open failure after successful queueing with the queued truth and
      a retry or manual option, and never label a queued row as printed (FR-054, FR-055, FR-058).
      · `Module_Reprint/Views/View_Reprint_ModulePage.xaml.cs`

**Checkpoint**: after a save, Reprint opens with the batch filtered and ticked, and one confirmed
interaction queues the labels and opens the label. US4 is independently testable.

## Phase 7: User Story 5 - Find a recent batch after the fact (P2)

Files: `Database/Database_Deployment/Sql_Files/StoredProcedures/Receiving/sp_Receiving_History_GetForReprint.sql`,
`Module_Receiving/Data/Dao_ReceivingLoad.cs`, `Module_Reprint/ViewModels/ViewModel_Reprint_Receiving.cs`,
`Module_Reprint/ViewModels/ViewModel_Reprint_ModuleBase.Recency.cs`

### Tests

**Wave 1 — independent (different files):**

- [x] **T043** [P] [US5] Unit-test the recency and filter behaviour: after a restart with no handoff the
      24-hour filter finds a batch applied the previous day (FR-050); clearing the batch filter restores
      ordinary date search (FR-049); `Location` and `Heat/Lot` are offered as columns with Location visible
      and Heat/Lot hidden by default and stay that way through a preference reload (FR-051); both are
      offered as search options (FR-051); a queued row states who queued it and when and distinguishes this
      batch from an earlier run (FR-052).
      · `MTM_Receiving_Application.Tests/Unit/Module_Reprint/ViewModels/ViewModel_Reprint_RecencyTests.cs`

- [x] **T044** [P] [US5] Integration-test the reprint history query mapping with `TEST-` prefixed data under
      `IAsyncLifetime`: `location`, `heat`, `queued_by` and `queued_at` map onto `Model_ReprintHistoryRow`,
      `location` search returns the seeded row, and `already_queued` still follows `is_reprint = 1`
      (FR-050 to FR-052). Skips when no MySQL connection string is set, as the existing stored procedure
      tests do. · `MTM_Receiving_Application.Tests/Integration/Database/Dao_ReceivingLoadReprintTests.cs`

**⟶ Wait for Wave 1 to fail, then:**

### Implementation

**Wave 1 — independent (different files):**

- [x] **T045** [P] [US5] Change `sp_Receiving_History_GetForReprint.sql` only, and only after T001 records
      OD-002 approval: project `initial_location` as `location`, project `receiving_history.created_at`,
      project the queue row's `receiving_label_data.user_id` as `queued_by` and its `created_at` as
      `queued_at`, and add a `p_search_by = 'location'` branch written the way the existing `part` branch
      is written. Add no column, index, table or parameter, and touch no other procedure.
      · `Database/Database_Deployment/Sql_Files/StoredProcedures/Receiving/sp_Receiving_History_GetForReprint.sql`

- [x] **T046** [P] [US5] Map the four new result columns in `Dao_ReceivingLoad.MapReprintHistoryRow` and
      pass the search-by value through unchanged. Keep the DAO instance-based and returning
      `Model_Dao_Result`. · `Module_Receiving/Data/Dao_ReceivingLoad.cs`

- [x] **T047** [P] [US5] Add the `Location` and `Heat/Lot` search-by options in
      `ViewModel_Reprint_Receiving.BuildSearchByOptions`.
      · `Module_Reprint/ViewModels/ViewModel_Reprint_Receiving.cs`

- [x] **T048** [P] [US5] Add `ViewModel_Reprint_ModuleBase.Recency.cs` as a partial: the 24-hour and 7-day
      filters on the history write time, the two column options with Location visible and Heat/Lot hidden,
      the persisted preference, and the `partial void` hooks that fill the column options and the recency
      buttons the page declares in T041 (FR-050, FR-051).
      · `Module_Reprint/ViewModels/ViewModel_Reprint_ModuleBase.Recency.cs`

**Checkpoint**: after a restart, a recent batch is found in one interaction through a recency filter,
with Location and Heat/Lot available as columns and search options. US5 is independently testable.

## Phase 8: User Story 6 - Print a record of what changed (P2)

Files: `Module_Core/Helpers/Helper_PrintDocumentHtml.cs`, the five `Module_ShipRec_Tools` call sites,
`Module_Receiving/Contracts/IService_ReceivingBatchReport.cs`,
`Module_Receiving/Services/Service_ReceivingBatchReport.cs`,
`Module_Receiving/ViewModels/ViewModel_Receiving_BatchReport.cs`,
`Module_Receiving/ViewModels/ViewModel_Receiving_EditMode.BatchReport.cs`,
`Module_Receiving/Dialogs/Dialog_Receiving_BatchReport.xaml` and `.xaml.cs`

### Tests

**Wave 1 — independent (different files):**

- [x] **T049** [P] [US6] Unit-test `Service_ReceivingBatchReport`: the document carries the header with
      batch id, timestamp, operator and source mode; the transfer with both parts, the purchase order
      references and the expected total; one change row per skid with location, heat or lot, quantity and
      both part numbers; the reconciliation statement, saying `does not balance` when it does not; and the
      signature line (FR-059). With no expected total the document records the batch as not checked against
      paperwork instead of as balanced (FR-016, FR-020).
      · `MTM_Receiving_Application.Tests/Unit/Module_Receiving/Services/Service_ReceivingBatchReportTests.cs`

- [x] **T050** [P] [US6] Unit-test the moved `Helper_PrintDocumentHtml` from its new location: it renders
      every `Model_FormattedReportDocument` section, escapes operator text, and produces the one page source
      used by both print and Save as PDF (FR-060).
      · `MTM_Receiving_Application.Tests/Unit/Module_Core/Helpers/Helper_PrintDocumentHtmlTests.cs`

**⟶ Wait for Wave 1 to fail, then:**

### Implementation

**Wave 1 — independent (different files):**

- [x] **T051** [P] [US6] Move `Helper_PrintDocumentHtml` from `Module_ShipRec_Tools/Helpers/` to
      `Module_Core/Helpers/`, re-point its five existing call sites, and delete the old file so one copy of
      the page CSS and print script remains. · `Module_Core/Helpers/Helper_PrintDocumentHtml.cs`,
      `Module_ShipRec_Tools/` call sites

- [x] **T052** [P] [US6] Add `IService_ReceivingBatchReport` and `Service_ReceivingBatchReport` building a
      `Model_FormattedReportDocument` from the handoff: header, transfer, skids-changed table,
      reconciliation section and signature footer (FR-059, FR-060). Construct it from the batch report view
      model rather than adding a container entry, because it has one caller.
      · `Module_Receiving/Contracts/IService_ReceivingBatchReport.cs`,
      `Module_Receiving/Services/Service_ReceivingBatchReport.cs`

**⟶ Wait for Wave 1 to finish, then:**

- [x] **T053** [P] [US6] Add `ViewModel_Receiving_BatchReport.cs` and
      `ViewModel_Receiving_EditMode.BatchReport.cs`, the latter implementing the seam declared in T029:
      build the document for the current batch, expose print and Save as PDF, and surface an error with a
      retry when the document cannot be built.
      · `Module_Receiving/ViewModels/ViewModel_Receiving_BatchReport.cs`,
      `Module_Receiving/ViewModels/ViewModel_Receiving_EditMode.BatchReport.cs`

**⟶ Wait for T053 to finish, then:**

- [x] **T054** [US6] Build `Dialog_Receiving_BatchReport.xaml` and its code-behind: a WebView2 preview of
      the rendered document, a print action and Save as PDF, following the `Dialog_DunnageBookPreview`
      pattern with code-behind limited to hosting the WebView2. On the first build, verify
      `CoreWebView2.PrintToPdfAsync` exists and runs; if it does not, use the print page's own Save as PDF,
      note it, and add the matching `concerns` entry rather than adding a package (FR-060, plan risk 3).
      · `Module_Receiving/Dialogs/Dialog_Receiving_BatchReport.xaml`,
      `Module_Receiving/Dialogs/Dialog_Receiving_BatchReport.xaml.cs`

**Checkpoint**: a saved batch prints a complete report with its signature line and saves as a PDF, and
an out-of-balance batch says so. US6 is independently testable.

## Phase 9: Polish

- [x] **T055** Run the build and the full unit and integration suites against the Success Criteria:
      `dotnet build MTM_Receiving_Application.slnx` and
      `dotnet test MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj`. Report every SC
      not yet evidenced by a test or by the T056 run-through. · `MTM_Receiving_Application.slnx`

- [ ] **T056** Walk the spec's Verification Plan with `TEST-` prefixed data: three skids under
      `MMC000659`, expected total `154540`, shortfall `18040`, Part ID to `MMC000767` applied in memory,
      stored data unchanged, Save and Finish changing exactly those three rows, Reprint opening filtered and
      ticked, the summary saying queued, the report printing and saving as a PDF, and a restart clearing the
      handoff while the 24-hour filter still finds the batch. Report each step's outcome.
      · `specs/018-batch-skid-edit-and-reprint/spec.md`

- [x] **T057** Update the feature page from preview to shipped behaviour, both module change logs, and the
      view modal audit checklist entry for the batch dialog's help and searchability status.
      · `docs/features/receiving/batch-skid-editing-and-label-reprints.md`,
      `Module_Receiving/Documentation/`, `Module_Reprint/Documentation/`,
      `docs/development/App-Wide-View-Modal-Audit-Checklist.md`

- [x] **T058** Record the closure of OD-002 and OD-003, or their outstanding state with the decision that
      waits on them, in the module change logs, together with the outcome of the `PrintToPdfAsync`
      verification from T054. · `Module_Receiving/Documentation/`, `Module_Reprint/Documentation/`

## Dependencies & Execution Order

1. **Setup → Foundational.** T001 blocks T045 and nothing else. T002 and T003 are records, not code.
   T004 to T018 build every shared model, setting, helper and the handoff holder; no story starts first.
2. **Foundational → US2 (T019 to T023).** US2 is ordered before US1 because its strip is a
   self-contained control that the bar hosts, and a bar cannot reference a control that does not exist
   yet.
3. **US2 → US1 (T024 to T030).** US1's bar hosts the strip at T030, and T029 declares the three partial
   seams `OnBatchEditRequested`, `OnBatchSaveCompleted` and `OnPrintReportRequested` that US3, US4 and
   US6 implement in their own files.
4. **US1 → US3 (T031 to T036).** Apply reads the same in-memory rows US1's selection owns.
5. **US3 → US4 (T037 to T042).** There is nothing to hand off until a batch can be applied and saved.
6. **US4 → US5 (T043 to T048).** The batch filter and the recency fallback share one reload path, which
   US4 owns; US5 adds its filters, columns and search through a new partial.
7. **US5 → US6 (T049 to T054).** The report reads the saved rows and the reconciliation state the
   earlier phases produce.
8. **US6 → Polish (T055 to T058).** Polish runs the suites and the run-through after the last code phase.

**Wave summary.** Setup has no waves. Foundational is one independent wave of twelve tasks, a join,
then two more. US2 runs three single-task waves. US1 runs a wave of three independent files, then T029,
then T030. US3 runs a wave of three test files, then T034, then T035 and T036 in parallel. US4 runs a
wave of two test files, then T039 and T040 in parallel, then T041 and T042 in parallel. US5 runs two
test files, then four independent files. US6 runs two test files, then T051 and T052 in parallel, then
T053, then T054. Polish runs its four tasks in order.

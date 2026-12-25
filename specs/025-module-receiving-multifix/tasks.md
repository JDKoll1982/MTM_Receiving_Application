# Tasks: Module Receiving Audit Remediation

**Feature**: `025-module-receiving-multifix` | **Spec**: [spec.md](./spec.md) | **Plan**: [plan.md](./plan.md) | **Data model**: [data-model.md](./data-model.md) | **Contracts**: [contracts/](./contracts/) | **Size**: oversized

**Scale note**: This list spans roughly 40 production files across Module_Receiving (eight view models, views and dialogs, three services, two DAOs, four new helpers and three new models), six receiving stored procedures, the DI registration, and the receiving tests. Watch the two seams the plan names: the save boundary (which single transaction owns the edit batch and the receipt insert, and what it returns) and the operator-message boundary (every failure surface routes through one safe-message helper). Phase 2 builds everything the sixteen stories share; each story phase then owns its tests and the disjoint files it still owns.

**Format**: `[P]` marks a task that touches different files from its wave and has no incomplete dependency. `[US#]` maps a task to a user story. Every path is relative to the repository root. Every test is written to fail first and asserts through the public surface (the read API, the save result, the view model, or the rendered view); SQL is used for seeding only.

---

## Phase 1: Setup

**Files**: `MTM_Receiving_Application.Tests/Unit/Module_Receiving/ViewModels/TestSupport_EditModeViewModelFactory.cs`

**Wave 1 — independent (different files):**

- [x] **T001** [P] [US1] Extend the Edit Mode test support factory to build rows with persisted identities, snapshots, staged deletions and a mock edit-batch service result so the edit-save, mixed-save, source-switch and draft-state tests share one seam · `MTM_Receiving_Application.Tests/Unit/Module_Receiving/ViewModels/TestSupport_EditModeViewModelFactory.cs`

---

## Phase 2: Foundational

**Files**: the three new models, four new helpers, reshaped `Model_ReceivingLoad` and `Model_SaveResult`, three receiving contracts, both receiving DAOs, three receiving services, four receiving stored procedures, four shared view models, the shared Non-PO dialog, and the DI registration.

Every story below depends on this phase. Nothing here is a user story's own deliverable; it is the shared save, message and quality-hold core.

**Wave 1 — independent (different files): new model types**

- [x] **T002** [P] [US1] Add `Model_ReceivingEditSnapshot` owning the persisted key (`history:{id}`, `queue:{id}`, `load:{guid}`) and the loaded field values the diff compares · `Module_Receiving/Models/Model_ReceivingEditSnapshot.cs` (FR-004)
- [x] **T003** [P] [US3] Add `Model_ReceivingReceiptSaveResult` carrying `InsertedLoadIds`, `ReplayedLoadIds`, `ConflictedLoadIds`, `UnresolvedMarkingLoadIds`, `Failure` and `IsUncertain` · `Module_Receiving/Models/Model_ReceivingReceiptSaveResult.cs` (FR-013)
- [x] **T004** [P] [US8] Add `Model_ReceivingIncidentResult` carrying the short incident code, the safe operator text and the retry flag · `Module_Receiving/Models/Model_ReceivingIncidentResult.cs` (FR-028)

**⟶ Wait for Wave 1 to finish, then:**

**Wave 2 — independent (different files): the shared helpers**

- [x] **T005** [P] [US1] Add `Helper_Receiving_EditDiff` with persisted identity keys (`history:{id}`, `queue:{id}`, `load:{guid}`), snapshot diff and the pending edit set (changed rows plus staged deletions and `HasPendingWork`), failing a row with no identity rather than sharing an empty key · `Module_Receiving/Helpers/Helper_Receiving_EditDiff.cs` (FR-004, FR-005, FR-019)
- [x] **T006** [P] [US3] Add `Helper_Receiving_ReceiptReplay` comparing every receipt-written field of the stored row with the submitted row to classify an identical replay versus a conflict naming the load identifier · `Module_Receiving/Helpers/Helper_Receiving_ReceiptReplay.cs` (FR-011)
- [x] **T007** [P] [US8] Add `Helper_Receiving_OperatorMessage` producing a short unique incident code, the `Reference {incident}` operator text with no provider, procedure, server or exception text, and handing the original detail to `IService_ErrorHandler.LogErrorAsync` under the same code · `Module_Receiving/Helpers/Helper_Receiving_OperatorMessage.cs` (FR-028)
- [x] **T008** [P] [US12] Add `Helper_Receiving_QualityHoldDialog` as the single theme-safe confirmation dialog and approval wording, keeping the initial hold notice distinct from the acknowledgement · `Module_Receiving/Helpers/Helper_Receiving_QualityHoldDialog.cs` (FR-034)

**⟶ Wait for Wave 2 to finish, then:**

**Wave 3 — independent (different files): reshaped models, contracts and stored procedures**

- [x] **T009** [P] [US1] Reshape `Model_ReceivingLoad` to carry the recorded `WeightQuantity` from `weight_quantity`, `ReceivedDate` from `received_date` and `PartType` from `part_type` with no quantity or creation-time fallback on the history path, and expose a `Nothing Entered` display fallback while a blank heat stays blank in storage · `Module_Receiving/Models/Model_ReceivingLoad.cs` (FR-001, FR-003, FR-006)
- [x] **T010** [P] [US3] Carry the `Model_ReceivingReceiptSaveResult` on `Model_SaveResult` · `Module_Receiving/Models/Model_SaveResult.cs` (FR-013)
- [x] **T011** [P] [US1] Change `sp_Receiving_Load_GetAll` to return `weight_quantity`, `received_date` and the real `part_type` column instead of `NULL AS part_type` · `Database/Database_Deployment/Sql_Files/StoredProcedures/Receiving/sp_Receiving_Load_GetAll.sql` (FR-001)
- [x] **T012** [P] [US1] Change `sp_Receiving_Load_Update` to write only the columns the caller marks changed, keep every unmarked column as stored (including `weight_quantity`, `quantity`, `received_date`, `transaction_date`, `part_type`, `initial_location`), and match a row by its history record number, or by `load_guid` only when no record number exists · `Database/Database_Deployment/Sql_Files/StoredProcedures/Receiving/sp_Receiving_Load_Update.sql` (FR-002, FR-003)
- [x] **T013** [P] [US3] Change `sp_Receiving_LabelData_InsertWithTimestamp` to plain `INSERT` with no `INSERT IGNORE`, accepting nullable `heat_shape_code` and `heat_color_code` alongside the existing receipt parameters · `Database/Database_Deployment/Sql_Files/StoredProcedures/Receiving/sp_Receiving_LabelData_InsertWithTimestamp.sql` (FR-010, FR-014)
- [x] **T014** [P] [US3] Keep `sp_Receiving_LabelData_SetMarking` idempotent as the marking-only retry path that never re-submits the receipt · `Database/Database_Deployment/Sql_Files/StoredProcedures/Receiving/sp_Receiving_LabelData_SetMarking.sql` (FR-015)
- [x] **T015** [P] [US3] Update `IService_MySQL_Receiving` for the edit batch, the receipt save result and the reconcile members, keeping `TestConnectionAsync`'s name and signature unchanged · `Module_Receiving/Contracts/IService_MySQL_Receiving.cs` (FR-010, FR-018, FR-037)
- [x] **T016** [P] [US4] Update `IService_ReceivingWorkflow` so the save returns a reconcile-ready result · `Module_Receiving/Contracts/IService_ReceivingWorkflow.cs` (FR-018)
- [x] **T017** [P] [US12] Update `IService_QualityHoldWarning` with one confirmation entry point used by Manual Entry and Edit Mode · `Module_Receiving/Contracts/IService_QualityHoldWarning.cs` (FR-034)

**⟶ Wait for Wave 3 to finish, then:**

**Wave 4 — independent (different files): the DAOs and the quality-hold service**

- [x] **T018** [P] [US1] Implement `Dao_ReceivingLoad`: real history column mapping plus the transactional edit batch, where one connection and transaction covers every staged deletion and every changed row, commits only when every call reports the expected row, and returns zero confirmed counts on any failure · `Module_Receiving/Data/Dao_ReceivingLoad.cs` (FR-001, FR-002, FR-008, FR-009)
- [x] **T019** [P] [US3] Implement `Dao_ReceivingLabelData`: plain insert with the resolved marking inside the same save, zero-row insert fails the save, and a duplicate is classified as replay or conflict through `Helper_Receiving_ReceiptReplay` · `Module_Receiving/Data/Dao_ReceivingLabelData.cs` (FR-010, FR-011, FR-014)
- [x] **T020** [P] [US12] Implement `Service_QualityHoldWarning` with the shared confirmation and classification through `Helper_Receiving_QualityHoldDialog`, one approval wording for both entry modes and theme resources only · `Module_Receiving/Services/Service_QualityHoldWarning.cs` (FR-034)

**⟶ Wait for Wave 4 to finish, then:**

**Wave 5 — single task:**

- [x] **T021** [US3] Implement `Service_MySQL_Receiving`: one bounded real connection check in `TestConnectionAsync`, the edit batch over the new DAO path, receipt save storing resolved markings in the same transaction, the reconcile retry path, and safe failure results through the operator message helper · `Module_Receiving/Services/Service_MySQL_Receiving.cs` (FR-010, FR-011, FR-014, FR-015, FR-018, FR-028, FR-037)

**⟶ Wait for Wave 5 to finish, then:**

**Wave 6 — single task:**

- [x] **T022** [US4] Implement `Service_ReceivingWorkflow`: no advance on failure, draft kept, save guard held and released on every outcome, and the save returns the reconcile-ready result · `Module_Receiving/Services/Service_ReceivingWorkflow.cs` (FR-016, FR-017, FR-018)

**⟶ Wait for Wave 6 to finish, then:**

**Wave 7 — independent (different files): shared view models and the shared Non-PO dialog**

- [x] **T023** [P] [US1] Implement `ViewModel_Receiving_EditMode`: snapshot identity and diff-based save through the edit batch, mixed-save confirmed counts, source-switch discard and empty-source reset, shared draft state for navigation checks, blank-heat display without mutating storage, quality-hold delegation, and history reads isolated from the live receipt draft · `Module_Receiving/ViewModels/ViewModel_Receiving_EditMode.cs` (FR-002, FR-005, FR-006, FR-007, FR-008, FR-009, FR-019, FR-020, FR-021, FR-029)
- [x] **T024** [P] [US4] Implement `ViewModel_Receiving_Workflow`: save guard, return to the origin step on validation failure, cancellation or throw, uncertain-outcome reconcile, completion screen only after a successful save, and only confirmed stored rows offered for printing · `Module_Receiving/ViewModels/ViewModel_Receiving_Workflow.cs` (FR-012, FR-016, FR-017, FR-018, FR-029)
- [x] **T025** [P] [US7] Implement `ViewModel_Receiving_ReceiverSelection`: selectable-row gate, stale read rejection and safe failure message through the operator message helper · `Module_Receiving/ViewModels/ViewModel_Receiving_ReceiverSelection.cs` (FR-027, FR-028)
- [x] **T026** [P] [US12] Implement `ViewModel_Receiving_ManualEntry`: quality-hold confirmation delegated to the shared service, row removal confirmed for any changed editable field and refused when no dialog host is available · `Module_Receiving/ViewModels/ViewModel_Receiving_ManualEntry.cs` (FR-034, FR-038)
- [x] **T027** [P] [US6] Implement `View_Receiving_Dialog_NonPOEntry`: default applied only to an untouched field, confirmation blocked until the default is known, inline overwrite confirmation, retry keeping the dialog open with typed values, separate save-to-list and default-update opt-ins, and the saved reference delete button with accessible name, disabled pending state, double-click suppression, focus move to the next row and visible retry · `Module_Receiving/Views/View_Receiving_Dialog_NonPOEntry.xaml`, `Module_Receiving/Views/View_Receiving_Dialog_NonPOEntry.xaml.cs` (FR-025, FR-026, FR-028, FR-035)

**⟶ Wait for Wave 7 to finish, then:**

**Wave 8 — single task:**

- [x] **T028** [US12] Register any new receiving service introduced by the shared work in DI, keeping the existing quality-hold warning registration as the single registration · `Infrastructure/DependencyInjection/ModuleServicesExtensions.cs` (FR-034)

---

## Phase 3: User Story 1 — History edits change only the fields the operator edited (Priority: P1)

**Files**: `Module_Receiving/Views/View_Receiving_EditMode.xaml`

### Tests

- [x] **T029** [US1] Test FR-001: seeded history rows with distinct weight, quantity, receipt date, transaction date and part type read back every recorded value through the history read, with no quantity-for-weight or creation-time-for-receipt-date substitution · `MTM_Receiving_Application.Tests/Integration/Database/ReceivingHistoryEditSaveTests.cs`
- [x] **T030** [US1] Test FR-002: editing only the location of a seeded history row leaves weight, quantity, receipt date, transaction date and part type identical after reload and the record under its original date range · `MTM_Receiving_Application.Tests/Integration/Database/ReceivingHistoryEditSaveTests.cs`
- [x] **T031** [US1] Test FR-003: a history record whose stored part type is empty keeps it empty after saving a different field · `MTM_Receiving_Application.Tests/Integration/Database/ReceivingHistoryEditSaveTests.cs`
- [x] **T032** [US1] Test FR-004: two imported history records with no application identifier and distinct record numbers keep distinct snapshot keys, and a row with no record number, queue row number or application identifier fails the save instead of sharing a key · `MTM_Receiving_Application.Tests/Unit/Module_Receiving/Helpers/Helper_Receiving_EditDiffTests.cs`
- [x] **T033** [US1] Test FR-005: a save over loaded rows with k edits writes exactly k updates; untouched rows, rows hidden by a filter and rows with blank heat produce zero updates · `MTM_Receiving_Application.Tests/Unit/Module_Receiving/Helpers/Helper_Receiving_EditDiffTests.cs`
- [x] **T034** [US1] Test FR-006: a blank heat/lot stays blank after a no-edit save and displays `Nothing Entered` in the view · `MTM_Receiving_Application.Tests/Unit/Module_Receiving/Models/Model_ReceivingLoadHistoryMappingTests.cs`
- [x] **T035** [US1] Test FR-007: quality-hold checks run for exactly the set being written, the current in-memory rows for a session save and the changed rows otherwise · `MTM_Receiving_Application.Tests/Unit/Module_Receiving/ViewModels/ViewModel_Receiving_EditModeSaveScopeEditTests.cs`

### Implementation

**Wave 1 — single task:**

- [x] **T036** [US1] Bind the Edit Mode heat/lot column to the `Nothing Entered` display fallback without writing it to storage, and keep the status text on theme resources · `Module_Receiving/Views/View_Receiving_EditMode.xaml` (FR-006)

**Checkpoint**: History rows load with their recorded weight, receipt date and part type; editing one field saves only that field and the record stays under its original date range.

---

## Phase 4: User Story 2 — An Edit Mode save is all-or-nothing (Priority: P1)

**Files**: none, the shared production work is owned by Phase 2.

### Tests

- [x] **T037** [US2] Test FR-008: in each edit source, with a staged deletion and an edited row, a failing first update commits neither, and reload shows the deleted row present and the edited row unchanged · `MTM_Receiving_Application.Tests/Integration/Database/ReceivingEditBatchTransactionTests.cs`
- [x] **T038** [US2] Test FR-009: a retry after the cause is removed succeeds once with confirmed deletion and update counts equal to the confirmed records, and a matched row that ended up with no changed fields does not inflate the counts · `MTM_Receiving_Application.Tests/Unit/Module_Receiving/ViewModels/ViewModel_Receiving_EditModeMixedSaveTests.cs`

### Implementation

The implementation is the shared edit batch and save counts in Phase 2 (T012, T018, T023). This phase owns the tests above.

**Checkpoint**: A mixed edit save commits all changes or none, a retry addresses only rows that still exist, and the counts report exactly what was confirmed.

---

## Phase 5: User Story 3 — A receipt is saved only when the queue confirms it (Priority: P1)

**Files**: none, the shared production work is owned by Phase 2.

### Tests

- [x] **T039** [US3] Test FR-010: a queue insert that recalls zero rows for any reason other than a duplicate fails the save and is never counted as saved · `MTM_Receiving_Application.Tests/Integration/Database/ReceivingLabelDataSaveTests.cs`
- [x] **T040** [US3] Test FR-011: an identical duplicate reports a verified replay and any changed value reports a conflict naming the load identifier · `MTM_Receiving_Application.Tests/Unit/Module_Receiving/Helpers/Helper_Receiving_ReceiptReplayTests.cs`
- [x] **T041** [US3] Test FR-012: a conflicting replay rolls that row back, keeps the operator draft, returns a conflict result and never adds the row to the set offered for printing · `MTM_Receiving_Application.Tests/Unit/Module_Receiving/ViewModels/ViewModel_Receiving_WorkflowReceiptSaveTests.cs`
- [x] **T042** [US3] Test FR-013: the save result reports inserted load identifiers and replayed load identifiers separately · `MTM_Receiving_Application.Tests/Unit/Module_Receiving/ViewModels/ViewModel_Receiving_WorkflowReceiptSaveTests.cs`
- [x] **T043** [US3] Test FR-014: a resolved lot marking stores shape and colour in the same save, and a failed marking write rolls the receipt back · `MTM_Receiving_Application.Tests/Integration/Database/ReceivingLabelDataSaveTests.cs`
- [x] **T044** [US3] Test FR-015: an unresolved marking still saves the receipt, surfaces the affected load identifiers and offers a marking-only retry that never re-submits the receipt · `MTM_Receiving_Application.Tests/Integration/Database/ReceivingLabelDataSaveTests.cs`

### Implementation

The implementation is the shared receipt save, replay classification and marking work in Phase 2 (T003, T006, T010, T013, T014, T019, T021, T024). This phase owns the tests above.

**Checkpoint**: A receipt counts as saved only when the queue confirms it; identical replays report a replay, changed replays report a conflict naming the load, and markings save atomically with the receipt.

---

## Phase 6: User Story 4 — A failed or cancelled save keeps the operator on the working screen (Priority: P1)

**Files**: none, the shared production work is owned by Phase 2.

### Tests

- [x] **T045** [US4] Test FR-016: a validation failure, a cancellation or an exception before commit returns the workflow to the origin step with the draft intact, a safe message and a retry, and the completion screen appears only after a successful save · `MTM_Receiving_Application.Tests/Unit/Module_Receiving/ViewModels/ViewModel_Receiving_WorkflowSaveRecoveryTests.cs`
- [x] **T046** [US4] Test FR-017: a second save is refused while one is running, and the guard is released when the save throws · `MTM_Receiving_Application.Tests/Unit/Module_Receiving/ViewModels/ViewModel_Receiving_WorkflowSaveRecoveryTests.cs`
- [x] **T047** [US4] Test FR-018: a retry after an uncertain outcome reconciles the submitted rows with the stored receipts before submitting again · `MTM_Receiving_Application.Tests/Unit/Module_Receiving/ViewModels/ViewModel_Receiving_WorkflowSaveRecoveryTests.cs`

### Implementation

The implementation is the shared workflow guard, origin-step return and reconcile work in Phase 2 (T016, T021, T022, T024). This phase owns the tests above.

**Checkpoint**: A failed, cancelled or thrown save returns to the working step with the draft kept and a retry offered; only a successful save reaches completion.

---

## Phase 7: User Story 5 — Switching edit sources never leaves stale rows or pending actions (Priority: P2)

**Files**: none, the shared production work is owned by Phase 2.

### Tests

- [x] **T048** [US5] Test FR-019: switching edit source with unsaved edits or staged deletions prompts first; cancel keeps them and accept clears changed rows, staged deletions, loaded rows, snapshots and selection · `MTM_Receiving_Application.Tests/Unit/Module_Receiving/ViewModels/ViewModel_Receiving_EditModeSourceSwitchTests.cs`
- [x] **T049** [US5] Test FR-020: a switch to an empty source shows the empty state, clears the pager, disables Save and leaves no rows that filtering can repopulate · `MTM_Receiving_Application.Tests/Unit/Module_Receiving/ViewModels/ViewModel_Receiving_EditModeSourceSwitchTests.cs`
- [x] **T050** [US5] Test FR-021: reading the same history date range twice leaves the editor showing only the history rows read and the live receipt draft unchanged · `MTM_Receiving_Application.Tests/Unit/Module_Receiving/ViewModels/ViewModel_Receiving_EditModeSourceSwitchTests.cs`

### Implementation

The implementation is the shared source-switch and history-isolation work in Phase 2 (T005, T023). This phase owns the tests above.

**Checkpoint**: Switching to an empty source leaves no stale rows or pending deletions, and history browsing never touches the live receipt draft.

---

## Phase 8: User Story 6 — Lookup and recommendation results never overwrite newer input (Priority: P2)

**Files**: `Module_Receiving/ViewModels/ViewModel_Receiving_LoadEntry.cs`, `Module_Receiving/ViewModels/ViewModel_Receiving_POEntry.cs`

### Tests

- [x] **T051** [US6] Test FR-022: a delayed recommendation read whose step changed or after leaving the step is discarded, recommended-location choices are cleared while a read runs, and loading state belongs to the current request only · `MTM_Receiving_Application.Tests/Unit/Module_Receiving/ViewModels/ViewModel_Receiving_LoadEntryStaleRecommendationTests.cs`
- [x] **T052** [US6] Test FR-023: a recommendation read failure surfaces an inline retry and leaves no unobserved exception · `MTM_Receiving_Application.Tests/Unit/Module_Receiving/ViewModels/ViewModel_Receiving_LoadEntryStaleRecommendationTests.cs`
- [x] **T053** [US6] Test FR-024: a delayed part lookup is discarded when the typed input, the flow mode or the step has changed, including after a fuzzy pick or quality dialog, and never applies a part or advances the workflow · `MTM_Receiving_Application.Tests/Unit/Module_Receiving/ViewModels/ViewModel_Receiving_POEntryStaleLookupTests.cs`
- [x] **T054** [US6] Test FR-025: a late-loaded Non-PO default does not overwrite text the operator has typed, and confirmation is blocked until the initial default is known · `MTM_Receiving_Application.Tests/Unit/Module_Receiving/Views/View_Receiving_NonPOEntryDialogTests.cs`
- [x] **T055** [US6] Test FR-026: a failed save-to-list or default update keeps the dialog open with the typed values and a retry, any overwrite decision is inline, and saving to the list and updating the default are honoured as separate opt-ins · `MTM_Receiving_Application.Tests/Unit/Module_Receiving/Views/View_Receiving_NonPOEntryDialogTests.cs`

### Implementation

**Wave 1 — independent (different files):**

- [x] **T056** [P] [US6] Version recommendation reads in `ViewModel_Receiving_LoadEntry`, incrementing on every new request and on leaving the step, clearing choices while a read runs and surfacing an inline retry on error · `Module_Receiving/ViewModels/ViewModel_Receiving_LoadEntry.cs` (FR-022, FR-023)
- [x] **T057** [P] [US6] Version part lookups in `ViewModel_Receiving_POEntry`, discarding a result when the typed input, flow mode or step changed, never applying a part or advancing the workflow · `Module_Receiving/ViewModels/ViewModel_Receiving_POEntry.cs` (FR-024)

The Non-PO dialog work is the shared Phase 2 task T027. This phase implements the two lookup view models and owns the tests above.

**Checkpoint**: A stale recommendation or lookup is discarded and cannot change a field, apply a part or advance the workflow; the Non-PO dialog preserves typing and recovers from write failures.

---

## Phase 9: User Story 7 — Receiver selection cannot start from stale rows (Priority: P2)

**Files**: none, the shared production work is owned by Phase 2.

### Tests

- [x] **T058** [US7] Test FR-027: rows are not selectable while the list is loading, after a failure, after a choice, off the step or when removed from the latest result; leaving the step invalidates pending reads and a late result is rejected · `MTM_Receiving_Application.Tests/Unit/Module_Receiving/ViewModels/ViewModel_Receiving_ReceiverSelectionStaleGateTests.cs`

### Implementation

The implementation is the shared selectable-row gate and stale-read work in Phase 2 (T025). This phase owns the test above.

**Checkpoint**: No click or keystroke on a stale receiver row starts a receipt, and a read finishing after leaving the step is ignored.

---

## Phase 10: User Story 8 — Provider errors are reported safely with a recovery path (Priority: P2)

**Files**: none, the shared production work is owned by Phase 2.

### Tests

- [x] **T059** [US8] Test FR-028: a provider error containing a test server name renders only the safe message with `Reference {incident}` and Retry, and one restricted log entry holds the original detail under the same code with no provider, procedure, server or exception text in the operator message · `MTM_Receiving_Application.Tests/Unit/Module_Receiving/Helpers/Helper_Receiving_OperatorMessageTests.cs`

### Implementation

The implementation is the shared operator message helper and its call sites in Phase 2 (T004, T007, T021, T025, T027). This phase owns the test above.

**Checkpoint**: Every operator-facing failure shows a safe message, a recovery action and a reference code that maps to one restricted log entry.

---

## Phase 11: User Story 9 — Leaving the module asks before discarding unsaved edits (Priority: P2)

**Files**: `Module_Receiving/Views/View_Receiving_Workflow.xaml.cs`

### Tests

- [x] **T060** [US9] Test FR-029: both navigation checks consult the same draft state covering snapshot differences, staged deletions including filtered-out rows and the workflow draft; a running save blocks leaving; a clean view does not prompt; choosing to stay keeps the work · `MTM_Receiving_Application.Tests/Unit/Module_Receiving/ViewModels/ViewModel_Receiving_EditModeDraftStateTests.cs`

### Implementation

**Wave 1 — single task:**

- [x] **T061** [US9] Make `ConfirmLeaveModuleAsync` consult the shared draft state, block while a save is running and skip the prompt when nothing is pending · `Module_Receiving/Views/View_Receiving_Workflow.xaml.cs` (FR-029)

**Checkpoint**: Leaving the module with any unsaved edit or staged deletion prompts first, a save in progress blocks leaving, and a clean view leaves without a prompt.

---

## Phase 12: User Story 10 — Dialogs and guided screens stay usable at compact widths (Priority: P3)

**Files**: `Module_Receiving/Dialogs/Dialog_Receiving_EditModeColumnChooser.xaml`, `Module_Receiving/Dialogs/Dialog_Receiving_EditModeColumnChooser.xaml.cs`, `Module_Receiving/Views/View_Receiving_ReceiverSelection.xaml`

### Tests

- [x] **T062** [US10] Test FR-030: at 800 x 500 and 960 x 540 effective pixels the column chooser fits the window with no fixed minimum, its footer stays outside the scroller with Apply reachable by keyboard, groups reflow to 1 below 620, 2 below 900 and 3 at 900 and above, and size and column count recompute on resize · `MTM_Receiving_Application.Tests/Unit/Module_Receiving/Views/Dialog_Receiving_EditModeColumnChooserReflowTests.cs`
- [x] **T063** [US10] Test FR-031: at compact widths the receiver header and row change to the two-line layout together, with receiver number and PO/line on the first line, the full part number on the second with explicit trimming, a tooltip and an accessible name, and estimates in a row keyboard can expand · `MTM_Receiving_Application.Tests/Unit/Module_Receiving/Views/View_Receiving_ReceiverSelectionCompactRowTests.cs`

### Implementation

**Wave 1 — independent (different files):**

- [x] **T064** [P] [US10] Remove the fixed minimum size, recompute size and 1, 2 or 3 column reflow at the 620 and 900 effective-pixel breakpoints on open and window resize, and keep the Apply and Cancel footer outside the scroller · `Module_Receiving/Dialogs/Dialog_Receiving_EditModeColumnChooser.xaml`, `Module_Receiving/Dialogs/Dialog_Receiving_EditModeColumnChooser.xaml.cs` (FR-030)
- [x] **T065** [P] [US10] Build the compact receiver header and two-line row, move estimates into a keyboard-expandable row, and bind the selectable-row gate from the view model · `Module_Receiving/Views/View_Receiving_ReceiverSelection.xaml` (FR-031, FR-027)

**Checkpoint**: The column chooser is fully operable at 800 x 500 and 960 x 540 effective pixels, and the compact receiver row keeps receiver, PO/line and part number distinguishable with keyboard-expandable estimates.

---

## Phase 13: User Story 11 — Status colors and content edges are consistent across themes (Priority: P3)

**Files**: `Module_Receiving/ViewModels/ViewModel_Receiving_Review.cs`, `Module_Receiving/Views/View_Receiving_Review.xaml`, `Module_Receiving/Views/View_Receiving_Review.xaml.cs`, `Module_Receiving/Views/View_Receiving_Workflow.xaml`

### Tests

- [x] **T066** [US11] Test FR-032: completion, review-counter and quality messages take success from `SystemFillColorSuccessBrush`, failure from the shared critical brush and warning from the shared themed warning template with no literal colors, and state their status in words in Light, Dark and contrast themes · `MTM_Receiving_Application.Tests/Unit/Module_Receiving/Views/View_Receiving_ThemeStatusTests.cs`
- [x] **T067** [US11] Test FR-033: every guided workflow step uses the same host-owned page inset with no competing per-page padding · `MTM_Receiving_Application.Tests/Unit/Module_Receiving/Views/View_Receiving_WorkflowInsetTests.cs`

### Implementation

**Wave 1 — independent (different files):**

- [x] **T068** [P] [US11] Implement themed review counters in words and colour in `ViewModel_Receiving_Review` · `Module_Receiving/ViewModels/ViewModel_Receiving_Review.cs` (FR-032)
- [x] **T069** [P] [US11] Move Review status messages to the shared theme resources · `Module_Receiving/Views/View_Receiving_Review.xaml`, `Module_Receiving/Views/View_Receiving_Review.xaml.cs` (FR-032)
- [x] **T070** [P] [US11] Apply the same host-owned page inset on every guided step · `Module_Receiving/Views/View_Receiving_Workflow.xaml` (FR-033)

**Checkpoint**: Status messages follow the active theme and state their outcome in words, and the header and first field align to the same inset on every guided step.

---

## Phase 14: User Story 12 — One quality-hold confirmation behaves the same in every entry mode (Priority: P3)

**Files**: none, the shared production work is owned by Phase 2.

### Tests

- [x] **T071** [US12] Test FR-034: Manual Entry and Edit Mode show the same shared confirmation with the same approval wording and theme-safe styling; cancel stops the save; an unavailable restriction check is handled the same way; an unrestricted part shows no confirmation; the initial hold notice stays distinct from the acknowledgement · `MTM_Receiving_Application.Tests/Unit/Module_Receiving/Services/Service_QualityHoldWarningConfirmationTests.cs`

### Implementation

The implementation is the shared quality-hold dialog, contract, service and view-model delegation in Phase 2 (T008, T017, T020, T026, T028). This phase owns the test above.

**Checkpoint**: Both entry modes ask for a quality hold through one shared confirmation with identical wording and theme-safe styling.

---

## Phase 15: User Story 13 — Saved reference removal is explicit and recoverable (Priority: P3)

**Files**: none, the shared production work is owned by Phase 2.

### Tests

- [x] **T072** [US13] Test FR-035: each saved reference delete button has the accessible name `Remove saved reference {value}`, asks for inline confirmation with Cancel as the safe choice, disables while in flight, ignores a double click, moves focus to the next row after removal, and shows a visible retry when deletion fails · `MTM_Receiving_Application.Tests/Unit/Module_Receiving/Views/View_Receiving_NonPOEntrySavedReferenceTests.cs`

### Implementation

The implementation is the shared Non-PO dialog work in Phase 2 (T027). This phase owns the test above.

**Checkpoint**: Removing a saved reference asks first, is named for its reference, and leaves the row in place with a retry when the delete fails.

---

## Phase 16: User Story 14 — The weight reminder stays readable and stops when hidden (Priority: P3)

**Files**: `Module_Receiving/ViewModels/ViewModel_Receiving_WeightQuantity.cs`, `Module_Receiving/Views/View_Receiving_WeightQuantity.xaml`, `Module_Receiving/Views/View_Receiving_WeightQuantity.xaml.cs`

### Tests

- [x] **T073** [US14] Test FR-036: a total change plays one short cue or shows a static total when system animations are disabled; hiding the step or unloading the view stops the cue; loading the same instance again applies sizing and total notifications exactly once per change · `MTM_Receiving_Application.Tests/Unit/Module_Receiving/Views/View_Receiving_WeightQuantityLifecycleTests.cs`

### Implementation

**Wave 1 — independent (different files):**

- [x] **T074** [P] [US14] Implement a single short cue or a static total, honor the animation setting and re-attach size and total notifications on every load · `Module_Receiving/ViewModels/ViewModel_Receiving_WeightQuantity.cs` (FR-036)
- [x] **T075** [P] [US14] Stop the cue when the step hides or the view unloads and re-attach notifications on load · `Module_Receiving/Views/View_Receiving_WeightQuantity.xaml`, `Module_Receiving/Views/View_Receiving_WeightQuantity.xaml.cs` (FR-036)

**Checkpoint**: The weight reminder plays once, stops when hidden or unloaded, and a reloaded instance updates exactly once per change.

---

## Phase 17: User Story 15 — Manual row removal only removes what the operator confirms (Priority: P3)

**Files**: none, the shared production work is owned by Phase 2.

### Tests

- [x] **T076** [US15] Test FR-038: removing a row with only a PO, only a quantity, only a location or any changed editable field asks for confirmation; a pristine row is removed without confirmation; with no dialog host a changed row is kept; and the confirmed target is the row the operator chose even when the selection changed while the prompt was open · `MTM_Receiving_Application.Tests/Unit/Module_Receiving/ViewModels/ViewModel_Receiving_ManualEntryRemovalTests.cs`

### Implementation

The implementation is the shared manual-entry removal work in Phase 2 (T026). This phase owns the test above.

**Checkpoint**: Any partially entered manual row prompts before removal, a missing dialog host keeps the row, and the confirmed row is the row removed.

---

## Phase 18: User Story 16 — The connection probe reports the real connection state (Priority: P3)

**Files**: none, the shared production work is owned by Phase 2.

### Tests

- [x] **T077** [US16] Test FR-037: `TestConnectionAsync` returns true for a reachable database and false with a logged error for an unreachable one, performing one bounded operation that does not hang · `MTM_Receiving_Application.Tests/Unit/Module_Receiving/Services/Service_MySQL_ReceivingProbeTests.cs`

### Implementation

The implementation is the shared probe in Phase 2 (T021). This phase owns the test above.

**Checkpoint**: The connection probe reports true only when the database answers and false with a logged error when it does not.

---

## Phase 19: Polish

**Files**: `Module_Receiving/Documentation/Changes-and-Decisions/Change-Log.md`, `MTM_Receiving_Application.slnx`, `MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj`

**Wave 1 — independent (different files):**

- [x] **T078** [P] Record the remediation decisions and their audit finding ids in the Module_Receiving change log · `Module_Receiving/Documentation/Changes-and-Decisions/Change-Log.md`

**⟶ Wait for Wave 1 to finish, then:**

**Wave 2 — single task:**

- [x] **T079** Validate against Success Criteria: build the solution, run the receiving unit and integration suites and the convention guard suite, and run the spec's manual UI checks (800 x 500 and 960 x 540 effective pixels, 200% scaling on 1920 x 1080, Light, Dark and contrast themes, keyboard-only Tab, Enter and Escape, and narrator names), fixing regressions · `MTM_Receiving_Application.slnx`, `MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj` (SC-001 to SC-018)

---

## Dependencies & Execution Order

**Phase dependencies**: Setup (Phase 1) → Foundational (Phase 2) → User Stories 1 to 16 (Phases 3 to 18, in priority order) → Polish (Phase 19). Every story phase depends on Phase 2; story phases own disjoint files, so after Phase 2 they have no dependency on each other and can run in any order.

- **Phase 1 (Setup)**: Wave 1 (T001) unblocks the edit-save, source-switch and draft-state test files.
- **Phase 2 (Foundational)**: Wave 1 (T002-T004) → Wave 2 (T005-T008) → Wave 3 (T009-T017) → Wave 4 (T018-T020) → Wave 5 (T021) → Wave 6 (T022) → Wave 7 (T023-T027) → Wave 8 (T028). Each wave blocks the next; Wave 7 blocks every story phase through the shared view models and dialog.
- **Phase 3 (US1)**: Tests (T029-T035) precede Wave 1 (T036); T036 blocks the FR-006 display check.
- **Phase 4 (US2)**: Tests only (T037-T038); no implementation wave.
- **Phase 5 (US3)**: Tests only (T039-T044); no implementation wave.
- **Phase 6 (US4)**: Tests only (T045-T047); no implementation wave.
- **Phase 7 (US5)**: Tests only (T048-T050); no implementation wave.
- **Phase 8 (US6)**: Tests (T051-T055) precede Wave 1 (T056-T057, parallel); T056 and T057 have no dependency on each other.
- **Phase 9 (US7)**: Test only (T058); no implementation wave.
- **Phase 10 (US8)**: Test only (T059); no implementation wave.
- **Phase 11 (US9)**: Test (T060) precedes Wave 1 (T061).
- **Phase 12 (US10)**: Tests (T062-T063) precede Wave 1 (T064-T065, parallel).
- **Phase 13 (US11)**: Tests (T066-T067) precede Wave 1 (T068-T070, parallel).
- **Phase 14 (US12)**: Test only (T071); no implementation wave.
- **Phase 15 (US13)**: Test only (T072); no implementation wave.
- **Phase 16 (US14)**: Test (T073) precedes Wave 1 (T074-T075, parallel).
- **Phase 17 (US15)**: Test only (T076); no implementation wave.
- **Phase 18 (US16)**: Test only (T077); no implementation wave.
- **Phase 19 (Polish)**: Wave 1 (T078) → Wave 2 (T079, the validation run).

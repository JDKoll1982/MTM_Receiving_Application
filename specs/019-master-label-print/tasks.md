# Tasks: Print Master Label

**Scale note.** This change spans roughly thirty-four files: one new table and three procedures, shared models and data access in `Module_Core`, one shared dialog in `Module_Shared`, a path resolver in `Module_Settings.Core`, and wiring plus settings across three action modules and three settings modules. Read the phase headers first. Phase 2 builds everything all five stories share; each story phase then owns a disjoint set of files, so Phase 3 onward can be handed to separate workers in any order.

**No setup phase.** The solution, the DevWinUI 11.2.0 and Windows App SDK 2.7.0 packages, the single application project, the test project, and the SQL auto-copy in `MTM_Database_Deployment.csproj` already exist. Adding folders or a baseline build task would be scaffolding, not work.

**Format.** `[P]` marks a task that touches different files from its wave and has no incomplete dependency. `[US#]` maps a task to a user story. Every path is relative to the repository root.

---

## Phase 2: Foundational (blocks every story)

Shared persistence, models, contracts, the pure payload builder, the DAO, the service, and the path resolver. No story work starts until this phase compiles and its tests pass.

### Wave 1: the persisted contract

- [x] **T001** Create the `master_label_data` table with the thirteen columns from `data-model.md`, both indexes (`idx_master_label_data_module_operator`, `idx_master_label_data_module_date`), no foreign key, no JSON or blob column, and no unique key on module, operator and label index (FR-014, FR-015) · `Database/Database_Deployment/Sql_Files/Schemas/53_Table_master_label_data.sql`

**⟶ Wait for Wave 1 to finish, then:**

### Wave 2: SQL objects and the deployment record (independent files)

- [x] **T002** [P] Create `sp_MasterLabelData_Insert` with the pinned parameter list, the module whitelist, the `piece_quantity > 0`, `source_row_count > 0` and `label_index > 0` checks, and the `p_new_id` / `p_status` / `p_error_message` outputs (FR-016, FR-023) · `Database/Database_Deployment/Sql_Files/StoredProcedures/Master/sp_MasterLabelData_Insert.sql`
- [x] **T003** [P] Create `sp_MasterLabelData_GetByOperator` filtered by module and operator and ordered by `label_index, id` · `Database/Database_Deployment/Sql_Files/StoredProcedures/Master/sp_MasterLabelData_GetByOperator.sql`
- [x] **T004** [P] Create `sp_MasterLabelData_ClearByOperator` deleting only the named module, the caller's own rows unless `p_clear_all = 1`, and failing when an own-clear has no employee number · `Database/Database_Deployment/Sql_Files/StoredProcedures/Master/sp_MasterLabelData_ClearByOperator.sql`
- [x] **T005** [P] Record the new table, the three procedures, the two separators and the four-field order in the deployment change log · `MTM_Database_Deployment/Documentation/Changes-and-Decisions/Change-Log.md`

**⟶ Wait for Wave 2 to finish, then:**

### Wave 3: shared types, contracts and the resolver seam (independent files)

- [x] **T006** [P] Add `Model_MasterLabel` with module, operator employee number and name, work date, PO number, part id, location, piece quantity, source row count, lot string, row data, label index, and created metadata (FR-007, FR-009, FR-010, FR-011, FR-012) · `Module_Core/Models/Master/Model_MasterLabel.cs`
- [x] **T007** [P] Add `Model_MasterLabelSourceRow` with Module, SourceRowId, LoadNumber, WeightQuantity, HeatLotNumber, InitialLocation, PoNumber, PartId, Location, WorkDate and OperatorEmployeeNumber (FR-003, FR-007, FR-025) · `Module_Core/Models/Master/Model_MasterLabelSourceRow.cs`
- [x] **T008** [P] Add `IDao_MasterLabelData` with `InsertAsync`, the transactional `InsertManyAsync`, `GetByOperatorAsync` and `ClearByOperatorAsync`, all returning `Model_Dao_Result` or `Model_Dao_Result<T>` · `Module_Core/Contracts/Services/IDao_MasterLabelData.cs`
- [x] **T009** [P] Add `IService_MasterLabelData` with `SaveAsync(module, labels)`, `GetByOperatorAsync(module, operatorEmployeeNumber)` and `ClearAsync(module, employeeNumber, clearAll)` · `Module_Core/Contracts/Services/IService_MasterLabelData.cs`
- [x] **T010** [P] Add `Model_SettingsLabelPathRequest` with Module, FooterButtonId, UserCategory, UserKey and SystemKey · `Module_Settings.Core/Models/Model_SettingsLabelPathRequest.cs`
- [x] **T011** [P] Add `IService_SettingsLabelPathResolver.ResolveAsync(request)` returning the resolved path or an empty string when nothing is configured · `Module_Settings.Core/Interfaces/IService_SettingsLabelPathResolver.cs`

**⟶ Wait for Wave 3 to finish, then:**

### Wave 4: the payload builder and its tests (independent files)

- [x] **T012** [P] Add `Helper_MasterLabelPayload` with `Clean` (pipe, CR and LF become one space), invariant `0.##` quantity formatting, `BuildLotNumbers` (one entry per row joined with `|`) and `BuildRowData` (one record per row joined with newline, no trailing newline, fields in `LoadNumber|WeightQuantity|HeatLotNumber|InitialLocation` order) (FR-010, FR-011) · `Module_Core/Helpers/Master/Helper_MasterLabelPayload.cs`
- [x] **T013** [P] Add the pure builder tests first: row count, one lot entry per row including an empty lot, `|` join, newline join with no trailing newline, fixed field order, comma preserved, pipe and CR and LF replaced by one space, and invariant `48` / `48.5` · `MTM_Receiving_Application.Tests/Unit/Module_Core/Helpers/Master/Helper_MasterLabelPayloadTests.cs`

**⟶ Wait for Wave 4 to finish, then:**

### Wave 5: data access, service and service tests (independent files)

- [x] **T014** [P] Add instance-based `Dao_MasterLabelData` over the three procedures. `InsertManyAsync` opens one connection and transaction, inserts every label, and rolls back on the first failure, mirroring `Dao_VolvoGeneratedLabelData.ReplaceForShipmentAsync` · `Module_Core/Data/Dao_MasterLabelData.cs`
- [x] **T015** [P] Add `Service_MasterLabelData`: `SaveAsync` delegates to `InsertManyAsync`, the read passes module and operator through, and the clear forwards module, employee number and the own/all flag. Log failures and return `Model_Dao_Result`; never throw · `Module_Core/Services/Service_MasterLabelData.cs`
- [x] **T016** [P] Add service tests with a mocked DAO: save passes every label in one `InsertManyAsync` call, read passes the requested module and operator, a DAO failure surfaces as a failed result without throwing, and nothing is written when the label list is empty · `MTM_Receiving_Application.Tests/Unit/Module_Core/Services/Master/Service_MasterLabelDataTests.cs`

**⟶ Wait for Wave 5 to finish, then:**

### Wave 6: path resolution

- [x] **T017** Implement `Service_SettingsLabelPathResolver`: read the footer button by id through `IService_SettingsUserLabelButtons`, then the user key through `Dao_SettingsCoreUser` with the session user id, then the system key through `IService_SettingsCoreFacade`; return the first non-empty value and an empty string when none is configured · `Module_Settings.Core/Services/Service_SettingsLabelPathResolver.cs`

---

## Phase 3: User Story 1, create one master label from the rows an operator picks (P1)

Files: `Module_Shared/Models/Master/Model_MasterLabelSourceRowViewModel.cs`, `Module_Shared/Models/Master/Model_MasterLabelPendingViewModel.cs`, `Module_Shared/ViewModels/ViewModel_Shared_MasterLabelDialog.cs`, `Module_Shared/Views/View_Shared_MasterLabelDialog.xaml`, `Module_Shared/Views/View_Shared_MasterLabelDialog.xaml.cs`, `Infrastructure/DependencyInjection/ModuleServicesExtensions.cs`, `Module_Receiving/ViewModels/ViewModel_Receiving_Workflow.cs`, `Module_Receiving/Views/View_Receiving_Workflow.xaml`, `Module_Dunnage/ViewModels/ViewModel_Dunnage_WorkFlowViewModel.ShellActions.cs`, `Module_Dunnage/Views/View_Dunnage_WorkflowView.xaml`.

This is the MVP slice. It owns the one shared dialog and the Receiving and Dunnage wiring. Volvo's action row is owned by US5.

### Tests

- [x] **T018** [US1] Add dialog view model tests with a mocked `IService_MasterLabelData` and `IService_LabelViewLauncher` first: `Add Master Label` with no ticks creates nothing and sets a selection-required `StatusMessage` (FR-022); a selection mixing PO, part, location, work date or operator is rejected with a message naming each differing field (FR-025); one add produces exactly one pending label whose `PieceQuantity` equals the exact sum, whose `SourceRowCount` equals the tick count, whose index is 1, and whose rows become assigned (FR-004, FR-006, FR-008, FR-009); `Save & Print` writes one label per pending card through the service and then launches the resolved file (FR-013, FR-030); an empty resolved path still saves and reports the master label file is not configured (US4 scenario 3); no pending view model exposes the pipe lot string or the newline per-row text (FR-029); the first label takes three operator actions (SC-007); confirming opens the configured file in the same session (SC-009) · `MTM_Receiving_Application.Tests/Unit/Module_Shared/ViewModels/Master/ViewModel_Shared_MasterLabelDialogTests.cs`

### Implementation

**Wave 1: dialog row models (independent files)**

- [x] **T019** [P] [US1] Add `Model_MasterLabelSourceRowViewModel` with `IsSelected`, `IsAssigned`, a `Description` line naming load number, part id, quantity and lot, and the underlying source row · `Module_Shared/Models/Master/Model_MasterLabelSourceRowViewModel.cs`
- [x] **T020** [P] [US1] Add `Model_MasterLabelPendingViewModel` with Rows, SourceRowCount, a read-only `PieceQuantity` that is the exact sum, `LotNumbersDisplay` (lots joined with comma and space), `LabelIndex` and the identity values. Expose no payload string · `Module_Shared/Models/Master/Model_MasterLabelPendingViewModel.cs`

**⟶ Wait for Wave 1 to finish, then:**

**Wave 2: dialog view model**

- [x] **T021** [US1] Add `ViewModel_Shared_MasterLabelDialog` with `SourceRows`, `PendingLabels`, `UnassignedCount`, `PendingCount`, `IsSaving`, `StatusMessage`, and the `AddMasterLabelCommand`, `RemovePendingLabelCommand` and `SaveAndPrintCommand`. It enforces one label per row, index 1..N without renumbering on remove, mixed-identity rejection, zero-pending no-op, save before launch, the not-configured report, and `Growl` status text · `Module_Shared/ViewModels/ViewModel_Shared_MasterLabelDialog.cs`

**⟶ Wait for Wave 2 to finish, then:**

**Wave 3: the dialog surface**

- [x] **T022** [US1] Add the dialog view rooted at `dev:WindowedContentDialog`, resizable and wide enough for the tick list beside the pending column: one `dev:CheckBoxWithDescriptionControl` per row, one `dev:Card` per pending label with a remove action, `Add Master Label`, `Save & Print` as a `dev:ProgressButton` with a `dev:LoadingIndicator`, one `dev:Growl`, and `Cancel` (FR-002, FR-026, FR-027, FR-028, FR-030, FR-031). `x:Bind` only; the code-behind holds `InitializeAsync` and `ShowAsync` and nothing else · `Module_Shared/Views/View_Shared_MasterLabelDialog.xaml`, `Module_Shared/Views/View_Shared_MasterLabelDialog.xaml.cs`

**⟶ Wait for Wave 3 to finish, then:**

**Wave 4: registration**

- [x] **T023** [US1] Register `IDao_MasterLabelData` and `IService_MasterLabelData` with the existing DAO and service lifetime convention, `IService_SettingsLabelPathResolver`, and the dialog view with its view model as transient. Register nothing in `App.xaml.cs` · `Infrastructure/DependencyInjection/ModuleServicesExtensions.cs`

**⟶ Wait for Wave 4 to finish, then:**

**Wave 5: Receiving and Dunnage wiring (independent modules)**

- [x] **T024** [P] [US1] Receiving: inject the dialog, add `OpenMasterLabelDialogCommand` that reads `GetCurrentLabelDataAsync`, filters to the signed-in operator, projects `Model_MasterLabelSourceRow`, resolves the master path with `IService_SettingsLabelPathResolver`, and opens the dialog (FR-001, FR-003). Add a `Print Master Label` button to the completion label panel beside "Print the symbol over" · `Module_Receiving/ViewModels/ViewModel_Receiving_Workflow.cs`, `Module_Receiving/Views/View_Receiving_Workflow.xaml`
- [x] **T025** [P] [US1] Dunnage: inject the dialog, add `OpenMasterLabelDialogCommand` that reads `GetActiveLabelDataAsync`, filters to the signed-in operator, projects `Model_MasterLabelSourceRow` with `label_number` as load and `quantity` as weight, resolves the path, and opens the dialog (FR-001, FR-003). Add a `Print Master Label` overlay button on the Review step · `Module_Dunnage/ViewModels/ViewModel_Dunnage_WorkFlowViewModel.ShellActions.cs`, `Module_Dunnage/Views/View_Dunnage_WorkflowView.xaml`

**Checkpoint: US1 is independently functional.** In Receiving or Dunnage an operator can open the one shared dialog, tick rows, add one master label with a computed read-only total, save it, and launch the configured master file, or see that the file is not configured.

---

## Phase 4: User Story 2, build several master labels in one session (P2)

Files: `MTM_Receiving_Application.Tests/Unit/Module_Shared/ViewModels/Master/ViewModel_Shared_MasterLabelDialogMultiLabelTests.cs`.

### Tests

- [x] **T026** [US2] Add the multi-label dialog tests first: a row already in a pending card cannot be selected into another (FR-006); five adds produce indices 1 through 5 and removing the middle card does not renumber the rest (FR-012, FR-028); twenty rows of 48 pieces yield five labels of 192 pieces with every row in exactly one (FR-005, FR-008, SC-001, SC-002, SC-003); `UnassignedCount` and `PendingCount` track the split (FR-006); `Save & Print` with zero pending cards calls neither the service nor the launcher (FR-022) · `MTM_Receiving_Application.Tests/Unit/Module_Shared/ViewModels/Master/ViewModel_Shared_MasterLabelDialogMultiLabelTests.cs`

### Implementation

No new production file. The shared dialog view model built in Phase 3 already supports repeated `Add Master Label`, index counting and zero-pending confirmation; this phase proves those behaviors and adds no code.

**Checkpoint: US2 is independently proven.** The 960-into-five-192s case passes in the unit suite and no source row can be counted twice.

---

## Phase 5: User Story 3, master labels clear with the module label data (P3)

Files: `Module_Receiving/Services/Service_ReceivingWorkflow.cs`, `Module_Dunnage/Services/Service_DunnageWorkflow.cs`, `Module_Volvo/Handlers/Commands/ClearLabelDataCommandHandler.cs`.

### Tests

- [x] **T027** [US3] Add clear tests with a mocked DAO first: an own clear calls `ClearByOperatorAsync` with the module, the employee number and `clearAll = false`; a clear-everything calls it with `true`; a DAO failure returns a failed result without throwing (FR-017, FR-024, SC-004, SC-005) · `MTM_Receiving_Application.Tests/Unit/Module_Core/Services/Master/Service_MasterLabelDataClearTests.cs`

### Implementation

**Wave 1: one hook per module (independent files)**

- [x] **T028** [P] [US3] Receiving: after `ClearLabelDataToHistoryAsync` succeeds inside `ResetLabelDataAsync`, call `IService_MasterLabelData.ClearAsync("Receiving", employeeNumber, clearAllRows)` and keep the existing Admin/Developer gate and messaging unchanged · `Module_Receiving/Services/Service_ReceivingWorkflow.cs`
- [x] **T029** [P] [US3] Dunnage: after the existing label clear succeeds inside `ClearLabelDataAsync`, call `ClearAsync("Dunnage", employeeNumber, clearAllRows)` and keep the existing gate unchanged · `Module_Dunnage/Services/Service_DunnageWorkflow.cs`
- [x] **T030** [P] [US3] Volvo: after `ClearToHistoryAsync` succeeds inside `Handle`, call `ClearAsync("Volvo", employeeNumber, request.ClearAllRows)` and keep the existing authorization gate unchanged · `Module_Volvo/Handlers/Commands/ClearLabelDataCommandHandler.cs`

**Checkpoint: US3 is independently functional.** Each module's ordinary clear removes that operator's master rows for that module only, and its clear-everything form removes every operator's rows for that module.

---

## Phase 6: User Story 4, set the Master Label file per module (P4)

Files: `Module_Settings.Core/Defaults/settings.manifest.json`, `Module_Receiving/Settings/ReceivingSettingsKeys.cs`, `Module_Dunnage/Settings/DunnageSettingsKeys.cs`, `Module_Volvo/Settings/VolvoSettingsKeys.cs`, `Module_Receiving/Contracts/IService_ReceivingUserLabelSettings.cs`, `Module_Receiving/Services/Service_ReceivingUserLabelSettings.cs`, `Module_Dunnage/Contracts/IService_DunnageUserLabelSettings.cs`, `Module_Dunnage/Services/Service_DunnageUserLabelSettings.cs`, `Module_Volvo/Contracts/IService_VolvoUserLabelSettings.cs`, `Module_Volvo/Services/Service_VolvoUserLabelSettings.cs`, `Module_Settings.Receiving/ViewModels/ViewModel_Settings_Receiving_LabelPaths.cs`, `Module_Settings.Receiving/Views/View_Settings_Receiving_LabelPaths.xaml`, `Module_Settings.Receiving/Views/View_Settings_Receiving_LabelPaths.xaml.cs`, `Module_Settings.Dunnage/ViewModels/ViewModel_Settings_Dunnage_LabelPaths.cs`, `Module_Settings.Dunnage/Views/View_Settings_Dunnage_LabelPaths.xaml`, `Module_Settings.Dunnage/Views/View_Settings_Dunnage_LabelPaths.xaml.cs`, `Module_Settings.Volvo/ViewModels/ViewModel_Settings_Volvo_LabelPaths.cs`, `Module_Settings.Volvo/Views/View_Settings_Volvo_LabelPaths.xaml`, `Module_Settings.Volvo/Views/View_Settings_Volvo_LabelPaths.xaml.cs`.

### Tests

- [x] **T031** [US4] Add resolver tests first: a footer button path wins over both settings, the user key wins over the system key, the system key is used when the other two are empty, and an unknown footer id falls through (FR-019) · `MTM_Receiving_Application.Tests/Unit/Module_Settings.Core/Services/Service_SettingsLabelPathResolverTests.cs`
- [x] **T032** [US4] Add the Receiving settings round-trip test: save a master path through the view model, reload, and read the same value back; an empty value saves; a non-empty invalid path is rejected (FR-018, SC-006) · `MTM_Receiving_Application.Tests/Unit/Module_Settings/Receiving/ViewModels/ViewModel_Settings_Receiving_LabelPathsTests.cs`
- [x] **T033** [US4] Add the Dunnage settings round-trip test with the same three cases (FR-018, SC-006) · `MTM_Receiving_Application.Tests/Unit/Module_Settings.Dunnage/ViewModels/ViewModel_Settings_Dunnage_LabelPathsTests.cs`
- [x] **T034** [US4] Add the Volvo settings round-trip test with the same three cases (FR-018, SC-006) · `MTM_Receiving_Application.Tests/Unit/Module_Settings.Volvo/ViewModels/ViewModel_Settings_Volvo_LabelPathsTests.cs`

### Implementation

**Wave 1: keys and the manifest (independent files)**

- [x] **T035** [P] [US4] Add the three system-scoped fallback entries `Receiving.Labels.MasterReceivingLabelPath`, `Dunnage.Labels.MasterDunnageLabelPath` and `Volvo.Labels.MasterVolvoLabelPath`, each an empty String at System scope with the existing `.lbl` validation wording · `Module_Settings.Core/Defaults/settings.manifest.json`
- [x] **T036** [P] [US4] Add `UserLabels.MasterLabelPath` and `Labels.MasterReceivingLabelPath` constants · `Module_Receiving/Settings/ReceivingSettingsKeys.cs`
- [x] **T037** [P] [US4] Add `UserLabels.MasterLabelPath` and `Labels.MasterDunnageLabelPath` constants · `Module_Dunnage/Settings/DunnageSettingsKeys.cs`
- [x] **T038** [P] [US4] Add `UserLabels.MasterLabelPath` and `Labels.MasterVolvoLabelPath` constants · `Module_Volvo/Settings/VolvoSettingsKeys.cs`

**⟶ Wait for Wave 1 to finish, then:**

**Wave 2: one user-scoped method pair per module (independent files)**

- [x] **T039** [P] [US4] Receiving user label settings: add `GetMasterLabelPathAsync` and `SaveMasterLabelPathAsync` to the interface and service, using the existing `GetUserLabelPathAsync` / `SaveUserLabelPathAsync` helpers · `Module_Receiving/Contracts/IService_ReceivingUserLabelSettings.cs`, `Module_Receiving/Services/Service_ReceivingUserLabelSettings.cs`
- [x] **T040** [P] [US4] Dunnage user label settings: add the same master path get and save pair to the interface and service · `Module_Dunnage/Contracts/IService_DunnageUserLabelSettings.cs`, `Module_Dunnage/Services/Service_DunnageUserLabelSettings.cs`
- [x] **T041** [P] [US4] Volvo user label settings: add the same master path get and save pair to the interface and service · `Module_Volvo/Contracts/IService_VolvoUserLabelSettings.cs`, `Module_Volvo/Services/Service_VolvoUserLabelSettings.cs`

**⟶ Wait for Wave 2 to finish, then:**

**Wave 3: one `Master Label` field per settings page (independent modules)**

- [x] **T042** [P] [US4] Receiving label paths page: add `MasterLabelPath`, load it and save it through the new method, and add a `Master Label` field with a `Browse...` button mirroring the existing Mini-Receiving field. Keep the code-behind to the Browse picker only · `Module_Settings.Receiving/ViewModels/ViewModel_Settings_Receiving_LabelPaths.cs`, `Module_Settings.Receiving/Views/View_Settings_Receiving_LabelPaths.xaml`, `Module_Settings.Receiving/Views/View_Settings_Receiving_LabelPaths.xaml.cs`
- [x] **T043** [P] [US4] Dunnage label paths page: add `MasterLabelPath`, load and save it, and add the `Master Label` field with Browse · `Module_Settings.Dunnage/ViewModels/ViewModel_Settings_Dunnage_LabelPaths.cs`, `Module_Settings.Dunnage/Views/View_Settings_Dunnage_LabelPaths.xaml`, `Module_Settings.Dunnage/Views/View_Settings_Dunnage_LabelPaths.xaml.cs`
- [x] **T044** [P] [US4] Volvo label paths page: add `MasterLabelPath`, load and save it, and add the `Master Label` field with Browse · `Module_Settings.Volvo/ViewModels/ViewModel_Settings_Volvo_LabelPaths.cs`, `Module_Settings.Volvo/Views/View_Settings_Volvo_LabelPaths.xaml`, `Module_Settings.Volvo/Views/View_Settings_Volvo_LabelPaths.xaml.cs`

**Checkpoint: US4 is independently functional.** Each of the three settings pages stores a master path for the user, survives reopening, falls back to its system key, and reports an unconfigured file without blocking a save.

---

## Phase 7: User Story 5, Volvo's mini label entry is gone and the row is correct (P5)

Files: `Module_Volvo/ViewModels/ViewModel_Volvo_ShipmentEntry.cs`, `Module_Volvo/Views/View_Volvo_ShipmentEntry.xaml`.

### Tests

- [x] **T045** [US5] Add the Volvo action-row contract test first: the view contains `Print Master Label` and `Print Label`, contains no `Print Mini Label` and no `OpenMiniVolvoLabelCommand`, and the view model exposes no mini-label command (FR-020) · `MTM_Receiving_Application.Tests/Unit/Module_Volvo/Views/View_Volvo_ShipmentEntryContractTests.cs`

### Implementation

**Wave 1: the Volvo action row**

- [x] **T046** [US5] Add `OpenMasterLabelDialogCommand` that reads the generated-label rows, filters to the signed-in operator, maps `part_number` to part and `quantity` to weight with empty load, lot and location, resolves the path, and opens the dialog (FR-001, FR-003, FR-020). Add `Print Master Label` beside `Complete Shipment` and `Print Label` bound to the existing `OpenVolvoLabelCommand`. Delete nothing: no mini button or mini command exists, so removal is satisfied by absence · `Module_Volvo/ViewModels/ViewModel_Volvo_ShipmentEntry.cs`, `Module_Volvo/Views/View_Volvo_ShipmentEntry.xaml`

**Checkpoint: US5 is independently functional.** The Volvo action row has no mini label, `Print Label` behaves exactly as before, and `Print Master Label` opens the shared dialog.

---

## Phase 8: Polish

### Wave 1: documentation (independent files)

- [x] **T047** [P] Record the shared code in the change logs: the table and procedures, the payload separators, the service and DAO, the dialog, the resolver and its order, and the superseded editable-quantity wording · `Module_Core/Documentation/Changes-and-Decisions/Change-Log.md`, `Module_Shared/Documentation/Changes-and-Decisions/Change-Log.md`, `Module_Settings.Core/Documentation/Changes-and-Decisions/Change-Log.md`, `MTM_Receiving_Application.Tests/Documentation/Changes-and-Decisions/Change-Log.md`
- [x] **T048** [P] Record the action module changes: the `Print Master Label` action in each of the three views, Volvo's `Print Label` addition, the absent mini label, and each clear hook · `Module_Receiving/Documentation/Changes-and-Decisions/Change-Log.md`, `Module_Dunnage/Documentation/Changes-and-Decisions/Change-Log.md`, `Module_Volvo/Documentation/Changes-and-Decisions/Change-Log.md`
- [x] **T049** [P] Record the new `Master Label` field, user key and system fallback on each settings page · `Module_Settings.Receiving/Documentation/Changes-and-Decisions/Change-Log.md`, `Module_Settings.Dunnage/Documentation/Changes-and-Decisions/Change-Log.md`, `Module_Settings.Volvo/Documentation/Changes-and-Decisions/Change-Log.md`
- [x] **T050** [P] Document the master label table, both separators, the separator-substitution rule, the computed quantity, and the footer-then-user-then-system path order · `.github/instructions/architecture/labelview-mainwindow-user-label-buttons.instructions.md`

**⟶ Wait for Wave 1 to finish, then:**

### Wave 2: validation

- [x] **T051** Validate against Success Criteria. Run `dotnet build MTM_Receiving_Application.slnx`, `dotnet build MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj`, and `dotnet test MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj --filter "FullyQualifiedName~Tests.Unit."`. Confirm one dialog only in the tree (SC-008), no file, CSV or JSON persistence (FR-021), no Infor Visual write, the 960-into-five-192s test (SC-001 to SC-003), and a clean ConventionGuardTests run (FR-031, SC-010)

---

## Dependencies & Execution Order

**Phase order.** Phase 2 Foundational completes before any story. Then the five story phases may run in any order because each owns disjoint files; the priority order is US1, US2, US3, US4, US5. Polish runs last.

**Foundational waves.** Wave 1 (table) blocks Wave 2 (procedures and deployment log). Wave 2 blocks Wave 3 (models and contracts). Wave 3 blocks Wave 4 (builder), Wave 5 (DAO and service) and Wave 6 (resolver). Waves 4 and 5 and 6 have no dependency on each other and could run together; they are separated here only so each lands as one verifiable unit.

**US1 waves.** Tests first, then row models (Wave 1), dialog view model (Wave 2), dialog view (Wave 3), DI registration (Wave 4), then Receiving and Dunnage wiring in parallel (Wave 5). Every later story depends on US1's dialog and its DI registration.

**US2.** Tests only, against the Phase 3 dialog view model.

**US3.** Test first, then the three clear hooks in parallel. It depends on Foundational only, not on US1 or US2.

**US4.** Tests first, then keys and manifest (Wave 1), user settings method pairs (Wave 2), settings pages (Wave 3). It depends on Foundational only.

**US5.** Test first, then the Volvo action row. It depends on US1's dialog and registration.

**Polish.** Documentation waits for every code phase; validation waits for documentation and every code phase.

---

## Phase 9: Convergence

- [x] **T052** `CRITICAL` Stop resolving the master label path through the module's ordinary footer label button: pass a master-specific footer button id in the Receiving, Dunnage and Volvo view models instead of `receiving` / `dunnage` / `volvo`, so a configured ordinary `Print Label` path cannot outrank the user-scoped and system-scoped master paths (no master footer button exists today, so tier 1 must stay empty until one is configured), and add a regression test proving the ordinary module footer path does not override the master path per FR-019, US4/AC2 and research D4 (contradicts) · `Module_Receiving/ViewModels/ViewModel_Receiving_Workflow.cs`, `Module_Dunnage/ViewModels/ViewModel_Dunnage_WorkFlowViewModel.cs`, `Module_Volvo/ViewModels/ViewModel_Volvo_ShipmentEntry.cs`, `MTM_Receiving_Application.Tests/Unit/Module_Settings.Core/Services/Service_SettingsLabelPathResolverTests.cs`

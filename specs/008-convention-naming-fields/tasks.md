# Tasks: Convention Cleanup 1 — Private Field Names

**Feature**: `008-convention-naming-fields` | **Spec**: [spec.md](./spec.md) | **Plan**: [plan.md](./plan.md)
**Size**: oversized (183 renames)

## How the files are owned

A private field cannot be referenced outside its declaring type, so **one file is one task** and
no two tasks in this list share a file. Tasks within a wave are `[P]` (parallel-safe). The work
list is `convention-violations.json` filtered on `rule == "naming.static-field-s"` and
`rule == "naming.private-field-underscore"` — read the file:line:name from there rather than
re-deriving it, because the scan knows which members are private.

Order inside a file: rename the declaration, then every reference in the same file, then build.

## Phase 1: Setup

Nothing to set up. No package, no project, no configuration change.

- [x] **T000** Record the baseline: `dotnet build MTM_Receiving_Application.slnx` and
  `dotnet test MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj`, saving
  the pass count. Every later phase compares against this number.

## Phase 2: Foundational — the shell window (highest fan-out, do first)

`MainWindow` is a partial class spread over three files and every navigation route reads its
static tables, so it lands first and alone.

- [x] **T001** Rename `ShutdownTimeout` → `s_shutdownTimeout` · `App.xaml.cs:36`
- [x] **T002** Rename `_navRoutes`, `_searchDestinations`, `_searchCommandDestinations`,
  `_searchDestinationsByKey`, `_searchCommandNames` → `s_navRoutes`, `s_searchDestinations`,
  `s_searchCommandDestinations`, `s_searchDestinationsByKey`, `s_searchCommandNames` ·
  `MainWindow.Search.cs:86,127,130,133,138`, plus their references at
  `MainWindow.Search.cs:155,976`
- [x] **T003** Rename `_settingsRoutes` → `s_settingsRoutes` and `ModuleAccentMap` →
  `s_moduleAccentMap` · `MainWindow.xaml.cs:533,1265`

## Phase 3: User Story 2 — the one observable outlier (34)

- [x] **T004** Rename all 34 `[ObservableProperty]` backing fields to `_camelCase`
  (`preferredServer` → `_preferredServer` … `stepHint` → `_stepHint`) · `MTM_Database_Deployment/ViewModels/ViewModel_DatabaseDeployment.cs:32-…`
  Confirm afterwards that the generated properties (`PreferredServer`, `FallbackServer`, `Port`,
  `Database`, `DatabaseIndex`, `UserName`, `Password`, `StepIndex`, `StepTitle`, `StepHint`, …)
  are unchanged, and that the matching `View_*.xaml` in `MTM_Database_Deployment/Views/` still
  binds them.

## Phase 4: User Story 1 — Module_Core (41 statics, 27 files)

**Wave 1 — one field per file:**

- [x] **T005** [P] `Module_Core/Helpers/Database/Helper_Database_StoredProcedure.cs` (1)
- [x] **T006** [P] `Module_Core/Helpers/UI/Helper_MaterialIcons.cs` (1)
- [x] **T007** [P] `Module_Core/Services/Service_AppSettings.cs` (1)
- [x] **T008** [P] `Module_Core/Services/Service_LabelViewLauncher.cs` (1)
- [x] **T009** [P] `Module_Core/Services/Database/Service_InforVisualMockDataCatalog.cs` (1)
- [x] **T010** [P] `Module_Core/Services/Database/Service_VisualCredentialValidator.cs` (1)
- [x] **T011** [P] `Module_Core/Converters/Converter_PartIDToQualityHoldTextColor.cs` (1)
- [x] **T012** [P] `Module_Core/Converters/Converter_QualityHoldToTextColor.cs` (1)

**Wave 2 — multi-field files, each independent:**

- [x] **T013** [P] `Module_Core/Converters/Converter_DeliveryStatusToBrush.cs` (5: `ClosedBrush`,
  `LateBrush`, `PartialBrush`, `OnTimeBrush`, `DefaultBrush`)
- [x] **T014** [P] `Module_Core/Behaviors/Behavior_TextBoxCharacterCasing.cs` (4: `Comparison`,
  `PresetHeatLotExceptions`, `ForceUppercaseProperty`, `IsUpdatingTextProperty`) — these are
  `DependencyProperty` registrations; rename both the field and its `nameof()` uses
- [x] **T015** [P] `Module_Core/Converters/Converter_VolvoPoStatusToBrush.cs` (3)
- [x] **T016** [P] `Module_Core/Helpers/Database/Helper_Database_Variables.cs` (3)
- [x] **T017** [P] `Module_Core/Converters/Converter_PartIDToQualityHoldBrush.cs` (2)
- [x] **T018** [P] `Module_Core/Converters/Converter_VolvoDiscrepancyBorderBrush.cs` (2)
- [x] **T019** [P] `Module_Core/Helpers/UI/Helper_KeyboardShortcuts.cs` (2)
- [x] **T020** [P] `Module_Core/Helpers/UI/Helper_UI_ThemeTextBrush.cs` (2)
- [x] **T021** [P] `Module_Core/Helpers/UI/Helper_WindowExtensions.cs` (2)
- [x] **T022** [P] `Module_Core/Services/Authentication/Service_Authentication.cs` (2)
- [x] **T023** [P] `Module_Core/Services/Authentication/Service_UserPrivileges.cs` (2)
- [x] **T024** [P] `Module_Core/Services/Database/Service_ErrorHandler.cs` (2)
- [x] **T025** [P] `Module_Core/Services/Versioning/Service_SoftwareVersionMonitor.cs` (2)
- [x] **T026** Remaining `Module_Core` single-field files not listed above (11 files) — read the
  remaining `naming.static-field-s` rows whose path starts `Module_Core/`

## Phase 5: User Story 1 — Module_Receiving (25 statics)

- [x] **T027** [P] `Module_Receiving/Views/View_Receiving_Workflow.xaml.cs` (3)
- [x] **T028** [P] `Module_Receiving/Models/Model_ReceivingLoad.cs` (2)
- [x] **T029** [P] `Module_Receiving/Services/Service_ReceivingValidation.cs` (2)
- [x] **T030** [P] `Module_Receiving/ViewModels/ViewModel_Receiving_EditMode.cs` (2)
- [x] **T031** [P] `Module_Receiving/ViewModels/ViewModel_Receiving_ManualEntry.cs` (2)
- [x] **T032** [P] `Module_Receiving/ViewModels/ViewModel_Receiving_Workflow.cs` (2)
- [x] **T033** Remaining `Module_Receiving` single-field files (14): `Dao_ReceivingLabelData.cs`,
  `Helper_LabelOverlayPrinter.cs`, `Helper_ReceivingLoadSearch.cs`,
  `Helper_ReceivingLotMarkingNeeds.cs`, `Service_ReceivingLabelOverlaySettings.cs`,
  `Service_ReceivingWorkflow.cs`, `ViewModel_Receiving_PackageType.cs`,
  `ViewModel_Receiving_POEntry.cs`, `View_Receiving_EditMode.xaml.cs`,
  `View_Receiving_ManualEntry.xaml.cs`, `View_Receiving_POEntry.xaml.cs`,
  `Dialog_Receiving_EditModeColumnChooser.xaml.cs` and any remainder in the report

## Phase 6: User Story 1 — remaining modules (47 statics)

- [x] **T034** [P] `Module_Dunnage/Helpers/Helper_DunnageImagePaths.cs` (4)
- [x] **T035** [P] `Module_Dunnage/Helpers/Helper_DunnagePoNumber.cs` (2)
- [x] **T036** [P] `Module_Dunnage/ViewModels/ViewModel_Dunnage_EditModeViewModel.cs` (2)
- [x] **T037** [P] remaining `Module_Dunnage` singles (7)
- [x] **T038** [P] `Module_Scanner/Services/Service_ScannerExecution.cs` (2) and
  `Service_ScannerHotkey.cs` (2); plus `Helper_ScannerAccess.cs`, `Service_ScannerAccessPolicy.cs`
- [x] **T039** [P] `Module_Settings.Core/ViewModels/ViewModel_Settings_System.cs` (2),
  `Views/View_Settings_CoreWindow.xaml.cs` (2), and 4 singles
- [x] **T040** [P] `Module_Shared/Helpers/Helper_SharedLocationFormat.cs` (2),
  `Module_Shared/Helpers/Helper_SharedPartNumberFormat.cs` (1),
  `Module_Shared/Views/Controls/Control_Shared_TypedLookupTextBox.xaml.cs` (1)
- [x] **T041** [P] `Module_ShipRec_Tools/Services/Service_Tool_DunnageBook.cs` (2) and 4 singles
- [x] **T042** [P] `MTM_Database_Deployment/Models/Model_TableSnapshot.cs` (1) and
  `Services/Service_DeploymentSettings.cs` (1)
- [x] **T043** [P] `Module_Reconciliation`, `Module_Reprint`, `Module_Settings.Receiving`,
  `Module_Settings.Dunnage`, `Module_Settings.Volvo`, `Module_Volvo`, `Module_Reporting`,
  `Module_Settings.Reporting` singles

## Phase 7: User Story 1 — test project (35 statics, 25 files)

- [x] **T044** [P] `MTM_Receiving_Application.Tests/Unit/Module_Receiving/Helpers/Helper_ReceivingEditModeBatchValueTests.cs` (4)
- [x] **T045** [P] `MTM_Receiving_Application.Tests/Integration/Database/StoredProcedureCoverage/StoredProcedureRepository.cs` (3)
- [x] **T046** [P] `MTM_Receiving_Application.Tests/Unit/Module_Receiving/Views/View_Receiving_ReceiverSelectionColumnsTests.cs` (3)
- [x] **T047** [P] `.../ReconciliationStoredProcedureTests.cs` (2), `.../ReportingStoredProcedureTests.cs` (2),
  `ReceivingAnalyticsAppStoredProcedureTests.cs` (2)
- [x] **T048** [P] `.../ViewModel_ReconciliationMainTests.cs` (2), `SearchDestinationCatalogTests.cs` (2),
  `Service_Tool_ReceivingAnalyticsAppTests.cs` (2)
- [x] **T049** [P] remaining test singles (13 files)

## Phase 8: Documentation — so the rule survives the change

- [x] **T050** Add the field-naming rule to `.github/instructions/languages/csharp.instructions.md`:
  a private instance field is `_camelCase`, a private static field is `s_camelCase`, a
  thread-static field is `t_camelCase`, and a `const` is `PascalCase`. State the
  `[ObservableProperty]` case explicitly: the backing field is `_camelCase` and the generated
  property keeps its `PascalCase` name.
- [x] **T051** Append the change note to
  `Module_Core/Documentation/Changes-and-Decisions/Change-Log.md` (validation slice) and to each
  module's `Documentation/Changes-and-Decisions/Change-Log.md` whose files were touched, with the
  date and the field count.
- [x] **T052** Refresh the `Last Updated:` line in every documentation file touched by T051, per
  `module-doc-maintenance.instructions.md`.
- [x] **T053** Update the `DOC-META-START` block in `.github/instructions/languages/csharp.instructions.md`:
  new `Last Updated` date and a Quick TOC line for the naming section.

## Validation

- Re-run the convention scan: `naming.static-field-s` = 0, `naming.private-field-underscore` = 0.
- `dotnet build MTM_Receiving_Application.slnx` — 0 errors.
- `dotnet test MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj` — same
  pass count as T000.
- `git diff --stat` lists only `.cs` and `.md` files.
- Spot-check the three highest-fan-out renames by hand: `MainWindow.Search.cs`, `App.xaml.cs`,
  `ViewModel_DatabaseDeployment.cs`.

## Guardrails

- Rename only the fields named in `convention-violations.json`; do not sweep with a fresh regex
  and catch public or internal members.
- Never rename an `[ObservableProperty]` field in a way that changes the generated property name.
- Never touch a `.xaml` file in this spec; if a rename seems to need one, the rename is wrong.
- Never reformat a file you are already editing; a rename is the only change in each diff.
- Never `git add -A`; stage per module so a bad rename is one `git checkout --` away.
- Do not start spec 009 until this spec's validation block passes.

## Completion Criteria

- 149 static fields and 34 observable fields renamed; scan clean on both rules.
- Build and test green against the T000 baseline.
- `.github/instructions/languages/csharp.instructions.md` carries the rule with a fresh
  `Last Updated` and TOC entry.
- Every touched module's `Change-Log.md` records the change.

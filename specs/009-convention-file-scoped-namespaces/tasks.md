# Tasks: Convention Cleanup 2 — File-Scoped Namespaces

**Feature**: `009-convention-file-scoped-namespaces` | **Spec**: [spec.md](./spec.md) | **Plan**: [plan.md](./plan.md) | **Research**: [research.md](./research.md)
**Size**: oversized (107 files)

## How the files are owned

One file is one conversion and no two tasks share a file, so every task is `[P]`. Build once per
module phase rather than per file — 107 builds is waste, and every conversion in a module is the
same lexical change. The work list is `convention-violations.json` filtered on
`rule == "layout.file-scoped-namespace"`.

## Phase 1: Setup

- [x] **T000** Record the baseline build and test pass count. Then confirm the tool: try
  `dotnet format --verify-no-changes --severity info` or the IDE conversion on one throwaway file
  first; if neither lands a clean whitespace-only diff, fall back to hand edits.

## Phase 2: Foundational — the shell window partial

- [x] **T001** Convert `MainWindow.xaml.cs` (namespace at line 32) · `MainWindow.xaml.cs`
- [x] **T002** Convert `MainWindow.Search.cs` (namespace at line 11) · `MainWindow.Search.cs`

  T001 and T002 are the same partial class — do them together and build once.

## Phase 3: User Story 1 — Module_Core (52 files)

**Wave 1 — Behaviors (4):**

- [x] **T003** [P] `Module_Core/Behaviors/AuditBehavior.cs`
- [x] **T004** [P] `Module_Core/Behaviors/Behavior_TextBoxCharacterCasing.cs`
- [x] **T005** [P] `Module_Core/Behaviors/LoggingBehavior.cs`
- [x] **T006** [P] `Module_Core/Behaviors/ValidationBehavior.cs`

**Wave 2 — Contracts (12):**

- [x] **T007** [P] `IService_AuthCredentialProtection.cs`, `IService_Authentication.cs`,
  `IService_Dispatcher.cs`, `IService_Focus.cs`, `IService_InforVisual.cs`,
  `IService_OnStartup_AppLifecycle.cs`, `IService_Pagination.cs`, `IService_SessionManager.cs`,
  `IService_UserSessionManager.cs`, `IService_ViewModelRegistry.cs`, `ITimer.cs` · `Module_Core/Contracts/Services/`
- [x] **T008** [P] `IResettableViewModel.cs` · `Module_Core/Contracts/ViewModels/`

**Wave 3 — Converters (10):**

- [x] **T009** [P] `Converter_BoolToString.cs`, `Converter_BooleanToVisibility.cs`,
  `Converter_DateTimeToString.cs`, `Converter_DecimalToInt.cs`, `Converter_DecimalToString.cs`,
  `Converter_DoubleToDecimal.cs`, `Converter_EmptyStringToVisibility.cs`,
  `Converter_InfoBarSeverity.cs`, `Converter_IntToVisibility.cs`, `Converter_StringFormat.cs` · `Module_Core/Converters/`

**Wave 4 — Models (12):**

- [x] **T010** [P] `Module_Core/Models/Core/Model_Dao_Result_Generic.cs`
- [x] **T011** [P] `Module_Core/Models/Enums/Enum_DataSourceType.cs`, `Enum_PackageType.cs`,
  `Enum_ReceivingWorkflowStep.cs`, `Enum_ValidationSeverity.cs`
- [x] **T012** [P] `Module_Core/Models/InforVisual/Model_InforVisualPO.cs`, `Model_InforVisualPart.cs`
- [x] **T013** [P] `Module_Core/Models/Systems/Model_AuthenticationResult.cs`,
  `Model_CreateUserResult.cs`, `Model_SessionTimedOutEventArgs.cs`, `Model_User.cs`,
  `Model_UserSession.cs`, `Model_ValidationResult.cs`, `Model_WorkstationConfig.cs`

**Wave 5 — Services and helpers (14):**

- [x] **T014** [P] `Module_Core/Services/Authentication/Service_AuthCredentialProtection.cs`,
  `Service_Authentication.cs`, `Service_UserSessionManager.cs`
- [x] **T015** [P] `Module_Core/Services/Service_Dispatcher.cs`, `Service_DispatcherTimerWrapper.cs`,
  `Service_Focus.cs`, `Service_Pagination.cs`
- [x] **T016** [P] `Module_Core/Services/Startup/Service_OnStartup_AppLifecycle.cs`,
  `Module_Core/Services/UI/Service_ViewModelRegistry.cs`
- [x] **T017** [P] `Module_Core/Data/Authentication/Dao_User.cs`,
  `Module_Core/Helpers/Database/Helper_SqlQueryLoader.cs`,
  `Module_Core/Helpers/UI/Helper_WorkflowHelpContentGenerator.cs`

  Build `Module_Core` before leaving this phase.

## Phase 4: User Story 1 — Module_Receiving (41 files)

- [x] **T018** [P] Contracts (5): `IService_MySQL_PackagePreferences.cs`,
  `IService_MySQL_Receiving.cs`, `IService_ReceivingLabelData.cs`,
  `IService_ReceivingValidation.cs`, `IService_ReceivingWorkflow.cs`
- [x] **T019** [P] Models (10): `Model_LabelDataAvailabilityResult.cs`,
  `Model_LabelDataClearResult.cs`, `Model_LabelDataSaveResult.cs`,
  `Model_PackageTypePreference.cs`, `Model_ReceivingLoad.cs`, `Model_ReceivingSession.cs`,
  `Model_ReceivingValidationResult.cs`, `Model_ReceivingWorkflowStepResult.cs`,
  `Model_SaveResult.cs`, `Model_WorkflowStepResult.cs`
- [x] **T020** [P] Services (6): `Service_MySQL_PackagePreferences.cs`, `Service_MySQL_Receiving.cs`,
  `Service_ReceivingLabelData.cs`, `Service_ReceivingValidation.cs`,
  `Service_ReceivingWorkflow.cs`, `Service_SessionManager.cs`
- [x] **T021** [P] ViewModels (9): `ViewModel_Receiving_EditMode.cs`, `_HeatLot.cs`, `_LoadEntry.cs`,
  `_ManualEntry.cs`, `_POEntry.cs`, `_PackageType.cs`, `_Review.cs`, `_WeightQuantity.cs`,
  `_Workflow.cs`
- [x] **T022** [P] Views (11): `IReceivingWorkflowFocusable.cs` and the nine
  `View_Receiving_*.xaml.cs` files listed in the report

  Build `Module_Receiving` before leaving this phase.

## Phase 5: User Story 1 — Module_Dunnage and Module_Shared (12 files)

- [x] **T023** [P] `Module_Dunnage/Contracts/IService_DunnageWorkflow.cs`,
  `IService_MySQL_Dunnage.cs`; `Module_Dunnage/Enums/Enum_DunnageWorkflowStep.cs`
- [x] **T024** [P] `Module_Dunnage/Services/Service_DunnageWorkflow.cs`,
  `Service_MySQL_Dunnage.cs`
- [x] **T025** [P] `Module_Dunnage/Views/View_Dunnage_Dialog_AddMultipleRowsDialog.xaml.cs`,
  `View_Dunnage_EditModeView.xaml.cs`
- [x] **T026** [P] `Module_Shared/ViewModels/ViewModel_Shared_NewUserSetup.cs`,
  `ViewModel_Shared_SharedTerminalLogin.cs`
- [x] **T027** [P] `Module_Shared/Views/View_Shared_NewUserSetupDialog.xaml.cs`,
  `View_Shared_SharedTerminalLoginDialog.xaml.cs`, `View_Shared_SplashScreenWindow.xaml.cs`

  Build the whole solution.

## Phase 6: Documentation — so a new file starts file-scoped

- [x] **T028** Add the layout rule to `.github/instructions/languages/csharp.instructions.md`:
  a file declares its namespace with the file-scoped form; a file that needs two namespace blocks
  is the only allowed exception, and it says why in a comment.
- [x] **T029** Record the accepted deviations (if any) in `research.md` under
  `## Accepted deviations`, one line each with file, line, and reason.
- [x] **T030** Append the change note to `Module_Core/`, `Module_Receiving/`, `Module_Dunnage/`,
  and `Module_Shared/` `Documentation/Changes-and-Decisions/Change-Log.md`, naming the file count
  per module and the conversion date.
- [x] **T031** Refresh `Last Updated:` in each Change-Log touched by T030, and refresh the
  `DOC-META-START` `Last Updated` plus Quick TOC entry in
  `.github/instructions/languages/csharp.instructions.md`.

## Validation

- Re-run the convention scan: `layout.file-scoped-namespace` = 0 or only the recorded deviations.
- `dotnet build MTM_Receiving_Application.slnx` — 0 errors.
- `dotnet test MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj` — same
  pass count as T000.
- For three sampled files (one from each of `Module_Core`, `Module_Receiving`, `Module_Shared`)
  run `git diff -w` and confirm only the namespace line and the removed brace appear.
- Confirm the diff contains no `.xaml` file.

## Guardrails

- Whitespace only. A rename, a reformat, a comment edit, or a `using` reorder is a different
  change and must not ride along — the reviewer must be able to run `git diff -w` and see nothing
  but the namespace.
- Never convert only one file of a partial class.
- Never run a solution-wide formatter; it destroys the whitespace-only property of the diff.
- Never edit a `.xaml` file; the namespace name does not change, so no XAML edit is legitimate.
- Do not start spec 010 until this spec's validation block passes.

## Completion Criteria

- 107 files converted; scan clean or deviation list recorded.
- Build and test green against the T000 baseline.
- Every converted file passes the `git diff -w` review.
- The layout rule lives in `.github/instructions/languages/csharp.instructions.md` with a fresh
  `Last Updated` and TOC entry, and the four module Change-Logs record the change.

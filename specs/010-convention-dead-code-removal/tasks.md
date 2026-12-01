# Tasks: Convention Cleanup 3 — Dead Code Removal

**Feature**: `010-convention-dead-code-removal` | **Spec**: [spec.md](./spec.md) | **Plan**: [plan.md](./plan.md) | **Research**: [research.md](./research.md)
**Size**: normal

## How the files are owned

Every deletion is independent, so most tasks are `[P]`. Two ordering rules: remove a **view before**
the title-table string key that names it, and remove a **view and its view model in one task** so
neither is left orphaned between builds. Nothing here shares a file with spec 008 or 009 edits
except `ViewModel_Receiving_EditMode.cs` and `ViewModel_Volvo_ShipmentEntry.cs`, which 011 and 012
also touch later — those specs run after this one, so the order is safe.

## Phase 1: Setup

- [x] **T000** Record the baseline: build, test pass count, and a manual pass over the Settings
  hub (open every card) plus Reporting preview, so the post-change behaviour has something to be
  compared against.

## Phase 2: Foundational — prove each deletion before making it

- [x] **T001** For each of the eight types and ten members in FR-001 / FR-003, run
  `rg -n "<Name>" --glob "*.cs" --glob "*.xaml"` **including** `MTM_Receiving_Application.Tests/`
  and confirm the only hit is the declaration. Any extra hit means the type is kept and the
  deviation is recorded in `research.md`.
- [x] **T002** For `RemovePartFromShipmentCommandHandler`, confirm
  `rg -n "RemovePartFromShipmentCommand" Module_Volvo/` finds the construction at
  `ViewModel_Volvo_ShipmentEntry.cs:664`. Record the false finding in `research.md` (already
  written — re-confirm, do not re-derive).

## Phase 3: User Story 1 — dead types

- [x] **T003** [P] Delete `Module_Core/Converters/Converter_EnumToVisibility.cs`
- [x] **T004** [P] Delete `Module_Core/Converters/Converter_LoadNumberToOneBased.cs`
- [x] **T005** Delete the whole folder `Module_Volvo/Interfaces/` — `IDao_VolvoPart.cs`,
  `IDao_VolvoShipment.cs`, `IDao_VolvoShipmentLine.cs`. Confirm `Dao_VolvoPart`,
  `Dao_VolvoShipment`, and `Dao_VolvoShipmentLine` carry no interface clause before deleting.
- [x] **T006** [P] Delete `Module_Reporting/Views/View_Reporting_PreviewDialog.xaml` and
  `View_Reporting_PreviewDialog.xaml.cs`. Do **not** touch `View_Reporting_PreviewPage` — it is
  registered at `ModuleServicesExtensions.cs:467` and created at `View_Reporting_Main.xaml.cs:31`.
- [x] **T007** Delete `Module_Settings.Core/Views/View_Settings_Database.xaml`,
  `View_Settings_Database.xaml.cs`, and `Module_Settings.Core/ViewModels/ViewModel_Settings_Database.cs`
- [x] **T008** Delete `Module_Settings.Core/Views/View_Settings_Logging.xaml`,
  `View_Settings_Logging.xaml.cs`, and `Module_Settings.Core/ViewModels/ViewModel_Settings_Logging.cs`
- [x] **T009** Remove the two now-dangling title-table arms from
  `Module_Settings.Core/Views/View_Settings_CoreWindow.xaml.cs`: the `"View_Settings_Database"`
  case at `:398` and the `"View_Settings_Logging"` case at `:406`. Leave
  `"View_Settings_DatabaseConfig"` at `:402` in place.
- [x] **T010** Run `rg -n "View_Settings_Database\b|View_Settings_Logging\b|PreviewDialog\b" --glob "*.csproj" --glob "*.cs" --glob "*.xaml"`
  and remove any remaining `<Page>` / `<ContentDialog>` / DI / `Type`-switch reference.

  Build `MTM_Receiving_Application` after T010.

## Phase 4: User Story 2 — dead members

- [x] **T011** [P] Delete `CanReprintFromHistory` · `Module_Receiving/ViewModels/ViewModel_Receiving_EditMode.cs:2351-2354`.
  Confirm no `[RelayCommand(CanExecute = …)]` names it first.
- [x] **T012** [P] Delete `TryLoadFromDefaultLabelDataAsync` (the full method starting `:1936`)
  · `Module_Receiving/ViewModels/ViewModel_Receiving_EditMode.cs`. Read the whole method before
  cutting so the closing brace is the method's own.
- [x] **T013** [P] Delete `ReplaceVendorVariableMappings` (`:358-379`) ·
  `Module_Settings.Receiving/ViewModels/ViewModel_Settings_Receiving_UserPreferences.cs`
- [x] **T014** [P] Delete `DeserializeVendorVariableMappings` (`:465-483`) ·
  `Module_Settings.Receiving/ViewModels/ViewModel_Settings_Receiving_UserPreferences.cs`
- [x] **T015** [P] Delete `FormatRecipientsFromJson` (`:1987-…`) ·
  `Module_Volvo/ViewModels/ViewModel_Volvo_ShipmentEntry.cs` — remove the XML doc comment with it.
- [x] **T016** Delete all six orphan handlers (`OnStep2Clicked`, `OnStep3Clicked`,
  `OnStep4Clicked`, `OnStep5Clicked`, `OnStep6Clicked`, `OnStepClicked`) ·
  `Module_Settings.Volvo/Views/View_Settings_Volvo_WorkflowHub.xaml.cs:144-…`.
  Keep `OnStep0Clicked` (`:140`) and `OnStep1Clicked` (`:142`) — the `.xaml` wires both.

  Build the whole solution after T016.

## Phase 5: Cycle triage — report only

- [x] **T017** Write the 101-type cycle conclusion into
  `Module_Core/Documentation/Changes-and-Decisions/Decisions.md`: what was reported, why the
  edges are static access / `typeof` / attributes, that no construction order is blocked, and that
  the decision is to leave it. Date it. Do not change code for this finding.
- [x] **T018** Append the same conclusion in one line to this spec's `research.md` under a
  `## Cycle triage outcome` heading with the date the decision was taken.

## Phase 6: Documentation — so the next scan does not repeat the work

- [x] **T019** Add a dead-code section to
  `.github/instructions/architecture/dotnet-architecture-good-practices.instructions.md`:
  before deleting an allegedly unused type, search the test project and search for the request
  type a MediatR handler handles; a handler type name never appears at a call site.
- [x] **T020** Append change notes to
  `Module_Core/Documentation/Changes-and-Decisions/Change-Log.md`,
  `Module_Volvo/...`, `Module_Reporting/...`, `Module_Settings.Core/...`,
  `Module_Settings.Volvo/...`, `Module_Receiving/...`, and
  `Module_Settings.Receiving/...` naming each removed type and member.
- [x] **T021** Refresh `Last Updated:` in every documentation file touched by T020, and refresh
  the `DOC-META-START` block in
  `.github/instructions/architecture/dotnet-architecture-good-practices.instructions.md`.
- [x] **T022** If any user-facing doc named the removed settings pages (search
  `docs/`, `Module_Settings.Core/Documentation/`, `Module_Settings.Core/docs/` for
  "Database Settings" and "Logging Settings"), correct it to point at
  `View_Settings_DatabaseConfig` / the live logging surface.

## Validation

- Re-run the dependency scan: `unused-type` = 0, `unused-member` = 0 against the names in this
  spec. `RemovePartFromShipmentCommandHandler` will still appear — confirm it is recorded as a
  false finding rather than silently ignored.
- `dotnet build MTM_Receiving_Application.slnx` — 0 errors.
- `dotnet test MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj` — same
  pass count as T000.
- Launch the app: Settings hub renders and every card it shows opens; Reporting preview opens;
  Volvo part removal still works (the kept handler).
- `git diff --stat` shows a net deletion.

## Guardrails

- Never delete a type without running the `rg` in T001 first — the scan excludes tests and cannot
  see MediatR dispatch.
- Never delete `RemovePartFromShipmentCommandHandler`, `View_Reporting_PreviewPage`,
  `View_Settings_DatabaseConfig`, or `ViewModel_Settings_DatabaseConfig`.
- Never delete a view model without its view, or a view without its view model.
- Never delete an `[ObservableProperty]` field.
- Do not "fix" the cycle finding with code; it is a triage item and the answer is a written
  decision.
- Do not start spec 011 until this spec's validation block passes.

## Completion Criteria

- Eight dead types and ten orphan members removed; four stale title arms removed.
- `research.md` carries the confirmed false finding and the cycle decision.
- Build, tests, and the Settings hub / Reporting preview / Volvo part removal all verified.
- The dead-code rule lives in the architecture instruction file with a refreshed `DOC-META-START`,
  and seven module Change-Logs record the removals.

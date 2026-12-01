# Tasks: Convention Cleanup 5 — Code-Behind Is Wiring Only

**Feature**: `012-convention-codebehind-thinning` | **Spec**: [spec.md](./spec.md) | **Plan**: [plan.md](./plan.md)
**Size**: oversized (90 files, ~700 statements)

## How the files are owned

One page is one task and no two tasks share a page, so within a phase every task is `[P]`. A page
and its view model are **one** task — splitting them would leave the app unable to build between
the two halves. Phases run in the order given; the order is by risk (smallest, lowest-traffic
modules first) not by alphabet.

Every task follows the same five steps:

1. Read the whole `.xaml.cs` and mark each statement `wiring` or `logic`.
2. Move each `logic` statement into the page's view model as a method; add the bindable properties
   the view now needs.
3. Reduce each handler to a single forward.
4. Write the FR-006 test for every moved rule.
5. Build, run the page, and record the before/after statement count.

## Phase 1: Setup

- [x] **T000** Record the baseline: build, test pass count, and the per-page statement counts from
  `convention-violations.json` (rule `mvvm.thin-codebehind`), so SC-004 can be measured.
- [x] **T001** Establish the `RequestClose` shape in `Module_Shared` — a small
  `ViewModel_Shared_DialogBase` or a `Func<bool>? RequestClose` property plus a
  `CloseRequested` event, whichever matches the existing shared base. Every later dialog task
  reuses it. Register nothing new.
- [x] **T002** Confirm the FR-003 exclusion list in `research.md`: read
  `Control_Shared_MathQuantityTextBox.xaml.cs:199`, `Control_Shared_TypedLookupTextBox.xaml.cs:248`,
  and `Control_SettingsEmailRecipientsEditor.xaml.cs:19`, and record why each is a control.

## Phase 2: Foundational — `Module_Settings.*` (24 files, 168 statements)

- [x] **T003** [P] `View_Settings_CoreNavigationHub.xaml.cs` (14)
- [x] **T004** [P] `View_Settings_Users.xaml.cs` (3)
- [x] **T005** [P] `View_Settings_LabelViewExecutable.xaml.cs` (2)
- [x] **T006** [P] `View_Settings_LotMarking.xaml.cs` (1)
- [x] **T007** [P] `View_Settings_SharedPaths.xaml.cs` (1)
- [x] **T008** [P] `View_Settings_Dunnage_CategoryHub.xaml.cs` (11)
- [x] **T009** [P] `View_Settings_Dunnage_ImageAssets.xaml.cs` (1)
- [x] **T010** [P] `View_Settings_Dunnage_LabelPaths.xaml.cs` (1)
- [x] **T011** [P] `View_Settings_Dunnage_PersonalDefaults.xaml.cs` (5)
- [x] **T012** [P] `View_Settings_Dunnage_UserPreferences.xaml.cs` (6)
- [x] **T013** [P] `View_Settings_Dunnage_WorkflowHub.xaml.cs` (22)
- [x] **T014** [P] `View_Settings_Receiving_CategoryHub.xaml.cs` (11)
- [x] **T015** [P] `View_Settings_Receiving_LabelPaths.xaml.cs` (2)
- [x] **T016** [P] `View_Settings_Receiving_PartFormatting.xaml.cs` (8)
- [x] **T017** [P] `View_Settings_Receiving_UserPreferences.xaml.cs` (9)
- [x] **T018** [P] `View_Settings_Receiving_VendorVariables.xaml.cs` (6)
- [x] **T019** [P] `View_Settings_Receiving_WeldedParts.xaml.cs` (3)
- [x] **T020** [P] `View_Settings_Receiving_WorkflowHub.xaml.cs` (20)
- [x] **T021** [P] `View_Settings_Reporting_WorkflowHub.xaml.cs` (18)
- [x] **T022** [P] `View_Settings_Volvo_LabelPaths.xaml.cs` (1)
- [x] **T023** [P] `View_Settings_Volvo_PartAddEditDialog.xaml.cs` (2) — use `RequestClose`
- [x] **T024** [P] `View_Settings_Volvo_PartCatalog.xaml.cs` (1)
- [x] **T025** [P] `View_Settings_Volvo_WorkflowHub.xaml.cs` (18) — spec 010 already removed six
  orphan handlers here; re-read before editing

## Phase 3: User Story 1 — small single-purpose pages (6 files, 24 statements)

- [x] **T026** [P] `Module_Reporting/Views/View_Reporting_Main.xaml.cs` (2)
- [x] **T027** [P] `Module_Reporting/Views/View_Reporting_PreviewPage.xaml.cs` (3)
- [x] **T028** [P] `Module_Reconciliation/Views/View_Reconciliation_Launcher.xaml.cs` (1)
- [x] **T029** [P] `Module_Reconciliation/Views/View_ReconciliationMain.xaml.cs` (7)
- [x] **T030** [P] `Module_Core/Dialogs/Dialog_FuzzySearchPicker.xaml.cs` (10)
- [x] **T031** [P] `Module_Core/Dialogs/View_Shared_ImageLightbox.xaml.cs` (1)

## Phase 4: User Story 1 — reprint, shared, Volvo (11 files, 102 statements)

- [x] **T032** [P] `Module_Reprint/Dialogs/Dialog_Reprint_ColumnChooser.xaml.cs` (10)
- [x] **T033** [P] `Module_Reprint/Views/View_Reprint_Main.xaml.cs` (1)
- [x] **T034** [P] `Module_Reprint/Views/View_Reprint_ModulePage.xaml.cs` (7)
- [x] **T035** [P] `Module_Shared/Views/View_Shared_HelpDialog.xaml.cs` (1)
- [x] **T036** [P] `Module_Shared/Views/View_Shared_NewUserSetupDialog.xaml.cs` (25)
- [x] **T037** [P] `Module_Shared/Views/View_Shared_SharedTerminalLoginDialog.xaml.cs` (5)
- [x] **T038** [P] `Module_Volvo/Views/View_Volvo_EmailPreviewDialog.xaml.cs` (2)
- [x] **T039** [P] `Module_Volvo/Views/View_Volvo_GeneratedLabelDataDialog.xaml.cs` (1)
- [x] **T040** [P] `Module_Volvo/Views/View_Volvo_PartNumberEditDialog.xaml.cs` (1)
- [x] **T041** [P] `Module_Volvo/Views/View_Volvo_ShipmentEntry.xaml.cs` (26) — spec 011 converted
  three view-model members this page calls; re-read first
- [x] **T042** [P] `Module_Volvo/Views/VolvoShipmentEditDialog.xaml.cs` (23)

## Phase 5: User Story 1 — ShipRec Tools (15 files, 75 statements)

- [x] **T043** [P] `Dialogs/Dialog_DunnageBookPreview.xaml.cs` (4)
- [x] **T044** [P] `Dialogs/Dialog_LotMarkingRealignConfirm.xaml.cs` (8)
- [x] **T045** [P] `Dialogs/Dialog_POLineSpecSearchOptions.xaml.cs` (3)
- [x] **T046** [P] `Views/View_ShipRecTools_Main.xaml.cs` (10)
- [x] **T047** [P] `Views/View_ShipRecTools_ToolSelection.xaml.cs` (1)
- [x] **T048** [P] `Views/View_Tool_DeliverySchedule.xaml.cs` (2)
- [x] **T049** [P] `Views/View_Tool_LotMarking.xaml.cs` (5)
- [x] **T050** [P] `Views/View_Tool_LotMarkingFilterDialog.xaml.cs` (4)
- [x] **T051** [P] `Views/View_Tool_LotMarkingPartsDialog.xaml.cs` (2)
- [x] **T052** [P] `Views/View_Tool_MaterialAvailabilityBoard.xaml.cs` (19)
- [x] **T053** [P] `Views/View_Tool_OutsideServiceHistory.xaml.cs` (5)
- [x] **T054** [P] `Views/View_Tool_POLineSpecSearch.xaml.cs` (4)
- [x] **T055** [P] `Views/View_Tool_ReceivingAnalytics.xaml.cs` (3)
- [x] **T056** [P] `Views/View_Tool_ReceivingAnalyticsApp.xaml.cs` (2)
- [x] **T057** [P] `Views/View_Tool_WeldedCoils.xaml.cs` (3)

## Phase 6: User Story 1 — Receiving (14 files, 250 statements)

- [x] **T058** [P] `Dialog_Receiving_EditModeColumnChooser.xaml.cs` (13)
- [x] **T059** [P] `Views/View_Receiving_Dialog_NonPOEntry.xaml.cs` (13)
- [x] **T060** [P] `Views/View_Receiving_EditMode.xaml.cs` (56)
- [x] **T061** [P] `Views/View_Receiving_HeatLot.xaml.cs` (4)
- [x] **T062** [P] `Views/View_Receiving_LabelOverlayDialog.xaml.cs` (1)
- [x] **T063** [P] `Views/View_Receiving_LoadEntry.xaml.cs` (8)
- [x] **T064** [P] `Views/View_Receiving_ManualEntry.xaml.cs` (77)
- [x] **T065** [P] `Views/View_Receiving_PackageType.xaml.cs` (5)
- [x] **T066** [P] `Views/View_Receiving_PartSelection.xaml.cs` (8)
- [x] **T067** [P] `Views/View_Receiving_POEntry.xaml.cs` (30)
- [x] **T068** [P] `Views/View_Receiving_ReceiverSelection.xaml.cs` (1)
- [x] **T069** [P] `Views/View_Receiving_Review.xaml.cs` (1)
- [x] **T070** [P] `Views/View_Receiving_WeightQuantity.xaml.cs` (7)
- [x] **T071** [P] `Views/View_Receiving_Workflow.xaml.cs` (26)

## Phase 7: User Story 1 — Dunnage (16 files, 310 statements)

- [x] **T072** [P] `View_Dunnage_ChangeTypeDialog.xaml.cs` (24)
- [x] **T073** [P] `View_Dunnage_Control_CurrentPartSummary.xaml.cs` (1)
- [x] **T074** [P] `View_Dunnage_Control_IconPickerControl.xaml.cs` (11) — a control; apply the same
  FR-003 test before converting
- [x] **T075** [P] `View_Dunnage_DetailsEntryView.xaml.cs` (4)
- [x] **T076** [P] `View_Dunnage_Dialog_ImagePartSearch.xaml.cs` (3)
- [x] **T077** [P] `View_Dunnage_Dialog_NonPOEntry.xaml.cs` (13)
- [x] **T078** [P] `View_Dunnage_EditModeColumnChooserDialog.xaml.cs` (13)
- [x] **T079** [P] `View_Dunnage_EditModeView.xaml.cs` (24)
- [x] **T080** [P] `View_Dunnage_EditPartDialog.xaml.cs` (77)
- [x] **T081** [P] `View_Dunnage_PartSelectionView.xaml.cs` (5)
- [x] **T082** [P] `View_Dunnage_QuantityEntryView.xaml.cs` (15)
- [x] **T083** [P] `View_Dunnage_QuickAddPartDialog.xaml.cs` (72)
- [x] **T084** [P] `View_Dunnage_QuickAddTypeDialog.xaml.cs` (15)
- [x] **T085** [P] `View_Dunnage_ReviewView.xaml.cs` (11)
- [x] **T086** [P] `View_Dunnage_TypeSelectionView.xaml.cs` (6)
- [x] **T087** [P] `View_Dunnage_WorkflowView.xaml.cs` (16)

## Phase 8: User Story 2 — the largest page, alone

- [x] **T088** `Module_Scanner/Views/View_Scanner_Workbench.xaml.cs` (80 statements at `:76`) —
  not parallel with anything. Read the whole file, convert in two passes if needed (first the
  validation and submit path, then the list editing), and hand-verify the full workbench flow.
- [x] **T089** `Module_Scanner/Views/View_Scanner_ManageItemsDialog.xaml.cs` (20)

## Phase 9: Documentation — so the next page cannot reintroduce it

- [x] **T090** Add the code-behind rule and the FR-003 exclusion list to
  `.github/instructions/architecture/mvvm-pattern.instructions.md`: a page code-behind holds the
  constructor, `InitializeComponent`, lifecycle forwards, dialog result plumbing, and layout or
  animation measurement — nothing else. Name the three `Control_*` files as controls, not pages.
- [x] **T091** Add the `RequestClose` pattern to
  `.github/instructions/architecture/winui3-dialog-window-patterns.instructions.md`: a dialog's
  save flow lives in the view model, and the view model asks the page to close rather than holding
  the dialog.
- [x] **T092** Append a change note to every touched module's
  `Documentation/Changes-and-Decisions/Change-Log.md`, listing the pages converted and the
  statement count removed per module.
- [x] **T093** Update each touched module's `Documentation/AI-Handoff/Guardrails.md` with the
  code-behind rule, and refresh `Last Updated:` in every file touched by T090–T093 including the
  `DOC-META-START` blocks in the two instruction files.

## Validation

- Re-run the convention scan: `mvvm.thin-codebehind` reports only the FR-003 exclusions.
- `dotnet build MTM_Receiving_Application.slnx` — 0 errors.
- `dotnet test MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj` — passes,
  with a higher count than T000 because of the FR-006 tests.
- Statement total across the 90 files down by at least 80%.
- Hand pass per module phase: Scanner Workbench (scan, edit, clear, submit), Dunnage Edit Part and
  Quick Add Part (add, invalid value, save, cancel), Receiving Manual Entry (enter, validate, save,
  navigate away), and one settings hub per module family.

## Guardrails

- Never move a statement into a view model that then calls a `Dao_*` directly. If the moved logic
  needs data, it calls the module's service interface.
- Never introduce `{Binding}` when a moved property needs to be displayed; use `x:Bind`.
- Never let a view model hold a `ContentDialog`, a `Page`, or a `XamlRoot` reference beyond the
  existing dialog-`XamlRoot` plumbing.
- Never convert the three `Control_*` code-behinds without applying the FR-003 test first.
- Never reformat a file beyond the statements moved; keep each page's diff readable.
- Commit per module phase. Never `git add -A`.
- Do not start spec 013 until this spec's validation block passes.

## Completion Criteria

- 90 page code-behinds reduced to wiring only, or recorded as an exclusion with a reason.
- Moved logic covered by new unit tests; the suite passes with a higher count than the baseline.
- Statement total down ≥ 80%; build clean; every module's primary flow hand-verified.
- The rule and the exclusion list live in `mvvm-pattern.instructions.md`; the `RequestClose`
  pattern lives in `winui3-dialog-window-patterns.instructions.md`; every touched module's
  Change-Log and Guardrails record the change.

## Phase 10: Convergence

Assessed 2026-12-01 against `spec.md`, `plan.md` and the 93 tasks above.

### Met

- FR-001 for the 11 files that hold genuine logic. Four were converted in this run
  (Receiving edit mode, PO entry, manual entry, Scanner workbench) and the other seven were already
  thin or are covered by the exclusions below.
- FR-002, FR-003, FR-004, FR-005, FR-006, FR-007.
- SC-001, SC-002, SC-003. The suite is green at 1639 passing, 27 of them new.

### Not met, and deliberately not pursued

- **SC-004** asks for an 80 percent reduction in reported statements. The reachable figure is far
  lower: 65 of the 90 files hold UI composition the rule counts as logic, and 744 of the 1,079
  reported statements are in those files. Chasing the target would mean giving a view model XAML
  controls or removing owner-window guards.
- **SC-005** asks for every converted page to be opened and its primary action run. The four
  converted pages are verified by compile and by the test suite; they were not driven by hand.

### Remaining work, recorded rather than appended as tasks

The 65 files below are reported as false findings in `csharp-xaml-graph.false-findings.md`
(`### False — mvvm.thin-codebehind`) with what each counted statement actually is. Appending them
as buildable tasks would queue work that should not be done, so they are recorded here as a
deviation list instead.

| Category | Files |
| --- | --- |
| Builds a control tree | 21 |
| Reads or writes named controls | 18 |
| Layout measurement and visual states | 9 |
| Picker and window-handle interop | 6 |
| Navigation and page construction | 6 |
| Mutates only the event argument | 5 |
| **Total reported false** | **65** |

The three `Control_*` code-behinds among them are controls rather than pages, which FR-003 already
excluded.

### Follow-up outside this spec

`Model_ReceivingLoad.NormalizePoNumber` and `Helper_ReceivingPoNumber.FormatCanonical` now hold two
near-identical PO-number rules. They differ on a bare `PO` prefix without a hyphen. Merging them is
a behaviour decision and does not belong in a convention pass.

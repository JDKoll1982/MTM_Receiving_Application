# Tasks: Convention Cleanup 7 — A Text Size Ramp

**Feature**: `014-convention-type-ramp` | **Spec**: [spec.md](./spec.md) | **Plan**: [plan.md](./plan.md) | **Research**: [research.md](./research.md)
**Size**: oversized (315 edits, 70 files)

## How the files are owned

Foundational first: the ramp must exist and resolve before any page names it. After that one file
is one task and no two tasks share a file, so within a module phase every task is `[P]`. Build
after each module, and launch the app after each module so a bad `StaticResource` surfaces at once
rather than at the end of 70 files.

## Phase 1: Setup

- [x] **T000** Record the baseline: build, test pass count, and a screenshot of one page per
  module (the pages named in `plan.md` `## Screens`).
- [x] **T001** Export the 315 rows of `xaml.no-raw-fontsize` to a working table of
  `file, line, value, rung` — this table is what SC-004 is checked against.

## Phase 2: Foundational — build the ramp

- [x] **T002** Create `Module_Core/Themes/TypeRamp.xaml` with one `x:Double` per distinct value,
  using the role names in `research.md`. Seven are on the WinUI ramp (`FontSizeCaption` 12,
  `FontSizeBody` 14, `FontSizeBodyLarge` 18, `FontSizeSubtitle` 20, `FontSizeTitle` 28,
  `FontSizeTitleLarge` 40, `FontSizeDisplay` 64); the other thirteen take the role their consumers
  play. Add a header comment saying this is the one file allowed to hold a numeric text size.
- [x] **T003** Read at least three consumers of each of the thirteen non-ramp values and confirm
  the proposed role name in `research.md`; correct the table where a consumer disagrees. Record the
  final table in `research.md` and in the module documentation (T040).
- [x] **T004** For each rung, add a `Style x:Key="TextBlock{Role}Style" TargetType="TextBlock"`
  that sets `FontSize` to the rung, so a new element can name a style rather than a size. Keep the
  `x:Double` as the primitive.
- [x] **T005** Merge the ramp in `App.xaml` immediately after `MaterialIcons.xaml`:
  `<ResourceDictionary Source="ms-appx:///Module_Core/Themes/TypeRamp.xaml" />`
- [x] **T006** Build and launch with zero consumers. A `XamlParseException` here means the
  dictionary is malformed; fix before continuing.

## Phase 3: User Story 1 — the shell windows

- [x] **T007** Convert all 16 values in `MainWindow.xaml` (the shell) and launch. This proves the
  merge reaches the first page the app creates.
- [x] **T008** Convert all 12 values in `MTM_Database_Deployment/MainWindow.xaml`. Check that
  window's own `MergedDictionaries`; if it does not inherit `App.xaml`, add the ramp merge there and
  record it in `research.md`.

## Phase 4: User Story 1 — the five heaviest module files

- [x] **T009** [P] `Module_Dunnage/Views/View_Dunnage_QuickAddTypeDialog.xaml` (15)
- [x] **T010** [P] `Module_Settings.Receiving/Views/View_Settings_Receiving_UserPreferences.xaml` (15)
- [x] **T011** [P] `Module_ShipRec_Tools/Views/View_Tool_ReceivingAnalyticsApp.xaml` (15)
- [x] **T012** [P] `Module_ShipRec_Tools/Views/View_Tool_ReceivingAnalytics.xaml` (12)
- [x] **T013** [P] `Module_Receiving/Views/View_Receiving_Review.xaml` (11)
- [x] **T014** [P] `Module_Reconciliation/Views/View_ReconciliationMain.xaml` (11)
- [x] **T015** [P] `Module_Reprint/Views/View_Reprint_Main.xaml` (10) — check for
  `Property="FontSize"` setters, not only attributes

## Phase 5: User Story 1 — remaining files, module by module

- [x] **T016** [P] `Module_Receiving/Views/`: `View_Receiving_POEntry.xaml` (9),
  `View_Receiving_PartSelection.xaml` (5), `View_Receiving_LabelOverlayDialog.xaml` (4),
  `View_Receiving_WeightQuantity.xaml` (4), `View_Receiving_HeatLot.xaml` (3),
  `View_Receiving_PackageType.xaml` (3), `View_Receiving_ReceiverSelection.xaml` (3),
  `View_Receiving_Workflow.xaml` (3), `View_Receiving_EditMode.xaml` (2),
  `View_Receiving_Dialog_NonPOEntry.xaml` (1), `View_Receiving_LoadEntry.xaml` (1)
- [x] **T017** [P] `Module_Dunnage/Views/`: `View_Dunnage_PartSelectionView.xaml` (8),
  `View_Dunnage_TypeSelectionView.xaml` (6), `View_Dunnage_Control_CurrentPartSummary.xaml` (4),
  `View_Dunnage_DetailsEntryView.xaml` (3), `View_Dunnage_EditModeView.xaml` (2),
  `View_Dunnage_QuantityEntryView.xaml` (2), `View_Dunnage_Control_IconPickerControl.xaml` (1),
  `View_Dunnage_Dialog_ImagePartSearch.xaml` (1), `View_Dunnage_Dialog_NonPOEntry.xaml` (1),
  `View_Dunnage_ReviewView.xaml` (1)
- [x] **T018** [P] `Module_ShipRec_Tools/`: `View_Tool_LotMarking.xaml` (9),
  `View_Tool_DeliverySchedule.xaml` (7), `View_Tool_LotMarkingPartsDialog.xaml` (7),
  `View_Tool_ReceivingAnalyticsTopDays.xaml` (5), `Dialog_LotMarkingPalette.xaml` (4),
  `View_Tool_DunnageBook.xaml` (4), `View_Tool_LotMarkingChangeDialog.xaml` (4),
  `View_ShipRecTools_ToolSelection.xaml` (2), `View_Tool_MaterialAvailabilityBoard.xaml` (2),
  `Dialog_POLineSpecTextViewer.xaml` (1), `View_Tool_LotMarkingFilterDialog.xaml` (1),
  `View_Tool_OutsideServiceHistory.xaml` (1), `View_Tool_POLineSpecSearch.xaml` (1),
  `View_Tool_WeldedCoils.xaml` (1)
- [x] **T019** [P] `Module_Settings.Receiving/Views/`: `View_Settings_Receiving_CategoryHub.xaml` (7),
  `View_Settings_Receiving_PartFormatting.xaml` (4),
  `View_Settings_Receiving_WorkflowHub.xaml` (4)
- [x] **T020** [P] `Module_Settings.Dunnage/Views/`: `View_Settings_Dunnage_CategoryHub.xaml` (6),
  `View_Settings_Dunnage_WorkflowHub.xaml` (6)
- [x] **T021** [P] `Module_Settings.Core/Views/`: `View_Settings_CoreNavigationHub.xaml` (9),
  `View_Settings_Users.xaml` (2), `View_Settings_CoreWindow.xaml` (1), `View_Settings_LotMarking.xaml` (1)
- [x] **T022** [P] `Module_Settings.Volvo/Views/View_Settings_Volvo_WorkflowHub.xaml` (2) and
  `Module_Settings.Reporting/Views/View_Settings_Reporting_WorkflowHub.xaml` (2)
- [x] **T023** [P] `Module_Shared/Views/`: `View_Shared_MathQuantityHelpWindow.xaml` (8),
  `View_Shared_IconSelectorWindow.xaml` (2),
  `Controls/Control_Shared_MathQuantityTextBox.xaml` (1),
  `View_Shared_NewUserSetupDialog.xaml` (1)
- [x] **T024** [P] `Module_Reporting/Views/`: `View_Reporting_Main.xaml` (3),
  `View_Reporting_PreviewPage.xaml` (2). Skip `View_Reporting_PreviewDialog.xaml` — spec 010
  deletes that file; if it still exists, the series is out of order.
- [x] **T025** [P] `Module_Reprint/Views/View_Reprint_ModulePage.xaml` (2)
- [x] **T026** [P] `Module_Scanner/Views/`: `View_Scanner_Workbench.xaml` (9),
  `View_Scanner_History.xaml` (3), `View_Scanner_Settings.xaml` (1)
- [x] **T027** [P] `Module_Volvo/Views/`: `View_Volvo_History.xaml` (1),
  `View_Volvo_ShipmentEntry.xaml` (1), `View_Volvo_ShipmentHistoryDetailDialog.xaml` (1)
- [x] **T028** [P] `Module_Reconciliation/Views/View_Reconciliation_Launcher.xaml` (1)

  After T028: build the whole solution and launch every module.

## Phase 6: User Story 2 — prove the rendering did not move

- [x] **T029** Run the SC-004 check: for every row in the T001 table, confirm the chosen rung's
  `x:Double` value equals the original integer. Any mismatch is fixed by correcting the rung, never
  by accepting the change.
- [x] **T030** `rg -n 'FontSize="[0-9]' --glob "*.xaml"` — expect hits only inside
  `Module_Core/Themes/TypeRamp.xaml`.
- [x] **T031** `rg -n 'Property="FontSize"' --glob "*.xaml"` — confirm every setter now references a
  rung.
- [x] **T032** Compare the pre/post screenshots from T000; record the comparison result per module
  in `research.md`.

## Phase 7: Documentation — so a new page names a rung

- [x] **T033** Add the ramp table (rung name, value, role) to
  `Module_Core/Documentation/How-To-Guides/Daily-Tasks.md` under a "Text sizes" heading, so a
  developer picks from a list instead of inventing a number.
- [x] **T034** Add the rule to the repo's XAML guidance — `.github/instructions/languages/csharp.instructions.md`
  or a dedicated `xaml-typography` instruction file: a page names a rung from `TypeRamp.xaml`;
  `TypeRamp.xaml` is the only file that holds a numeric text size; a size is a `StaticResource`,
  not a `ThemeResource`.
- [x] **T035** Add the same one-line rule to every touched module's
  `Documentation/AI-Handoff/Guardrails.md`.
- [x] **T036** Append change notes to every touched module's
  `Documentation/Changes-and-Decisions/Change-Log.md` naming the file count and value count.
- [x] **T037** Record the rejected "collapse to eight rungs" option in
  `Module_Core/Documentation/Changes-and-Decisions/Decisions.md` with the reason (a visual change
  needs its own review), so the next pass does not relitigate it.
- [x] **T038** Refresh `Last Updated:` in every file touched by T033–T037, and the
  `DOC-META-START` block of any instruction file edited.

## Validation

- Re-run the convention scan: `xaml.no-raw-fontsize` = 0 outside `TypeRamp.xaml`.
- `dotnet build MTM_Receiving_Application.slnx` — 0 errors.
- Launch the app and open every module's landing page; no `XamlParseException`.
- Launch `MTM_Database_Deployment`; its window renders.
- `dotnet test MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj` — pass count
  equal to the baseline.
- SC-004 table check passes for all 315 rows; screenshots identical.

## Guardrails

- Never change a value. If a rung's number differs from the attribute it replaces, the conversion
  is wrong — fix the rung choice, not the rendering.
- Never name a rung after its number.
- Never use `ThemeResource` for a text size; sizes do not vary with theme.
- Never edit `Module_Reporting/Views/View_Reporting_PreviewDialog.xaml` — spec 010 deletes it.
- Never touch a `.xaml.cs` file; this spec is markup only.
- Do not collapse rungs in this spec; the collapse is a separate design decision recorded in T037.
- Do not start spec 015 until this spec's validation block passes.

## Completion Criteria

- `TypeRamp.xaml` exists, is merged in `App.xaml` (and in the deployment window if it needs it), and
  holds one named rung per distinct size.
- 315 page attributes reference a rung; every rung value equals the size it replaced.
- Build and tests green; app and deployment tool both launch; screenshots identical.
- The ramp table is in the module docs and the rule is in the XAML guidance with a refreshed
  `Last Updated`, and every touched module's Change-Log and Guardrails record the change.

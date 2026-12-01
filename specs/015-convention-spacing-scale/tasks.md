# Tasks: Convention Cleanup 8 — Spacing Is On The Scale

**Feature**: `015-convention-spacing-scale` | **Spec**: [spec.md](./spec.md) | **Plan**: [plan.md](./plan.md) | **Research**: [research.md](./research.md)
**Size**: oversized (572 edits, 113 files)

## How the files are owned

Modules are the unit of work here, not files: a module's pages are read against each other, so
normalizing half a module leaves a screen inconsistent with itself. Within a module every file is
`[P]` because no two files share a value. Build and screenshot after each **module**, never after
each file.

For every file the steps are the same:

1. Read the rows for that file from `convention-violations.json` (rule `xaml.spacing-scale`).
2. Rewrite each value using the mapping in `research.md`, component by component for a `Thickness`.
3. Also catch any value the scan missed: `rg -n '(Margin|Padding|Spacing|RowSpacing|ColumnSpacing)="[^"]*[0-9]'`.
4. Check `Property="Margin"` / `Property="Padding"` setters in the same file.
5. Build, then screenshot the page.

## Phase 1: Setup

- [x] **T000** Record the baseline: build, test pass count, and the before screenshots listed in
  `plan.md` `## Screens` — one landing page plus the two densest pages per module.
- [x] **T001** Export the 572 rows to a working table of `file, line, property, current, target`, so
  the audit in T075 has something to check against.

## Phase 2: Foundational — the token dictionary

- [x] **T002** Create `Module_Core/Themes/Spacing.xaml` with the six `x:Double` spacing tokens
  (`SpacingHairline` 4, `SpacingSnug` 8, `SpacingDefault` 12, `SpacingRoomy` 16,
  `SpacingSection` 24, `SpacingPage` 32) and the first `Thickness` tokens (`PaddingCard` 24,
  `PaddingSection` 16, `ThicknessCardStack` 12,8, `MarginHeaderRow` 8,8,8,0, `MarginPage` 24).
- [x] **T003** Merge `Spacing.xaml` in `App.xaml`, after `TypeRamp.xaml`:
  `<ResourceDictionary Source="ms-appx:///Module_Core/Themes/Spacing.xaml" />`
- [x] **T004** Build and launch with zero consumers.

## Phase 3: Foundational — the shell

- [x] **T005** Normalize all 17 values in `MainWindow.xaml`, including
  `Margin="0,20,20,20"` (`:203`), `Margin="-36,0,-4,0"` (`:215` → `-32,0,-4,0`),
  `Padding="12,10"` (`:226` → `12,12`), the six `Margin="8,6,8,0"` header rows → `8,8,8,0`,
  `Spacing="6"` → `8`, `Spacing="2"` → `4`, and `Margin="0,0,0,2"` (`:342` → `0,0,0,4`).
  Use `MarginHeaderRow` for the repeated header row. Screenshot the shell, header and pane.

## Phase 4: The settings family (129 violations, 6 modules)

- [x] **T006** [P] `Module_Settings.Receiving/Views/**/*.xaml` (43)
- [x] **T007** [P] `Module_Settings.Core/Views/**/*.xaml` (37) — including
  `View_Settings_CoreNavigationHub.xaml` and `View_Settings_CoreWindow.xaml`
- [x] **T008** [P] `Module_Settings.Dunnage/Views/**/*.xaml` (35)
- [x] **T009** [P] `Module_Settings.Volvo/Views/**/*.xaml` (9)
- [x] **T010** [P] `Module_Settings.Reporting/Views/**/*.xaml` (4)
- [x] **T011** [P] `Module_Settings.Reconciliation/Views/**/*.xaml` (1)

  Build, then screenshot every settings hub and category hub. The settings family is the
  consistency payoff for this spec — the hubs must now share one rhythm.

## Phase 5: Small modules

- [x] **T012** [P] `Module_Core/Dialogs/Dialog_FuzzySearchPicker.xaml` (2)
- [x] **T013** [P] `Module_Reprint/**/*.xaml` (11)
- [x] **T014** [P] `Module_Scanner/**/*.xaml` (14)
- [x] **T015** [P] `Module_Volvo/**/*.xaml` (16)

  Build and screenshot `View_Scanner_Workbench` and `View_Volvo_ShipmentEntry`.

## Phase 6: The second application

- [x] **T016** Normalize all 19 values in `MTM_Database_Deployment/**/*.xaml` (its `MainWindow.xaml`
  and views). Check that window's `MergedDictionaries` reaches `Spacing.xaml`; add the merge if it
  does not, and record it in `research.md`.

  Build `MTM_Database_Deployment` and walk its three wizard steps.

## Phase 7: Mid-size modules

- [x] **T017** [P] `Module_Reconciliation/**/*.xaml` (24) — including
  `View_ReconciliationMain.xaml` and `View_Reconciliation_Launcher.xaml`
- [x] **T018** [P] `Module_Shared/**/*.xaml` (30) — including the math-quantity help window and the
  shared controls
- [x] **T019** [P] `Module_Reporting/**/*.xaml` (40) — including `View_Reporting_PreviewPage.xaml`.
  Skip `View_Reporting_PreviewDialog.xaml`; spec 010 deletes it.

  Build and screenshot each.

## Phase 8: Dunnage (64)

- [x] **T020** [P] `Module_Dunnage/Views/**/*.xaml` (64 across the module's views and dialogs)

  Build and screenshot `View_Dunnage_WorkflowView`, `View_Dunnage_QuickAddTypeDialog`, and
  `View_Dunnage_PartSelectionView` — the three dialogs whose spacing was hand-tuned.

## Phase 9: Receiving (92)

- [x] **T021** [P] `Module_Receiving/Views/**/*.xaml` (92 across the workflow pages, edit mode,
  manual entry, PO entry, review, and the label overlay dialog)

  Build and screenshot `View_Receiving_Review` and `View_Receiving_POEntry`. `View_Receiving_Review`
  had 11 off-scale values and is the densest table in the module — check for clipped columns.

## Phase 10: ShipRec Tools (114, last and largest)

- [x] **T022** [P] `Module_ShipRec_Tools/Views/View_Tool_ReceivingAnalyticsApp.xaml`
- [x] **T023** [P] `Module_ShipRec_Tools/Views/View_Tool_ReceivingAnalytics.xaml`
- [x] **T024** [P] `Module_ShipRec_Tools/Views/View_Tool_ReceivingAnalyticsTopDays.xaml`
- [x] **T025** [P] `Module_ShipRec_Tools/Views/View_Tool_LotMarking.xaml`
- [x] **T026** [P] `Module_ShipRec_Tools/Views/View_Tool_LotMarkingPartsDialog.xaml`
- [x] **T027** [P] `Module_ShipRec_Tools/Views/View_Tool_DeliverySchedule.xaml`
- [x] **T028** [P] `Module_ShipRec_Tools/Views/View_Tool_MaterialAvailabilityBoard.xaml`
- [x] **T029** [P] `Module_ShipRec_Tools/Views/View_Tool_DunnageBook.xaml` and the remaining
  `View_Tool_*.xaml` files (read the rows from the report)
- [x] **T030** [P] `Module_ShipRec_Tools/Dialogs/**/*.xaml`

  Build and screenshot the two analytics views — they carry chart legends and stat tiles where a
  4-epx shift is most visible.

## Phase 11: Verification

- [x] **T031** Run the audit against the T001 table: every row's value is now an allowed magnitude.
- [x] **T032** Re-run the convention scan: `xaml.spacing-scale` = 0.
- [x] **T033** Count distinct `Thickness` strings across the solution; confirm ≤ 25 (SC-004).
- [x] **T034** Confirm `Spacing`/`RowSpacing`/`ColumnSpacing` doubles are only the six token values.
- [x] **T035** Compare every before/after screenshot pair from T000; for each difference, either
  accept it as the intended one-step change or fix the site. Record every deliberate departure
  from the mapping in `research.md` under a `## Deviations` heading.
- [x] **T036** Check the shell at its narrowest window width for a gutter scrollbar (the 260 → 256
  offset).

## Phase 12: Documentation — so the next layout snaps

- [x] **T037** Add the scale table and the token list to
  `Module_Core/Documentation/How-To-Guides/Daily-Tasks.md` under a "Spacing and layout" heading.
- [x] **T038** Add the rule to the repo's XAML guidance: every margin, padding and spacing value is
  0 or one of 4, 8, 12, 16, 24, 32, 40, 48 (or its negative); prefer a token from
  `Module_Core/Themes/Spacing.xaml`; a spacing value is a `StaticResource`, not a `ThemeResource`.
- [x] **T039** Add the one-line rule to every touched module's
  `Documentation/AI-Handoff/Guardrails.md`.
- [x] **T040** Append change notes to every touched module's
  `Documentation/Changes-and-Decisions/Change-Log.md` with the count normalized.
- [x] **T041** Record in `Module_Core/Documentation/Changes-and-Decisions/Decisions.md` that the
  tie rule (positive halfway rounds up, negative halfway rounds toward zero) was chosen and why, so
  the next normalization is consistent.
- [x] **T042** Refresh `Last Updated:` in every file touched by T037–T041 and the
  `DOC-META-START` block of any instruction file edited.

## Validation

- Re-run the convention scan: `xaml.spacing-scale` = 0.
- `dotnet build MTM_Receiving_Application.slnx` — 0 errors; app launches.
- `MTM_Database_Deployment` launches and its wizard renders.
- `dotnet test MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj` — pass count
  equal to the baseline.
- Distinct thicknesses ≤ 25; spacing doubles only the six tokens.
- Every screenshot pair reviewed; deviations recorded.

## Guardrails

- Normalize by the mapping; a "this looks better at 18" is recorded as a deviation, not applied
  silently.
- Never normalize a value inside `XamlControlsResources` or `DevWinUI` — only files in this repo.
- Never touch a `.xaml.cs` file.
- Never edit `Module_Reporting/Views/View_Reporting_PreviewDialog.xaml`; spec 010 removes it.
- Never use `ThemeResource` for a spacing value.
- Never `git add -A`; commit per module phase so a bad module is one `git checkout --` away.
- Do not start spec 016 until this spec's validation block passes.

## Completion Criteria

- 572 values on the scale; 0 scan findings; distinct thicknesses ≤ 25.
- `Spacing.xaml` exists, is merged, and the shell plus the settings family name its tokens.
- Build, tests, app, and deployment tool all green; every screenshot pair reviewed with deviations
  recorded.
- The scale and tokens are documented, the rule lives in the XAML guidance with a refreshed
  `Last Updated`, and every touched module's Change-Log and Guardrails record the change.

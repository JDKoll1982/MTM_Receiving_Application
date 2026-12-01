# Tasks: Convention Cleanup 6 — Test Method Names

**Feature**: `013-convention-test-method-names` | **Spec**: [spec.md](./spec.md) | **Plan**: [plan.md](./plan.md) | **Research**: [research.md](./research.md)
**Size**: oversized (455 renames, 121 files)

## How the files are owned

One file is one task — a file's tests share a subject and are renamed together once its arrange
blocks have been read. No two tasks share a file, so within a batch every task is `[P]`. Run the
full test project after each batch, never after each file.

For every file the steps are the same:

1. Read each named test's body and write down the state its arrange block builds.
2. Rename to `Method_ShouldResult_WhenCondition`, taking the scenario from step 1.
3. If the test is a whole-tree invariant, use a scope part (`_AcrossTheWholeTree`,
   `_ForEveryFile`) — see `research.md`.
4. `rg` the old name across `*.ps1`, `*.yml`, `*.md`, `*.runsettings`, `*.json` and update any hit.
5. Check the file for duplicate method names after the renames.

## Phase 1: Setup

- [x] **T000** Record the baseline: `dotnet test MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj`
  and save the pass count. Every batch is compared against it.
- [x] **T001** Prove the rename is inert: rename one test, run the suite, confirm the count is
  unchanged and the new name appears in the output. Then rename it back or keep it as the first
  real rename.

## Phase 2: Batch 1 — the ten highest-count files (147 renames)

- [x] **T002** `Unit/Module_ShipRec_Tools/Services/Service_Tool_MaterialAvailabilityBoardTests.cs` (28)
- [x] **T003** `Unit/Module_Reconciliation/ViewModels/ViewModel_ReconciliationMainTests.cs` (27)
- [x] **T004** `Unit/Module_ShipRec_Tools/ViewModels/ViewModel_Tool_ReceivingAnalyticsAppTests.cs` (21)
- [x] **T005** `Unit/Module_Scanner/ViewModels/ViewModel_Scanner_WorkbenchTests.cs` (19)
- [x] **T006** `Unit/Module_Receiving/Helpers/Helper_LabelOverlayPrinterCardSheetTests.cs` (14)
- [x] **T007** `Unit/Module_Reconciliation/Services/Service_ReconciliationMovementSelectorTests.cs` (11)
- [x] **T008** `Unit/Module_Reconciliation/ViewModels/ViewModel_ReconciliationMainReviewTests.cs` (10)
- [x] **T009** `Unit/Module_Reporting/ViewModels/ViewModel_Reporting_MainTests.cs` (10)
- [x] **T010** `Unit/Module_Dunnage/Services/Service_MySQL_DunnageTests.cs` (9)
- [x] **T011** `Unit/Module_Dunnage/ViewModels/ViewModel_Dunnage_WorkFlowViewModelTests.cs` (9)

  Run the full test project.

## Phase 3: Batch 2 — remaining Reconciliation (one-part-heavy, highest judgment cost)

- [x] **T012** `Unit/Module_Reconciliation/Services/Service_ReconciliationAllocatorTests.cs` — 7
  one-part names, all `AllocateShould…`; the transformations are worked out in `research.md`
- [x] **T013** `Unit/Module_Reconciliation/Services/Service_ReconciliationBucketBuilderTests.cs` — 5
  `BuildShould…`
- [x] **T014** `Unit/Module_Reconciliation/Services/Service_ReconciliationGroupResolverTests.cs` (6)
- [x] **T015** `Unit/Module_Reconciliation/Services/Service_ReconciliationDayReaderTests.cs` (5)
- [x] **T016** `Unit/Module_Reconciliation/Services/Service_ReconciliationQuantityProofTests.cs` (5)
- [x] **T017** `Unit/Module_Reconciliation/Services/Service_ReconciliationWriteServiceTests.cs` (5)
- [x] **T018** `Unit/Module_Reconciliation/Services/Service_ReconciliationNonPurchaseOrderResolverTests.cs` (5)
- [x] **T019** `Unit/Module_Reconciliation/ViewModels/ViewModel_ReconciliationNeedsAttentionTests.cs` (5)
- [x] **T020** remaining `Unit/Module_Reconciliation/**` files (read the rows from
  `convention-violations.json` for the exact remainder)

  Run the full test project.

## Phase 4: Batch 3 — remaining ShipRec Tools and Scanner

- [x] **T021** [P] `Unit/Module_ShipRec_Tools/Helpers/Translation_ReceivingAnalyticsCategoryTests.cs` (8)
- [x] **T022** [P] `Unit/Module_ShipRec_Tools/Services/Service_Tool_ReceivingAnalyticsAppTests.cs` (6)
- [x] **T023** [P] remaining `Unit/Module_ShipRec_Tools/**` rows
- [x] **T024** [P] remaining `Unit/Module_Scanner/**` rows

  Run the full test project.

## Phase 5: Batch 4 — Dunnage, Receiving, Core, Shared, Reporting

- [x] **T025** [P] `Unit/Module_Dunnage/ViewModels/ViewModel_Dunnage_QuickAddTypeDialogTests.cs` (5)
- [x] **T026** [P] `Unit/Module_Dunnage/ViewModels/ViewModel_Dunnage_TypeSelectionViewModelTests.cs` (5)
- [x] **T027** [P] `Unit/Module_Dunnage/Services/Service_DunnageImageStorageTests.cs` (4), plus the
  remaining `Unit/Module_Dunnage/**` rows
- [x] **T028** [P] `Unit/Module_Receiving/ViewModels/ViewModel_Receiving_PartSelectionTests.cs` (5), plus
  `Unit/Module_Receiving/Helpers/Helper_ReceivingLotMarkingNeedsTests.cs` (7) and the remaining
  `Unit/Module_Receiving/**` rows
- [x] **T029** [P] `Unit/Module_Core/Helpers/Database/Helper_SqlQueryLoaderTests.cs` (7), plus the
  remaining `Unit/Module_Core/**` rows
- [x] **T030** [P] `Unit/Module_Shared/Helpers/Helper_SharedMathExpressionTests.cs` (6), plus the
  remaining `Unit/Module_Shared/**` rows
- [x] **T031** [P] remaining `Unit/Module_Reporting/**` rows

  Run the full test project.

## Phase 6: Batch 5 — integration tests and the coverage suite

- [x] **T032** [P] `Integration/Database/StoredProcedureCoverage/StoredProcedureCoverageTests.cs` (5) —
  whole-tree invariants; use the scope form, not an invented scenario
- [x] **T033** [P] `Integration/Database/StoredProcedureCoverage/StoredProcedureExecutionContractTests.cs` (2)
- [x] **T034** [P] `Integration/Database/StoredProcedures/ReceivingAnalyticsAppStoredProcedureTests.cs` (4)
- [x] **T035** [P] remaining `Integration/Database/StoredProcedureCoverage/**` rows —
  `DunnageStoredProcedureTests`, `LotMarkingStoredProcedureTests`,
  `ReceivingScannerStoredProcedureTests`, `ReceivingStoredProcedureTests`,
  `ReconciliationStoredProcedureTests`, `ReportingStoredProcedureTests`,
  `SettingsCoreStoredProcedureTests`, `WeldedCoilsStoredProcedureTests`
- [x] **T036** [P] `Integration/InforVisual/Dao_InforVisualReceiverMergeTests.cs` (1),
  `Dao_InforVisualReceiverRemovalTests.cs` (1), and any remaining `Integration/**` rows

  Run the full test project and compare to T000.

## Phase 7: Verification sweep

- [x] **T037** Confirm no file has duplicate method names: for each of the five collision-watch
  files in `research.md`, run `rg -o "public (async )?Task \w+\("` and check.
- [x] **T038** Confirm the attribute counts are unchanged: `rg -c "\[Fact|\[Theory"` per file
  before and after (spot-check ten files).
- [x] **T039** `git diff -w` a random sample of ten files and confirm only signature lines moved.

## Phase 8: Documentation — so a new test starts correctly named

- [x] **T040** Verify and sharpen the naming rule in
  `.github/instructions/testing/testing-strategy.instructions.md`: state the three-part shape
  `MethodName_ShouldResult_WhenCondition`, state that the scenario comes from the arrange block,
  and state the scope form used for a whole-tree invariant
  (`MethodName_ShouldResult_AcrossTheWholeTree`).
- [x] **T041** Add the same one-paragraph rule to
  `MTM_Receiving_Application.Tests/Documentation/How-To-Guides/Daily-Tasks.md` if that folder
  exists; if the test project has no `Documentation/` folder, create the mandatory files per
  `module-doc-maintenance.instructions.md` and put the rule in
  `How-To-Guides/Daily-Tasks.md`.
- [x] **T042** Append the change note to the test project's
  `Documentation/Changes-and-Decisions/Change-Log.md`: 455 renames across 121 files, the rule
  applied, the date.
- [x] **T043** Refresh `Last Updated:` in every documentation file touched by T040–T042, and the
  `DOC-META-START` block in `testing-strategy.instructions.md`.

## Validation

- Re-run the convention scan: `naming.test-method` = 0.
- `dotnet test MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj` — pass count
  equal to T000.
- `git diff --stat` touches only `*.cs` under the test project plus the documentation files.
- Attribute count per file unchanged (spot-check ten).
- Ten renamed methods across five files read correctly as a bare build-log line.

## Guardrails

- Never rename without reading the arrange block. A generated `_When…` suffix is a defect.
- Never touch a `[Fact]`, `[Theory]`, `[InlineData]`, `[Trait]`, `using`, or assertion line.
- Never touch a production file — if the diff shows one, the batch went wrong.
- Never run a solution-wide rename tool; it cannot choose a scenario.
- Never let two tests in one file share a name.
- Do not start spec 014 until this spec's validation block passes.

## Completion Criteria

- 455 methods renamed to `Method_ShouldResult_WhenCondition` or the scope form.
- Test pass count identical to the baseline; attribute counts identical; diff is signature lines.
- The rule is explicit in `testing-strategy.instructions.md` and in the test project's
  Daily-Tasks guide, with a Change-Log entry and refreshed `Last Updated` stamps.

## Execution Record

All 455 `naming.test-method` rows resolved. Zero originals remain verbatim in the tree, verified by
re-reading each reported name against its file.

### How the 455 split

| Route | Count | Third part |
| ----- | ----- | ---------- |
| Mechanical qualifier split | 281 | The qualifier already in the name (`When`, `In`, `From`, `By`, `For`, `After`, `Before`, `Rather`, `Only`, `Until`, `Even`, `While`, `Across`, `On`, `To`, `At`, `With`, `Without`, `As`, `If`) |
| Body-read scenario | 141 | A condition read out of the arrange block |
| Scope or theory form | 33 | `_ForEach…`, `_ForEachStoredValue`, `_ForEachTwoSegmentLocation`, `_ForEachExpression`, `_ForEachAcceptedSpelling`, `_ForEachSlashAlias`, `_ForEachPlainNumber`, `_ForEachMalformedInput`, `_ForEachInputVariant`, `_ForEachCanonicalInput`, `_ForEveryPaletteShape`, `_ForEveryDocumentedVariant`, `_ForTheReceiverQueryFile`, `_ForAFailure`, `_InTheLabelLayout`, `_ForTheTagOverlayFormat`, `_ForTheDefaultSettings`, `_ForEachKnownDatabase`, `_ForEachJsonSetting`, `_ForTheScannedItem`, `_ForTheReferenceMovements`, `_ForEachPaddedVariant`, `_ForEachUnpaddedSuffix`, `_ForEachThreeSegmentLocation` |

The 281 split with no scenario invented and no per-file collision. The 141 body-read names were each
chosen after reading the arrange block; where the body held no condition (a constant, a constant
collection, a parameterless property assertion) the scope form was used instead of guessing.

### Decisions

- **Scope and theory forms are accepted for the third part.** A test such as
  `CardsPerSheet_ShouldBeEight` has no condition to state. Its honest third part is where the value
  applies, not a fabricated `_When…`. `ForEach…` is honest for an `[InlineData]` table, which is a
  case set rather than a scenario.
- **One `nameof(...)` reference had to move with its method.** `Service_ErrorHandlerTests` passes
  its own method name to a private-static invoker, so the rename had to reach inside the body. It is
  the only body edit in the whole spec.
- **Renames are inert.** The pass count is identical before and after, which is what T001 set out to
  prove. No assertion, attribute, `using`, or production file changed.

### Files

- 121 test files under `MTM_Receiving_Application.Tests/`
- `MTM_Receiving_Application.Tests/README.md` — the naming section documented
  `MethodName_Scenario_ExpectedBehavior`, the wrong order, which is how result-last and two-part
  names kept being written. Replaced with the enforced shape plus the two accepted forms.
- `.github/instructions/testing/testing-strategy.instructions.md` — the rule now states the
  three-part requirement, both accepted forms, and the ban on guessing a `_When…` suffix.
- `docs/development/Change-Log.md` — dated entry.

### Validation

- Originals still present verbatim: **0 of 455**.
- Declared test methods with fewer than three underscore parts: **0** (the nine remaining two-part
  declarations are `InitializeAsync`, `DisposeAsync`, `Dispose` ×4, `SetDefaultMode`, and
  `RaiseShellActions` — lifecycle and helper methods, not tests).
- `dotnet build` on the test project: 0 errors, 0 warnings.
- `dotnet test`: 1639 passed, 274 skipped, 0 failed — identical to the pre-spec baseline.
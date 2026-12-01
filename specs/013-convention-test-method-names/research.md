# Research: Test Method Name Shapes

**Date**: 2026-12-01
**Input**: `convention-violations.json` rule `naming.test-method` (455 rows, 121 files)
**Method**: extract the method name from each row's detail, count underscore-separated parts, then
read a sample of bodies to see what a scenario part would need to say.

## Shape census

| Underscore parts | Count | Example |
| --- | --- | --- |
| 1 (no underscore) | 94 | `AllocateShouldNeverDriveABucketBelowZero` |
| 2 (`Method_Should…`) | 361 | `Overlay_ShouldShowTheCapacityBar` |
| 3 or more | 0 | — |

So there are **two** broken shapes, not one, and they need different edits:

- **Two-part names** are missing the scenario. The fix is to append `_When…` read from the arrange
  block.
- **One-part names** welded the method and the expectation together with no separator and no
  scenario. The fix is to split at the `Should` and add a `_When…`.

## Where the debt sits

| File | Count |
| --- | --- |
| `Unit/Module_ShipRec_Tools/Services/Service_Tool_MaterialAvailabilityBoardTests.cs` | 28 |
| `Unit/Module_Reconciliation/ViewModels/ViewModel_ReconciliationMainTests.cs` | 27 |
| `Unit/Module_ShipRec_Tools/ViewModels/ViewModel_Tool_ReceivingAnalyticsAppTests.cs` | 21 |
| `Unit/Module_Scanner/ViewModels/ViewModel_Scanner_WorkbenchTests.cs` | 19 |
| `Unit/Module_Receiving/Helpers/Helper_LabelOverlayPrinterCardSheetTests.cs` | 14 |
| `Unit/Module_Reconciliation/Services/Service_ReconciliationMovementSelectorTests.cs` | 11 |
| `Unit/Module_Reconciliation/ViewModels/ViewModel_ReconciliationMainReviewTests.cs` | 10 |
| `Unit/Module_Reporting/ViewModels/ViewModel_Reporting_MainTests.cs` | 10 |
| `Unit/Module_Dunnage/Services/Service_MySQL_DunnageTests.cs` | 9 |
| `Unit/Module_Dunnage/ViewModels/ViewModel_Dunnage_WorkFlowViewModelTests.cs` | 9 |

The remaining 111 files hold four or fewer each. `Module_Reconciliation` contributes the most
one-part names, because that module's tests were written in a `MethodShouldBehavior` style.

## Worked transformations

Read from the bodies, not invented:

| Current | Target |
| --- | --- |
| `AllocateShouldBindSavedLocationBeforeTheGeneralPass` | `Allocate_ShouldBindSavedLocationFirst_WhenBothPassesCouldClaimTheRow` |
| `AllocateShouldPreferAnExactFitOverASmallerConsumingBucket` | `Allocate_ShouldPreferAnExactFit_WhenASmallerBucketWouldAlsoCover` |
| `AllocateShouldNeverDriveABucketBelowZero` | `Allocate_ShouldNeverDriveABucketBelowZero_WhenTheBucketIsNearlyConsumed` |
| `BuildShouldOrderBucketsDeterministically` | `Build_ShouldOrderBucketsDeterministically_WhenTheInputOrderIsShuffled` |
| `GetDayShouldExcludeReprintsAndReportTheCount` | `GetDay_ShouldExcludeReprintsAndReportTheCount_WhenTheDayHoldsBothRowKinds` |
| `ResolveShouldMakeTwoGroupsWhenThePurchaseOrderDiffersOnTheSameDay` | `Resolve_ShouldMakeTwoGroups_WhenThePurchaseOrderDiffersOnTheSameDay` |
| `Overlay_ShouldShowTheCapacityBar` | `Overlay_ShouldShowTheCapacityBar_WhenTheBoardHasACapacityLimit` |
| `SqlTree_ShouldDeclareStoredProcedures` | `SqlTree_ShouldDeclareStoredProcedures_WhenTheTreeIsScanned` — this one is a repo-wide invariant with no scenario; the target is `SqlTree_ShouldDeclareStoredProcedures_ForEveryProcedureFile` |
| `EveryProcedureName_ShouldBeUnique` | `ProcedureNames_ShouldBeUnique_AcrossTheWholeTree` |
| `GetSupplierTotals_ShouldGroupABlankSupplierAsUnknown` | `GetSupplierTotals_ShouldGroupABlankSupplierAsUnknown_WhenTheSupplierColumnIsEmpty` |

Note `ResolveShouldMakeTwoGroupsWhenThePurchaseOrderDiffersOnTheSameDay`: the scenario is already
in the name, so the split is mechanical and no body read is needed beyond confirming the arrange.

## Names with no natural scenario

A handful are whole-repository invariants rather than input-driven tests — the stored-procedure
coverage suite (`StoredProcedureCoverageTests`, `StoredProcedureExecutionContractTests`) asserts
that *every* `.sql` file declares a procedure, that every name is unique, that every procedure has
a test. There is no "when" because the condition is "for the whole tree".

For these the third part is the scope, not a scenario: `_AcrossTheWholeTree`,
`_ForEveryProcedureFile`, `_InTheDeployedSchema`. That still satisfies the three-part shape and
still reads as a build-log line, and it does not pretend a setup exists where none does.

## Renames with a reference outside the method name

`rg` over `*.ps1`, `*.yml`, `*.md`, `*.runsettings`, and `*.json` for each old name is the check
required by FR-005. At spec-writing time the sample found none, but the check is per-file and must
run before the batch, not after.

## Collision watch list

These files hold many tests of the same method, so the scenario parts must differ:

- `Service_ReconciliationAllocatorTests` — 7 `Allocate*` tests.
- `Service_ReconciliationBucketBuilderTests` — 5 `Build*` tests.
- `Service_ReconciliationMovementSelectorTests` — 7 `Select*` tests.
- `Service_ReconciliationGroupResolverTests` — 6 `Resolve*` tests.
- `Service_ReconciliationDayReaderTests` — 5 `GetDay*` / `GetActivityDates*` /
  `FindNearestActiveDay*` tests.

After each file's batch, `rg -o "public (async )?Task \w+\("` and check for duplicates.

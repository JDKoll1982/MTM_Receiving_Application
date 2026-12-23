# Implementation Plan: Module Receiving Audit Remediation

## Scale note

This change spans roughly 40 files across Module_Receiving (eight view models, eight views and dialogs, three services, two DAOs, new helpers and result models), six receiving stored procedures, and the receiving test folders. Watch two seams: the save boundary (which single transaction owns the edit batch and the receipt insert, and what it returns) and the operator-facing message boundary (every failure surface off Module_Receiving now goes through one safe-message helper).

## Summary

Fix the twenty-four findings of the Module Receiving audit inside Module_Receiving, its receiving stored procedures, and the shared helper or registration they use. History edits become diff-based and transactional, receipt saves verify that the queue confirmed each row and store lot markings in the same transaction, and the workflow returns to the operator's step when a save does not succeed. A round of stale-result, message-hygiene and layout work covers the remaining findings.

The stack does not change: WinUI 3 with CommunityToolkit.Mvvm, the existing service and DAO contracts, and the existing stored-procedure deployment scripts. No new package, table, column or screen is added.

## Project Structure

```text
Module_Receiving/
  Helpers/
    Helper_Receiving_EditDiff.cs              # new: persisted identity keys, snapshot diff, pending edit set
    Helper_Receiving_OperatorMessage.cs       # new: incident code plus safe message text, provider text stripped
    Helper_Receiving_ReceiptReplay.cs         # new: identical / conflicted replay comparison
    Helper_Receiving_QualityHoldDialog.cs     # new: one theme-safe confirmation dialog and wording
  Models/
    Model_ReceivingEditSnapshot.cs            # new: loaded field values under a persisted identity
    Model_ReceivingReceiptSaveResult.cs       # new: inserted, replayed, conflicted load ids and safe failure
    Model_ReceivingIncidentResult.cs          # new: incident code, operator text, retry flag
    Model_ReceivingLoad.cs                    # changed: recorded weight, received date and part type from history
    Model_SaveResult.cs                       # changed: carries the receipt save result
  Data/
    Dao_ReceivingLoad.cs                      # changed: transactional edit batch, real history column mapping
    Dao_ReceivingLabelData.cs                 # changed: plain insert with marking, duplicate classification
  Contracts/
    IService_MySQL_Receiving.cs               # changed: edit batch and receipt result members (TestConnectionAsync unchanged)
    IService_ReceivingWorkflow.cs             # changed: save returns reconcile-ready result
    IService_QualityHoldWarning.cs            # changed: one entry point used by both entry modes
  Services/
    Service_MySQL_Receiving.cs                # changed: real connection probe, marking inside the save, edit batch
    Service_ReceivingWorkflow.cs              # changed: no advance on failure, draft kept, save guard
    Service_QualityHoldWarning.cs             # changed: shared confirmation with theme resources
  ViewModels/
    ViewModel_Receiving_EditMode.cs           # changed: snapshot identity, mixed save, source switch, draft state
    ViewModel_Receiving_Workflow.cs           # changed: save guard, origin step, uncertain-outcome reconcile
    ViewModel_Receiving_ReceiverSelection.cs  # changed: selectable-row gate, stale read rejection
    ViewModel_Receiving_ManualEntry.cs        # changed: confirmation for any changed field, quality hold delegation
    ViewModel_Receiving_LoadEntry.cs          # changed: versioned recommendation reads
    ViewModel_Receiving_POEntry.cs            # changed: versioned part lookups
    ViewModel_Receiving_Review.cs             # changed: themed review counters in words and colour
    ViewModel_Receiving_WeightQuantity.cs     # changed: single reminder cue, re-attached handlers
  Views/
    View_Receiving_EditMode.xaml              # changed: navigation-check draft state, themed status text
    View_Receiving_Dialog_NonPOEntry.xaml(.cs)# changed: deferred default, inline confirmation, retry, row delete
    View_Receiving_ReceiverSelection.xaml     # changed: compact header and row, expandable estimates
    View_Receiving_WeightQuantity.xaml(.cs)   # changed: cue stops on unload, re-attaches on load
    View_Receiving_Workflow.xaml              # changed: shared page inset on every step
    View_Receiving_Review.xaml(.cs)           # changed: themed status messages
  Dialogs/
    Dialog_Receiving_EditModeColumnChooser.xaml(.cs) # changed: no fixed minimum, reflow, footer outside scroller
Database/Database_Deployment/Sql_Files/StoredProcedures/Receiving/
  sp_Receiving_Load_GetAll.sql                # changed: real weight_quantity, received_date, part_type
  sp_Receiving_Load_Update.sql                # changed: write only supplied changed columns
  sp_Receiving_LabelData_InsertWithTimestamp.sql # changed: plain INSERT with shape and colour codes
  sp_Receiving_LabelData_SetMarking.sql       # changed: stays for marking-only retry, idempotent
Infrastructure/DependencyInjection/
  ModuleServicesExtensions.cs                 # changed: registrations for new services if any are introduced
MTM_Receiving_Application.Tests/
  Unit/Module_Receiving/...                   # new: diff, replay, save recovery, stale read, message, probe tests
  Integration/...                             # new: stored-procedure cases on a disposable database
```

**Structure Decision**: Every production change lives under Module_Receiving or the receiving stored procedures. The only outside edit is the DI registration file if a new service is registered, and the tests.

## Call paths

```calls edit mode mixed save
  SaveAsync @ Module_Receiving/ViewModels/ViewModel_Receiving_EditMode.cs:2072
~   UpdateReceivingLoadsAsync @ Module_Receiving/Services/Service_MySQL_Receiving.cs:101
+     ApplyEditBatchAsync @ Module_Receiving/Data/Dao_ReceivingLoad.cs:187
      DeleteLoadsAsync @ Module_Receiving/Data/Dao_ReceivingLoad.cs:311
+       sp_Receiving_Load_Update @ Database/Database_Deployment/Sql_Files/StoredProcedures/Receiving/sp_Receiving_Load_Update.sql:13
```
note: One connection and transaction now covers every staged deletion and every changed row.

```calls save a receipt to the queue
  PerformSaveAsync @ Module_Receiving/ViewModels/ViewModel_Receiving_Workflow.cs:940
~   SaveSessionAsync @ Module_Receiving/Services/Service_ReceivingWorkflow.cs:751
~     SaveReceivingLoadsAsync @ Module_Receiving/Services/Service_MySQL_Receiving.cs:77
~       SaveLoadsAsync @ Module_Receiving/Data/Dao_ReceivingLabelData.cs:71
+         sp_Receiving_LabelData_InsertWithTimestamp @ Database/Database_Deployment/Sql_Files/StoredProcedures/Receiving/sp_Receiving_LabelData_InsertWithTimestamp.sql:11
+     ReconcileReceiptsAsync @ Module_Receiving/Services/Service_MySQL_Receiving.cs:77
```
note: A duplicate is classified as replay or conflict against the stored row, and an unconfirmed insert fails.

```calls report a failed lookup safely
  LoadAsync @ Module_Receiving/ViewModels/ViewModel_Receiving_ReceiverSelection.cs:371
+   DescribeFailure **new** @ Module_Receiving/Helpers/Helper_Receiving_OperatorMessage.cs
~     LogErrorAsync @ Module_Core/Contracts/Services/IService_ErrorHandler.cs:36
```
note: The operator sees the safe message and incident code, and the restricted log holds the detail under the same code.

## Code pins

```sql Database/Database_Deployment/Sql_Files/StoredProcedures/Receiving/sp_Receiving_Load_GetAll.sql:22-24 hl=23
        part_description,
        NULL AS part_type,
        po_number,
```
pin 23: The history read returned a null part type while the table carries one, which is what made C01 overwrite it.

```sql Database/Database_Deployment/Sql_Files/StoredProcedures/Receiving/sp_Receiving_LabelData_InsertWithTimestamp.sql:51-53 hl=52
    SET FOREIGN_KEY_CHECKS = 0;
    INSERT IGNORE INTO receiving_label_data
    (
```
pin 52: `INSERT IGNORE` swallows a duplicate, so the caller could not tell a refused row from a stored one.

```csharp Module_Receiving/ViewModels/ViewModel_Receiving_Workflow.cs:1007-1008 hl=1007
            // Advance to Complete step
            await _workflowService.AdvanceToNextStepAsync();
```
pin 1007: The guard this line sits behind must test the result, so a failed save never reaches the completion screen.

## States

```states edit mode save
Clean: Loaded rows match their snapshots. (start)
Dirty: At least one row edited or a deletion staged.
Switching: Discard prompt open for a source switch. (proposed)
Saving: One transaction covers deletions and updates. (proposed)
Failed: Rolled back, rows restored, retry offered. (proposed)
Saved: Exact confirmed counts reported, snapshots refreshed. (proposed) (final)
Clean -> Dirty: edit or stage deletion
Dirty -> Saving: Save
Dirty -> Switching: switch edit source
Switching -> Dirty: cancel the discard
Switching -> Clean: accept the discard
Saving -> Failed: any statement fails
Failed -> Saving: retry
Saving -> Saved: every change confirmed
grid:
Clean | Saving | Saved | .
Dirty | Failed | . | .
Switching | . | . | .
```
note: Leaving the module reads Dirty the same way the discard prompt does, and a running save blocks the move.

```states receipt save
Draft: Operator holds one or more receipt rows. (start)
Saving: One save in progress, the guard is held. (proposed)
Rejected: Validation failed, cancelled or threw before commit. (proposed)
Conflict: Duplicate identifier with changed values refused. (proposed)
Uncertain: Outcome not confirmed, reconcile before retrying. (proposed)
Saved: Inserted, replayed and marking outcomes reported. (proposed) (final)
Draft -> Saving: Save
Saving -> Rejected: validation, cancel or throw
Rejected -> Draft: return to origin step, draft kept
Saving -> Conflict: changed duplicate refused
Conflict -> Draft: draft kept, row excluded from printing
Saving -> Uncertain: outcome not confirmed
Uncertain -> Saving: retry after reconcile
Saving -> Saved: every row confirmed and marked
grid:
Draft | Saving | Saved | .
Rejected | Conflict | Uncertain | .
```
note: The guard releases on every outcome by way of the existing finally block.

## Screens

```screen receivers Receiver Selection
title: Receiver Selection
row:
  field: Search (changed)
  button: Refresh (changed)
  list: Receiver header and rows in the same compact state (changed) (1)
row:
  text: Receiver number and PO line on the first line, full part number on the second (new) (2)
  button: Expand this row for estimates (new) (3)
```
1: **Selection gate.** Rows are not selectable while loading, after a failure, after a choice, or when absent from the latest result.
2: **Compact row.** Two lines keep long common-prefix identifiers distinguishable, with explicit trimming and an accessible name.
3: **Keyboard expansion.** Estimates move into expandable details instead of a wide row.

```screen columnchooser Column Chooser
title: Choose Columns
row:
  list: Grouped column options reflowing to one, two or three columns (changed) (1)
  button: Apply (changed) (2)
  button: Cancel (changed)
```
1: **No fixed minimum.** The fixed minimum width and height are removed; the size is recomputed whenever the window resizes.
2: **Footer outside the scroller.** Apply stays visible and reachable by keyboard at 800 x 500 effective pixels.

## Constitution Check

| Principle | Assessment |
|---|---|
| I. MVVM and View Purity | PASS: view changes stay in XAML bindings and adaptive states; new dialog logic and confirmation wording sit in helpers and view models. |
| II. Data Access Integrity | PASS: MySQL work stays in instance DAOs through stored procedures, returns Model_Dao_Result, and keeps Infor Visual read-only. |
| III. CQRS + Mediator First | VIOLATION: Module_Receiving has no MediatR usage; new work extends the existing service and DAO contracts. See Complexity Tracking. |
| IV. Dependency Injection and Modular Boundaries | PASS: new logic stays in Module_Receiving; registration stays in ModuleServicesExtensions. |
| V. Validation, Errors, and Structured Logging | PASS: operator messages go through one helper that returns typed result text, logs details through IService_ErrorHandler, and keeps exceptions off the UI. |
| VI. Security and Session Discipline | PASS: provider, server and exception text is stripped from operator messages; the restricted log keeps the detail under an incident code. |
| VII. Library-First Reuse | PASS: existing services, helpers, dialogs and test libraries are reused; no new package. |

### Complexity Tracking

| Violation | Why needed | Simpler alternative rejected |
|---|---|---|
| Principle III: edits and receipt saves are not modelled as MediatR commands | The spec's change-level rules require keeping the receiving service contracts compatible and forbid a new dependency, and the whole module state lives in the existing view models and services. Adding handlers for half the module would split state ownership between two patterns in one workflow. | Introducing MediatR handlers that duplicate the existing service calls; this would leave two owners of the draft and save guard and could reintroduce the stale-state findings. |

## Phase 0 research

See `research.md`.

## Phase 1 design

See `data-model.md` and `contracts/`.

# Module_Receiving · Code and UI/UX audit

## 1. Executive Summary

**Code Quality 5/10 · UI/UX 6/10**\
**24 findings** · 2 Critical · 12 High · 10 Medium\
[MTM_Receiving_Application · master · 29afb4a3689d](https://github.com/JDKoll1982/MTM_Receiving_Application/commit/29afb4a3689d517a038eb84ac195283c6440f8d8) · Reviewed December 22, 2026

**Release recommendation** · Fix and regression-test both critical paths before deploying changes to history editing or queue insertion. Then make row deletions and updates atomic.

1. **History edits can change unrelated values.** A location-only save can replace a decimal weight with an integer, replace the receipt date and erase part type (C01).

2. **Receipt success is not proof of insertion.** An ignored duplicate can count as saved, clear the draft and leave the completion workflow using unverified data (C02).

3. **A failed save can still delete a row.** Edit Mode commits deletions separately from updates. If an update fails, the operator may retry a deletion that already succeeded (H03).

**Why these scores** · The service/DAO separation, parameter binding, scoped disposal, ownership checks and existing tests give the code a useful foundation. The score is limited by read/write mismatches and inconsistent state ownership. The UI has shared shell navigation, focus routing, progress indicators and several good retry patterns. Recovery, narrow layouts and theme support vary across screens. Scores are qualitative judgments, not automated metrics.

**Coverage and confidence** · Static review of the [156 tracked module files](https://github.com/JDKoll1982/MTM_Receiving_Application/tree/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving) included a full-tree scan, parsing all 19 XAML files and targeted tracing of the 130 C# files. The seven documentation, build and proposed-design artifacts were distinguished from active code. The 66 unit-test and test-support files were inventoried, with targeted test inspection. Related SQL, shared helpers, registration and resource files were checked where relevant. No sibling UI was needed. No Windows app, .NET tests, printer, database or live ERP calls were run. Deployed SQL may differ. Timing, assistive technology, theme contrast and clipping require runtime verification.

**Checks that did not establish a defect** · No direct string-injection path was identified in the traced queries. The label DAO uses await using for connections and transactions. No synchronous Wait or GetAwaiter blocking was found in module C#. Async void occurrences were in views and dialogs. The workflow already gates reentrant saves and filters repeated shortcut presses. No general claim of missing keyboard support or retained-object leaks is warranted.

## 2. Prioritized Findings Table

Finding IDs retain their original numbers for cross-reference.

| ID | Severity | Category | File & Line/Symbol | Summary |
| - | - | - | - | - |
| C01 | Critical | Bug | [`sp_Receiving_Load_GetAll.sql:18-49`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Database/Database_Deployment/Sql_Files/StoredProcedures/Receiving/sp_Receiving_Load_GetAll.sql#L18-L49) · sp_Receiving_Load_GetAll | A location edit can overwrite the original weight and date |
| C02 | Critical | Bug | [`Dao_ReceivingLabelData.cs:187-209`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Data/Dao_ReceivingLabelData.cs#L187-L209) · SaveLoadsAsync | An ignored queue insert is counted as a new receipt |
| H02 | High | Bug | [`ViewModel_Receiving_EditMode.cs:2312-2318`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/ViewModels/ViewModel_Receiving_EditMode.cs#L2312-L2318) · CaptureRowSnapshots | Imported records can overwrite each other’s edit snapshots |
| H03 | High | Bug | [`ViewModel_Receiving_EditMode.cs:2212-2276`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/ViewModels/ViewModel_Receiving_EditMode.cs#L2212-L2276) · SaveAsync | A failed mixed save can leave deletes committed |
| H04 | High | Bug | [`ViewModel_Receiving_EditMode.cs:157-163`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/ViewModels/ViewModel_Receiving_EditMode.cs#L157-L163) · ShowEmptyStateFor | An empty source switch leaves the prior grid and pending deletes active |
| H05 | High | Bug | [`ViewModel_Receiving_EditMode.cs:1949-1956`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/ViewModels/ViewModel_Receiving_EditMode.cs#L1949-L1956) · LoadFromHistoryAsync | History browsing appends archived rows to the live receipt |
| H06 | High | UX/Layout | [`ViewModel_Receiving_Workflow.cs:990-1021`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/ViewModels/ViewModel_Receiving_Workflow.cs#L990-L1021) · PerformSaveAsync | Failed or cancelled saves lead to a completion screen without recovery |
| H07 | High | Bug | [`ViewModel_Receiving_EditMode.cs:2120-2145`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/ViewModels/ViewModel_Receiving_EditMode.cs#L2120-L2145) · SaveAsync | Save mutates untouched rows before finding changes |
| H09 | High | Bug | [`ViewModel_Receiving_LoadEntry.cs:186-215`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/ViewModels/ViewModel_Receiving_LoadEntry.cs#L186-L215) · OnStepChanged | A stale recommendation can set the next part’s location |
| H10 | High | Bug | [`ViewModel_Receiving_POEntry.cs:457-481`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/ViewModels/ViewModel_Receiving_POEntry.cs#L457-L481) · LookupPartAsync | A slow non-PO lookup can replace newer input and advance |
| H11 | High | Bug | [`View_Receiving_Dialog_NonPOEntry.xaml.cs:35-78`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Views/View_Receiving_Dialog_NonPOEntry.xaml.cs#L35-L78) · LoadSavedEntriesAsync | Non-PO defaults can overwrite typing and save after the dialog closes |
| H12 | High | Bug | [`Service_MySQL_Receiving.cs:86-94`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Services/Service_MySQL_Receiving.cs#L86-L94) · SaveReceivingLoadsAsync | Lot markings are written after the queue commit |
| H13 | High | Bug | [`View_Receiving_Workflow.xaml.cs:321-386`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Views/View_Receiving_Workflow.xaml.cs#L321-L386) · ConfirmLeaveModuleAsync | Leaving Current Labels can discard uncommitted edits without a prompt |
| H14 | High | Bug | [`ViewModel_Receiving_ReceiverSelection.cs:371-414`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/ViewModels/ViewModel_Receiving_ReceiverSelection.cs#L371-L414) · LoadAsync | Receiver refresh leaves stale rows actionable |
| M01 | Medium | UX/Layout | [`Dialog_Receiving_EditModeColumnChooser.xaml:9-16`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Dialogs/Dialog_Receiving_EditModeColumnChooser.xaml#L9-L16) · PrepareDialogSize | The column chooser enforces a 900 × 720 minimum |
| M02 | Medium | UX/Layout | [`View_Receiving_ReceiverSelection.xaml:25-39`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Views/View_Receiving_ReceiverSelection.xaml#L25-L39) · ReceiverSelectionGrid | Receiver identifiers compete with all eleven columns at compact widths |
| M03 | Medium | UI Consistency | [`View_Receiving_Workflow.xaml:155-163`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Views/View_Receiving_Workflow.xaml#L155-L163) · Completion details | Completion and quality messages bypass theme colors |
| M04 | Medium | UI Consistency | [`View_Receiving_Workflow.xaml:21-40`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Views/View_Receiving_Workflow.xaml#L21-L40) · ReceivingWorkflowContentGrid | Guided screens shift their content edges between steps |
| M05 | Medium | UX/Layout | [`View_Receiving_Dialog_NonPOEntry.xaml:66-83`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Views/View_Receiving_Dialog_NonPOEntry.xaml#L66-L83) · OnDeleteEntryClick | The shared reference delete button lacks a specific name and recovery |
| M06 | Medium | Security | [`ViewModel_Receiving_ReceiverSelection.cs:391-407`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/ViewModels/ViewModel_Receiving_ReceiverSelection.cs#L391-L407) · LoadAsync | Provider diagnostics reach operator-facing messages |
| M07 | Medium | Architecture | [`ViewModel_Receiving_ManualEntry.cs:970-1027`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/ViewModels/ViewModel_Receiving_ManualEntry.cs#L970-L1027) · ShowQualityHoldConfirmationAsync | Quality confirmations have three divergent implementations |
| M08 | Medium | UX/Layout | [`View_Receiving_WeightQuantity.xaml.cs:50-55`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Views/View_Receiving_WeightQuantity.xaml.cs#L50-L55) · View_Receiving_WeightQuantity_Unloaded | The weight reminder runs indefinitely and loses its handlers on reload |
| M09 | Medium | Architecture | [`Service_MySQL_Receiving.cs:263-266`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Services/Service_MySQL_Receiving.cs#L263-L266) · TestConnectionAsync | The connection probe always reports success |
| M10 | Medium | UX/Layout | [`ViewModel_Receiving_ManualEntry.cs:650-699`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/ViewModels/ViewModel_Receiving_ManualEntry.cs#L650-L699) · RemoveRowAsync | Manual removal treats a blank part as a blank row |

## 3. Detailed Findings & Fixes

Each location opens the reviewed commit. Before blocks are source excerpts. After blocks are proposed edits or design sketches. New helpers, contracts and SQL parameters require implementation. Each verification case is a proposed test for a disposable database or mocked provider.

### Critical

#### C01 · A location edit can overwrite the original weight and date

**Location** · sp_Receiving_Load_GetAll / MapRowToLoad / sp_Receiving_Load_Update

- [`Database/Database_Deployment/Sql_Files/StoredProcedures/Receiving/sp_Receiving_Load_GetAll.sql:18-49`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Database/Database_Deployment/Sql_Files/StoredProcedures/Receiving/sp_Receiving_Load_GetAll.sql#L18-L49)

- [`Module_Receiving/Data/Dao_ReceivingLoad.cs:620-630`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Data/Dao_ReceivingLoad.cs#L620-L630)

- [`Module_Receiving/Data/Dao_ReceivingLoad.cs:718-748`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Data/Dao_ReceivingLoad.cs#L718-L748)

- [`Module_Receiving/Data/Dao_ReceivingLoad.cs:762-772`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Data/Dao_ReceivingLoad.cs#L762-L772)

- [`Database/Database_Deployment/Sql_Files/StoredProcedures/Receiving/sp_Receiving_Load_Update.sql:34-52`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Database/Database_Deployment/Sql_Files/StoredProcedures/Receiving/sp_Receiving_Load_Update.sql#L34-L52)

- [`Database/Database_Deployment/Sql_Files/Schemas/10_Table_receiving_history.sql:3-17`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Database/Database_Deployment/Sql_Files/Schemas/10_Table_receiving_history.sql#L3-L17)

**Issue** · GetAll returns integer quantity, creation time and transaction date. It omits weight_quantity and received_date and explicitly returns NULL for part_type. The mapper falls back to quantity and created_at. The update rewrites all three fields and derives transaction_date from the substituted date. A row with weight 12.75 and quantity 13 can become 13 after changing only its location. This depends on the deployed procedure matching the repository.

**Fix** · Before

```sql
load_number,
quantity,
heat,
```

After

```sql
load_number,
quantity,
weight_quantity,
received_date,
heat,
-- Also replace NULL AS part_type with part_type.
-- For legacy NULLs preserve the original column unless edited.
```

**Verify** · Seed 12.75, quantity 13, distinct received and created dates and a part type. Change only location, reload and compare all other fields, including the date filter the record appears under.

#### C02 · An ignored queue insert is counted as a new receipt

**Location** · SaveLoadsAsync / sp_Receiving_LabelData_InsertWithTimestamp / SaveToDatabaseOnlyAsync / PerformSaveAsync

- [`Module_Receiving/Data/Dao_ReceivingLabelData.cs:187-209`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Data/Dao_ReceivingLabelData.cs#L187-L209)

- [`Database/Database_Deployment/Sql_Files/StoredProcedures/Receiving/sp_Receiving_LabelData_InsertWithTimestamp.sql:50-55`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Database/Database_Deployment/Sql_Files/StoredProcedures/Receiving/sp_Receiving_LabelData_InsertWithTimestamp.sql#L50-L55)

- [`Database/Database_Deployment/Sql_Files/Schemas/11_Table_receiving_label_data.sql:42`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Database/Database_Deployment/Sql_Files/Schemas/11_Table_receiving_label_data.sql#L42-L42)

- [`Module_Core/Helpers/Database/Helper_Database_StoredProcedure.cs:545-550`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Core/Helpers/Database/Helper_Database_StoredProcedure.cs#L545-L550)

- [`Module_Receiving/Services/Service_ReceivingWorkflow.cs:710-738`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Services/Service_ReceivingWorkflow.cs#L710-L738)

- [`Module_Receiving/Services/Service_ReceivingWorkflow.cs:819-851`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Services/Service_ReceivingWorkflow.cs#L819-L851)

- [`Module_Receiving/ViewModels/ViewModel_Receiving_Workflow.cs:975-1000`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/ViewModels/ViewModel_Receiving_Workflow.cs#L975-L1000)

**Issue** · INSERT IGNORE can complete normally with zero new rows. The helper reports execution success separately from affected rows. The DAO increments savedCount anyway. Even the explicit duplicate-exception branch skips without comparing payloads. The service treats short counts as success and clears the session. The finish page retains every submitted object for printing. A conflicting replay can therefore look saved while the queue contains older values.

**Fix** · Before

```csharp
savedCount++;
```

After

```csharp
// Use plain INSERT. Replace the duplicate “continue” with this check.
if (!result.Success && IsDuplicateKeyError(result)) {
    var existing = await ReadForUpdateAsync(connection, transaction, load.LoadID);
    if (!SamePersistedReceipt(existing, load)) throw new ReceiptConflict(load.LoadID);
    replayed.Add(existing);
    continue;
}
if (!result.Success || result.AffectedRows != 1)
    throw result.Exception ?? new InvalidOperationException("Insert not confirmed");
inserted.Add(load.LoadID);
```

**Verify** · Repeat an identical GUID and payload, then change its quantity and replay. Expect one original insert, one verified replay and one conflict. Roll back conflicts, retain the draft, and print only confirmed stored rows. Return separate inserted and replayed IDs through the service.

### High

#### H02 · Imported records can overwrite each other’s edit snapshots

**Location** · CaptureRowSnapshots / ReadGuid

- [`Module_Receiving/ViewModels/ViewModel_Receiving_EditMode.cs:2312-2318`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/ViewModels/ViewModel_Receiving_EditMode.cs#L2312-L2318)

- [`Module_Receiving/ViewModels/ViewModel_Receiving_EditMode.cs:2357-2373`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/ViewModels/ViewModel_Receiving_EditMode.cs#L2357-L2373)

- [`Module_Receiving/Data/Dao_ReceivingLoad.cs:721-724`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Data/Dao_ReceivingLoad.cs#L721-L724)

- [`Module_Receiving/Data/Dao_ReceivingLoad.cs:841-850`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Data/Dao_ReceivingLoad.cs#L841-L850)

- [`Database/Database_Deployment/Sql_Files/Schemas/10_Table_receiving_history.sql:2-4`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Database/Database_Deployment/Sql_Files/Schemas/10_Table_receiving_history.sql#L2-L4)

**Issue** · Imported history records with a missing GUID map to Guid.Empty. The edit tracker uses this value as the dictionary key, so the last imported row replaces the snapshot of every other row with the same key. Saving can mark an untouched record as changed or miss a real edit.

**Fix** · Before

```csharp
_persistedRowSnapshots[load.LoadID] = BuildRowSnapshot(load);
```

After

```csharp
// Use this key in capture, diff, and removal.
static string RowKey(Model_ReceivingLoad r) =>
    r.HistoryRecordID is int id ? $"history:{id}" :
    r.LabelDataRecordID is int queueId ? $"queue:{queueId}" :
    r.LoadID != Guid.Empty ? $"load:{r.LoadID:D}" :
    throw new InvalidOperationException("Missing persisted identity");
_persistedRowSnapshots[RowKey(load)] = BuildRowSnapshot(load);
```

**Verify** · Load two imported records with NULL GUIDs and distinct history IDs. Save without editing and expect zero updates. Change the location on one record, save again and verify that only that record changes.

#### H03 · A failed mixed save can leave deletes committed

**Location** · SaveAsync / DeleteCurrentLabelDataAsync / UpdateCurrentLabelDataAsync / DeleteLoadsAsync / UpdateLoadsAsync

- [`Module_Receiving/ViewModels/ViewModel_Receiving_EditMode.cs:2212-2276`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/ViewModels/ViewModel_Receiving_EditMode.cs#L2212-L2276)

- [`Module_Receiving/ViewModels/ViewModel_Receiving_EditMode.cs:2292-2305`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/ViewModels/ViewModel_Receiving_EditMode.cs#L2292-L2305)

- [`Module_Receiving/Data/Dao_ReceivingLabelData.cs:348-354`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Data/Dao_ReceivingLabelData.cs#L348-L354)

- [`Module_Receiving/Data/Dao_ReceivingLabelData.cs:435-440`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Data/Dao_ReceivingLabelData.cs#L435-L440)

- [`Module_Receiving/Data/Dao_ReceivingLabelData.cs:457-463`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Data/Dao_ReceivingLabelData.cs#L457-L463)

- [`Module_Receiving/Data/Dao_ReceivingLabelData.cs:538-543`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Data/Dao_ReceivingLabelData.cs#L538-L543)

- [`Module_Receiving/Data/Dao_ReceivingLoad.cs:187-199`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Data/Dao_ReceivingLoad.cs#L187-L199)

- [`Module_Receiving/Data/Dao_ReceivingLoad.cs:311-324`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Data/Dao_ReceivingLoad.cs#L311-L324)

**Issue** · Edit Mode makes separate delete and update calls with independent transactions. If the second call fails, the first has committed. The operator sees a failed save even though the deletion succeeded. The delete list is cleared only on total success, so retry can target a row already removed. Math.Max also inflates short counts in the success dialog.

**Fix** · Before

```csharp
labelDeleted = await _mysqlService.DeleteCurrentLabelDataAsync(
    _deletedLoads
);
```

After

```csharp
// One service call after authorizing both sets. DAO methods share this transaction.
await using var tx = await connection.BeginTransactionAsync(ct);
var deleted = await DeleteRowsAsync(connection, tx, deletes, ct);
var updated = await UpdateRowsAsync(connection, tx, edits, ct);
EnsureExactKeys(deletes, deleted);
EnsureExactKeys(edits, updated);
await tx.CommitAsync(ct);
return new EditResult(updated, deleted);
```

**Verify** · Force the first update to fail after a successful delete in each source. Assert both rows remain, retry once, and compare confirmed keys with the dialog. Handle unchanged matched rows explicitly.

#### H04 · An empty source switch leaves the prior grid and pending deletes active

**Location** · ShowEmptyStateFor / LoadFromCurrentLabelsAsync / LoadFromHistoryAsync / CanSave

- [`Module_Receiving/ViewModels/ViewModel_Receiving_EditMode.cs:157-163`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/ViewModels/ViewModel_Receiving_EditMode.cs#L157-L163)

- [`Module_Receiving/ViewModels/ViewModel_Receiving_EditMode.cs:1843-1876`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/ViewModels/ViewModel_Receiving_EditMode.cs#L1843-L1876)

- [`Module_Receiving/ViewModels/ViewModel_Receiving_EditMode.cs:1930-1963`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/ViewModels/ViewModel_Receiving_EditMode.cs#L1930-L1963)

- [`Module_Receiving/ViewModels/ViewModel_Receiving_EditMode.cs:2379-2382`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/ViewModels/ViewModel_Receiving_EditMode.cs#L2379-L2382)

- [`Module_Receiving/ViewModels/ViewModel_Receiving_EditMode.cs:1236-1253`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/ViewModels/ViewModel_Receiving_EditMode.cs#L1236-L1253)

**Issue** · Empty branches return before replacing the source, page, snapshots and staged deletions. ShowEmptyStateFor changes only the filtered list and message. Save remains eligible if old deletes exist. Filtering again can repopulate old rows. A successful nonempty reload silently clears pending deletions instead.

**Fix** · Before

```csharp
_hasLoadedData = true;
_filteredLoads = new List<Model_ReceivingLoad>();
EmptyStateMessage = message;
OnPropertyChanged(nameof(ShowEmptyState));
```

After

```csharp
// Resolve unsaved changes before switching. Call this only for accepted results.
CurrentDataSource = requestedSource;
_deletedLoads.Clear();
_allLoads.Clear();
_allLoads.AddRange(rows);
CaptureRowSnapshots();
SelectedLoad = null;
FilterAndPaginate();
if (rows.Count == 0) { ReplaceLoads([]); ShowEmptyStateFor(message); }
NotifyCommands();
```

**Verify** · Stage a deletion, switch to an empty date range and cancel the discard prompt. Verify original edits survive. Accept discard, verify an empty pager, disabled Save and no stale rows after filtering.

#### H05 · History browsing appends archived rows to the live receipt

**Location** · LoadFromHistoryAsync / LoadFromCurrentMemoryAsync / SaveToDatabaseOnlyAsync

- [`Module_Receiving/ViewModels/ViewModel_Receiving_EditMode.cs:1949-1956`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/ViewModels/ViewModel_Receiving_EditMode.cs#L1949-L1956)

- [`Module_Receiving/ViewModels/ViewModel_Receiving_EditMode.cs:1754-1764`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/ViewModels/ViewModel_Receiving_EditMode.cs#L1754-L1764)

- [`Module_Receiving/Services/Service_ReceivingWorkflow.cs:694-701`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Services/Service_ReceivingWorkflow.cs#L694-L701)

**Issue** · History clears its private list but appends each historical load to CurrentSession.Loads on every successful read. Repeating a date search grows the session and mixes archived objects into the collection used by memory editing and session saves. A later workflow reset can mask this. No automatic reinsert is assumed.

**Fix** · Before

```csharp
foreach (var load in visibleLoads)
{
    _allLoads.Add(load);
    _workflowService.CurrentSession.Loads.Add(load);
}
```

After

```csharp
// The history editor owns this list. Only explicit imports should touch the draft.
_allLoads.AddRange(visibleLoads);
CaptureRowSnapshots();
```

**Verify** · Start with one unsaved load. Read the same 20 history rows twice and verify the session still contains only that original load and the editor contains 20.

#### H06 · Failed or cancelled saves lead to a completion screen without recovery

**Location** · PerformSaveAsync / AdvanceToNextStepAsync / BuildBackSlot / StartNewEntryAsync

- [`Module_Receiving/ViewModels/ViewModel_Receiving_Workflow.cs:990-1021`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/ViewModels/ViewModel_Receiving_Workflow.cs#L990-L1021)

- [`Module_Receiving/Services/Service_ReceivingWorkflow.cs:449-451`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Services/Service_ReceivingWorkflow.cs#L449-L451)

- [`Module_Receiving/Services/Service_ReceivingWorkflow.cs:764-773`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Services/Service_ReceivingWorkflow.cs#L764-L773)

- [`Module_Receiving/Services/Service_ReceivingWorkflow.cs:793-803`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Services/Service_ReceivingWorkflow.cs#L793-L803)

- [`Module_Receiving/ViewModels/ViewModel_Receiving_Workflow.cs:2387-2398`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/ViewModels/ViewModel_Receiving_Workflow.cs#L2387-L2398)

- [`Module_Receiving/ViewModels/ViewModel_Receiving_Workflow.cs:1966-1976`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/ViewModels/ViewModel_Receiving_Workflow.cs#L1966-L1976)

- [`Module_Receiving/Views/View_Receiving_Workflow.xaml:168-180`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Views/View_Receiving_Workflow.xaml#L168-L180)

- [`Module_Receiving/Views/View_Receiving_Workflow.xaml:240-253`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Views/View_Receiving_Workflow.xaml#L240-L253)

**Issue** · The completion view does have a failure title. However, advancement runs for unsuccessful results too. Validation populates Errors, while the view binds the two storage message fields. Start New Entry resets the draft. A thrown exception instead leaves the service at Saving with the guard released.

**Fix** · Before

```csharp
// Advance to Complete step
await _workflowService.AdvanceToNextStepAsync();
```

After

```csharp
if (!LastSaveResult.Success) {
    _workflowService.GoToStep(originStep);
    ShowSaveFailure(SafeMessage(LastSaveResult.Errors), retry: RetrySaveCommand);
    return;
}
await _workflowService.AdvanceToNextStepAsync();
```

**Verify** · Capture the source step before Saving. Restore it on pre-commit exceptions, cancellation and validation failures. For an uncertain commit reconcile C02 before retry. Simulate all three and verify the draft, focus and retry action.

#### H07 · Save mutates untouched rows before finding changes

**Location** · SaveAsync / BuildRowSnapshot / GetChangedLoads

- [`Module_Receiving/ViewModels/ViewModel_Receiving_EditMode.cs:2120-2145`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/ViewModels/ViewModel_Receiving_EditMode.cs#L2120-L2145)

- [`Module_Receiving/ViewModels/ViewModel_Receiving_EditMode.cs:2182-2199`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/ViewModels/ViewModel_Receiving_EditMode.cs#L2182-L2199)

- [`Module_Receiving/ViewModels/ViewModel_Receiving_EditMode.cs:2321-2332`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/ViewModels/ViewModel_Receiving_EditMode.cs#L2321-L2332)

- [`Module_Receiving/ViewModels/ViewModel_Receiving_EditMode.cs:2357-2366`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/ViewModels/ViewModel_Receiving_EditMode.cs#L2357-L2366)

**Issue** · Save replaces blank heat values across \_allLoads with “Nothing Entered” and evaluates holds before the diff. Heat is part of the snapshot. Opening an existing row with an empty heat and saving can manufacture an edit. Even hidden rows change in memory, and an unrelated hold can prompt the operator.

**Fix** · Before

```csharp
foreach (var load in _allLoads)
{
    if (string.IsNullOrWhiteSpace(load.HeatLotNumber))
    {
        load.HeatLotNumber = "Nothing Entered";
    }
```

After

```csharp
var targets = CurrentDataSource == Enum_DataSourceType.Memory
    ? _filteredLoads.ToList() : GetChangedLoads();
foreach (var row in targets)
    await ValidateHoldForActualEditAsync(row);
// Show a fallback in the view. Keep the original blank in storage.
```

**Verify** · Save without edits on a blank-heat record, then edit a different row under a filter. Expect zero and one updates respectively. Validate ownership and holds against the same immutable target set.

#### H09 · A stale recommendation can set the next part’s location

**Location** · OnStepChanged / RefreshRecommendedLocationsAsync / ApplyRecommendedLocation

- [`Module_Receiving/ViewModels/ViewModel_Receiving_LoadEntry.cs:186-215`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/ViewModels/ViewModel_Receiving_LoadEntry.cs#L186-L215)

- [`Module_Receiving/ViewModels/ViewModel_Receiving_LoadEntry.cs:217-276`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/ViewModels/ViewModel_Receiving_LoadEntry.cs#L217-L276)

- [`Module_Receiving/ViewModels/ViewModel_Receiving_LoadEntry.cs:280-350`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/ViewModels/ViewModel_Receiving_LoadEntry.cs#L280-L350)

- [`Module_Receiving/ViewModels/ViewModel_Receiving_LoadEntry.cs:462-475`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/ViewModels/ViewModel_Receiving_LoadEntry.cs#L462-L475)

- [`Module_Receiving/Views/View_Receiving_LoadEntry.xaml.cs:163-174`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Views/View_Receiving_LoadEntry.xaml.cs#L163-L174)

**Issue** · The step starts an unawaited read without invalidating previous work on exit. Both the PO and part-only paths publish results and clear the loading flag after awaits. A slow A response can arrive after B and replace B’s choices. Existing buttons also remain in the collection during a refresh.

**Fix** · Before

```csharp
_ = RefreshRecommendedLocationsAsync();
```

After

```csharp
// Increment on every step change and on Deactivate, including navigation away.
var version = ++_locationVersion;
var key = CapturePartPoAndLine();
RecommendedLocations.Clear();
IsRecommendedLocationsLoading = true;
try {
    var result = await ReadRecommendationsAsync(key, token);
    if (version == _locationVersion) PublishRecommendations(result);
} finally {
    if (version == _locationVersion) IsRecommendedLocationsLoading = false;
}
```

**Verify** · Consolidate the two branches into a command with cancellation, observed exceptions and an inline Retry. Propagate tokens through supported providers and check the version for errors too. Delay A, finish B, release A and verify B alone remains selectable.

#### H10 · A slow non-PO lookup can replace newer input and advance

**Location** · LookupPartAsync / ApplyFoundPartAsync / PartIDLookupControl

- [`Module_Receiving/ViewModels/ViewModel_Receiving_POEntry.cs:457-481`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/ViewModels/ViewModel_Receiving_POEntry.cs#L457-L481)

- [`Module_Receiving/ViewModels/ViewModel_Receiving_POEntry.cs:514-562`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/ViewModels/ViewModel_Receiving_POEntry.cs#L514-L562)

- [`Module_Receiving/ViewModels/ViewModel_Receiving_POEntry.cs:594-610`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/ViewModels/ViewModel_Receiving_POEntry.cs#L594-L610)

- [`Module_Receiving/Views/View_Receiving_POEntry.xaml:155-165`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Views/View_Receiving_POEntry.xaml#L155-L165)

**Issue** · The part textbox updates PartID as the user types. Lookup captures a term and awaits the provider. A successful response then overwrites PartID and can move forward without checking whether the input, flow or step has changed. The same problem applies after fuzzy selection. A busy command alone does not freeze the input.

**Fix** · Before

```csharp
var searchTerm = PartID.Trim();
var result = await _inforVisualService.GetPartByIDAsync(searchTerm);
if (result.IsSuccess && result.Data != null)
{
    await ApplyFoundPartAsync(result.Data, advanceWhenFound);
```

After

```csharp
var stamp = CaptureLookupStamp(); // term, input revision, mode and step
var result = await _inforVisualService.GetPartByIDAsync(stamp.Term);
if (!StillCurrent(stamp)) return;
if (result.IsSuccess && result.Data is { } part)
    await ApplyFoundPartAsync(part, advanceWhenFound);
```

**Verify** · Invalidate the stamp on edits and navigation. Recheck after fuzzy picker, quality dialog and before navigation, accounting for the canonical value assigned by the lookup itself. Start A, type B, complete A. No selection or advancement should occur.

#### H11 · Non-PO defaults can overwrite typing and save after the dialog closes

**Location** · LoadSavedEntriesAsync / OnConfirmClick / ConfirmOverwritePartDefaultAsync

- [`Module_Receiving/Views/View_Receiving_Dialog_NonPOEntry.xaml.cs:35-78`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Views/View_Receiving_Dialog_NonPOEntry.xaml.cs#L35-L78)

- [`Module_Receiving/Views/View_Receiving_Dialog_NonPOEntry.xaml.cs:120-179`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Views/View_Receiving_Dialog_NonPOEntry.xaml.cs#L120-L179)

- [`Module_Receiving/Views/View_Receiving_Dialog_NonPOEntry.xaml:9-13`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Views/View_Receiving_Dialog_NonPOEntry.xaml#L9-L13)

**Issue** · The constructor starts loading defaults while input is enabled. The returned default overwrites typed text and selection. On confirmation, Result is set before optional writes. No deferral holds the parent open, both DAO results are ignored and a second ContentDialog may be requested on the same root while the first is active. The checkbox controls saving to the list, while the part default can still be written separately.

**Fix** · Before

```csharp
Result = reference;

var currentUser =
    App.GetService<MTM_Receiving_Application.Module_Core.Contracts.Services.IService_UserSessionManager>().CurrentSession?.User?.WindowsUsername
    ?? "System";

if (SaveForNextTimeCheckBox.IsChecked == true)
{
    await _receivingService.SaveNonPOEntryAsync(reference, currentUser);
}
```

After

```csharp
// Resolve overwrite in an inline choice before submitting, never in a nested dialog.
var hold = args.GetDeferral();
args.Cancel = true;
try {
    var saved = await vm.SaveReferenceAsync(reference, saveToList, updateDefault);
    if (!saved.IsSuccess) { ShowRetry(); return; }
    Result = reference;
    args.Cancel = false;
} catch (Exception ex) { LogAndShowRetry(ex); }
finally { hold.Complete(); }
```

**Verify** · Track dirty input before applying a late default. Gate submission while the original default is unknown. Delay the read, type a value, then fail each write. Preserve text, keep the dialog open, and verify separate opt-ins for list and default.

#### H12 · Lot markings are written after the queue commit

**Location** · SaveReceivingLoadsAsync / AttachLotMarkingsAsync / WriteLotMarkingsToQueueRowsAsync

- [`Module_Receiving/Services/Service_MySQL_Receiving.cs:86-94`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Services/Service_MySQL_Receiving.cs#L86-L94)

- [`Module_Receiving/Services/Service_MySQL_Receiving.cs:603-630`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Services/Service_MySQL_Receiving.cs#L603-L630)

- [`Module_Receiving/Services/Service_MySQL_Receiving.cs:637-664`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Services/Service_MySQL_Receiving.cs#L637-L664)

- [`Module_Receiving/Data/Dao_ReceivingLabelData.cs:187-209`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Data/Dao_ReceivingLabelData.cs#L187-L209)

- [`Database/Database_Deployment/Sql_Files/StoredProcedures/Receiving/sp_Receiving_LabelData_InsertWithTimestamp.sql:11-52`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Database/Database_Deployment/Sql_Files/StoredProcedures/Receiving/sp_Receiving_LabelData_InsertWithTimestamp.sql#L11-L52)

- [`Database/Database_Deployment/Sql_Files/StoredProcedures/Receiving/sp_Receiving_LabelData_SetMarking.sql:25-40`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Database/Database_Deployment/Sql_Files/StoredProcedures/Receiving/sp_Receiving_LabelData_SetMarking.sql#L25-L40)

**Issue** · Queue rows commit before separate shape and color updates. A failure result only logs a warning. A thrown exception can instead report failure after the receipt already committed. Both cases leave the operator uncertain about what will print. A legitimate no-marking result is distinct from a failed lookup.

**Fix** · Before

```csharp
var result = await _receivingLabelDataDao.SaveLoadsAsync(loads);

if (result.IsSuccess)
{
    await WriteLotMarkingsToQueueRowsAsync(loads);
```

After

```csharp
// In SaveLoadsAsync, before committing the existing transaction:
if (HasResolvedMarking(load)) {
    var mark = await SetMarkingAsync(connection, transaction, load);
    if (!mark.IsSuccess) throw new InvalidOperationException("Marking write failed");
}
// No second write after SaveLoadsAsync returns.
```

**Verify** · Prefer including shape/color in the insert itself. If optional resolution fails, surface the affected load IDs and provide a marking-only retry. Test no marking, failed resolution and failed storage. Never retry the whole receipt solely to repair a marking.

#### H13 · Leaving Current Labels can discard uncommitted edits without a prompt

**Location** · ConfirmLeaveModuleAsync / HasUnsavedData / OnUnloaded / ResetToDefaults

- [`Module_Receiving/Views/View_Receiving_Workflow.xaml.cs:321-386`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Views/View_Receiving_Workflow.xaml.cs#L321-L386)

- [`Module_Receiving/ViewModels/ViewModel_Receiving_Workflow.cs:2796-2800`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/ViewModels/ViewModel_Receiving_Workflow.cs#L2796-L2800)

- [`Module_Receiving/ViewModels/ViewModel_Receiving_Workflow.cs:2843-2857`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/ViewModels/ViewModel_Receiving_Workflow.cs#L2843-L2857)

- [`Module_Receiving/ViewModels/ViewModel_Receiving_EditMode.cs:1862-1876`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/ViewModels/ViewModel_Receiving_EditMode.cs#L1862-L1876)

- [`Module_Receiving/Views/View_Receiving_EditMode.xaml.cs:259-262`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Views/View_Receiving_EditMode.xaml.cs#L259-L262)

- [`Module_Receiving/ViewModels/ViewModel_Receiving_EditMode.cs:429-440`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/ViewModels/ViewModel_Receiving_EditMode.cs#L429-L440)

- [`MainWindow.xaml.cs:996-1003`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/MainWindow.xaml.cs#L996-L1003)

**Issue** · The two navigation checks inspect workflow session fields. Current Labels keeps records in the editor’s own list. Starting there with a fresh session, editing a row or staging a deletion can leave every property checked by navigation empty. The page then resets and unloading clears edits. Conversely, browsing History can trigger a prompt with no edits because of H05.

**Fix** · Before

```csharp
if (!HasUnsavedData())
{
    await _workflowService.ResetWorkflowAsync();
    return true;
}
```

After

```csharp
// Both navigation paths should consult the same draft tracker.
if (editor.SaveCommand.IsRunning) return false;
if (editor.HasPendingEdits || workflow.HasDraft)
    return await ConfirmDiscardAndResetAsync();
await _workflowService.ResetWorkflowAsync();
return true;
```

**Verify** · Compute HasPendingEdits from all editor snapshots and staged deletions, including filtered-out rows. Start in Current Labels, change one field, open Settings, choose Stay. Verify the change survives. Repeat during save and with a clean history view.

#### H14 · Receiver refresh leaves stale rows actionable

**Location** · LoadAsync / SelectRow / ReceiverList_ItemClick

- [`Module_Receiving/ViewModels/ViewModel_Receiving_ReceiverSelection.cs:371-414`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/ViewModels/ViewModel_Receiving_ReceiverSelection.cs#L371-L414)

- [`Module_Receiving/ViewModels/ViewModel_Receiving_ReceiverSelection.cs:643-678`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/ViewModels/ViewModel_Receiving_ReceiverSelection.cs#L643-L678)

- [`Module_Receiving/Views/View_Receiving_ReceiverSelection.xaml:123-134`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Views/View_Receiving_ReceiverSelection.xaml#L123-L134)

- [`Module_Receiving/Views/View_Receiving_ReceiverSelection.xaml:243-254`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Views/View_Receiving_ReceiverSelection.xaml#L243-L254)

- [`Module_Receiving/Views/View_Receiving_ReceiverSelection.xaml.cs:74-81`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Views/View_Receiving_ReceiverSelection.xaml.cs#L74-L81)

**Issue** · The loading guard prevents duplicate reads. The old rows remain visible and enabled during refresh, and the click handler directly executes SelectRow. That method only rejects null before copying the old PO, part, quantity and location into workflow state. A row removed by the refresh can still start a receipt.

**Fix** · Before

```csharp
if (row is null)
{
    return;
}
```

After

```csharp
if (row is null || IsLoading || IsFailed || IsChosen ||
    _workflowService.CurrentStep != Enum_ReceivingWorkflowStep.ReceiverSelection ||
    !Rows.Contains(row)) return;
```

**Verify** · Also bind list interaction to a notified CanSelectReceiver, invalidate pending reads when leaving the step, and reject stale results. Delay refresh, remove a receiver in the new result and attempt mouse and keyboard selection during the delay.

### Medium

#### M01 · The column chooser enforces a 900 × 720 minimum

**Location** · PrepareDialogSize / RootGrid / BuildGroupedColumnOptions

- [`Module_Receiving/Dialogs/Dialog_Receiving_EditModeColumnChooser.xaml:9-16`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Dialogs/Dialog_Receiving_EditModeColumnChooser.xaml#L9-L16)

- [`Module_Receiving/Dialogs/Dialog_Receiving_EditModeColumnChooser.xaml:104-106`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Dialogs/Dialog_Receiving_EditModeColumnChooser.xaml#L104-L106)

- [`Module_Receiving/Dialogs/Dialog_Receiving_EditModeColumnChooser.xaml.cs:78-95`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Dialogs/Dialog_Receiving_EditModeColumnChooser.xaml.cs#L78-L95)

- [`Module_Receiving/Dialogs/Dialog_Receiving_EditModeColumnChooser.xaml.cs:170-182`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Dialogs/Dialog_Receiving_EditModeColumnChooser.xaml.cs#L170-L182)

- [`Module_Receiving/Views/View_Receiving_EditMode.xaml.cs:405-416`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Views/View_Receiving_EditMode.xaml.cs#L405-L416)

**Issue** · Math.Max forces the available dimensions up to the minimum, even when the root is smaller. The XAML enforces 900 again and the generated grid assumes three columns. At 200% a 1920 × 1080 display gives at most 960 × 540 effective pixels before window chrome. The footer can fall outside the usable area.

**Fix** · Before

```csharp
var availableWidth = Math.Max(900, XamlRoot.Size.Width - 32);
var availableHeight = Math.Max(720, XamlRoot.Size.Height - 48);

Width = Math.Min(desiredWidth, availableWidth);
MinWidth = Math.Min(900, availableWidth);
MinHeight = Math.Min(720, availableHeight);
MaxHeight = availableHeight;
```

After

```csharp
var w = Math.Max(1, XamlRoot.Size.Width - 32);
var h = Math.Max(1, XamlRoot.Size.Height - 48);
MinWidth = MinHeight = 0;
Width = Math.Min(desiredWidth, w);
MaxHeight = h;
RebuildGroups(w < 620 ? 1 : w < 900 ? 2 : 3);
```

**Verify** · Remove both XAML minimums and the fixed three-column arithmetic. Recompute on resize, keep the footer outside the scroller and tab to Apply at 800 × 500 and 960 × 540 effective pixels.

#### M02 · Receiver identifiers compete with all eleven columns at compact widths

**Location** · ReceiverSelectionGrid / HeaderReceiverNumber / ReceiverList

- [`Module_Receiving/Views/View_Receiving_ReceiverSelection.xaml:25-39`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Views/View_Receiving_ReceiverSelection.xaml#L25-L39)

- [`Module_Receiving/Views/View_Receiving_ReceiverSelection.xaml:149-167`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Views/View_Receiving_ReceiverSelection.xaml#L149-L167)

- [`Module_Receiving/Views/View_Receiving_ReceiverSelection.xaml:270-306`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Views/View_Receiving_ReceiverSelection.xaml#L270-L306)

**Issue** · Compact mode adjusts spacing while the header and item template keep eleven star columns. Vendor text uses ellipsis, but the PO, receiver and part strings have no explicit overflow policy. Matching prefixes can become indistinguishable on a narrow workstation. This is a layout risk pending rendering.

**Fix** · Before

```xml
<TextBlock
    Grid.Column="3"
    VerticalAlignment="Center"
    Text="{x:Bind PartNumber}" />
```

After

```xml
<TextBlock Grid.Column="3" Text="{x:Bind PartNumber}"
           TextTrimming="CharacterEllipsis"
           ToolTipService.ToolTip="{x:Bind PartNumber}"
           AutomationProperties.Name="{x:Bind PartNumber}" />
```

**Verify** · Use a compact row template with receiver, PO/line and full part ID on two lines. Move estimates into expandable details and switch header and row together. Test long common prefixes, keyboard expansion and 200% text sizing.

#### M03 · Completion and quality messages bypass theme colors

**Location** · Completion details / Review entry counter / ConfirmBeforeSaveAsync

- [`Module_Receiving/Views/View_Receiving_Workflow.xaml:155-163`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Views/View_Receiving_Workflow.xaml#L155-L163)

- [`Module_Receiving/Views/View_Receiving_Workflow.xaml:188-210`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Views/View_Receiving_Workflow.xaml#L188-L210)

- [`Module_Receiving/Views/View_Receiving_Workflow.xaml:242-251`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Views/View_Receiving_Workflow.xaml#L242-L251)

- [`Module_Receiving/Views/View_Receiving_Review.xaml:67-78`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Views/View_Receiving_Review.xaml#L67-L78)

- [`Module_Receiving/Services/Service_QualityHoldWarning.cs:158-174`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Services/Service_QualityHoldWarning.cs#L158-L174)

- [`Module_Receiving/ViewModels/ViewModel_Receiving_ManualEntry.cs:1005-1017`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/ViewModels/ViewModel_Receiving_ManualEntry.cs#L1005-L1017)

- [`Module_Receiving/ViewModels/ViewModel_Receiving_EditMode.cs:2498-2508`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/ViewModels/ViewModel_Receiving_EditMode.cs#L2498-L2508)

**Issue** · The result icon uses semantic resources but adjacent statuses use literal Green and Red. Review forces white on a static accent and three quality prompts construct DarkRed text at size 14. These choices can reduce contrast as palettes change. No numeric FontSize or inline hex literal was found in module XAML.

**Fix** · Before

```xml
<TextBlock
    Foreground="Green"
    Text="{x:Bind ViewModel.CompletionSavedText, Mode=OneWay}"
    Visibility="{x:Bind ViewModel.LastSaveResult.LabelQueueSuccess, Mode=OneWay, Converter={StaticResource BooleanToVisibilityConverter}}" />
```

After

```xml
<TextBlock Foreground="{ThemeResource SystemFillColorSuccessBrush}"
           Text="{x:Bind ViewModel.CompletionSavedText, Mode=OneWay}"
           Visibility="{x:Bind ViewModel.LastSaveResult.LabelQueueSuccess, Mode=OneWay, Converter={StaticResource BooleanToVisibilityConverter}}" />
```

**Verify** · Pair failure text with the critical brush and put warnings in a shared themed template using BodyTextBlockStyle. Use a matched accent/background foreground pair. Toggle Light, Dark and contrast themes while open, and verify that words convey status independently of color.

#### M04 · Guided screens shift their content edges between steps

**Location** · ReceivingWorkflowContentGrid / HeatLotRootGrid / PackageTypeRootGrid

- [`Module_Receiving/Views/View_Receiving_Workflow.xaml:21-40`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Views/View_Receiving_Workflow.xaml#L21-L40)

- [`Module_Receiving/Views/View_Receiving_POEntry.xaml:18-35`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Views/View_Receiving_POEntry.xaml#L18-L35)

- [`Module_Receiving/Views/View_Receiving_HeatLot.xaml:22-43`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Views/View_Receiving_HeatLot.xaml#L22-L43)

- [`Module_Receiving/Views/View_Receiving_PackageType.xaml:17-35`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Views/View_Receiving_PackageType.xaml#L17-L35)

- [`Module_Receiving/Views/View_Receiving_WeightQuantity.xaml:22-39`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Views/View_Receiving_WeightQuantity.xaml#L22-L39)

- [`Module_Core/Themes/Spacing.xaml:3-21`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Core/Themes/Spacing.xaml#L3-L21)

**Issue** · The host already supplies adaptive margins. PO adds 24 horizontally, Heat/Lot and Weight add no default root padding, and Package adds 24 on every edge. Compact and wide roots use 10 and 20. The shared dictionary allows literal on-scale values, so the issue is the visible jump between equivalent steps and inconsistent token use.

**Fix** · Before

```xml
<Grid
    x:Name="PackageTypeRootGrid"
    Padding="24">
```

After

```xml
<Grid x:Name="PackageTypeRootGrid" Padding="0">
    <!-- The host owns page insets. Apply PaddingSection to inner cards. -->
</Grid>
```

**Verify** · Apply one host inset policy across guided roots and remove competing child setters. Compare header and first-field edges while moving forward and back through all steps. Preserve intentional card spacing.

#### M05 · The shared reference delete button lacks a specific name and recovery

**Location** · OnDeleteEntryClick / SavedEntriesList / ColumnsButton

- [`Module_Receiving/Views/View_Receiving_Dialog_NonPOEntry.xaml:66-83`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Views/View_Receiving_Dialog_NonPOEntry.xaml#L66-L83)

- [`Module_Receiving/Views/View_Receiving_Dialog_NonPOEntry.xaml.cs:95-118`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Views/View_Receiving_Dialog_NonPOEntry.xaml.cs#L95-L118)

- [`Database/Database_Deployment/Sql_Files/StoredProcedures/Receiving/sp_Receiving_NonPO_GetAll.sql:10-18`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Database/Database_Deployment/Sql_Files/StoredProcedures/Receiving/sp_Receiving_NonPO_GetAll.sql#L10-L18)

- [`Database/Database_Deployment/Sql_Files/StoredProcedures/Receiving/sp_Receiving_NonPO_Delete.sql:12-16`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Database/Database_Deployment/Sql_Files/StoredProcedures/Receiving/sp_Receiving_NonPO_Delete.sql#L12-L16)

- [`Module_Receiving/Views/View_Receiving_EditMode.xaml:112-138`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Views/View_Receiving_EditMode.xaml#L112-L138)

**Issue** · The 28-unit glyph button gets a generic tooltip, but no explicit row-specific accessible name. Clicking immediately deletes a saved list entry by ID. Failed results leave the list unchanged with no explanation. Select, remove and columns icons in Edit Mode also rely on tooltips. This concerns saved choices, not historical receipts.

**Fix** · Before

```csharp
var deleteResult = await _receivingService.DeleteNonPOEntryAsync(entry.Id);
if (deleteResult.IsSuccess)
{
    SavedEntries.Remove(entry);
```

After

```csharp
// Set this when the row is bound, before the button receives focus.
AutomationProperties.SetName(btn, $"Remove saved reference {entry.Value}");
// On click, stage an inline confirmation with Cancel as the safe action.
if (!await ConfirmInlineAsync(entry.Value)) return;
var result = await _receivingService.DeleteNonPOEntryAsync(entry.Id);
if (!result.IsSuccess) { ShowDeleteRetry(entry); return; }
SavedEntries.Remove(entry);
```

**Verify** · Disable the row button while pending, handle thrown errors and move focus to the next row. Verify unique Narrator names, Escape to cancel, double-click suppression and a visible retry on failure.

#### M06 · Provider diagnostics reach operator-facing messages

**Location** · LoadAsync / ReportFailure / PerformSaveAsync

- [`Module_Receiving/ViewModels/ViewModel_Receiving_ReceiverSelection.cs:391-407`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/ViewModels/ViewModel_Receiving_ReceiverSelection.cs#L391-L407)

- [`Module_Receiving/ViewModels/ViewModel_Receiving_ReceiverSelection.cs:460-469`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/ViewModels/ViewModel_Receiving_ReceiverSelection.cs#L460-L469)

- [`Module_Receiving/Views/View_Receiving_ReceiverSelection.xaml:420-437`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Views/View_Receiving_ReceiverSelection.xaml#L420-L437)

- [`Module_Receiving/ViewModels/ViewModel_Receiving_Workflow.cs:1010-1016`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/ViewModels/ViewModel_Receiving_Workflow.cs#L1010-L1016)

- [`Module_Receiving/Services/Service_ReceivingWorkflow.cs:740-744`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Services/Service_ReceivingWorkflow.cs#L740-L744)

- [`Module_Receiving/Views/View_Receiving_Workflow.xaml:242-251`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Views/View_Receiving_Workflow.xaml#L242-L251)

**Issue** · Receiver errors display provider messages or ex.Message verbatim. Save errors also concatenate underlying exception text. This can disclose internal procedure names, server details or record values and makes recovery unclear. No actual credential disclosure, full stack trace or injectable query was established.

**Fix** · Before

```csharp
ErrorMessage = string.IsNullOrWhiteSpace(message) ? FailureMessageText : message;
```

After

```csharp
var incident = Guid.NewGuid().ToString("N")[..8];
_logger.LogWarning($"Receiver lookup {incident} failed"); // use protected diagnostic logging
ErrorMessage = $"Could not load receivers. Select Retry. Reference {incident}.";
```

**Verify** · Link the incident to the original exception in restricted logs with data redaction. Simulate a provider error containing a test server name. Confirm the screen shows only the reference and safe recovery instructions.

#### M07 · Quality confirmations have three divergent implementations

**Location** · ShowQualityHoldConfirmationAsync / ConfirmBeforeSaveAsync / ResolveRestrictionType / IsRestrictedPartAsync

- [`Module_Receiving/ViewModels/ViewModel_Receiving_ManualEntry.cs:970-1027`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/ViewModels/ViewModel_Receiving_ManualEntry.cs#L970-L1027)

- [`Module_Receiving/ViewModels/ViewModel_Receiving_EditMode.cs:2460-2513`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/ViewModels/ViewModel_Receiving_EditMode.cs#L2460-L2513)

- [`Module_Receiving/Services/Service_QualityHoldWarning.cs:124-182`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Services/Service_QualityHoldWarning.cs#L124-L182)

- [`Module_Receiving/Services/Service_QualityHoldWarning.cs:185-228`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Services/Service_QualityHoldWarning.cs#L185-L228)

- [`Module_Receiving/Services/Service_ReceivingValidation.cs:508-557`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Services/Service_ReceivingValidation.cs#L508-L557)

**Issue** · Manual and Edit construct dialogs in their view models despite a shared confirmation service. Edit uses different approval wording and omits the explicit theme helper used in the other paths. Restriction classification also duplicates mock and live rules. The same production checkpoint can drift between entry modes.

**Fix** · Before

```csharp
// Show confirmation dialog for quality hold acknowledgment
var acknowledged = await ShowQualityHoldConfirmationAsync(
    loadsWithUnacknowledgedHolds
);
```

After

```csharp
var acknowledged = await _qualityHoldWarning
    .ConfirmBeforeSaveAsync(loadsWithUnacknowledgedHolds);
if (!acknowledged) return;
```

**Verify** · Inject the service into both view models and delegate classification to one policy. Keep the initial notification distinct from approval. Test restricted, unrestricted, missing root, cancel and retry in each entry mode.

#### M08 · The weight reminder runs indefinitely and loses its handlers on reload

**Location** · View_Receiving_WeightQuantity_Unloaded / InitializeCurrentTotalReminderAnimation

- [`Module_Receiving/Views/View_Receiving_WeightQuantity.xaml.cs:50-55`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Views/View_Receiving_WeightQuantity.xaml.cs#L50-L55)

- [`Module_Receiving/Views/View_Receiving_WeightQuantity.xaml.cs:90-109`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Views/View_Receiving_WeightQuantity.xaml.cs#L90-L109)

- [`Module_Receiving/Views/View_Receiving_WeightQuantity.xaml.cs:124-150`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Views/View_Receiving_WeightQuantity.xaml.cs#L124-L150)

- [`Module_Receiving/Views/View_Receiving_WeightQuantity.xaml.cs:152-184`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Views/View_Receiving_WeightQuantity.xaml.cs#L152-L184)

- [`Module_Receiving/Views/View_Receiving_Workflow.xaml.cs:113-126`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Views/View_Receiving_Workflow.xaml.cs#L113-L126)

**Issue** · The red/black storyboard repeats forever after a total change. Unload does not stop it and removes Loaded and Unloaded themselves. If the same instance returns, its adaptive sizing and total notifications no longer reattach. The workflow hosts steps through visibility changes, which can also leave hidden motion running. This is a lifecycle risk, not a measured memory leak.

**Fix** · Before

```csharp
private void View_Receiving_WeightQuantity_Unloaded(object sender, RoutedEventArgs e)
{
    _isViewLoaded = false;
    ViewModel.PropertyChanged -= ViewModel_PropertyChanged;
    this.Unloaded -= View_Receiving_WeightQuantity_Unloaded;
    Loaded -= View_Receiving_WeightQuantity_Loaded;
    SizeChanged -= View_Receiving_WeightQuantity_SizeChanged;
}
```

After

```csharp
// Keep Loaded and Unloaded wired once. Move size and VM hookups into Loaded.
private void OnUnloaded(object sender, RoutedEventArgs e) {
    _isViewLoaded = false;
    _currentTotalReminderStoryboard.Stop();
    ViewModel.PropertyChanged -= ViewModel_PropertyChanged;
    SizeChanged -= View_Receiving_WeightQuantity_SizeChanged;
}
```

**Verify** · Replace the perpetual animation with one short cue, honor disabled animation settings and stop on step exit. Load, unload and reload the same instance and verify exactly one notification per change plus a readable static total.

#### M09 · The connection probe always reports success

**Location** · TestConnectionAsync

- [`Module_Receiving/Services/Service_MySQL_Receiving.cs:263-266`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Services/Service_MySQL_Receiving.cs#L263-L266)

- [`Module_Receiving/Contracts/IService_MySQL_Receiving.cs:73`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Contracts/IService_MySQL_Receiving.cs#L73-L73)

- [`Module_Receiving/ViewModels/ViewModel_Receiving_Review.cs:490-536`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/ViewModels/ViewModel_Receiving_Review.cs#L490-L536)

**Issue** · The public service contract promises a connection test but never touches the database. No direct Receiving call site was found, so this is a misleading unused contract rather than an observed false status in the UI. The Review cascade method also has no direct caller in the checkout. Verify bindings and external consumers before deleting either.

**Fix** · Before

```csharp
public async Task<bool> TestConnectionAsync()
{
    return true;
}
```

After

```csharp
public async Task<bool> TestConnectionAsync() {
    try {
        await using var db = _connectionFactory.Create();
        await db.OpenAsync();
        await using var cmd = new MySqlCommand("SELECT 1", db);
        return Convert.ToInt32(await cmd.ExecuteScalarAsync()) == 1;
    } catch (MySqlException ex) {
        _logger.LogError("Receiving connection probe failed", ex);
        return false;
    }
}
```

**Verify** · Prefer removal if there is no consumer. Otherwise put the bounded probe behind a DAO and test offline and reachable targets. Check Review\.HandleCascadingUpdate at Module_Receiving/ViewModels/ViewModel_Receiving_Review\.cs lines 490–536 for intended behavior.

#### M10 · Manual removal treats a blank part as a blank row

**Location** · RemoveRowAsync

- [`Module_Receiving/ViewModels/ViewModel_Receiving_ManualEntry.cs:650-699`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/ViewModels/ViewModel_Receiving_ManualEntry.cs#L650-L699)

**Issue** · Confirmation depends on PartID alone. A partially entered PO, quantity or location can disappear with no prompt. Even with a part present, a missing XamlRoot skips confirmation and reaches removal.

**Fix** · Before

```csharp
// Confirm before destroying a row that already has data entered.
if (!string.IsNullOrWhiteSpace(SelectedLoad.PartID))
{
    var xamlRoot = _windowService.GetXamlRoot();
    if (xamlRoot != null)
```

After

```csharp
var target = SelectedLoad;
if (target is null) return;
if (HasUserEdits(target) && !await ConfirmRemoveAsync(target)) return;
// ConfirmRemoveAsync returns false when no dialog host is available.
RemoveAndRenumber(target);
```

**Verify** · Compare against initial defaults for all editable fields. Test a PO-only row, a quantity-only row, a pristine row, missing host and changed selection while the prompt is open.

## 4. Cross-View UI Consistency Matrix

The matrix covers 15 XAML surfaces. Measurements are effective pixels from the markup. The host margin is additional to the child inset. H means horizontal only. Native means ContentDialog supplies the frame and button placement. The last column lists **loading / empty / error and recovery**, in order. A dash means the state is inapplicable to a local control. “None” means no dedicated local treatment was found. Shell actions, validation and status messages are listed separately where relevant.

| View or dialog | Header and main control | Outer inset | Form gaps and cards | Button placement | Loading / Empty / Error and recovery |
| - | - | - | - | - | - |
| [Workflow](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Views/View_Receiving_Workflow.xaml) | Shell step title, Title result | 16,12,16,16 margin, compact 10, wide 20,16,20,20 | 16 saving, 24 result, radius 8 | Shell Back, Next or Save, then Start New and print | Ring and bar / — / failure title, no direct retry (H06) |
| [PO entry](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Views/View_Receiving_POEntry.xaml) | BodyStrong, Subtitle, typed part lookup | 24 H, compact 10 H, wide 20 H | 24 rows, 16 and 8 groups, radius 8 | Load or Lookup and mode switch inline | Bar / no-match feedback / dialog, repeat lookup (H10) |
| [By receiver](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Views/View_Receiving_ReceiverSelection.xaml) | Search, Caption, BodyStrong ListView headers | 24 H, compact 10 H, wide 20 H | 12 rows, 8 fields, radius 12 | Refresh above, pager below | Bar / explicit message / Retry, stale rows during refresh (H14) |
| [Part selection](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Views/View_Receiving_PartSelection.xaml) | Subtitle, DataGrid, filter flyout | 24 H | 16 rows, 12 and 8 groups, radius 8 | Clear and Reset near filters, shell advance | PO read upstream / explicit filtered empty / hold InfoBar, no local fetch retry |
| [Load entry](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Views/View_Receiving_LoadEntry.xaml) | BodyStrong context, NumberBox and location lookup | Host only | 16 groups, 8 fields, radius 8 | Recommended location buttons, shell Next | Ring / stock message / unavailable message without retry (H09) |
| [Weight and quantity](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Views/View_Receiving_WeightQuantity.xaml) | BodyStrong summary, digit-filtered text inputs | 0, compact 10, wide 20 | 16 rows, 8 fields, radius 8 | Auto-Fill in form, shell Next | Local / no zero-load panel / warning InfoBar and validation |
| [Heat and lot](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Views/View_Receiving_HeatLot.xaml) | BodyStrong context, preset buttons | 0, compact 10, wide 20 | 16 rows, 8 fields, radius 8 | Preset, Add and Auto-Fill near fields | No preset loader / no zero-load panel / status and step validation |
| [Package type](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Views/View_Receiving_PackageType.xaml) | BodyStrong context, package selectors | 24, compact 10, wide 20 | 16 separation, 8 and 12 groups, radius 8 | Auto-Fill inline, shell Next | No preference loader / no zero-load panel / step validation |
| [Review](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Views/View_Receiving_Review.xaml) | Subtitle counter, cards or table | 24, compact 10, wide 20 | 16 rows, 8 fields, split radius 8 | Local previous, next and layout switch, shell Save | Save in host / no dedicated empty panel / lot InfoBar, save errors in host |
| [Manual entry](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Views/View_Receiving_ManualEntry.xaml) | Shell title, editable DataGrid | 16 | 12 toolbar, 8 actions | Row actions above grid, Save in shell | Busy guards, no local progress / Add row available / row validation, resubmit |
| [Edit Mode](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Views/View_Receiving_EditMode.xaml) | Caption groups, BodyStrong summary, DataGrid | 16 | 8 groups, 4 labels, radius 6 | Source and row tools above, pager below, Save in shell | Busy overlay / conditional empty (H04) / dialog, repeat source action |
| [Lot code cards window](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Views/View_Receiving_LotCodeCardsPage.xaml) | Title, shared date flyout, quantity controls | 24 | 12 rows, 8 groups, overlay radius | Close then Print below | Print gated / no-rows message / status, repeat Print |
| [Non-PO reference](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Views/View_Receiving_Dialog_NonPOEntry.xaml) | Native title, Body and Caption list | Native, fixed 400 content | 16 groups, 8 list | Use This Reference and Cancel, row delete | None / hidden panel / ignored failures (H11) |
| [Blank label](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Dialogs/Dialog_Receiving_BlankLabel.xaml) | Native title, type and count | Native | 12 | Print Blank Label then Cancel | Local / — / invalid input disables Print |
| [Column chooser](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/29afb4a3689d517a038eb84ac195283c6440f8d8/Module_Receiving/Dialogs/Dialog_Receiving_EditModeColumnChooser.xaml) | Native title, generated Subtitle groups | 900 minimum, 720 height floor | 12 rows, 8 actions, radius 6 | Custom Cancel then Apply | Local / — / narrow footer risk (M01) |

**Dialogs constructed in code** · These share a native frame unless noted. Primary and Close describe the configured button roles. Physical order can vary with the dialog template.

| Dialog family | Header and spacing | Actions and default | State handling |
| - | - | - | - |
| Add multiple rows and Remove Row | Native title, count input or text | Add and Cancel, default Add. Remove and Cancel, default Cancel | Manual busy guard, partial-row gap (M10) |
| Update package type | Native title with load, 12 gap, 240 minimum fields | Apply and Cancel, default Apply | Inline validation holds the dialog open |
| Initial and final quality checks | Uppercase warning text and fixed 14 font | First accepts by default, final defaults to cancel | Initial missing root permits continuation, final missing root blocks. Keep decisions separate |
| Save in progress and Leave Receiving | Native sentence messages | OK or Leave and Stay, default Stay on discard | Saving blocks navigation, editor dirty state incomplete (H13) |
| Partial Auto-Fill, receiver quantity mismatch, mode change | Configured titles and text | Continue and Cancel, default Continue only for partial Auto-Fill | Local confirmations, no independent loading state |
| Overwrite saved part default | Native question, current and proposed values | Overwrite and Keep Existing, default Keep Existing | Replace nested prompt with inline choice (H11) |
| No inventoriable items | Native message | OK | Explicit no-results notice |

**Consistency decisions** · Keep the shared typed lookup for canonical IDs, the date-range flyout for date intervals and the DataGrid where rows require editing. A read-only receiver list is reasonable if it has a compact template. Use sentence case for new action labels, preserve PO and ID, and reserve the shell title for the step name. “Choose visible columns” and “Print Blank Label” currently use different casing. Make the safe default explicit for destructive choices and keep equivalent dialog actions in the same order.

**Runtime verification** · On a Windows test workstation, exercise 100%, 125%, 150%, 175% and 200% scale, a narrow restored window and a maximized one. Repeat with large text, keyboard only, Narrator, Light, Dark and high contrast. Check first focus, Tab and Shift+Tab across editable cells, Enter during lookup, Escape in nested surfaces, focus restoration after cancel, wheel scrolling at list boundaries and primary-action reachability. Test short, empty, delayed and failed reads. Use an isolated database and a PDF test printer for write and print cases.

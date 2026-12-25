# Data Model: Module Receiving Audit Remediation

No table or column changes. The entities below are the in-memory shapes and the result types this feature introduces or reshapes, with the validation rules the requirements impose.

## Receiving History Record *(existing, table `receiving_history`)*

One received line saved to history. Its shape does not change; the read now returns the real values.

| Field | Column | Notes |
|---|---|---|
| Record number | `id` | Persisted identity for a history row |
| Application identifier | `load_guid` | Blank for imported records |
| Part | `part_id` | Required by the history read filter |
| Part type | `part_type` | Real column, returned by the history read instead of `NULL` |
| Weight | `weight_quantity` | Returned as stored, never substituted by issue quantity |
| Quantity | `quantity` | Returned as stored |
| Receipt date | `received_date` | Returned as stored, never substituted by creation time |
| Transaction date | `transaction_date` | Drives the date-range filter and must not move on an unrelated edit |
| Location | `initial_location` | The field most edits change |
| Heat / lot | `heat` | Blank allowed; blank stays blank (FR-006) |
| Lot marking | `heat_shape_code`, `heat_color_code` | Shape and colour codes |
| Quality hold | `is_quality_hold_required`, `is_quality_hold_acknowledged`, `quality_hold_restriction_type` | Hold state |

Validation rules: a blank `part_type` stays blank unless the operator edits part type (FR-003). A blank `heat` stays blank in storage; the view shows `Nothing Entered` (FR-006).

## Receiving Label Queue Row *(existing, table `receiving_label_data`)*

One active receipt row awaiting printing, unique per `load_id`. Carries the same receipt values as a history record plus the lot marking. Its shape does not change.

Validation rules: an insert must affect exactly one row (FR-010). A duplicate key on `load_id` is classified, never counted as a new receipt (FR-011, FR-012). A resolved marking must store in the same save or the whole save rolls back (FR-014).

## Receiving Load *(existing, `Model_ReceivingLoad`, reshaped)*

The in-memory record the workflow and the editor both hold. After this change it carries the recorded weight, received date and part type read from history, with no fallback from quantity or creation time when the read is a history read.

New or corrected read fields: `WeightQuantity` from `weight_quantity`, `ReceivedDate` from `received_date`, `PartType` from `part_type`. Existing fields keep their names, including `LoadID` (the application identifier), `HistoryRecordID`, `HeatShapeCode` and `HeatColorCode`.

Validation rules: the mapper must not substitute another column for a missing `weight_quantity` or `received_date` on the history read path (FR-001).

## Edit Snapshot *(new, `Model_ReceivingEditSnapshot`)*

The field values a row had when loaded, stored under the row's persisted identity.

| Field | Notes |
|---|---|
| `Key` | The persisted identity, one of `history:{id}`, `queue:{id}`, `load:{guid}` |
| `WeightQuantity`, `Quantity`, `ReceivedDate`, `TransactionDate`, `PartType`, `InitialLocation`, `Heat`, `PackagesPerLoad`, `PackageTypeName`, `WeightPerPackage`, `IsNonPoItem` | The loaded values the diff compares |

Validation rules: a row with no history record number, no queue row number and no application identifier fails the save rather than sharing an empty key (FR-004). A snapshot is taken once at load and refreshed only after a confirmed save.

## Pending Edit Set *(new, derived)*

The rows whose current values differ from their snapshot, plus the staged deletions.

| Member | Notes |
|---|---|
| `ChangedRows` | Rows with at least one differing field, and the set of fields that differ |
| `DeletedRows` | Rows the operator staged for deletion |
| `HasPendingWork` | True when either set is non-empty; drives Save and the navigation checks |

Validation rules: an untouched row never appears in `ChangedRows`, including rows hidden by a filter and rows with blank heat (FR-005). Quality-hold checks run for exactly the set being written: the current in-memory rows for a session save, the changed rows otherwise (FR-007). Accepting a source-switch discard clears changed rows and staged deletions together with the loaded rows, snapshots and selection (FR-019).

## Receipt Save Result *(new, `Model_ReceivingReceiptSaveResult`, carried by `Model_SaveResult`)*

The outcome of one receipt save, per load. Drives the completion screen and what is offered for printing.

| Member | Notes |
|---|---|
| `InsertedLoadIds` | Rows the queue confirmed as new |
| `ReplayedLoadIds` | Rows already stored with identical values |
| `ConflictedLoadIds` | Rows stored with different values, each naming its load identifier |
| `UnresolvedMarkingLoadIds` | Rows saved without a marking because none was resolved |
| `Failure` | Safe operator message and incident code, or null |
| `IsUncertain` | The outcome could not be confirmed, so a retry reconciles first |

Validation rules: only confirmed stored rows are offered for printing (FR-012). A conflicting replay rolls that row back, keeps the draft and adds the row to no printing set (FR-012). Inserted and replayed identifiers are reported separately (FR-013). An unresolved marking still saves the receipt but names its load and offers a marking-only retry (FR-015).

## Lot Marking *(existing shape)*

| Field | Column | Notes |
|---|---|---|
| Shape code | `heat_shape_code` | Passed on the queue insert when resolved |
| Colour code | `heat_color_code` | Passed on the queue insert when resolved |

Validation rules: a resolved marking that fails to store fails the whole receipt save (FR-014). A marking that was never resolved leaves the receipt saved without one (FR-015).

## Receiver Entry *(existing)*

Receiver number, PO/line, part, quantity and location shown in Receiver Selection and refreshed from the provider. Not a persisted entity. Validation rules: a row is selectable only when the list is loaded, not loading, not failed and not after a choice, and only when the row is in the current result (FR-027).

## Saved Non-PO Reference *(existing, `Model_ReceivingNonPOEntry`)*

A saved reference value and its per-part default. Not a persisted entity here. Validation rules: the delete button's accessible name is `Remove saved reference {value}` (FR-035); deletion requires inline confirmation with Cancel as the safe choice; a failure keeps the row and shows a retry.

## State transitions

### Edit row and pending edit set

A row moves Clean (current values equal its snapshot) to Dirty when a field changes or a deletion is staged. Saving takes Dirty into one transaction; a confirmed save returns the rows to Clean with refreshed snapshots, and a failed save restores the rows and keeps Dirty so a retry addresses only rows that still exist (FR-008, FR-009). A source switch with Dirty asks first; cancel keeps Dirty, accept clears to Clean with the empty state (FR-019, FR-020).

### Receipt row

A receipt row moves from Draft to Saving when Save starts. It lands in one of four outcomes: Saved as a confirmed insert, Saved as a replay, Conflict when the stored row differs, or Unresolved marking when no marking was resolved. A save that fails validation, is cancelled or throws returns to Draft at the step the operator came from. An uncertain outcome returns to Draft with the reconcile-first flag set (FR-016, FR-017, FR-018).

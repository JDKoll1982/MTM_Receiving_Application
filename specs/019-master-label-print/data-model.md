# Data Model: Print Master Label

## Entity: Master Label (persisted)

One row per saved master label in `master_label_data`. It stands alone: no foreign key, no join, and no history table, because LabelView 2022 reads it directly over ODBC (FR-014, FR-015) and the rows must survive the source queue being cleared.

| Column | Type | Null | Rule |
|---|---|---|---|
| `id` | `INT AUTO_INCREMENT` | no | Primary key. |
| `module` | `VARCHAR(20)` | no | One of `Receiving`, `Dunnage`, `Volvo`. |
| `operator_employee_number` | `INT` | no | Greater than zero. The operator who built and saved the label. |
| `operator_name` | `VARCHAR(100)` | no | The signed-in Windows user name at save time. |
| `work_date` | `DATE` | no | The day the label was created (today's date). |
| `po_number` | `VARCHAR(1000)` | yes | Distinct PO numbers or references in label order, separated by a comma and a space; empty when the module has none. |
| `part_id` | `VARCHAR(1000)` | no | Distinct part identifiers in label order, separated by a comma and a space. |
| `location` | `VARCHAR(1000)` | yes | Distinct locations in label order, separated by a comma and a space; empty when the module has none. |
| `piece_quantity` | `DECIMAL(18,2)` | no | Greater than zero. Exactly the sum of the rows' `WeightQuantity`. Never operator-edited. |
| `source_row_count` | `INT` | no | At least one. Number of rows combined. |
| `lot_numbers` | `TEXT` | no | Heat/lot numbers of the rows, in selection order, separated by `|`. One entry per row, including empty ones. |
| `row_data` | `TEXT` | no | One record per row, in selection order, separated by newline. Each record is `LoadNumber|WeightQuantity|HeatLotNumber|InitialLocation`. |
| `line_data` | `TEXT` | no | One record per printed line, in label order, separated by newline. Each record is `PartId|Quantity|PoNumber`. |
| `label_index` | `INT` | no | At least one. Counts from 1 within one dialog session. Restarts at 1 in a later session; earlier rows keep their own values. |
| `created_at` | `TIMESTAMP` | no | Defaults to the current timestamp. |
| `created_by` | `VARCHAR(100)` | no | The signed-in Windows user name that wrote the row. |

Indexes: `idx_master_label_data_module_operator (module, operator_employee_number)` for the operator read and the clear, and `idx_master_label_data_module_date (module, work_date)` for operational queries.

There is deliberately **no unique key on `(module, operator_employee_number, label_index)`**: a later session numbers its own labels from 1 again while the earlier rows remain, which a unique key would reject.

## Entity: Source Row (in memory)

The dialog's input. It is projected from a module's current label queue by that module and never persisted by the master-label code.

| Field | Type | Source |
|---|---|---|
| `Module` | `string` | The calling module. |
| `SourceRowId` | `string` | The row's own stored identity, so a row cannot be silently replaced: `receiving_label_data.load_id`, `dunnage_label_data.load_uuid`, `volvo_generated_label_data.id`. |
| `LoadNumber` | `string` | `receiving_label_data.load_number`, `dunnage_label_data.label_number`, empty for Volvo. |
| `WeightQuantity` | `decimal` | `receiving_label_data.weight_quantity`, `dunnage_label_data.quantity`, `volvo_generated_label_data.quantity`. |
| `HeatLotNumber` | `string` | `receiving_label_data.heat`; empty for Dunnage and Volvo. |
| `InitialLocation` | `string` | `receiving_label_data.initial_location`, `dunnage_label_data.location`; empty for Volvo. |
| `PoNumber` | `string` | `po_number`; for Volvo, `volvo_label_data.po_number` resolved through `shipment_id`. |
| `PartId` | `string` | `part_id`, or `part_number` for Volvo. |
| `Location` | `string` | The identity location: `initial_location`, `location`, empty for Volvo. |
| `WorkDate` | `DateOnly` | `transaction_date`, `DATE(received_date)`, `shipment_date`. |
| `OperatorEmployeeNumber` | `int` | The row's `employee_number`. |

## Entity: Pending Master Label (in dialog only)

Exists between `Add Master Label` and `Save & Print`, or until it is removed. It is never written on its own.

| Field | Derivation |
|---|---|
| `Module`, `OperatorEmployeeNumber`, `OperatorName` | From the dialog session. |
| `PoNumber`, `PartId`, `Location` | The selected rows' distinct values, trimmed and joined with `, ` (FR-025). |
| `WorkDate` | Today's date when the label was added. |
| `Rows` | The selected source rows. |
| `Lines` | `Helper_MasterLabelLines.Group(Rows)`: one line per distinct part and PO pair, summing the pair's quantity. |
| `SourceRowCount` | `Rows.Count`. |
| `PieceQuantity` | `Rows.Sum(row => row.WeightQuantity)`. Read-only. |
| `LotNumbers` | `Helper_MasterLabelPayload.BuildLotNumbers(Rows)`. |
| `RowData` | `Helper_MasterLabelPayload.BuildRowData(Rows)`. |
| `LineData` | `Helper_MasterLabelLines.BuildLineData(Lines)`. |
| `LabelIndex` | Pending-label count at creation plus one. |

A source row belongs to at most one pending label (FR-006). Removing a card releases its rows back to the unassigned list.

## Entity: Master Label Path Setting (per module)

Three user-scoped keys (`Receiving.UserLabels` / `Dunnage.UserLabels` / `Volvo.UserLabels`, key `MasterLabelPath`) with three system-scoped fallbacks (`Receiving.Labels.MasterReceivingLabelPath`, `Dunnage.Labels.MasterDunnageLabelPath`, `Volvo.Labels.MasterVolvoLabelPath`). Resolution reads the footer button path first, then the user key, then the system key.

## Relationships

```text
Master Label 1 --- * Source Row     (by value at save time; no foreign key)
Master Label * --- 1 Module          (string column, not a lookup table)
Module 1 --- 1 Master Label Path Setting (user key plus system fallback)
Operator 1 --- * Master Label        (operator_employee_number)
```

No relationship reaches a history or saved table: master labels are built only from the current queue (FR-003).

## Validation rules

1. An empty selection creates no pending label and reports that a selection is required (FR-022).
2. A row already in a pending label cannot be selected for another (FR-006).
3. Rows in one pending label may differ in PO number, part number, location, work date and operator; the label records every distinct value and prints one line per distinct part and PO pair (FR-025).
4. The summed quantity must be greater than zero; zero or negative sums are rejected (FR-023).
5. `SourceRowCount` equals the number of selected rows and is at least one (FR-009).
6. `lot_numbers` has exactly one entry per row, in selection order, so an empty lot leaves an empty entry (edge case).
7. `|`, carriage return and line feed inside a value are replaced with a single space before joining, so no value can split a record (edge case). Commas are left alone.
8. `LabelIndex` counts from 1 within the session and is unaffected by rows saved by earlier sessions (FR-012).
9. Confirming with zero pending labels writes nothing and opens no label file (FR-022).
10. Reading master rows returns only the requested module's rows for the requested operator (FR-024).
11. If the module has no master label path, the rows are still saved and the dialog reports that the master label file is not configured (US4 scenario 3).
12. `line_data` has one record per distinct part and PO pair; a part on two different POs produces two lines (FR-025).
13. Row quantities and the grand total are rounded up; each line's quantity is the ceiling of its combined `WeightQuantity` (FR-025a).

## State transitions

```text
Browsing  --Add Master Label-->  Pending
Pending   --remove card------>  Browsing
Browsing  --Save & Print------>  Saving
Pending   --Save & Print------>  Saving
Saving    --rows written------>  Saved        (final)
Saving    --write fails------->  Pending
any       --cancel------------>  Cancelled    (final)
```

`Saving` writes every pending label before it launches LabelView, so a partial write is reported as a failure and leaves the pending labels in place to retry.

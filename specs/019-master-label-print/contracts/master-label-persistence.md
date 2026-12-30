# Contract: Master Label Persistence

This is the interface LabelView 2022 and the application both code against. Every name here is fixed: LabelView reads the table directly over ODBC, so a rename is a breaking change to a printed label.

## Table

`master_label_data` in the `mtm_receiving_application` schema, created by `Database/Database_Deployment/Sql_Files/Schemas/53_Table_master_label_data.sql`. Column names, types and meanings are those in `../data-model.md` and must not drift.

The table has no foreign keys and no history table. Rows are written once and deleted by the module's clear path.

## Stored procedures

Folder: `Database/Database_Deployment/Sql_Files/StoredProcedures/Master/`.

### `sp_MasterLabelData_Insert`

Writes one master label row.

```sql
IN  p_module                   VARCHAR(20)
IN  p_operator_employee_number INT
IN  p_operator_name            VARCHAR(100)
IN  p_work_date                DATE
IN  p_po_number                VARCHAR(1000)
IN  p_part_id                  VARCHAR(1000)
IN  p_location                 VARCHAR(1000)
IN  p_piece_quantity           DECIMAL(18,2)
IN  p_source_row_count         INT
IN  p_lot_numbers              TEXT
IN  p_row_data                 TEXT
IN  p_line_data                TEXT
IN  p_label_index              INT
IN  p_created_by               VARCHAR(100)
OUT p_new_id                   INT
OUT p_status                   INT      -- 0 success, 1 failure
OUT p_error_message            VARCHAR(1000)
```

Fails with `p_status = 1` and a message when the module is not one of `Receiving`, `Dunnage`, `Volvo`, when `p_piece_quantity <= 0`, when `p_source_row_count <= 0`, or when `p_label_index <= 0`. On success sets `p_new_id = LAST_INSERT_ID()`.

### `sp_MasterLabelData_GetByOperator`

Returns the operator's master labels for one module.

```sql
IN p_module                   VARCHAR(20)
IN p_operator_employee_number INT
```

Returns every column of `master_label_data` for `module = p_module AND operator_employee_number = p_operator_employee_number`, ordered by `label_index, id`. A row from another module or another operator is never returned (FR-024).

### `sp_MasterLabelData_ClearByOperator`

Deletes master labels for one module, either the caller's own or every operator's.

```sql
IN  p_module          VARCHAR(20)
IN  p_employee_number INT
IN  p_clear_all       TINYINT(1)
OUT p_rows_deleted    INT
OUT p_status          INT      -- 0 success, 1 failure
OUT p_error_message   VARCHAR(1000)
```

Deletes `WHERE module = p_module AND (COALESCE(p_clear_all, 0) = 1 OR operator_employee_number = p_employee_number)`. Fails when `p_clear_all = 0` and `p_employee_number <= 0`. Only the named module is touched (FR-017).

The procedure pairs with each module's existing clear flag unchanged: `clearAllRows` in Receiving, `ClearAllRows` in Volvo, and Dunnage's existing clear-all form. No new role check is added; the Admin/Developer gate that already guards the clear-everything form runs before the call.

## Payload format

### `lot_numbers`

The heat/lot number of each selected row, in selection order, joined with `|`.

```text
HEAT-1|HEAT-2||HEAT-4
```

One entry per row, always. An empty lot leaves an empty entry, so the entry count equals `source_row_count`.

### `row_data`

One record per selected row, in selection order, joined with a newline. No trailing newline. Each record is four fields joined with `|` in this exact order:

```text
LoadNumber|WeightQuantity|HeatLotNumber|InitialLocation
```

A complete example for three rows:

```text
12|48|HEAT-1|A-01
13|48|HEAT-2|A-02
14|48||A-02
```

Rules:

- `WeightQuantity` is written with invariant culture and format `0.##` (`48`, `48.5`).
- Every field is trimmed before joining.
- A literal `|`, carriage return or line feed inside a value is replaced with one space, so a value cannot split a record or a field. Commas are left unchanged.
- `LoadNumber`, `HeatLotNumber` and `InitialLocation` may be empty; the field position is always present.

### `line_data`

One record per printed line of the label, in label order, joined with a newline. No trailing newline. Each record
is three fields joined with `|` in this exact order:

```text
PartId|Quantity|PoNumber
```

A complete example for two part / PO lines:

```text
GENFOAM4|48|PO-073424
0L5741-Blank|960|PO-073361
```

`Quantity` is written with invariant culture and format `0.##`. When `line_data` is empty, a saved row from before
lines were kept prints one line built from its `part_id`, `po_number` and `piece_quantity`.

### `po_number`, `part_id`, `location`

Each column holds the distinct values of its field across the label's rows, trimmed, in label order, joined with a
comma and a space (for example `PO-073424, PO-073361`). `location` is empty when the module has none and
`po_number` is empty when no row has one.

## DAO and service contract

`IDao_MasterLabelData` and `IService_MasterLabelData` in `Module_Core` expose the same three operations, returning `Model_Dao_Result` / `Model_Dao_Result<T>`:

```csharp
Task<Model_Dao_Result<int>> InsertAsync(Model_MasterLabel label);
Task<Model_Dao_Result<List<Model_MasterLabel>>> GetByOperatorAsync(string module, int operatorEmployeeNumber);
Task<Model_Dao_Result<int>> ClearByOperatorAsync(string module, int employeeNumber, bool clearAll);
```

`SaveAsync(string module, IReadOnlyList<Model_MasterLabel> labels)` on the service wraps the inserts in one `Helper_Database_StoredProcedure.ExecuteInTransactionAsync` transaction and rolls back on the first failure, mirroring `Dao_VolvoGeneratedLabelData.ReplaceForShipmentAsync`.

## Out of contract

- The dialog never displays `lot_numbers`, `row_data` or `line_data` (FR-029).
- Nothing is written to a file, CSV or JSON (FR-021).
- No write of any kind reaches the Infor Visual SQL Server database.

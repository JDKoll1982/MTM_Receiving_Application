# Contract: Receiving Save Surface

Identifiers a consumer or test codes against. Every string below is copied from the spec's Verbatim Constraints and must not be renamed, recased or pluralized.

## Stored procedures (names fixed)

- `sp_Receiving_Load_GetAll`
- `sp_Receiving_Load_Update`
- `sp_Receiving_LabelData_InsertWithTimestamp`
- `sp_Receiving_LabelData_SetMarking`
- `sp_Receiving_NonPO_GetAll`
- `sp_Receiving_NonPO_Delete`

### `sp_Receiving_Load_GetAll`

Must return `weight_quantity`, `received_date` and the real `part_type` column instead of `NULL AS part_type`.

### `sp_Receiving_Load_Update`

Writes only the columns the caller marks changed. A column not marked changed keeps its stored value, including `weight_quantity`, `quantity`, `received_date`, `transaction_date`, `part_type` and `initial_location`. A row is matched by its history record number, or by its `load_guid` only when no record number exists.

### `sp_Receiving_LabelData_InsertWithTimestamp`

Uses plain `INSERT` with no `INSERT IGNORE`, so a duplicate raises an error instead of being swallowed. Accepts `heat_shape_code` and `heat_color_code` alongside the existing receipt parameters, both nullable, so a resolved marking stores in the same save and transaction as the queue row.

### `sp_Receiving_LabelData_SetMarking`

Stays the marking-only path used by the retry that never re-submits the receipt.

## Tables and columns (must not change)

`receiving_history`, `receiving_label_data`, `load_guid`, `load_id`, `weight_quantity`, `received_date`, `part_type`, `transaction_date`, `heat_shape_code`, `heat_color_code`.

## Service contract members (name and signature stay)

- `IService_MySQL_Receiving.TestConnectionAsync` keeps its name and signature and changes behavior only: one bounded real connection check, true only when the database answers, false with a logged error when it does not.

## Persisted identity keys (edit tracker)

- `history:{id}`
- `queue:{id}`
- `load:{guid}`

A row with none of these fails the save rather than sharing an identity.

## Receipt save result

A save reports inserted load identifiers and replayed load identifiers separately, conflicts as identifiers that name the load, and the loads whose marking was never resolved. Only confirmed stored rows are offered for printing.

## Operator-facing messages

Every operator-facing failure message includes the reference in the form `Reference {incident}`, where `{incident}` is a short unique code, and contains no provider, procedure, server or exception text. Example copy: `Could not load receivers. Select Retry. Reference {incident}.`

The restricted log holds one entry per incident, linked by the same `{incident}` code, with sensitive values removed.

## Display fallback

A blank heat/lot value shows as `Nothing Entered`. The stored value stays blank.

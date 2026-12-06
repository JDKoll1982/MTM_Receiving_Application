# Phase 1 Data Model: Batch Skid Edit and Batch Reprint

Two of these types are new behavior behind existing surfaces, three are new session-only types, and
two are existing types that gain fields. Nothing here is persisted except through the stored
procedures the app already calls, and no schema object is added.

## Model_ReceivingLoad (existing, working state added)

The receiving skid is the row the operator edits. Its stored shape does not change. This feature adds
one piece of in-memory working state beside the existing `IsSelected`, and the selection truth stays
`IsSelected` exactly as the spec pins it.

| Member | Kind | Rule |
| --- | --- | --- |
| `IsSelected` | existing | The only selection truth. Never derived from the grid. |
| `HasPendingBatchChange` | new, memory only | Set when Apply writes a field on this row, cleared when the row is saved or the batch is discarded. Drives the pending marker from FR-013. |

The fields the batch window may change are the ones the row already carries: part ID, heat or lot,
location, weight or quantity, packages per load, package type, PO number, the user-set variable and
the customer variable. Re-deriving description, unit of measure, part type and quality hold from a new
part writes onto the same row and is not a new field.

## Model_ReceivingBatchEditField (new)

One row in the batch window. The window is a list of these, so the field list from FR-024 becomes data
rather than nine rendered blocks.

| Member | Type | Rule |
| --- | --- | --- |
| `FieldKey` | enum | PartId, HeatLot, Location, WeightQuantity, PackagesPerLoad, PackageType, PoNumber, UserSetVariable, CustomerVariable. Fixed by FR-024. |
| `Header` | string | Read from a settings key, never inline text (FR-061). |
| `IsOverridden` | bool | The apply toggle. Off means every selected skid keeps its own value (FR-023). PO number starts off (FR-034). |
| `Operation` | enum | Set, Add, Subtract, ScaleBy, Distribute. Only meaningful for the numeric fields (FR-027). |
| `OperationValue` | decimal? | The operand. Ignored when the operation is Distribute, which splits the value across rows. |
| `CurrentValueText` | string | The single shared value, or the mixed literal `(mixed — 3 values)`, or `(blank)`. Never the first skid's value (FR-026). |
| `DistinctValueCount` | int | Feeds the mixed literal. Blank counts as its own distinct group and renders as `(blank)`. |
| `NewValueText` | string | What the operator typed, kept as text so a bad value can be shown back unchanged. |
| `IsValidationInProgress` | bool | Mirrors the lookup control so the window has one busy concept. |
| `Findings` | list | Every finding for this field, in severity order. |

Derived display state, not stored: whether the field is applicable at all (a part change is the only
one that re-derives other fields), and whether the value differs from the current value on every row.

## Model_ReceivingBatchFinding (new)

One finding, naming the rows it affects. The severity model is the one already approved in
`Module_Shared/Proposed_Validation_Safeguards.md`, so the window and the safeguard document cannot
disagree.

| Member | Type | Rule |
| --- | --- | --- |
| `Severity` | enum | Block, Confirm, Warn, Info. Exactly one Block disables Apply (FR-037). |
| `FieldKey` | enum | Which field produced it, or the reconciliation pseudo-field. |
| `MessageKey` | string | Settings key for the operator text (FR-061). |
| `Message` | string | The formatted sentence, naming the rows. |
| `AffectedLoadNumbers` | list of string | Named rows, not a bare count, per the safeguards document. |
| `IsAcknowledged` | bool | Set when the operator ticks the one acknowledgement a Confirm finding requires for the batch. |

## Model_ReceivingBatchRowPreview (new)

One line of the preview from FR-035: the skid, its location, and the before and after value for each
overridden field. The preview is built from the same evaluation that Apply uses, so what is previewed
is what is applied.

| Member | Rule |
| --- | --- |
| `LoadNumber` | Identifies the skid to the operator. |
| `Location` | The skid's own location, which an untoggled location field leaves alone. |
| `Changes` | One entry per overridden field: field key, before text, after text, and whether it actually changes. |

## Reconciliation (session-only value state)

Not a stored entity. FR-014 keeps it in the session, FR-019 forbids rewriting the entered value, and
FR-015 needs four facts on screen at once.

| Member | Rule |
| --- | --- |
| `SelectedTotal` | Sum of the selection's weight or quantity in the row's unit. A zero-weight skid counts as one skid and contributes zero. |
| `ExpectedTotal` | What the operator typed, held for the session, never rewritten. |
| `Variance` | `SelectedTotal - ExpectedTotal`, signed. |
| `BalanceState` | Neutral when no expected total is entered, else Balanced, WithinTolerance, Over or Short. A variance exactly on the tolerance reads WithinTolerance. |
| `Tolerance` | From `ReceivingSettingsKeys.BatchEdit.ReconciliationTolerance`, default 25, compared on the absolute variance. |
| `IsAcknowledged` | Cleared whenever the selection or the expected total changes, per the spec's edge case. |

## Model_ReprintBatchHandoff (new, session only)

The record of one saved batch. The spec pins these member names, and they keep them exactly.

| Member | Type | Rule |
| --- | --- | --- |
| `BatchId` | string | `B-YYYYMMDD-NNN`, sequence restarting each day. |
| `SourceModule` | string | Which surface produced the batch. `Module_Receiving` for this feature. |
| `SourcePartId` | string | The part the skids carried before the batch. |
| `TargetPartId` | string | The part the batch moved them to. |
| `AffectedHistoryIds` | list of string | Matched against `Model_ReprintHistoryRow.HistoryId`. Empty is legitimate and triggers the recency fallback. |
| `AffectedLocations` | list of string | Distinct locations in the batch, for the banner and the report. |
| `SelectedTotal` | decimal | The reconciled selection total. |
| `ExpectedTotal` | decimal? | Null when the operator never typed one (FR-016). |
| `Variance` | decimal? | Null with `ExpectedTotal`. |
| `CreatedUtc` | DateTime | When the save succeeded. |
| `CreatedByUserId` | int | The operator. |

Two members are added beside the pinned list because FR-044 and the report cannot be satisfied without
them. Neither renames or recases a pinned name.

| Member | Type | Rule |
| --- | --- | --- |
| `AffectedLoadIds` | list of string | FR-044 requires the affected skids' load identifiers, and the spec's assumption carries them for the day Reprint can match on them. Their count is the skid count on the banner and the `Print Batch (3)` label. |
| `SourceMode` | enum | Memory, Current Labels or History. FR-059 puts the source mode in the report header, and FR-025 requires the window to name it, so the save records which one was in force. |

## IService_ReprintBatchHandoff (new)

The spec pins the member names: `Set`, `Current`, `HandoffChanged`, `Clear`. Registered as a
singleton, so `Current` is the session's most recent batch, a second save replaces the first, and an
app restart empties it. No storage, no schema, nothing to clean up.

## Model_ReprintHistoryRow (existing, extended)

The reprint grid's row. Four members are added, and each maps to a column the changed procedure
returns.

| Member | Type | Source | Rule |
| --- | --- | --- | --- |
| `Location` | string | `receiving_history.initial_location` | Location column, visible by default, and a search option. |
| `HeatLot` | string | `receiving_history.heat` | Heat/Lot column, hidden by default, and a search option. The procedure already returns this, so only the model was missing it. |
| `QueuedBy` | string | `receiving_label_data.user_id` of the queue row | Names who queued an already-queued row (FR-052). Empty when the row is not queued. |
| `QueuedAt` | DateTime? | `receiving_label_data.created_at` of the queue row | Names when, and distinguishes this batch from an earlier run. |

`HistoryId`, `RecordDate`, `Part`, `Quantity`, `Reference`, `HeatShapeCode`, `HeatColorCode` and
`AlreadyQueued` are unchanged, and `AlreadyQueued` still decides `CanSelect` on the selectable row
wrapper.

## The procedure's result shape

`sp_Receiving_History_GetForReprint` is the one stored procedure that changes, and only with the
owner approval OD-002 gates. Its result set gains four columns and its parameter handling gains one
branch. Nothing else about it moves.

| Result column | Feeds | Note |
| --- | --- | --- |
| `location` | `Model_ReprintHistoryRow.Location` | New projection of `receiving_history.initial_location`. |
| `created_at` | The 24-hour and 7-day recency filters | New projection of `receiving_history.created_at`, and the field the presets filter on instead of the transaction date. |
| `queued_by` | `Model_ReprintHistoryRow.QueuedBy` | New projection of the queue row's `receiving_label_data.user_id`. |
| `queued_at` | `Model_ReprintHistoryRow.QueuedAt` | New projection of the queue row's `receiving_label_data.created_at`. |

`p_search_by = 'location'` is the new branch, written the way the existing `p_search_by = 'part'`
branch is written. `heat`, `heat_shape_code`, `heat_color_code` and `already_queued` keep their current
names and meaning, and `is_reprint = 1` still decides whether a row counts as queued.

## Reprint column and search option data

`Model_ReprintColumnOption` and the search-by option list are data, not code paths. Two column options
are added for the Receiving module, `Location` visible and `Heat/Lot` hidden by default, and two
search-by options are added with the labels `Location` and `Heat/Lot`. Persisted per user through the
existing `ReprintSettingsKeys.UserPreferences` keys, so an operator who hides Location keeps it
hidden.

## Validation rules, drawn from the requirements

| Rule | Severity | Source |
| --- | --- | --- |
| Part value has no exact match | Block | FR-031 |
| Part value matched only approximately | Confirm, once per batch | FR-032 |
| New part is restricted | Confirm, once per batch | FR-033 |
| Location value has no exact match | Block | Safeguards document |
| Weight or quantity result would be negative | Block, naming the rows | FR-029 |
| Distribute cannot place the remainder | Block | FR-028 |
| Heat or lot blank | Warn, saved as `Nothing Entered` | Spec edge case |
| Variance outside tolerance | Confirm, one acknowledgement | FR-018 |
| Reconciliation without an expected total | Info, never blocking | FR-016 |
| New part equals the current part on a row | Info, no change for that row | Spec edge case |
| Batch has no selected skid | Block on Apply | FR-040 |
| Validator cannot reach its data source | Error with retry, never valid | FR-063 |
| Selected skid owned by another user | Block | FR-005 |

## State transitions

A batch moves through the states drawn in `plan.md`, and the data follows it. Applying writes values
onto rows and sets `HasPendingBatchChange`; saving clears that flag only on rows the save actually
persisted, which is how FR-042 keeps unsaved rows marked. Discarding sets values back from the row's
own before-image held in the preview, or simply reloads, and touches nothing stored. The handoff is
written once, at the moment a save succeeds, and is replaced by any later save.

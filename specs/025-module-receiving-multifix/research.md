# Research: Module Receiving Audit Remediation

Genuine unknowns the plan leaves open, resolved before the Phase 1 design.

## C01. How a location-only edit stops rewriting weight, date and part type

**Decision**: `sp_Receiving_Load_GetAll` returns the real `weight_quantity`, `received_date` and `part_type` columns, and `sp_Receiving_Load_Update` writes only the columns whose values the caller passed as changed. The DAO sends a changed-column set for each edited row; an unedited column is passed as null and the procedure leaves it alone (`COALESCE` is not enough because a cleared value is also a change, so the procedure tests a per-column changed flag).

**Rationale**: The current procedure recomputes `quantity = ROUND(p_WeightQuantity, 0)` and `transaction_date = DATE(p_ReceivedDate)` on every call, so any save rewrites fields nobody touched. Sending an explicit changed flag per column keeps the procedure name the spec pins, needs no schema change, and leaves the null-versus-cleared distinction in one place.

**Alternatives considered**: A full read-modify-write in the DAO (re-read the row, merge, write every column). Rejected because a concurrent change between read and write would be silently overwritten, and the operator's edit would be indistinguishable from the merge. Passing only changed columns through a second procedure. Rejected because the spec pins the procedure names and one name with a changed flag is simpler.

## H03. One transaction for deletions and updates

**Decision**: A new DAO method on `Dao_ReceivingLoad` opens one connection and transaction, issues every staged deletion and then every update through the existing `Helper_Database_StoredProcedure.ExecuteInTransactionAsync`, and commits only when every call reports the expected row. On any failure it rolls back and returns the failure result with the counts confirmed so far set to zero.

**Rationale**: The DAO already owns connection and transaction scope for saves, and the helper already exposes an in-transaction execute. The editor currently calls delete and update as separate service calls, which is why a failed update leaves a committed deletion.

**Alternatives considered**: A single new stored procedure taking a JSON batch. Rejected because the helper has no JSON parameter pattern in this repository, the change-level rules keep procedure names stable, and the DAO-level transaction is already the established pattern in `Dao_ReceivingLabelData`.

## H02. Persisted identity for edit tracking

**Decision**: Each loaded row is keyed by `history:{id}`, then `queue:{id}`, then `load:{guid}`, exactly as the spec pins. A row with none of the three fails the save with a safe message instead of sharing an empty key. Snapshots are stored under that key, and the pending edit set is computed by comparing current values to the snapshot field by field.

**Rationale**: Imported records carry no application identifier, so keying on `LoadID` alone collapses two imported rows into one snapshot and lets one overwrite the other. The key format is a verbatim constraint, so the string is fixed.

**Alternatives considered**: Keying on the composite of part, PO and date. Rejected because two legitimate receipts can share those values.

## C02. Telling a duplicate apart from an unconfirmed insert

**Decision**: `sp_Receiving_LabelData_InsertWithTimestamp` uses plain `INSERT`, so a duplicate raises MySQL error 1062 and any other failure raises its own error. The DAO reads the row count for success, and on 1062 it reads the stored row by `load_id` and hands both rows to a pure comparison helper. Equal values on every written field produce a replay entry; any difference produces a conflict naming the load id. Zero affected rows without 1062 fails the save.

**Rationale**: With `INSERT IGNORE` the caller cannot tell a refused row from a stored one, which is the root of the finding. The stored-procedure constraint also requires a plain insert. The comparison is a pure function so the replay and conflict rules are unit tested without a database.

**Alternatives considered**: A pre-insert existence check followed by an insert. Rejected because of the race between the two statements and because the duplicate error is already the authoritative signal.

## H12. Lot markings inside the receipt save

**Decision**: Resolved shape and colour codes ride on the queue insert as two new nullable parameters on `sp_Receiving_LabelData_InsertWithTimestamp`. A row whose marking was never resolved inserts without one, its load id is surfaced, and a marking-only retry calls `sp_Receiving_LabelData_SetMarking` inside its own transaction. A resolved marking that fails the write fails the whole save and rolls the receipt back.

**Rationale**: The spec's assumption says the marking travels with the insert when resolved and the whole receipt rolls back when a resolved marking fails. Extending the parameter list keeps the procedure name the spec pins and the table shape unchanged. `sp_Receiving_LabelData_SetMarking` stays for the marking-only path.

**Alternatives considered**: Calling `SetMarking` after each insert inside the same transaction. Rejected because it doubles the round trips per row and still leaves a window where a crash between the two statements leaves a queued row without its marking unless the transaction wraps both, which then cannot be retried marking-only without re-submitting the receipt.

## H06. Recovering from an uncertain save outcome

**Decision**: When a save result is neither a confirmed success nor a definite pre-commit failure, the workflow marks the attempt uncertain. A retry first reads the stored queue rows for the submitted load ids and reconciles them with the submitted values before deciding whether to insert.

**Rationale**: A network failure after the server committed cannot be told apart from a failure before commit on the client side. Reconciling against the stored row makes the retry idempotent using the same replay comparison as C02.

**Alternatives considered**: Always resubmitting and relying on the duplicate error. Rejected because a changed value on the retry would then surface as a conflict against the operator's own earlier attempt.

## M06. Safe operator messages with an incident reference

**Decision**: One helper builds a short unique incident code and the operator text in the form `Reference {incident}`, and hands the original detail to `IService_ErrorHandler.LogErrorAsync` with the same code prefixed to the log message. Screens only ever display the helper's text.

**Rationale**: `IService_ErrorHandler` already logs and can suppress the dialog, so the restricted log needs no new sink. Formatting the text in one pure helper makes the no-provider-text rule testable without a screen.

**Alternatives considered**: Scrubbing the exception message at each call site. Rejected because one missed call site leaks server or procedure text again.

## M09. The connection probe

**Decision**: `TestConnectionAsync` opens one connection from the existing connection string with a short connect timeout and runs one bounded command. It returns true only when that answers, and false after logging the failure through the error handler.

**Rationale**: The contract name and signature are pinned and an external caller cannot be ruled out, so the method keeps its shape and gains real behavior.

**Alternatives considered**: Deleting the method. Rejected by the spec assumption. Reusing `HasActiveLabelDataAsync`. Rejected because it reads a table and would fail if the table is empty.

## H09, H10, H14. Stale reads

**Decision**: Each of the recommendation read, the part lookup and the receiver list load carries a version number that increments on every new request and on leaving the step. A result whose version is no longer current is discarded before it touches state. Loading indicators are owned by the current version only. Cancellation tokens are forwarded where a provider already takes one; the version check discards what still arrives.

**Rationale**: The spec's assumption accepts version checking where providers lack cancellation. A version check is small, works for every provider, and covers the cases where the operator changed the input, the step or the flow.

**Alternatives considered**: Relying on cancellation alone. Rejected because most Infor Visual providers in this checkout do not accept a token.

## M07. One quality-hold confirmation

**Decision**: `Service_QualityHoldWarning` keeps classification and owns the confirmation, using one shared dialog built from theme resources with the same approval wording for Manual Entry and Edit Mode. The initial notice stays a separate call from the save-time acknowledgement. Edit Mode and Manual Entry both delegate and never build their own confirmation.

**Rationale**: The service already holds classification and the notice path, so the confirmation belongs beside it. The spec assumption names it as the single policy.

**Alternatives considered**: A shared dialog class called from both view models, keeping classification in the service. Rejected because it leaves two call sites deciding wording and styling again.

## H11. Non-PO reference dialog

**Decision**: The initial default loads into a pending slot and is applied only when the field is still untouched. Confirmation waits for that load to finish. Both writes report their own result, so a failure keeps the dialog open with the typed value and a retry, and an overwrite decision is asked inline. Saving to the list and updating the part default are two separate check boxes.

**Rationale**: Applying the default when it arrives is what overwrites typing, and the current code asks a second dialog for the overwrite and ignores persistence results.

**Alternatives considered**: Cancelling the default load when the operator types. Rejected because the default is still wanted when the field is empty, and the untouched check already covers the typed case.

## M01. Column chooser fit and reflow

**Decision**: The fixed minimum width and height are removed. On open and on window size change the dialog computes its size from the available window, chooses one, two or three columns at the pinned breakpoints (620 and 900 effective pixels), and keeps the Apply and Cancel footer outside the scroller.

**Rationale**: The breakpoints and the footer placement are pinned by the spec. Recomputing on resize is what keeps the size correct when the window changes while the dialog is open.

**Alternatives considered**: Relying on XAML adaptive visual states only. Rejected because the dialog's effective width is not a page width and the breakpoints are specified numerically.

## M02. Compact receiver row

**Decision**: At compact widths the row puts receiver number and PO line on the first line and the full part number on the second, with explicit trimming, a tooltip and an accessible name, and estimates move into an expandable row that keyboard can open.

**Rationale**: The spec's assumption fixes this two-line shape. Header and row read the same layout state so they change together.

**Alternatives considered**: Horizontal scrolling of the eleven-column row. Rejected because it hides the part number the operator matches on.

## M08. Weight reminder lifecycle

**Decision**: The cue is a single storyboard started once per total change and stopped when the step hides or the view unloads. Size and total notifications are attached on every load and detached on unload, so a reloaded instance reacts exactly once per change. With system animations disabled a static total is shown instead.

**Rationale**: The current code removes its own handlers on unload, so a reused view instance stops updating, and the cue repeats indefinitely.

**Alternatives considered**: Recreating the view on every visit. Rejected because the step is hosted in one workflow shell and its instance is reused.

## M10. Manual row removal confirmation

**Decision**: The row is treated as changed when any editable field differs from the model's initial value, and removal without a confirmation host refuses and keeps the row. The confirmation captures the row it was opened for and acts on that row.

**Rationale**: A row with only a PO or quantity entered is real work the operator would lose, and the missing-host path currently removes without asking.

**Alternatives considered**: Checking only the part number. Rejected because that is the current behavior and the finding.

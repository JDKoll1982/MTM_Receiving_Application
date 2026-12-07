# Batch Skid Edit and Batch Reprint

Purchasing asked for 154,540 lb of `MMC000659` to be moved to `MMC000767`. The four deliveries behind the request had been booked under the wrong material. The warehouse locations report listed seven locations for `MMC000659`, and the instruction was to change the labels on three of them by hand. The person doing the work wrote: *"There is supposed to be 154,540 lbs. I can only find 136,500 lbs. Feel free to check my math."*

That sentence is the reason for this feature. The operator was changing permanent material identities while holding an unresolved arithmetic problem in their head, with nothing in the app to help them check it. Today the app changes one skid at a time, has no running total for a selection, and offers no way to compare a selection against the paperwork.

Four approved design documents remain the source of truth for the detail behind this spec: `docs/specs/BatchSkidEdit_UX_Specification.md`, `docs/specs/BatchReprint_Automation_Spec.md`, `Module_Receiving/Proposed_UI_Changes.xaml.md`, and `Module_Shared/Proposed_Validation_Safeguards.md`. The operator-facing preview is `docs/features/receiving/batch-skid-editing-and-label-reprints.md`.

## User Scenarios & Testing

### User Story 1 - Select many skids and see what the selection holds (Priority: P1)

An operator working a transfer gathers the skids they mean to change. They tick skids one at a time, take a run of rows with shift-click, or add and remove rows with ctrl-click. As soon as they tick one, a bar above the list tells them how many skids they hold, what the combined weight is, and which parts and locations are involved. The selection survives paging, so a batch can be gathered across a filtered list without losing earlier ticks.

**Why this priority**: Every other part of this feature acts on a selection. Without a selection that survives paging and a bar that tells the truth about it, nothing else is safe.

**Independent Test**: Filter the list, tick two skids on page one, page forward, tick a third, page back. The bar still reads three skids and the same total, and the same three rows are ticked.

**Acceptance Scenarios**:

1. **Given** the list shows several skids, **When** the operator ticks two, **Then** the selection bar appears showing a count of two and the combined weight.
2. **Given** a selection made on one page, **When** the operator pages forward and back, **Then** the same skids remain ticked and the count is unchanged.
3. **Given** a filtered list, **When** the operator presses the page checkbox, **Then** only the skids on the visible page are selected, and selecting every skid matching the filter needs a separate explicit action that names how many rows it will add.
4. **Given** a skid belongs to another user, **When** the list loads, **Then** the skid is neither visible nor selectable.
5. **Given** skids are selected, **When** the operator refreshes or reloads, **Then** the selection is cleared.
6. **Given** a selected row and a row carrying a pending change, **Then** the two are visually distinct at a glance.

### User Story 2 - Check the selection against the paperwork (Priority: P1)

The operator types the expected total from the transfer request into the selection bar. The app immediately shows the selected total, the expected total, the signed difference, and whether the two balance. A tolerance keeps trivial rounding quiet, but a real difference stays visible and must be acknowledged before anything is applied. The app never quietly edits the expected number to match what was found.

**Why this priority**: This is the requirement the original handwritten note could not satisfy. It is the reason the feature exists.

**Independent Test**: Select skids totalling 136,500 and enter 154,540. The app shows a shortfall of 18,040 and requires an acknowledgement before applying. Enter 136,500 instead and the batch reads balanced with no acknowledgement.

**Acceptance Scenarios**:

1. **Given** a selection, **When** the operator enters an expected total, **Then** the app shows the selected total, the expected total, the signed variance, and a balance state.
2. **Given** the variance is zero, **Then** the batch reads as balanced and can be applied.
3. **Given** the variance is not zero but is within tolerance, **Then** it reads as within tolerance and can be applied.
4. **Given** the variance is outside tolerance, **When** the operator applies, **Then** one explicit acknowledgement is required before the change goes in.
5. **Given** no expected total is entered, **Then** reconciliation reads as neutral and does not block anything.
6. **Given** a batch does not balance, **Then** the entered expected total is never changed, and the imbalance appears on the printed report and in the reprint confirmation.

### User Story 3 - Change the same fields across the selection in one reviewed action (Priority: P1)

The operator opens Batch Edit on the selection. The window lists every field they may change, each with its own tick. A field they do not tick is left exactly as it is on every skid. Fields where the skids disagree say so plainly, for example `(mixed — 3 values)`, instead of showing the first skid's value as if it applied to all of them. A preview lists every before and after value, skid by skid. Problems are named against the skids they affect while the operator is still deciding. Apply writes the change into the rows on screen only. Nothing reaches storage until Save and Finish.

**Why this priority**: This is the core action that replaces one-at-a-time editing, and its in-memory-only apply is the safety property that makes a mistake recoverable.

**Independent Test**: Select three skids, tick only Part ID, change `MMC000659` to `MMC000767`, read the preview, and apply. Stored data is unchanged. Save and Finish then updates exactly those three rows.

**Acceptance Scenarios**:

1. **Given** one or more selected skids, **When** the operator opens Batch Edit, **Then** a modal window lists every editable field with a separate apply toggle and names the source it will overwrite.
2. **Given** a field is not toggled, **When** the batch is applied, **Then** every selected skid keeps its own value for that field.
3. **Given** the selected skids disagree on a field, **Then** the current value reads as mixed with the number of distinct values, and blank reads as blank.
4. **Given** Part ID is changed, **Then** description, unit of measure, part type, and quality hold are re-derived for each skid from the new part.
5. **Given** weight or quantity is changed, **Then** the operator can choose set to, add, subtract, scale by, or distribute, and distribute shows its per-row arithmetic before commit.
6. **Given** a change would make any skid's weight or quantity negative, **Then** apply is blocked and the affected skids are named.
7. **Given** a part value has no exact match, **Then** apply is blocked until it is corrected.
8. **Given** a part value matches only approximately, **Then** the operator must explicitly confirm before apply.
9. **Given** the new part is a restricted part, **Then** one acknowledgement is required before apply.
10. **Given** the preview, **Then** every before and after value is listed per skid and field.
11. **Given** Apply is pressed, **Then** only the rows held in memory change and stored data is untouched.
12. **Given** Cancel, closing the window, or closing the app, **Then** nothing is written.
13. **Given** a blocking finding, **Then** apply is disabled; **Given** only warning or information findings, **Then** apply stays enabled.

### User Story 4 - Reprint exactly the batch just saved (Priority: P1)

After a successful save, the app carries the batch into Reprint Labels. The operator opens Reprint, Receiving and finds the affected skids already filtered and already ticked, with a banner naming the batch, the part it moved from and to, and the reconciliation. One button, Print Batch, confirms what is about to be queued, queues the labels, and opens the label in one interaction. The result says queued, not printed, because those are different physical steps.

**Why this priority**: A retag without a new physical label leaves the wrong material identity on the skid. The handoff is what closes the loop from correction to label.

**Independent Test**: Save a three-skid retag, open Reprint, Receiving, and press Print Batch without searching. Three rows are already ticked; confirm and the three labels are queued and the label opens, with a summary that says queued.

**Acceptance Scenarios**:

1. **Given** a batch saved successfully, **When** the operator opens Reprint, Receiving, **Then** the batch filter is active and the affected skids are already ticked with no search.
2. **Given** a batch that failed to save, **Then** no batch is handed to Reprint.
3. **Given** an active batch, **Then** a banner shows the batch id, the part moved from and to, the operator, the skid count, and the reconciliation when an expected total was entered.
4. **Given** Print Batch is pressed, **Then** a confirmation shows the parts, locations, totals, expected total, variance, and a `does not balance` note when the batch does not balance.
5. **Given** the confirmation is accepted, **Then** the batch's labels are queued and the label is opened in one interaction.
6. **Given** some rows were already queued, **Then** the summary reports queued, already queued, and failed counts separately.
7. **Given** a partial failure, **Then** failed rows stay ticked and a retry for only those rows is offered.
8. **Given** the label fails to open after successful queueing, **Then** the rows are reported as queued and the open failure is reported with a retry or manual option.
9. **Given** any outcome, **Then** the app never says printed when the labels were only queued.
10. **Given** a save, **Then** no label prints automatically; physical output always needs the operator's click and confirmation.

### User Story 5 - Find a recent batch after the fact (Priority: P2)

Not every reprint starts from a live handoff. The operator comes back the next morning, or the app was restarted, and still needs the skids that were retagged. Two recency filters surface rows written in the last day or week. Location and Heat/Lot become available as columns and as search options, because "which skid was in `V-F0-07`" is the natural question afterwards. A row that is already queued says who queued it and when.

**Why this priority**: It recovers the workflow when the session is gone and makes the history grid answer the questions the transfer request actually asks.

**Independent Test**: Restart the app, open Reprint, Receiving, and apply the 24-hour filter. The batch retagged shortly before the restart appears, with `Location` visible and `Heat/Lot` available.

**Acceptance Scenarios**:

1. **Given** a batch was applied the previous day and no handoff survives, **When** the operator applies a recency filter, **Then** the affected rows appear.
2. **Given** the column chooser, **Then** `Location` and `Heat/Lot` are available, with `Location` visible and `Heat/Lot` hidden by default.
3. **Given** the search options, **Then** `Location` and `Heat/Lot` can each be chosen as a search field.
4. **Given** a row was queued earlier, **Then** the row states who queued it and when, and distinguishes a row queued by the current batch from one queued by an earlier run.
5. **Given** the operator clears the batch filter, **Then** ordinary date search returns.

### User Story 6 - Print a record of what changed (Priority: P2)

The operator prints a batch report for the transfer package. It names the batch, the time, the operator, what moved from which part to which, every skid that changed with its location, heat or lot, quantity, and both part numbers, the reconciliation with an explicit statement when the batch does not balance, and a signature line for the person who physically re-labels and verifies the skids.

**Why this priority**: The handwritten note said "I will fix the system when completed", so a person is reconciling afterwards. They should have something to sign. It is valuable but not required for the correction itself.

**Independent Test**: After saving a batch, print the report and confirm every section is present, including the signature line and the out-of-balance statement, then save the same report as a PDF.

**Acceptance Scenarios**:

1. **Given** a saved batch, **When** the operator prints the batch report, **Then** it contains the header, the transfer, the change table, the reconciliation section, and the signature line.
2. **Given** the batch does not balance, **Then** the report states that explicitly rather than implying it balanced.
3. **Given** the report, **Then** it can be sent to a printer and saved as a PDF.

## Edge Cases

- A filter change hides a selected skid. The skid is cleared from the selection rather than changed while invisible.
- The page checkbox is pressed on a filtered result. It selects the visible page only; selecting all matching rows is a separate action that states the count.
- Two rows attempt to select the same skid. Selection is keyed on the skid, so a duplicate cannot exist.
- A selected skid is removed. It leaves the selection and the list exactly as removal works today.
- A selected skid disappears because ownership visibility changed on reload. The reload clears the selection first.
- Selected skids disagree on a field, and some are blank. The field reads mixed with its distinct value count; blank reads as blank, never as a value.
- Distribute cannot place the remainder evenly. The operator sees the per-row result before commit and cannot apply a remainder that does not fit.
- Add, subtract, or scale would drive a row below zero. Apply is blocked and the row is named.
- The new part is the same as the current part on some rows. Those rows report no change, and the batch still proceeds for the rest.
- Heat or lot is left blank. It saves as `Nothing Entered`, matching today.
- Location is left blank in the batch. Each row keeps its own location.
- No expected total is entered. Reconciliation stays neutral and the report records that the batch was not checked against paperwork.
- The expected total is entered and then the selection changes. The variance recomputes and any earlier acknowledgement is discarded.
- The variance lands exactly on the tolerance. It reads as within tolerance.
- The save returns fewer updated rows than were requested. The operator is told how many did not save, and those rows stay marked as changed.
- The app closes after Apply but before Save. No stored data changed, and the selection and pending change are gone.
- The batch was saved minutes ago but no history row exists yet. The handoff carries the skid identifiers, and Reprint degrades to a recency filter instead of showing an empty batch.
- The batch filter matches nothing. The page explains that and offers the recency filters rather than showing a silent empty grid.
- Every skid in the batch is already queued. The app says nothing new was added and offers to queue anyway.
- One label fails while others succeed. The good rows report queued, the failed row stays ticked, and a retry is offered for just that row.
- The operator cancels the print confirmation. Nothing is queued and the selection is unchanged.
- A second batch is saved while Reprint is open. The later batch replaces the earlier one in the Reprint context.
- The app restarts. The handoff is gone and date or recency search is the fallback, exactly as today.
- A batch contains one skid. Every count reads one and the flow works unchanged.
- A selected skid has zero weight. It still counts toward the skid count and contributes zero to the total.
- A very large selection is queued. Progress is reported and the window stays responsive.

## Requirements

### Functional Requirements

**Selection**

- **FR-001**: The Edit Mode skid list MUST allow more than one skid to be selected at a time, through the row checkbox, a shift-click run of rows, and ctrl-click to add or remove one row.
- **FR-002**: A selected skid MUST remain selected when the operator pages forward and back, and the selection count and totals MUST include off-page selections.
- **FR-003**: The page checkbox beside the pagination controls MUST select or clear only the skids on the visible page, and selecting every skid that matches the current filter MUST be a separate explicit action that states how many rows it will add.
- **FR-004**: The app MUST NOT add skids the operator cannot see to the selection except through that explicit action.
- **FR-005**: A skid hidden by ownership visibility rules MUST NOT be selectable and MUST NOT be modified by any batch action.
- **FR-006**: A refresh or reload MUST clear the selection.
- **FR-007**: Removing a selected skid MUST remove it from the selection as well as from the list, matching today's removal behaviour.
- **FR-008**: When a filter change hides a selected skid, that skid MUST be cleared from the selection rather than changed while invisible.

**Selection summary**

- **FR-009**: A selection bar MUST appear above the list whenever one or more skids are selected.
- **FR-010**: The selection bar MUST show the number of selected skids and their combined weight or quantity.
- **FR-011**: The selection bar MUST show the distinct part numbers and distinct locations in the selection, rendering a single value as that value and multiple values as a count whose details are available on demand.
- **FR-012**: The selection bar MUST offer batch edit, print report, reprint labels, remove, and clear selection actions, and MUST disable any action that cannot safely apply to the current selection.
- **FR-013**: A selected row and a row carrying a pending batch change MUST be visually distinct, so a selection is never mistaken for a change.

**Reconciliation**

- **FR-014**: The operator MUST be able to enter an expected total for the current selection, and that value MUST last for the session only and MUST NOT be written to storage.
- **FR-015**: The app MUST show the selected total, the expected total, the signed variance, and a balance state of balanced, over, or short.
- **FR-016**: With no expected total entered, reconciliation MUST read as neutral and MUST NOT block any action.
- **FR-017**: A variance within the configured tolerance MUST read as within tolerance and MUST NOT block.
- **FR-018**: A variance outside the configured tolerance MUST show a plain warning and MUST require one explicit acknowledgement before the change can be applied.
- **FR-019**: The app MUST never change the entered expected total to match the selected total.
- **FR-020**: A batch that does not balance MUST remain visibly out of balance, and that state MUST be carried onto the batch report and the reprint confirmation.
- **FR-021**: The tolerance MUST be a configurable setting rather than a code constant, with its default value and unit confirmed as described under OD-003.

**Batch edit**

- **FR-022**: Opening Batch Edit on a selection MUST present one modal window that lists every editable field, each with its own apply toggle.
- **FR-023**: A field whose toggle is off MUST be left unchanged on every selected skid.
- **FR-024**: The editable fields MUST be part ID, heat or lot, location, weight or quantity, packages per load, package type, PO number, the user-set variable, and the customer variable.
- **FR-025**: The window MUST name the source the batch will overwrite, which is memory, current labels, or history.
- **FR-026**: When selected skids disagree on a field, the current value MUST read as mixed with the number of distinct values, never as the first skid's value, and blank MUST read as blank.
- **FR-027**: Weight and quantity MUST offer set to, add, subtract, scale by, and distribute.
- **FR-028**: Distribute MUST show a per-row result before commit and MUST block a remainder that cannot be placed.
- **FR-029**: A change that would make any skid's weight or quantity negative MUST be blocked and MUST name the affected skids.
- **FR-030**: Changing part ID MUST re-derive description, unit of measure, part type, and quality hold for each skid from the new part, rather than copying them from the first skid.
- **FR-031**: A part value with no exact match MUST block apply until it is corrected.
- **FR-032**: A part value that matches only approximately MUST require an explicit confirmation once per batch and MUST never apply silently.
- **FR-033**: A restricted part MUST require one acknowledgement per batch.
- **FR-034**: A PO number change MUST be off by default.
- **FR-035**: The window MUST show a preview listing every before and after value per skid and field, with an option to show only the fields that change.
- **FR-036**: Validation MUST run while the operator edits, MUST name the affected skids in every finding, and MUST list every finding rather than only the first.
- **FR-037**: Exactly one blocking finding MUST disable apply, and a confirmation finding MUST keep apply enabled but gated behind its acknowledgement.
- **FR-038**: Apply MUST write the changes into the rows held in memory only.
- **FR-039**: Cancel, closing the window, or closing the app MUST leave stored data untouched.
- **FR-040**: A batch with no selected skid MUST NOT be applicable.

**Save**

- **FR-041**: A batch save MUST persist through the same save path the app already uses for a single edited skid, and MUST NOT change what saving means in any source mode.
- **FR-042**: When the number of rows saved differs from the number requested, the app MUST report a partial write with the difference and MUST leave the rows that did not save marked as changed.
- **FR-043**: A batch MUST never partially apply without telling the operator how many rows did not save.

**Batch handoff**

- **FR-044**: Only after a successful save, the app MUST record a batch reference containing the batch id, the source and target part, the affected skids and their load identifiers, their locations, the selected total, the expected total and variance when entered, the timestamp, and the operator.
- **FR-045**: The batch reference MUST last for the session only, MUST be lost on app restart, and MUST fall back to date search exactly as today.
- **FR-046**: The batch reference MUST NOT require a schema change.

**Reprint**

- **FR-047**: On activation with a batch reference present, Reprint Labels MUST apply the batch filter and tick the affected skids with no manual search.
- **FR-048**: The Reprint page MUST show a batch banner with the batch id, the source and target part, the operator, the skid count, and the reconciliation when an expected total was entered, escalating to a warning when the batch does not balance.
- **FR-049**: A current batch filter MUST be present and selected by default after a handoff, MUST show the source and target part plus the operator on demand, and MUST be clearable.
- **FR-050**: A 24-hour and a 7-day recency filter MUST be available, and both MUST use the time the history record was written.
- **FR-051**: Location and Heat/Lot MUST be available as reprint columns, with Location visible and Heat/Lot hidden by default, and MUST be available as search options.
- **FR-052**: An already-queued row MUST state who queued it and when, and MUST distinguish a row queued by the current batch from one queued by an earlier run.
- **FR-053**: Print Batch MUST include the batch size in its label, MUST confirm before queueing with parts, locations, totals, expected total, variance, and a `does not balance` note when applicable, and MUST then queue the labels and open the label in one interaction.
- **FR-054**: The result summary MUST distinguish queued from printed and MUST report queued, already queued, and failed counts separately.
- **FR-055**: A partial queue failure MUST leave the failed rows ticked and MUST offer a retry for just those rows.
- **FR-056**: Queueing a batch MUST report progress and MUST continue past a single failed row.
- **FR-057**: Saving MUST never print, and physical output MUST require the operator's click and confirmation.
- **FR-058**: The app MUST NOT report a label as printed when it was only queued.

**Batch report**

- **FR-059**: The batch report MUST contain a header with the batch id, timestamp, operator, and source mode; the transfer with the source and target part, the purchase order references, and the expected total; a change table with location, heat or lot, quantity, and both part numbers per skid; a reconciliation section with an explicit statement when the batch does not balance; and a signature line.
- **FR-060**: The batch report MUST be printable and MUST be savable as a PDF.

**Cross-cutting**

- **FR-061**: All new operator-facing text MUST come from settings keys rather than inline literals.
- **FR-062**: No validation step MUST perform synchronous database work on the UI thread, and a result that arrives after its field changed MUST be discarded.
- **FR-063**: A validation step that cannot reach its data source MUST surface as an error with a retry path and MUST NOT default to valid.
- **FR-064**: Every log entry in a batch's sequence MUST carry the batch id.
- **FR-065**: New controls MUST have accessible names, the selection summary MUST be announced when the count changes, the batch window MUST be operable by keyboard, hit targets MUST be at least 40 pixels, and the batch window MUST adapt below a 900 pixel window width.

### Open Decisions

The approved documents leave three questions open. They are carried here with a recommended default, so the choice is visible and can be challenged before implementation rather than discovered afterwards.

**OD-001: A batch saved minutes ago may have no history row to hand off.**

Reprint history reads `receiving_history`, which is populated by `sp_Receiving_LabelData_ClearToHistory`. A batch saved minutes ago may therefore have no history row for Reprint to reference, and the approved documents assume Reprint already knows which skids were just changed. That assumption is unverified.

*Default carried*: the handoff carries the affected skids' load identifiers alongside any history identifiers. Reprint filters on whichever identifiers exist, and when no history row exists yet it degrades to the recency filters and shows the batch banner from the handoff, rather than showing an empty grid.

*Verification required before implementation*: confirm when `sp_Receiving_LabelData_ClearToHistory` writes a history row relative to a batch save, and confirm what Reprint can display for a batch that has no history row. If the procedure change approved under OD-002 is needed to filter by load identifiers, that approval must cover it.

**OD-002: Location as a reprint column and search option changes a stored procedure.**

`receiving_history.initial_location` already exists, so exposing Location is a stored procedure change to `sp_Receiving_History_GetForReprint` only, with no schema change. The BatchReprint document claims "no new stored procedures"; that is true but incomplete, because an existing procedure still changes. A stored procedure change requires explicit owner approval before implementation.

*Findings from the current procedure*: `sp_Receiving_History_GetForReprint` already returns `receiving_history.heat`, so Heat/Lot needs no procedure change. It does not return `initial_location` and has no `location` search branch. It returns `already_queued` as a yes or no flag only, while `receiving_label_data` already stores `created_at` and `user_id`, so the who and when in FR-052 also needs this procedure to return them. The recency filters in FR-050 need `receiving_history.created_at`, which the procedure neither returns nor filters on.

*Default carried*: one approved change to `sp_Receiving_History_GetForReprint`, with no schema change, covering the Location column and search branch, the history write time for recency, and the queue owner and time for already-queued messaging. Owner approval is a gate on implementation, not a reason to widen the batch apply path.

*Resolution*: **approved by the receiving owner on 2026-12-05**, limited to that one procedure. No schema change and no other procedure is approved.

**OD-003: The reconciliation tolerance default value and unit are unspecified.**

*Default carried*: a default tolerance of 25, expressed in the weight or quantity unit of measure of the selected skids, which is pounds for this workflow. The comparison is on the absolute variance. The value is configurable through a settings key and MUST be confirmed by the receiving owner before release.

*Resolution*: **confirmed by the receiving owner on 2026-12-05**. 25, absolute, in the weight or quantity unit, configurable, ships as the default.

## Key Entities

- **Receiving skid** *(existing)*: one editable row in the receiving load list. It carries the part, heat or lot, location, weight or quantity, packages per load, package type, PO number, user-set and customer variables, and ownership. This feature adds only in-memory working state: whether the row is selected and whether it carries a pending batch change. Its stored shape does not change.
- **Batch edit field** *(new)*: one row in the batch edit window. It represents an editable field, the value shown as current, whether the operator has toggled it for override, the new value or operation, and its live validation state.
- **Batch reference** *(new, session only)*: the record of one saved batch. It carries the batch id, source and target part, the affected skids and their load identifiers, their locations, the selected total, the expected total and variance when entered, the timestamp, and the operator. It lives in memory for the session and never in storage.
- **Reprint history row** *(existing)*: one past receiving label run shown on the Reprint page. It is extended for display with location and heat or lot.
- **Reprint batch result** *(existing)*: the outcome of a reprint run, bucketed into queued, already queued, and failed.
- **Batch report** *(new artifact)*: the printable record of a batch, built from the existing formatted report document. It holds the header, the transfer, the change table, the reconciliation, and the signature line.

## Success Criteria

### Measurable Outcomes

- **SC-001**: An operator can retag ten skids in one reviewed batch action, where the same change needs ten separate row edits today.
- **SC-002**: The selection summary matches the checked rows in 100 percent of tested selections, including after paging forward and back.
- **SC-003**: Entering an expected total surfaces the variance before the operator leaves the field, with no extra action.
- **SC-004**: Zero out-of-tolerance batches can be applied without the acknowledgement.
- **SC-005**: Zero stored writes occur before Save and Finish, proven by comparing stored data before and after an applied but unsaved batch.
- **SC-006**: After a successful save, the affected skids appear in Reprint already filtered and ticked with zero search actions.
- **SC-007**: A batch retagged the previous day is found in one interaction using a recency filter.
- **SC-008**: Location and Heat/Lot are available both as a column and as a search option.
- **SC-009**: Mixed-value fields display as mixed in 100 percent of cases where the selected skids differ.
- **SC-010**: 100 percent of new operator-facing text is sourced from settings keys.
- **SC-011**: No batch or validation action blocks the window, and a 40-row queue reports progress while it runs.
- **SC-012**: Zero operator messages claim a label was printed when it was only queued.
- **SC-013**: The batch report contains every required section, prints, and saves as a PDF.
- **SC-014**: Partial save and partial queue outcomes are always reported with counts and are never silently accepted.

## Non-goals

- No schema or stored procedure changes on the batch apply path.
- No bulk creation of new skids; this surface edits existing rows.
- No writes to Infor Visual; that system stays read-only.
- No change to how labels physically print, including the label file, the LabelView launcher, and the print station.
- No automatic printing on save.
- No change to ownership visibility rules or to who can edit what.
- No change to the `is_reprint = 1` queue semantics.
- No email or unattended printing.
- No new reporting document model; the batch report reuses the existing formatted document.
- No change to `SaveAsync` source-mode semantics for memory, current labels, or history.

## Change-level Rules

- The batch apply path reuses the existing single-load persistence methods and adds no new stored procedure and no schema object.
- Any stored procedure change is limited to `sp_Receiving_History_GetForReprint` and needs explicit owner approval before implementation.
- No new third-party dependency is introduced for selection, validation, reporting, or PDF output.
- New user-facing strings go into the existing settings key families for Receiving and Reprint; no literal operator text in XAML.
- Reporting reuses the existing formatted document shape; a print surface is new, a second report model is not.
- All batch work stays on the existing asynchronous and busy-state conventions; no prompt or dialog blocks the UI thread.

## Verification Plan

1. Run the unit and integration tests for selection durability across paging, reconciliation math and severity, field application and untouched fields, mixed-value rendering, validation severity and stale-result discard, partial write reporting, and retry of failed reprint rows.
2. Reproduce the worked example with `TEST-` prefixed data: select three skids under `MMC000659`, enter `154540`, confirm the shortfall is shown, batch edit only Part ID to `MMC000767`, read the preview, apply, and confirm stored data is unchanged.
3. Press Save and Finish, then confirm exactly those three rows changed and no others.
4. Open Reprint, Receiving, and confirm the batch filter is active with the three skids ticked and the banner populated, then press Print Batch and confirm the summary says queued, not printed.
5. Print the batch report, confirm every section and the signature line, save it as a PDF, and confirm the out-of-balance statement appears when the batch does not balance.
6. Restart the app, confirm the handoff is gone, and confirm the 24-hour filter still finds the batch.

## Assumptions

- Selection state stays on the receiving row rather than in the grid, because the grid is paginated. This is the position the approved documents take.
- The weight or quantity used for totals and reconciliation is the row's weight or quantity value in the row's unit of measure, which is pounds for this workflow.
- The reconciliation tolerance default is 25 in that unit, configurable, and awaiting owner confirmation under OD-003.
- The handoff carries load identifiers and Reprint degrades to recency when no history row exists, per OD-001.
- The single stored procedure change described in OD-002 is approved before reprint columns and search options ship.
- Batch ids follow the form `B-YYYYMMDD-NNN`, with the sequence restarting each day.
- The batch report reuses the existing formatted document shape and adds a print surface rather than a new document model.
- A batch that is saved and then followed by a second batch replaces the first batch in the Reprint context; only the most recent batch is carried.
- Already-queued messaging depends on the queue record's owner and time, which exist in storage but are not currently returned by the reprint query; that gap falls under the OD-002 approval.
- When the operator enters no expected total, the batch is recorded as not checked against paperwork rather than as balanced.
- The feature ships behind the existing Receiving and Reprint navigation, with no new top-level menu entry.

## Verbatim Constraints

These literals must match exactly. Do not rename, recase, or paraphrase them.

**Persistence and data access**

- `UpdateReceivingLoadsAsync`, `UpdateCurrentLabelDataAsync`, and `SaveAsync` keep their names and meanings.
- `sp_Receiving_History_GetForReprint` is the only stored procedure that may change, and only with owner approval.
- `sp_Receiving_LabelData_ClearToHistory` is referenced as written.
- `receiving_history`, `receiving_history.initial_location`, `receiving_history.heat`, `receiving_history.created_at`, `receiving_label_data.created_at`, `receiving_label_data.user_id`, and `receiving_label_data.is_reprint` are referenced as written.
- The reprint queue flag is `is_reprint = 1`.
- Selection truth remains `Model_ReceivingLoad.IsSelected`.
- The batch apply grid is `EditModeDataGrid` with `SelectionMode="Extended"`.

**Modules and shared types**

- `Module_Receiving`, `Module_Reprint`, `Module_Core`.
- `Model_ReprintBatchHandoff` with `BatchId`, `SourceModule`, `SourcePartId`, `TargetPartId`, `AffectedHistoryIds`, `AffectedLocations`, `SelectedTotal`, `ExpectedTotal`, `Variance`, `CreatedUtc`, `CreatedByUserId`.
- `IService_ReprintBatchHandoff` with `Set`, `Current`, `HandoffChanged`, `Clear`.
- `Model_ReprintHistoryRow` gains `Location` and `HeatLot`.
- `Model_ReprintColumnOption` gains the two column options.
- `Model_FormattedReportDocument` is the report shape.
- `Dialog_Receiving_BatchEdit.xaml` and `ViewModel_Receiving_BatchEdit.cs` are the new overlay files.
- `ReceivingSettingsKeys.UiText` and `ReprintSettingsKeys` are the settings key families.

**Operator-facing copy and labels**

- `Batch Edit…`, `Print Report`, `Reprint Labels`, `Clear`.
- `Print Batch (3)` is the footer label when three skids are queued; the number tracks the batch.
- `Current batch (3)`, `Recently modified · 24h`, `Recently modified · 7d`, `Clear batch filter`.
- Search-by option labels `Location` and `Heat/Lot`.
- Column labels `Location` and `Heat/Lot`.
- `Expected total`, `Apply to 3 skids`, `Cancel`.
- Mixed and blank values render as `(mixed — 3 values)` and `(blank)`.
- The out-of-balance note reads `does not balance`.
- Source modes are `Memory`, `Current Labels`, `History`.
- Batch id example `B-20261002-001`; pattern `B-YYYYMMDD-NNN`.

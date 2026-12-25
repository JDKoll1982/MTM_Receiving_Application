# Module Receiving Audit Remediation

**Source**: Module_Receiving_MultiFix-Branch.md

## User Scenarios & Testing

### User Story 1 - History edits change only the fields the operator edited (Priority: P1)

An operator opens Edit Mode, picks a date range, changes the location on one history row and saves. Only the edited field changes. The recorded weight, quantity, receipt date, transaction date and part type stay exactly as stored, and the record stays under the date it was recorded on. Records the operator did not edit are not written at all, including imported records with no application identifier and records whose heat/lot is blank or hidden by a filter.

**Why this priority**: This is the audit's first critical finding. A location-only save can silently rewrite weight and date, so the plant's record of what was received stops matching reality.

**Independent Test**: Seed history records with distinct weight, quantity, received date, transaction date and part type, plus two imported records with no application identifier and one record with blank heat. Edit only the location of one imported record, save, reload and compare every field, including the date filter the record appears under.

**Acceptance Scenarios**:

1. **Given** a history row recorded with weight 12.75, quantity 13, a receipt date and transaction date different from its creation time and a part type, **When** the operator changes only its location and saves, **Then** after reload the location is new and the weight, quantity, both dates and part type are unchanged, and the record still appears under its original date range.
2. **Given** two imported history records with no application identifier and distinct history record numbers, **When** the operator saves with no edits, **Then** no update is written, and **When** one record's location is edited and saved, **Then** only that record changes.
3. **Given** a record whose heat/lot is blank, **When** the operator saves with no edits, **Then** nothing is written and the stored blank stays blank, and **When** an edit is made in another record while a filter hides this one, **Then** only the edited record is written.
4. **Given** a record whose stored part type is empty, **When** the operator saves a different field, **Then** the part type stays empty in storage.

### User Story 2 - An Edit Mode save is all-or-nothing (Priority: P1)

An operator stages a deletion and an edit in the same save. Both commit together or neither does. A failure leaves every row as it was, the retry does not target rows that are already gone, and the success message reports exactly the records that were confirmed changed.

**Why this priority**: Today a failed update can still leave the deletion committed, so a retry targets a row that is already removed and the operator cannot tell what actually happened.

**Independent Test**: In each edit source, force the first update to fail after a deletion has been staged, and verify on reload that the deleted row still exists and the row to be updated is unchanged. Fix the cause, retry once, and compare the dialog counts with the confirmed records.

**Acceptance Scenarios**:

1. **Given** a staged deletion and at least one edited row, **When** any change in the save fails, **Then** neither the deletion nor the updates are committed and the grid still shows the original rows.
2. **Given** a failed mixed save, **When** the operator retries after the cause is removed, **Then** the retry succeeds once and the confirmation dialog reports the exact number of confirmed deletions and updates.
3. **Given** a matched row that ended up with no changed fields, **When** the save completes, **Then** it is accounted for without inflating the confirmed counts.

### User Story 3 - A receipt is saved only when the queue confirms it (Priority: P1)

An operator saves a receipt. Each row counts as saved only when the queue confirms the insert. A repeated submission of the same receipt is checked against what is already stored: an identical replay is reported as already saved, and a changed replay stops the save as a conflict that names the load, keeps the operator's draft and is never offered for printing. Lot markings (shape and colour) are stored as part of the same receipt save. If a resolved marking cannot be stored, the receipt is not committed and the operator is offered a marking-only retry.

**Why this priority**: This is the audit's second critical finding. A duplicate insert can be counted as a new receipt, clear the draft and leave the completion workflow printing unverified data. Lot markings written after the commit leave the operator unsure what will print.

**Independent Test**: Replay an identical identifier with identical values, then replay the same identifier with a changed quantity, and verify one verified replay, one conflict with the draft kept and nothing from that row offered for printing. Simulate a failed marking write and verify the receipt is rolled back and the marking-only retry appears.

**Acceptance Scenarios**:

1. **Given** a receipt with an identifier and values already in the queue, **When** the operator saves the same receipt again, **Then** it is reported as a verified replay of the stored row, not as a new receipt, and only confirmed stored rows are offered for printing.
2. **Given** the same identifier with at least one changed value, **When** the operator saves, **Then** the save reports a conflict naming the load, does not write that row, keeps the draft and does not offer that row for printing.
3. **Given** a queue insert that does not confirm exactly one new row for any reason other than a duplicate, **When** saving, **Then** the save fails instead of counting the row as saved.
4. **Given** a row has a resolved lot marking, **When** the receipt is saved, **Then** the shape and colour are stored in the same save, and a failed marking write rolls the receipt back. **Given** a row whose marking was never resolved, **When** the receipt is saved, **Then** the receipt still saves without a marking, the affected loads are named and a marking-only retry is offered that never re-submits the receipt.
5. **Given** the save completes, **Then** the result distinguishes the load identifiers inserted from those replayed.

### User Story 4 - A failed or cancelled save keeps the operator on the working screen (Priority: P1)

The operator presses Save and the save fails validation, is cancelled, or throws. The workflow returns to the screen they came from with the draft intact and a retry action. The completion screen appears only after a successful save. A save in progress cannot be started twice and is always released, even when something throws.

**Why this priority**: Today a failed or cancelled save advances to the completion screen with no recovery, and Start New Entry there discards the draft.

**Independent Test**: Start from the Review step and simulate a validation failure, a cancellation and an exception before commit. Verify each returns to Review with the draft intact, a retry action available and the save guard released. Then verify a successful save still reaches the completion screen.

**Acceptance Scenarios**:

1. **Given** the operator is on a step before completion, **When** the save fails validation, is cancelled or throws before anything is committed, **Then** the workflow returns to that step, the draft is intact, a safe failure message is shown and a retry action is available.
2. **Given** the save result is unsuccessful, **When** the workflow advances, **Then** the completion screen is not shown.
3. **Given** a save may have committed but its result is uncertain, **When** the operator retries, **Then** the retry reconciles with the stored receipt before submitting again.
4. **Given** a save is running, **When** the operator presses Save again, **Then** no second save starts, and **Given** the save throws, **Then** the guard is released.

### User Story 5 - Switching edit sources never leaves stale rows or pending actions (Priority: P2)

An operator edits or stages a deletion in one edit source and then switches to another, including a source with no records. Unsaved changes are resolved before the switch. Accepting a discard leaves the empty state, no pager, a disabled Save and no old rows that filtering can bring back. Browsing history loads history only and never adds archived rows to the live receipt draft.

**Why this priority**: An empty source switch currently leaves the previous grid and pending deletions active, and history browsing appends archived rows to the live receipt draft.

**Independent Test**: Stage a deletion, switch to an empty date range and cancel the discard prompt, verifying the edits survive. Accept the discard and verify the empty state, disabled Save and that filtering cannot repopulate. Start with one unsaved load, read the same history rows twice, and verify the live draft still holds only the original load.

**Acceptance Scenarios**:

1. **Given** unsaved edits or staged deletions, **When** the operator switches source, **Then** a discard prompt appears first, and **When** the operator cancels, **Then** the edits and staged deletions are kept.
2. **Given** the operator accepts the discard into an empty source, **Then** the empty message is shown, the pager is empty, Save is disabled and filtering shows no old rows.
3. **Given** the operator reads the same history date range twice, **Then** the editor shows only the history rows read and the live receipt draft still contains only the records it had before.

### User Story 6 - Lookup and recommendation results never overwrite newer input (Priority: P2)

An operator types a part or changes the recommendation step while an earlier read is still running. When the earlier result arrives it is discarded: it cannot replace what the operator typed, cannot set the next part's location and cannot advance the workflow. Recommendation buttons are cleared while a refresh runs. The shared Non-PO reference dialog never applies a late default over text being typed, waits for the initial default before allowing submission, keeps the dialog open with a retry if a write fails, never stacks a second confirmation, and treats saving to the list and updating the default as separate choices.

**Why this priority**: A stale recommendation can set the next part's location, a slow lookup can replace newer input and advance, and non-PO defaults can overwrite typing and save after the dialog closes.

**Independent Test**: Delay request A, let B finish, release A and verify only B's choices remain selectable. Start a lookup for A, type B, complete A and verify nothing is selected or advanced. Delay the Non-PO default load, type a value and fail each write, verifying the text is preserved, the dialog stays open and a retry is shown.

**Acceptance Scenarios**:

1. **Given** a recommendation read is running for one part and the step changes or the operator navigates away, **When** the old read finishes, **Then** its results are discarded, the buttons for the old part are not shown and the loading indicator belongs to the current request only.
2. **Given** the lookup is running for one part while the operator types another or changes step or flow, **When** the earlier lookup finishes, **Then** it does not replace the input, does not apply the part and does not advance.
3. **Given** the Non-PO default has not finished loading, **When** the operator types a value, **Then** the late default does not overwrite the typed text, and **When** the operator confirms before the default is known, **Then** submission waits for it.
4. **Given** the operator confirms, **When** saving to the list or updating the default fails, **Then** the dialog stays open with the typed values kept and a retry shown, and **When** confirmation needs a decision, **Then** it is made inline rather than in a second dialog.
5. **Given** the saved-list box and the default-update box, **Then** each choice is honored independently.

### User Story 7 - Receiver selection cannot start from stale rows (Priority: P2)

While the receiver list is refreshing, or has failed, or after the operator has chosen and left the step, rows already on screen cannot be selected with mouse or keyboard. A receiver removed by the refresh cannot start a receipt, and a read that finishes after the operator leaves the step is ignored.

**Why this priority**: Old rows stay visible and clickable during refresh, and clicking one copies its PO, part, quantity and location into the workflow even if the refresh removed it.

**Independent Test**: Delay a refresh, remove a receiver from the new result and try selecting it by mouse and by keyboard while the refresh is running. Leave the step while a refresh is pending and verify the late result is ignored.

**Acceptance Scenarios**:

1. **Given** a refresh is running, **When** the operator clicks or presses Enter on an old row, **Then** nothing is selected and no receipt is started.
2. **Given** a refresh has returned a list without a receiver that was on screen, **Then** that receiver cannot be selected.
3. **Given** the list failed to load or a receiver was already chosen, **Then** rows cannot be selected, and **Given** the operator left the step while a read was pending, **Then** its result is discarded.

### User Story 8 - Provider errors are reported safely with a recovery path (Priority: P2)

When a receiver lookup or a save fails, the operator sees a plain message that says what to do next and a short reference code, not the internal server, procedure or exception text. Support can look up the reference code to find the recorded details.

**Why this priority**: Operator-facing messages currently show provider and exception text, which can disclose internal procedure names, server details and record values, and it makes recovery unclear.

**Independent Test**: Simulate a provider error containing a test server name and confirm the screen shows only the safe message with its reference and the recovery instruction. Confirm the restricted log entry holds the original error linked to the same reference.

**Acceptance Scenarios**:

1. **Given** a receiver lookup fails with provider text, **When** the screen reports it, **Then** the message contains no provider or exception text and offers Retry with a reference code.
2. **Given** any operator-facing failure message, **Then** each failure gets a short reference code that maps to one entry in the restricted log with the original detail.
3. **Given** the screen shows the reference, **Then** the words alone tell the operator what happened and what to do, and the restricted log keeps the details with sensitive values removed.

### User Story 9 - Leaving the module asks before discarding unsaved edits (Priority: P2)

An operator edits a row or stages a deletion in Edit Mode, then opens Settings or otherwise leaves the module. Both navigation checks use the same draft state, which includes edits in the editor's own rows and staged deletions. Choosing to stay keeps the work. A save in progress blocks leaving until it ends. A clean history view does not prompt.

**Why this priority**: Starting in Current Labels with a fresh session, an edit or staged deletion leaves the navigation checks blind, so the page resets and unloading clears the edits without a question.

**Independent Test**: Start in Current Labels, change one field, open Settings and choose to stay, verifying the change survives. Repeat while a save is running and with a clean history view.

**Acceptance Scenarios**:

1. **Given** any unsaved edit or staged deletion, including one hidden by a filter, **When** the operator navigates away, **Then** a discard prompt appears, and **When** the operator chooses to stay, **Then** the work is kept.
2. **Given** a save is running, **When** the operator tries to navigate away, **Then** leaving is blocked.
3. **Given** a clean history view with nothing pending, **When** the operator leaves, **Then** no prompt is shown.

### User Story 10 - Dialogs and guided screens stay usable at compact widths (Priority: P3)

The column chooser opens within the space the window actually offers, keeps its footer and Apply button on screen and reflows its groups to one, two or three columns as the width allows. In Receiver Selection, at compact widths the receiver number, PO/line and full part number remain distinguishable, with a tooltip and an accessible name for each, and the compact row can expand to show estimates.

**Why this priority**: At 200% scaling the column chooser's fixed minimum pushes the footer off screen, and the eleven-column receiver row makes matching prefixes indistinguishable. The audit rated both medium.

**Independent Test**: Open the column chooser at 800 x 500 and 960 x 540 effective pixels and tab to Apply, checking that the footer is visible outside the scroller and the groups reflow on resize. Check long common prefixes, keyboard expansion and 200% text size in Receiver Selection.

**Acceptance Scenarios**:

1. **Given** a window offering 800 x 500 effective pixels, **When** the column chooser opens, **Then** it fits the window, its groups reflow, its footer stays visible outside the scroll area and Apply can be reached by keyboard.
2. **Given** the chooser is open, **When** the window is resized, **Then** the size and column count are recomputed.
3. **Given** a receiver row with long common-prefix identifiers, **When** the view is compact, **Then** receiver, PO/line and full part number stay distinguishable, header and row change together, and the row can be expanded with the keyboard to show its estimates.

### User Story 11 - Status colors and content edges are consistent across themes (Priority: P3)

Completion and quality messages take their colors from the shared theme resources and state the outcome in words as well as color, in Light, Dark and contrast themes. Every step of the guided workflow uses the same page inset, so the header and first field stay put as the operator moves forward and back.

**Why this priority**: Literal colors can lose contrast as palettes change, and inconsistent per-step padding makes content edges jump between steps. The audit rated both medium.

**Independent Test**: Toggle Light, Dark and contrast themes with the completion screen and a quality prompt open and check every status message. Move forward and back through all guided steps and compare the header and first field edges.

**Acceptance Scenarios**:

1. **Given** any completion, review-counter or quality message, **When** the theme changes, **Then** its foreground comes from theme resources and its status is readable in words.
2. **Given** any guided step, **Then** its header and first field align to the same inset as the other steps, with no competing per-page padding.

### User Story 12 - One quality-hold confirmation behaves the same in every entry mode (Priority: P3)

Manual Entry and Edit Mode ask the operator to acknowledge a quality hold through the same shared confirmation and classification, with the same approval wording and theme-safe styling. The initial notice that a hold applies stays distinct from the confirmation that the hold was acknowledged.

**Why this priority**: Three divergent implementations exist, so the same production checkpoint can drift between entry modes, and Edit Mode uses different wording.

**Independent Test**: With a restricted and an unrestricted part, cancel and retry in both Manual Entry and Edit Mode and compare the prompts, wording and styling.

**Acceptance Scenarios**:

1. **Given** a restricted part in either entry mode, **When** the operator saves, **Then** the same shared confirmation appears with the same approval wording.
2. **Given** the operator cancels the confirmation, **Then** the save does not continue, and **Given** the restriction check is unavailable, **Then** both modes handle it the same way.
3. **Given** an unrestricted part, **When** saving, **Then** no quality-hold confirmation appears, and **Given** a part that requires a hold, **Then** the initial notice and the acknowledgement confirmation remain separate steps.

### User Story 13 - Saved reference removal is explicit and recoverable (Priority: P3)

Each saved Non-PO reference row has a delete button with an accessible name that names the reference, asks for inline confirmation with Cancel as the safe choice, disables itself while working, ignores double clicks, moves focus to the next row after removal and shows a visible retry if the delete fails.

**Why this priority**: The delete button currently has a generic tooltip, no row-specific name and deletes immediately, and a failed delete leaves the list unchanged with no explanation.

**Independent Test**: Delete a saved reference row, cancel the confirmation, confirm, and force a delete failure, checking narrator names, Escape to cancel, focus position and the retry.

**Acceptance Scenarios**:

1. **Given** a saved reference row, **When** assistive technology reads its delete button, **Then** the name identifies that reference.
2. **Given** the operator presses delete, **When** the confirmation appears and the operator presses Escape or Cancel, **Then** nothing is deleted.
3. **Given** the operator confirms, **When** the delete succeeds, **Then** the row disappears and focus moves to the next row, **When** it fails, **Then** the row stays and a retry is shown, and **When** it is in flight, **Then** the button is disabled and a double click does nothing.

### User Story 14 - The weight reminder stays readable and stops when hidden (Priority: P3)

The weight-reminder cue plays once and stops, honors the system animation setting, and does not keep running when the step is hidden or the view is unloaded. Loading the same view again re-attaches its size and total notifications so the total is shown correctly and updates once per change.

**Why this priority**: The reminder currently repeats forever, and unload removes the handlers themselves, so a reused instance stops reacting.

**Independent Test**: Load, unload and reload the same view instance, change the total and verify a single notification and a readable static total, and unload while the cue is playing and verify it stops.

**Acceptance Scenarios**:

1. **Given** the weight step is showing, **When** the total changes, **Then** a short reminder cue plays once, or a static total is shown if animation is disabled.
2. **Given** the step is hidden or the view unloads, **Then** the cue stops.
3. **Given** the same view is loaded again, **Then** the total notifications and sizing apply exactly once per change.

### User Story 15 - Manual row removal only removes what the operator confirms (Priority: P3)

When removing a row from Manual Entry, the confirmation appears whenever the row has been changed from its initial blank state on any editable field, not just the part number, and the row is never removed when no confirmation host is available.

**Why this priority**: A row with only a PO, quantity or location entered is removed with no prompt, and a missing dialog host skips the prompt and removes anyway.

**Independent Test**: Try removing a PO-only row, a quantity-only row, a pristine row and a changed row with no dialog host, verifying each behaves as specified.

**Acceptance Scenarios**:

1. **Given** a row with only a PO, or only a quantity, or only a location entered, **When** the operator removes it, **Then** a confirmation is required first.
2. **Given** a row still at its initial blank values, **When** the operator removes it, **Then** no confirmation is required.
3. **Given** no dialog host is available, **When** the operator removes a changed row, **Then** the row is not removed.
4. **Given** the confirmation is open and the selection changes, **Then** the confirmed target is the row the operator chose.

### User Story 16 - The connection probe reports the real connection state (Priority: P3)

The receiving service's connection test actually checks the database connection and returns false, with a logged error, when the database cannot be reached, instead of always reporting success.

**Why this priority**: The public contract promises a connection test but never touches the database, so any caller gets a false success.

**Independent Test**: Call the probe against a reachable and an unreachable database, verifying true and false with an error logged for the failure.

**Acceptance Scenarios**:

1. **Given** the database is reachable, **When** the probe runs, **Then** it returns true.
2. **Given** the database is unreachable, **When** the probe runs, **Then** it returns false and logs the error.
3. **Given** the probe is called, **Then** it performs one bounded operation and does not hang.

### Edge Cases

- Editing a record hidden by the current filter: it is not written unless edited, and when it is edited, hold checks and updates use the same set of records.
- Two imported history records with no application identifier: identity comes from the history record number and never from a shared empty identifier.
- A history record with an empty stored part type: stays empty unless the operator edits part type.
- A record with blank heat saved without edits: no write, display fallback only.
- Duplicate receipt replay: identical values report a verified replay; any changed value reports a conflict, keeps the draft and keeps the row out of printing.
- A queue insert recalling zero rows without a duplicate error: fails, never counted.
- Markings: not applicable to the part (saves without marking); resolution failed (receipt saves, loads named, marking-only retry); resolved marking write failed (whole receipt rolls back).
- Save failure paths: validation failure, cancellation, exception before commit, uncertain commit, Save pressed twice, exception during save.
- Source switch to an empty range with pending edits: cancel keeps them; accept clears the grid, pager, selection, edits and pending deletions; re-filtering cannot bring rows back.
- Repeated history date search, and an empty history range.
- Step change or navigating away while a recommendation or lookup read runs; a lookup response arriving after typing; fuzzy pick or quality dialog between lookup start and result.
- Non-PO default arriving after typing; confirm pressed before the default is known; save-to-list fails; default update fails; dialog closed while a write is in flight; a second dialog requested while the first is open.
- Receiver refresh in progress, failed, after a choice, off-step; a receiver removed by the refresh; a read finishing after leaving the step.
- Leaving the module during a save; a clean history view; edits hidden by a filter.
- 200% scaling on a 1920 x 1080 display (about 960 x 540 effective pixels), an 800 x 500 window, and resizing while the column chooser is open.
- Theme changed while the completion screen or a quality prompt is open (Light, Dark, contrast).
- Weight reminder view unloaded while playing and loaded again in the same instance; animation disabled in system settings.
- Manual row with one field filled, a pristine row, a missing dialog host, selection changed while the prompt is open.
- Non-PO reference delete pending, failing or double-clicked.
- Connection probe against an unreachable database.

### Requirements

#### Functional Requirements

- **FR-001** (C01) The Edit Mode history read MUST return the recorded weight, received date and part type with the fields it already returns, so no record is displayed or saved with the quantity substituted for the weight or the creation time substituted for the receipt date.
- **FR-002** (C01) Saving an edit MUST write only the fields the operator changed; weight, quantity, receipt date, transaction date, part type, location and every other recorded field MUST stay as stored, and the record MUST stay under its original transaction date.
- **FR-003** (C01) A history record whose stored part type is empty MUST keep it empty unless the operator edits part type.
- **FR-004** (H02) Each row in the edit tracker MUST be identified by its persisted identity (history record number, queue row number, then application load identifier) and a row with none of these MUST fail rather than share an identity with another row.
- **FR-005** (H02, H07) Saving MUST write only rows whose fields differ from what was loaded; untouched rows, including rows hidden by a filter and rows whose heat/lot is blank, MUST NOT be written.
- **FR-006** (H07) Blank heat/lot values MUST stay blank in storage and be shown in the view with the fallback text `Nothing Entered`.
- **FR-007** (H07) Quality-hold checks during an edit save MUST run for exactly the set of records being written (the current in-memory rows for a session save, the changed rows otherwise).
- **FR-008** (H03) An Edit Mode save MUST commit all deletions and updates in one transaction; a failure anywhere MUST leave every row unchanged.
- **FR-009** (H03) After a failed save, staged deletions MUST still describe only rows that remain, and the save result MUST report the exact number of confirmed deletions and updates, never a rounded-up minimum.
- **FR-010** (C02) A receipt row MUST count as saved only when the queue confirms exactly one inserted row; an insert that recalls zero rows for any reason other than a duplicate MUST fail the save.
- **FR-011** (C02) When the queue refuses a row as a duplicate, the save MUST compare the stored row with the submitted row: identical values report a verified replay, and any difference is a conflict that names the load identifier.
- **FR-012** (C02) A conflicting replay MUST roll back that row, MUST keep the operator's draft, MUST return a conflict result and MUST NOT add the row to the set offered for printing.
- **FR-013** (C02) The receipt save result MUST report inserted load identifiers and replayed load identifiers separately.
- **FR-014** (H12) Lot markings (shape code and colour code) MUST be stored inside the same save and transaction as the queue row, and a resolved marking that fails to store MUST fail the whole receipt save.
- **FR-015** (H12) When a marking was not resolved for a row, the receipt MUST still save, the affected load identifiers MUST be surfaced, and a marking-only retry MUST be offered that never re-submits the receipt.
- **FR-016** (H06) A save that fails validation, is cancelled or throws before commit MUST return the workflow to the step the operator came from, keep the draft, show a safe message and offer a retry; the completion screen MUST appear only after a successful save.
- **FR-017** (H06) While a save is running, a second save MUST be refused, and the save guard MUST be released on every outcome including exceptions.
- **FR-018** (H06, C02) When a save outcome is uncertain, a retry MUST reconcile the submitted rows with the stored receipts before submitting again.
- **FR-019** (H04) Before switching edit source, the editor MUST prompt when unsaved edits or staged deletions exist; cancelling MUST keep them, and accepting MUST clear them together with the loaded rows, snapshots, selection and pending deletions.
- **FR-020** (H04) A switch to an empty source MUST replace the grid with the empty state, clear the pager, disable Save and leave no rows that a later filter can repopulate.
- **FR-021** (H05) Browsing history MUST load only the editor's history list and MUST NOT add archived rows to the live receipt draft.
- **FR-022** (H09) Recommendation reads MUST be versioned per step change and per leaving the step: a result whose version is no longer current MUST be discarded, the recommended-location choices MUST be cleared while a read runs, and loading state MUST be owned by the current request only.
- **FR-023** (H09) Recommendation reads MUST surface errors with an inline retry and MUST NOT leave an unobserved exception.
- **FR-024** (H10) A part lookup MUST be discarded when the typed input, the flow mode or the step has changed since it started, including after a fuzzy pick or a quality dialog, and it MUST NOT apply a part or advance the workflow.
- **FR-025** (H11) The Non-PO reference dialog MUST NOT apply a late-loaded default over text the operator has typed, and MUST block confirmation until the initial default is known.
- **FR-026** (H11) Confirming a Non-PO reference MUST keep the dialog open with the typed values and a retry when saving to the list or updating the part default fails, MUST decide any overwrite inline rather than in a second dialog, and MUST honor saving to the list and updating the default as separate opt-ins.
- **FR-027** (H14) Receiver rows MUST NOT be selectable while the list is loading, after a failure, after a choice, off the receiver selection step, or when the row is no longer in the current result; pending reads MUST be invalidated when leaving the step and stale results MUST be rejected.
- **FR-028** (M06) Operator-facing error messages MUST NOT include provider, procedure, server or exception text; each failure MUST show a safe message with a short reference code and the recovery action, and the original details MUST be logged in the restricted log linked to that code.
- **FR-029** (H13) Both navigation checks MUST consult the same draft state, covering editor snapshot differences and staged deletions including filtered-out rows, plus the workflow draft; a running save MUST block leaving, and a clean view MUST NOT prompt.
- **FR-030** (M01) The column chooser dialog MUST fit the available window: no fixed minimum width or height, groups reflowing to one, two or three columns by available width, a footer that stays outside the scroller, and size recomputed on resize.
- **FR-031** (M02) At compact widths the receiver selection header and row MUST keep receiver, PO/line and full part number distinguishable with explicit trimming, a tooltip and an accessible name, and offer an expandable row for estimates while header and row change together.
- **FR-032** (M03) Completion, review-counter and quality messages MUST take their success, critical and warning colors from the shared theme palette, and MUST convey status in words as well as color.
- **FR-033** (M04) Every guided workflow step MUST use the same host-owned page inset with no competing per-page padding.
- **FR-034** (M07) Quality-hold classification and confirmation MUST be shared by Manual Entry and Edit Mode through one implementation with identical approval wording and theme-safe styling, keeping the initial hold notice distinct from the acknowledgement.
- **FR-035** (M05) Each saved reference delete button MUST have an accessible name naming its reference, an inline confirmation with Cancel as the safe choice, a disabled state while pending, double-click suppression, focus moved to the next row after removal, and a visible retry when deletion fails.
- **FR-036** (M08) The weight reminder MUST play as a single short cue or a static total, honor the system animation setting, stop when the step is hidden or the view unloads, and re-attach its sizing and total updates whenever the same view is loaded again so a reloaded instance notifies exactly once per change.
- **FR-037** (M09) The receiving connection probe MUST perform one bounded real connection check, returning true only when the database answers and false with a logged error when it does not.
- **FR-038** (M10) Manual row removal MUST confirm whenever the row differs from its initial values on any editable field, MUST NOT remove when no dialog host is available, and MUST act on the row that was confirmed.

### Key Entities

- **Receiving History Record** *(existing)*: one received line saved to history. Carries a record number, an optional application identifier (blank for imported records), part, PO, quantity, weight, receipt date, transaction date, part type, location, heat/lot and quality-hold state. Many per date range; one per label line.
- **Receiving Label Queue Row** *(existing)*: one active receipt row awaiting printing, unique per application identifier. Carries the same receipt values plus the lot marking shape and colour.
- **Receiving Load** *(existing)*: the in-memory receipt record used by the workflow and the editor. After this change it carries the recorded weight, received date and part type read from history.
- **Edit Snapshot**: the field values a row had when loaded, stored under the row's persisted identity. One per loaded row.
- **Pending Edit Set**: the rows whose current values differ from their snapshot, together with the staged deletions. Drives Save and the navigation checks.
- **Receipt Save Result**: the outcome for each receipt: inserted load identifiers, replayed load identifiers, conflicted load identifiers (each naming the load), and safe failure information. Drives the completion screen and what is offered for printing.
- **Lot Marking**: the shape code and colour code for a heat/lot, applied to a receipt row.
- **Receiver Entry** *(existing)*: receiver number, PO/line, part, quantity and location shown in Receiver Selection and refreshed from the provider.
- **Saved Non-PO Reference** *(existing)*: a saved reference value and its part default offered in the Non-PO dialog.

### Success Criteria

#### Measurable Outcomes

- **SC-001**: For every seeded history record, editing only the location leaves 100% of the other recorded fields (weight, quantity, receipt date, transaction date, part type) identical after reload, and the record stays under its original date range.
- **SC-002**: A save over N loaded records with k edits issues exactly k updates; untouched, hidden and blank-heat records produce 0 updates in 100% of runs.
- **SC-003**: A failed mixed save leaves 0 committed changes; a retry after removing the cause succeeds once with counts equal to the confirmed records.
- **SC-004**: 0 duplicate inserts are reported as new receipts; an identical replay is reported as a replay and a changed replay is reported as a conflict naming the load; 0 unconfirmed rows are offered for printing.
- **SC-005**: 0 receipts commit without their resolved lot markings; a failed marking write leaves 0 committed receipt rows and a marking-only retry is available.
- **SC-006**: 0 failed, cancelled or thrown saves land on the completion screen; 100% return to the origin step with the draft intact and a retry available.
- **SC-007**: 0 stale recommendation or lookup results change a field or advance the workflow in the delayed-response checks.
- **SC-008**: 0 operator-facing failure messages contain provider, server, procedure or exception text; 100% show a reference code that maps to one restricted log entry.
- **SC-009**: 0 silent discards when leaving the module while any edit or staged deletion exists; 0 prompts when nothing is pending.
- **SC-010**: Switching to an empty source leaves 0 stale selectable rows, a disabled Save and an empty pager.
- **SC-011**: Receiver selection during a refresh accepts 0 clicks or keystrokes on stale rows.
- **SC-012**: The column chooser is fully operable (footer visible, Apply reachable by keyboard) at 800 x 500 and 960 x 540 effective pixels and reflows groups at every resize.
- **SC-013**: Guided workflow steps share identical header and first-field insets across all steps.
- **SC-014**: In Light, Dark and contrast themes, 100% of completion, review-counter and quality status messages follow the active theme palette and state their status in words.
- **SC-015**: Quality-hold prompts are identical in wording, styling and outcome between Manual Entry and Edit Mode, with 0 divergent dialogs remaining.
- **SC-016**: The weight reminder runs 0 animations after the step is hidden or unloaded, and produces exactly one notification per total change after reloading the same instance.
- **SC-017**: 100% of partially entered manual rows prompt before removal, and 0 rows are removed without confirmation when no dialog host is available.
- **SC-018**: The connection probe returns false for an unreachable database and true for a reachable one, with 0 unconditional successes.

### Non-goals

- No database schema change: no new tables, columns or migrations; the history and label queue tables keep their current shape.
- No change to the receiving workflow's step order, shell navigation or page layout beyond the page inset named in this spec.
- No new feature, screen or report.
- No live ERP provider contract change; cancellation tokens are propagated only where a provider already supports them.
- No change to the Review cascade method noted in the audit; it is left as is because it has no direct caller in this checkout.
- No runtime measurement of timing, contrast or clipping beyond the manual verification described here.
- No changes outside Module_Receiving, its receiving stored procedures, and the shared helper or registration they use.
- No change to label printing or label parsing other than printing only confirmed stored rows.

### Change-level rules

- No new dependency or package.
- Keep the receiving service contracts compatible; the connection probe keeps its name and signature and changes behavior only.
- Stored procedure scripts stay idempotent and deployable from the repository's deployment folder; no ad-hoc database edits.
- Existing tests keep passing, and every finding gets a test or verification check through the public surface in the condition it states.
- UI changes use shared theme resources and spacing tokens only, with no literal colors and no fixed pixel font sizes.
- New confirmation prompts default to Cancel as the safe choice.
- A corner cut made on purpose carries a code comment and a concern entry in the step capture.

### Verification plan

1. Build the solution and run the existing receiving unit and integration test suites.
2. Add unit tests with mocked provider and data doubles for edit diffing and snapshots (C01 mapping, H02, H07), mixed-save rollback (H03), receipt replay and conflict outcomes (C02), failed save recovery (H06), source switching and history isolation (H04, H05), stale recommendation and lookup discard (H09, H10), Non-PO dialog deferral and retry (H11), receiver selection guards (H14), quality-hold delegation (M07), manual removal confirmation (M10) and the connection probe (M09).
3. Run data and stored-procedure integration tests on a disposable database for C01 (seed distinct weight, quantity, dates and part type, then location-only save), C02 (identical replay, changed replay, zero-row insert) and H12 (marking inside the transaction, failed marking rollback).
4. Run the UI checks from the audit's verification notes for M01 to M08 and H11, H13, H14: compact widths 800 x 500 and 960 x 540 effective pixels, 200% scaling on 1920 x 1080, Light, Dark and contrast themes, keyboard-only navigation (Tab, Enter, Escape) and narrator names.
5. Confirm that no operator-facing failure message shows provider text and that each reference code resolves to a restricted log entry.

### Assumptions

- For the connection probe (M09) the public contract is kept and given a real bounded check rather than deleted, because an external consumer cannot be ruled out from this checkout.
- For quality holds (M07) the existing shared quality-hold warning service is the single confirmation and classification policy; both Manual Entry and Edit Mode delegate to it, and the initial notice stays distinct from the acknowledgement.
- For lot markings (H12) shape and colour are passed with the queue insert when resolved; if a marking is never resolved, the receipt still saves, the affected loads are named and a marking-only retry is offered; if writing a resolved marking fails, the whole receipt rolls back.
- The history table already carries the weight, received date and part type columns, so no schema change is needed; the deployed procedures are assumed to match the repository scripts once deployed.
- A row with no history record number, no queue row number and no application identifier cannot be saved and fails rather than sharing the empty-identifier key.
- Heat blanks stay blank in storage; `Nothing Entered` is a display fallback only.
- The editor's pending-edit state is the single source of truth for navigation checks, combined with the workflow draft.
- For the Non-PO dialog (H11) any overwrite decision is made inline in the same dialog, saving to the list and updating the default are separate opt-ins, and the dialog holds the parent open until its writes finish.
- The compact receiver row puts receiver, PO/line and full part number on two lines and moves estimates into expandable details.
- Recommendation cancellation tokens are propagated through providers that support them; the version check alone discards late results where a provider does not.
- "Identical payload" in a receipt replay compares every field the receipt writes, and the stored queue row keeps its identity.
- The reviewed baseline is the audit's commit; any drift between the repository scripts and the deployed database is checked before the stored procedure scripts are applied.

### Verbatim Constraints

- Receiving stored procedures whose names must match: `sp_Receiving_Load_GetAll`, `sp_Receiving_Load_Update`, `sp_Receiving_LabelData_InsertWithTimestamp`, `sp_Receiving_LabelData_SetMarking`, `sp_Receiving_NonPO_GetAll`, `sp_Receiving_NonPO_Delete`.
- `sp_Receiving_Load_GetAll` must return `weight_quantity`, `received_date` and the real `part_type` column instead of `NULL AS part_type`.
- Table and column names that must not change: `receiving_history`, `receiving_label_data`, `load_guid`, `load_id`, `weight_quantity`, `received_date`, `part_type`, `transaction_date`, `heat_shape_code`, `heat_color_code`.
- The queue insert procedure must use plain `INSERT` (no `INSERT IGNORE`) so an ignored duplicate can never be counted as saved.
- Service contract member whose name and signature stay: `IService_MySQL_Receiving.TestConnectionAsync`.
- Display fallback for a blank heat/lot: `Nothing Entered` (display only; the stored value stays blank).
- Accessible name format for a saved reference delete button: `Remove saved reference {value}`, where `{value}` is that row's reference value.
- Operator-facing error messages must include the reference in the form `Reference {incident}`, where `{incident}` is a short unique code; example copy: `Could not load receivers. Select Retry. Reference {incident}.`
- Persisted identity key formats used by the edit tracker: `history:{id}`, `queue:{id}`, `load:{guid}`.
- Status brushes: `SystemFillColorSuccessBrush` for success, the shared critical brush for failure, and the shared themed warning template; no literal color values.
- Column chooser reflow breakpoints: 1 column below 620 effective pixels, 2 below 900, 3 at 900 and above.

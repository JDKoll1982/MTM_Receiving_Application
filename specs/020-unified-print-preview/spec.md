# Unified Print Preview

Printing is three half-features with three front doors. A label either opens a `.lbl` file in LABELVIEW or, if the operator knows to hold Shift, opens a plain grey preview window that looks nothing like the application. Every other screen that prints a table writes an HTML file and hands it to a browser tab. The overlay keeps its own printer setup beside the label module's own, so the same person can print tags to one tray and cards to another without noticing.

The print settings are invisible. They are only captured as a side effect of printing, they sit in a per-user settings store under a per-label key scheme with the overlay keeping its own copy beside it, and no screen lists them. Nobody can see which printer the dunnage label uses, correct it, or check that the receiving tag and the mini tag agree.

This change puts one window in front of every print action, keyed by print type instead of by label, with the printer, tray, paper, orientation and copies already applied. The preview becomes the confirmation, so the second printer dialog goes away. Labels keep their exact drawing. Table prints gain the shaping features that only make sense for a table. The Label Overlay is deleted, because the receiving tag already prints its own lot mark.

### Source documents and traceability

This spec was amended in place to fold in two review documents held beside it:

- `Print_Unification_Expanded_Recommendations.docx` — the authoritative review. It carries the repository review, the 21 recommendations `P-01`…`P-21`, effort/risk/dependency estimates, the corrections, the open decisions, the phased sequence, the definition of done, the reviewed files and the research appendix.
- `Print_Unification_Brief.docx` — the short executive overview of the same work.

Every recommendation keeps its `P-` identifier so the original documents stay traceable. The register in [Recommendation register](#recommendation-register-p-01--p-21) maps each `P-` identifier to the functional requirements that carry it; no identifier is dropped and none is left without a requirement. `PRINT-UNIFICATION-SUGGESTIONS.md` and `PRINT-UNIFICATION-IMPLEMENTATION.md`, which hold the earlier twelve-proposal version of the same plan, are the source the expanded register supersedes: where the two disagree, the expanded register wins.

## User Scenarios & Testing

### User Story 1 - See the pages before paper is spent (Priority: P1)

An operator finishes entering loads and presses the print action on the receiving finish page. A window belonging to this application opens with the pages of the job, one page per tag. They page through with first, previous, next and last, zoom out to check that nothing is clipped, and press `Print`. The job goes to the printer the window names and the window closes with the result stated on screen.

**Why this priority**: This is the front door every other part of the feature hands work to. Without it there is nothing to configure, nothing to shape, and nothing to replace the two grey windows.

**Independent Test**: With queued tags and an installed printer, press the print action, confirm the unified preview opens, page to the last page, press `Print`, and confirm the outcome names the printer and that no other window appeared.

**Acceptance Scenarios**:

1. **Given** three queued receiving tags, **When** the operator presses the print action, **Then** the preview opens showing three pages and the page indicator reads the first page of three.
2. **Given** the preview is open, **When** the operator presses next, last, previous and first in turn, **Then** the shown page moves accordingly and the navigation buttons disable at each end.
3. **Given** the preview is open, **When** the operator presses `Print`, **Then** the pages are sent and the outcome names the printer, with no second printer dialog and no other window.
4. **Given** the preview is open, **When** the operator closes it without printing, **Then** nothing is sent.

---

### User Story 2 - The receiving tag still prints exactly as it does today (Priority: P1)

The receiving tag is the one output that has been checked against real paper and a real part. The operator prints it from the new window and gets the same tag: the same frame geometry, the lot mark in the same place, the blue created-by line, the scrap line, and the part-type caption. Nothing about the drawing changes because the window changed.

**Why this priority**: Every other label is judged against this one. If the tag moves by a millimetre the rest of the rollout cannot be trusted, so this is proven before anything is layered on top.

**Independent Test**: Print one tag through the preview and compare it against the verified tag on the six named attributes, then compare a rendered page against the pre-change rendering produced by the existing renderer.

**Acceptance Scenarios**:

1. **Given** a tagged load, **When** the operator prints it through the preview, **Then** the printed tag matches the verified tag on geometry, lot-marking position, the blue created-by line, the scrap line, the part-type caption, and the barcode content and its symbol.
2. **Given** the same load, **When** a page is rendered before and after the change, **Then** the two renderings are identical element for element.
3. **Given** a label preview, **When** the operator looks at the window, **Then** there is no column list, no sort choice, no corrections column and no `Export to Excel`.
4. **Given** a saved copies count of two, **When** the operator prints three tags, **Then** each of the three pages is produced twice.

---

### User Story 3 - The printer is already right (Priority: P1)

The operator prints a label and the job goes to the printer, tray and paper that print type was set up with, with the copies already applied. There is no printer dialog to work through, because the preview is the confirmation. When something exceptional is needed, one optional action in the window opens the printer's own setup for that job only.

**Why this priority**: Removing the second dialog is what turns printing from a four-step ritual into one action, and it is the reason settings have to be keyed by print type in the first place.

**Independent Test**: Save a printer, tray and two copies for one print type, print from a surface of that type, and confirm the job used them without any dialog; then use `Print setup` and confirm the change applied to that job and was offered to be saved.

**Acceptance Scenarios**:

1. **Given** a saved setup for the print type, **When** the operator presses `Print`, **Then** the job uses that printer, tray, paper, orientation and copies, and no printer dialog appears.
2. **Given** no saved setup for the print type, **When** the operator opens the preview, **Then** the machine's default printer is selected and printing still works.
3. **Given** the preview is open, **When** the operator chooses `Print setup`, **Then** the printer's own setup opens for that job only and the ordinary `Print` path stays dialog-free.
4. **Given** the operator prints with a different tray chosen in `Print setup`, **Then** the next job of that print type opens on the saved setup and the printer's own defaults are unchanged.

---

### User Story 4 - Shape a table print before it goes to paper (Priority: P2)

A supervisor prints a table: the material availability board, a set of incoming lines, work-order details, lot markings, the dunnage book, the batch report, or the end-of-day report. Before printing they hide the columns they do not need, move the important one to the left, sort by a column, add an empty corrections column for handwritten notes, and send the rows to Excel instead of paper.

**Why this priority**: These are the features that make the preview worth opening on a report. They are separable from labels and can be proven on one table surface.

**Independent Test**: Open a table print, hide a column, move a column up, sort by a column, add the corrections column, export, open the workbook, and confirm the workbook matches the window.

**Acceptance Scenarios**:

1. **Given** a table print, **When** the operator unticks a column, **Then** it disappears from the page and from the export, and the page count updates.
2. **Given** a table print, **When** the operator moves a column up, **Then** it prints and exports in its new position.
3. **Given** a table print, **When** the operator chooses a sort column, **Then** the pages and the export show the rows in that order.
4. **Given** a table print, **When** the operator ticks the corrections option, **Then** an empty column is appended for handwritten notes.
5. **Given** a table print with a column hidden, **When** the operator presses `Export to Excel`, **Then** the workbook holds the visible columns in their on-screen order and the rows currently shown.

---

### User Story 5 - The other labels print from the app too (Priority: P2)

The receiving mini label, the master label, the dunnage label, the mini dunnage label and the Volvo label stop being files handed to LABELVIEW. Each gets its own layout inside the application, prints through the same window as the receiving tag, and keeps its own fields and wording.

**Why this priority**: Until every label prints from the application, "print" cannot mean one thing, and the label settings cannot be keyed by print type without leaving half the labels outside.

**Independent Test**: Print each of the five labels through the unified preview and compare the page against its existing LABELVIEW output field for field.

**Acceptance Scenarios**:

1. **Given** the receiving mini label action, **When** the operator prints, **Then** the preview shows the mini label and LABELVIEW is not launched.
2. **Given** the dunnage, mini dunnage, Volvo and master label actions, **When** each is printed, **Then** each opens the same preview and produces its own layout.
3. **Given** the mini labels print type, **When** the operator prints a mini label, **Then** the Zebra printer is used and no tray is applied.
4. **Given** a master label just saved, **When** the operator confirms printing, **Then** the rows are saved before the pages are sent, in the order the dialog already uses.

---

### User Story 6 - Every tool, dialog and report print uses the same window (Priority: P2)

The remaining prints stop opening a browser tab: lot marking, the material availability board, the incoming-details and work-order-details dialogs, the dunnage book preview, the edit-mode batch report, the delivery schedule tool, the receiving analytics tool, and the end-of-day report. Each opens the same preview, shows its pages, and prints from there.

**Why this priority**: These are the surfaces operators reach least often, so they can follow the shape the labels and one table surface establish, but leaving any of them on the old path keeps two print experiences alive.

**Independent Test**: Open each of the nine surfaces in the list, press its print action, and confirm the unified preview appears with that surface's pages and that no browser or temporary file is opened.

**Acceptance Scenarios**:

1. **Given** each tool and dialog print surface, **When** its print action runs, **Then** the unified preview opens and no `.html` file is opened in a browser.
2. **Given** the receiving reprint page, **When** the operator prints the queued labels, **Then** the unified preview shows the labels that will reprint.
3. **Given** the dunnage and Volvo reprint pages, **When** the operator prints, **Then** each uses the unified preview and its own label layout.
4. **Given** the end-of-day report, **When** the operator previews it, **Then** the report pages appear in the same window and the saved PDF output still works.

---

### User Story 7 - See and fix the printer for each print type in Settings (Priority: P3)

An administrator opens Settings and finds a `Printing` page. It lists each print type with the device setup that is saved for it, its page and orientation defaults, and a `Test print` action. Nobody has to print a real job to discover or correct which printer a type uses.

**Why this priority**: The preview is usable with its saved values alone; the page makes the values visible and is the place a wrong setting gets fixed without waiting for a job.

**Independent Test**: On the `Printing` page, change the printer for a print type, press `Test print`, confirm one page was produced and the outcome is shown, reopen the page and confirm the value persisted.

**Acceptance Scenarios**:

1. **Given** the `Printing` page, **When** it opens, **Then** every print type from the catalogue is listed once with its saved setup.
2. **Given** a print type row, **When** the operator presses `Test print`, **Then** one page prints for that type and the outcome is shown on the page.
3. **Given** the operator changes a page or orientation default and saves, **When** the page is reopened, **Then** the new value is shown.
4. **Given** two operators on one PC, **When** the second signs in, **Then** the page shows that operator's own saved setups.

---

### User Story 8 - The Label Overlay is gone and nothing else is lost (Priority: P3)

The Overlay action disappears from the shell action bar, and with it the overlay window, its advanced printer dialog, the cut-out card sheet, its stored settings keys, and its tests. The lot mark still prints on the tag, because the receiving label draws it from the load's own shape and colour code. Reprint and every other label behave exactly as before.

**Why this priority**: It is a cleanup that removes a second half-feature and the last rival to the new settings store. It is safe to do last because the tag no longer depends on it, but unsafe to leave behind because it would keep a second print pipeline alive.

**Independent Test**: Confirm no surface offers an Overlay action, no source or test references it, the overlay settings keys are gone from the manifest and the store, and a freshly printed receiving tag still carries its lot mark.

**Acceptance Scenarios**:

1. **Given** the shell action bar, **When** the operator looks at it in any module, **Then** no Overlay action is offered.
2. **Given** the settings store and its defaults manifest, **When** they are read, **Then** no overlay key remains in either.
3. **Given** a load with a lot mark, **When** its tag is printed, **Then** the mark and its caption are present.
4. **Given** the complete solution and test project, **When** they are built and the tests run, **Then** no type, test or settings key from the overlay remains.

---

### User Story 9 - One obvious print action, and printing it again (Priority: P1)

The operator finishes the receipt and sees one print control, not two buttons and a hidden modifier key. Opening it offers the ordinary print, the preview, the mini label, and the LABELVIEW fallback where one is still offered. After a job is sent, the result strip offers `Print again`, which repeats exactly that job — same labels, same printer, same setup — and, when a label is damaged, replaces the single label without reprinting the batch.

**Why this priority**: This is the friction the review rates highest, and it is the smallest change that removes a hidden gesture from a daily task. It also closes the loop on printing: a job that cannot be repeated sends the operator back through entry.

**Independent Test**: Confirm every surface exposes one print control with its choices, that no modifier key is needed to reach the preview, and that `Print again` after a successful job repeats that job's labels and setup while leaving the reprint batch untouched.

**Acceptance Scenarios**:

1. **Given** the receiving finish page, **When** the operator activates the print control, **Then** one menu offers `Print`, `Preview`, the mini label, and any LABELVIEW fallback, and no modifier key is needed.
2. **Given** a successful job of three tags on a saved printer, **When** the operator chooses `Print again`, **Then** the same three labels print on the same printer with the same setup, and no other queued label is included.
3. **Given** a successful job and one damaged label, **When** the operator chooses the single-label replacement, **Then** exactly one label prints.
4. **Given** the receiving finish page or a reprint page, **When** the operator presses Ctrl+P, **Then** the same print control runs, and the shortcut is listed in settings and explained in the printing help topic.
5. **Given** a job was sent to a printer that is now unavailable, **When** the operator chooses `Print again`, **Then** nothing is sent and the reason is stated, without switching to another printer.

---

### User Story 10 - Printing is dependable, and it tells the truth (Priority: P2)

Before a job is sent, the application checks the things that would waste paper: the label's own data, the paper and tray the printer actually offers, the copy count, and whether the page fits. A stale printer profile is caught and explained instead of quietly printing somewhere else. While a job is being prepared the action cannot be pressed a second time, the screen stays responsive, and the result says `Sent to printer` rather than claiming paper came out.

**Why this priority**: A preview that looks right but sends a broken job is worse than the dialog it replaced. These are the guards that make an unattended print action safe.

**Independent Test**: Point a print type at a removed printer, print, and confirm the operator is told which setting failed and can reconfigure or fall back to printer defaults; then double-activate the print action during a slow job and confirm one job is submitted, not two.

**Acceptance Scenarios**:

1. **Given** a saved setup whose printer has been removed, **When** the operator prints, **Then** the failure is explained, the saved values are kept, and the operator chooses between reconfiguring and using printer defaults.
2. **Given** a saved setup saved against one driver and applied to a printer whose driver changed, **When** it cannot be applied, **Then** the operator is told which setting failed and no other printer is chosen silently.
3. **Given** a label whose required data is missing, an unsupported paper or tray, or a page that does not fit, **When** the job is prepared, **Then** it is refused with the specific reason before anything is sent.
4. **Given** a job about to be sent, **When** the operator is shown its summary, **Then** it names the count, the printer, the paper and orientation, and the copies.
5. **Given** a slow printer, **When** the operator activates print twice in quick succession, **Then** exactly one job is prepared and sent, and the action shows it is busy until the result is known.
6. **Given** a job the application has submitted, **When** the result is shown, **Then** it reads as sent to the printer, names the printer, and carries a job or correlation identifier that also appears in the log.

---

### User Story 11 - The queue scope is unmistakable (Priority: P2)

Every print action says which records it will use before it uses them: this receipt, the reprint batch the operator selected, or the shared receiving queue. A count sits beside each name. No action ever includes another operator's rows by accident, and printing never clears or marks rows as printed.

**Why this priority**: The receiving queue holds every operator's rows, so an ambiguous "print all" is the way duplicate and wrong labels get made. Naming the scope is cheap and prevents the worst failure.

**Independent Test**: Queue rows from two operators, then print from the finish page and from the reprint page and confirm each sends only its own scope, that the panel names the scope and count, and that the queue is unchanged afterwards.

**Acceptance Scenarios**:

1. **Given** rows queued for two operators, **When** the operator prints from the finish page, **Then** only that receipt's labels are sent.
2. **Given** a selected reprint batch, **When** the operator opens the print action, **Then** the scope reads as that batch and its count, and printing sends only those rows.
3. **Given** the shared queue is shown, **When** the operator looks at the print action, **Then** the scope names the shared queue separately from the receipt and the batch.
4. **Given** a completed print, **When** the queue is read again, **Then** no row was cleared or marked as printed by the print.

---

## Edge Cases

- No printer is installed: the preview opens, says so, and `Print` stays disabled rather than failing after the operator commits.
- The saved printer no longer exists on the machine: the preview selects the default printer and says the saved one is unavailable.
- The job has no pages because nothing is queued or selected: the surface refuses before the preview opens, with a clear message.
- A queued label has no part number: the existing refusal is kept, because the tag would print blank.
- The operator sets a custom page range whose last page is before the first, or beyond the page count: `Print` is refused and the range is explained.
- The operator hides columns while a custom range is set: the range is clamped to the new page count.
- Every column but one is hidden: the last visible column cannot be hidden.
- The sort column is hidden: the sort choice falls back to the first visible column.
- The corrections column is the only extra width and the page is portrait: the table still fits without clipping.
- Export with no rows shown: the export is refused with a message rather than creating an empty workbook.
- A stored setup is unreadable, or was written by an older version: it is treated as no setup and printing proceeds on defaults.
- The settings core cannot be reached: the local mirror supplies the last-used setup for that operator and print type.
- The settings core becomes reachable again after a mirror was used: the more recently written copy wins and is written back to both.
- Two operators use one PC: each sees their own setup for each print type.
- A print type has no saved setup and no mirror: the machine's default printer, Letter, portrait and one copy are used.
- The spooler rejects the job (paper out, offline, driver error): the window reports the reason and offers another attempt instead of closing silently.
- The printer is a Zebra and a tray was somehow saved: the tray is ignored for `mini labels`.
- A label's saved setup exists only under its old per-label key: the migration applies it to that label's print type.
- Two labels with different old setups map to the same print type: the most recently used one becomes the print-type setup and the other is recorded as superseded.
- A table's column choice changes the page count while the operator is on the last page: the shown page is clamped and the indicator stays truthful.
- The preview is closed while pages are still being produced: the render work stops and no printer job is started.
- The overlay removal happens while a lot-marking run is open: the run is unaffected because it reads its own data, not overlay data.
- The end-of-day report contains stored photos: the preview shows them on their pages and the saved PDF still contains them.
- The receiving reprint page prints labels that were queued by an earlier session: the preview shows exactly those labels.
- A very long printer name or a long document title: the window stays usable and the controls do not clip.
- The saved printer was removed or renamed since the setup was saved: the operator is told which setting no longer applies, the saved values are kept as a recoverable backup, and no other printer is chosen without them.
- The printer's driver was updated and the saved driver block no longer applies: the same recovery applies, and the job is not sent with a partially applied setup.
- A printer does not offer the saved paper or tray: the job is refused before it is sent, naming the missing media, rather than printing on whatever is loaded.
- A label's page does not fit the printer's printable area: the job is refused with the page and printer named.
- A barcode value is empty or cannot be encoded: the job is refused before the preview opens.
- The operator activates print twice while the first job is still being prepared: only one job is sent and the action stays busy until the result is known.
- A submission ends without a definite answer from the spooler: nothing is retried automatically, and the operator is asked whether to send it again.
- `Print again` is used after the label data behind the job has been cleared: the repeat uses the retained job data, not the queue.
- `Print again` targets a printer that has since been removed: nothing is sent and the reason is stated.
- The shared queue contains rows from several operators: a surface prints only its own named scope and says so.
- A queue panel is open while another operator queues rows: the counts refresh without the panel claiming those rows.
- The settings core is unreachable while a stale profile is being repaired: the repair is kept in the local mirror and applied when the store returns.
- A label has no native template yet: its LABELVIEW fallback is offered explicitly, and the fallback is named in the menu rather than hidden.
- A label's native template is replaced by a new revision: the catalogue's revision changes and the regression fixture for that label is updated with it.

## Requirements

### Functional Requirements

- **FR-001**: Every print action on the surfaces named in FR-002 MUST open the unified in-application preview before anything is sent to a printer.
- **FR-002**: The surfaces are exactly the receiving label, the receiving mini label, the master label, the dunnage label, the mini dunnage label, the Volvo label, the receiving reprint page, the dunnage reprint page, the Volvo reprint page, lot marking, the material availability board, the material availability incoming-details dialog, the material availability work-order-details dialog, the dunnage book preview, the edit-mode batch report, the end-of-day report, the delivery schedule tool print, and the receiving analytics tool print.
- **FR-003**: The preview MUST show the pages the printer will receive, produced from the same drawing or page layout code that sends them, so a page that spills or clips is visible before paper is spent.
- **FR-004**: The preview MUST provide first, previous, next and last page navigation and MUST show the current page and the total page count.
- **FR-005**: The preview MUST provide a zoom choice that includes fitting the page to the window.
- **FR-006**: The preview MUST list the printers installed on the machine and MUST select the saved printer for that print type when it opens.
- **FR-007**: The preview MUST provide a portrait and landscape choice, opening on the saved orientation.
- **FR-008**: The preview MUST provide a colour and grayscale choice.
- **FR-009**: The preview MUST provide a page range of all pages, current page, or a custom range with a first and last page, and MUST refuse a custom range whose last page is before its first page or beyond the page count.
- **FR-010**: `Print` MUST send the job to the chosen printer without opening a printer dialog of the application's own or the printer's own.
- **FR-011**: The preview MUST state the outcome when the job is sent, naming the printer, and MUST state the reason and offer another attempt when the job fails.
- **FR-012**: Closing the preview without printing MUST send nothing.
- **FR-013**: The preview MUST offer an optional `Print setup` action that opens the printer's setup for one job as the exception path, and that action MUST NOT appear on the ordinary `Print` path.
- **FR-014**: Exactly one preview window and one preview view model MUST exist, and every surface in FR-002 MUST open that one.
- **FR-015**: The preview window MUST open centred on its owning window, be resizable, and carry the document title.
- **FR-016**: No surface may require a modifier key or a second action to reach the preview, and the hidden shift-click preview on the receiving finish page MUST be removed.
- **FR-017**: No surface may open a browser or another external program to show the pages.
- **FR-018**: A job with no pages MUST be refused before the preview opens, with a message that says what is missing.
- **FR-019**: The page count MUST be recalculated when a table's columns or sort order change it, and the shown page MUST stay within the new count.
- **FR-020**: A label page MUST keep its existing drawn geometry, fonts, barcode, and element positions unchanged.
- **FR-021**: The receiving label MUST print with the same geometry, lot-marking position, blue created-by line, scrap line, part-type caption and barcode content and symbol as the tag verified on paper.
- **FR-022**: A label preview MUST NOT show a column list, a sort choice, a corrections option, or `Export to Excel`.
- **FR-023**: Each label surface in FR-002 MUST print from the application's own layout and MUST NOT launch LABELVIEW to produce the label.
- **FR-024**: The saved copies count MUST be applied to every page of a label job, held to the existing maximum of 50.
- **FR-025**: A label job MUST produce one page per tag, in the order the surface supplies the tags.
- **FR-026**: A table print type MUST offer a column list with one visibility tick per column, a `Move up` action, and a `Move down` action.
- **FR-027**: A table print type MUST offer a sort choice drawn from the visible columns.
- **FR-028**: A table print type MUST offer a corrections option that appends an empty column for handwritten notes.
- **FR-029**: A table print type MUST offer `Export to Excel`, and the workbook MUST contain the visible columns in their on-screen order and the rows currently shown, in the order shown.
- **FR-030**: The column list, sort, corrections and export MUST be available for table print types only, decided from the print-type catalogue and never by inspecting the content.
- **FR-031**: The last visible column MUST NOT be hideable.
- **FR-032**: The export MUST use `ClosedXML`.
- **FR-033**: The print types MUST be defined once in one catalogue, and every surface, settings screen and test MUST read that one catalogue.
- **FR-034**: The catalogue MUST contain at least `normal labels`, `mini labels` and `normal print paper`, and each entry MUST record its display name, whether it is label-shaped or table-shaped, its default page and orientation, and whether it uses a printer tray.
- **FR-035**: `mini labels` MUST be the Zebra print type and MUST NOT apply a tray, even when a tray was saved against it.
- **FR-036**: A print setup MUST be stored against a print type and an operator.
- **FR-037**: The settings core MUST be the source of truth for a print setup, and a local JSON mirror MUST hold the last-used setup per operator and per print type so printing opens on the right printer when the settings core cannot be read.
- **FR-038**: When both copies of a setup exist, the more recently written copy MUST win, and the winner MUST be written back to both.
- **FR-039**: A setup saved from the preview MUST apply to the next job of that print type without the operator entering it again.
- **FR-040**: A print setup MUST be applied to the job only and MUST NOT write the printer's own saved defaults.
- **FR-041**: The settings area MUST provide a `Printing` page that lists every print type with its saved device setup, its page and orientation defaults, and a `Test print` action.
- **FR-042**: `Test print` MUST produce one page for the selected print type and report the outcome on the settings page.
- **FR-043**: The in-preview controls MUST save what the operator used as that print type's setup.
- **FR-044**: Existing per-label print setups MUST be migrated to the print type that label now uses, and a target type that already holds a value MUST keep the more recently used value.
- **FR-045**: A stored setup that cannot be read MUST fall back to defaults and MUST NOT block printing.
- **FR-046**: Every MySQL write needed by the settings work MUST go through a stored procedure, and any new procedure MUST be named in the plan.
- **FR-047**: The Label Overlay MUST be removed entirely: its window, dialog, advanced dialog, view model, services, helpers, models, print pipeline, tests, dependency-injection registrations, shell action-bar action in every module that sets it, settings keys, and manifest entries.
- **FR-048**: The removal MUST be preceded by a check, recorded with the change, that no label, tag or lot-marking path reads overlay-produced data, because the receiving tag already prints the lot mark from the load's own shape and colour codes.
- **FR-049**: This change MUST NOT drop or alter any MySQL table, column or stored procedure for the overlay, and that removal MUST be recorded as a separate follow-up for the owner to approve on its own.
- **FR-050**: The cut-out card sheet and the overlay's tag-overlay output MUST NOT be carried into the new preview. That capability is retired, not moved.
- **FR-051**: The end-of-day report MUST be shown in the same preview and printed from it, and its saved PDF output MUST keep working.
- **FR-052**: Previewing or printing MUST NOT change the data a surface prints.
- **FR-053**: The master label MUST keep its existing order of saving the rows before any page is sent.
- **FR-054**: *(P-02)* Each surface in FR-002 MUST expose one print control. The control's primary action is the ordinary print, and its menu offers `Preview`, the mini label where the surface has one, and the LABELVIEW fallback where a label has no native layout yet.
- **FR-055**: *(P-02)* The print control MUST replace the pairs of buttons and the hidden modifier key on the receiving finish page, the reprint pages and the master label dialog, and MUST NOT remove the existing action labels `Print Label`, `Print Mini Label` or `Print Master Label` as they are worded for the operator.
- **FR-056**: *(P-01)* The direct print path MUST apply the complete saved setup for the print type — printer, tray, paper, orientation, copies and the printer's own settings block — and MUST return the shared print-result model rather than reporting success on its own.
- **FR-057**: *(P-03)* After a job is sent, the surface MUST offer `Print again`, which repeats that job's retained label data and the setup that was actually used, and MUST offer replacing a single damaged label without reprinting the batch.
- **FR-058**: *(P-03)* `Print again` MUST be distinct from the reprint page's batch operation and MUST NOT read the shared queue to decide what to print.
- **FR-059**: *(P-10)* One result strip MUST report a print outcome on every surface, covering success, cancellation and failure, and MUST name the printer and the count, offer `Print again`, and offer `Details` with the diagnostic text.
- **FR-060**: *(P-12)* Ctrl+P MUST run the surface's print control on the receiving finish page and the reprint pages, and the shortcut MUST be listed in settings and described in the printing help topic.
- **FR-061**: *(P-13)* One shared service MUST own printer discovery, printer validity, the paper and tray options a printer offers, the resolution of a saved selection against those options, and the application of a setup to a single job. The existing `Helper_PrinterDevMode` interop MUST be reused rather than duplicated.
- **FR-062**: *(P-14)* Before a saved setup is applied, the printer MUST still exist and the saved settings block MUST apply to it. When either fails, the saved values MUST be kept, the failing setting MUST be named, and the operator MUST be offered `Reconfigure` or `Use printer defaults`.
- **FR-063**: *(P-14)* A stored setup MUST NOT be applied partially and MUST NOT cause a different printer to be chosen without the operator deciding it.
- **FR-064**: *(P-15)* Each print type MUST carry its own pre-print checks, covering required fields, barcode values that cannot be encoded, paper and tray support, orientation, the copy limit, and whether the rendered content fits the printable area. The required fields and barcode rules for each print type MUST be defined in one rule table in the plan, one entry per print type, rather than left to each surface.
- **FR-065**: *(P-15)* A failing check MUST refuse the job before it is sent, name what failed, and leave optional label fields optional.
- **FR-066**: *(P-15)* The operator MUST be shown a compact job summary — count, printer, paper, orientation and copies — before the job is sent.
- **FR-067**: *(P-16)* Every surface MUST name the scope its print action uses — this receipt, the selected reprint batch, or the shared receiving queue — and MUST show the count beside that name.
- **FR-068**: *(P-16)* No surface's print action may include rows outside its named scope, and printing MUST NOT clear queue rows or mark them as printed.
- **FR-069**: *(P-17)* Print preparation and spooling MUST NOT run on the UI thread, and MUST be cancellable so closing the preview stops it. UI updates MUST be marshalled back to the UI thread, and no WinUI control or dialog may be created or shown on a worker thread.
- **FR-070**: *(P-18)* Each surface MUST hold one active-job state. While a job is being prepared or sent, the primary print action MUST be disabled and the surface MUST show that a job is active, and the action MUST be restored once the outcome is known.
- **FR-071**: *(P-18)* A submission whose outcome is uncertain MUST NOT be retried automatically; the operator MUST be asked before a second job is sent.
- **FR-072**: *(P-19)* Result wording MUST claim only what the application can know, reading as sent to the printer rather than printed, unless completion evidence exists.
- **FR-073**: *(P-19)* Every job MUST carry a job or correlation identifier in its result and in the structured log entry, together with the print type, label key and template revision, printer, copies, page count, operator and outcome.
- **FR-074**: *(P-20)* Every label layout MUST have a fixed sample payload and an automated check of page size, orientation, element bounds, barcode output and a reference rendering held with the template's tests.
- **FR-075**: *(P-20)* Every supported printer, driver and media combination MUST have a short physical acceptance checklist covering the correct tray, no clipped edges, readable text, a scannable barcode, the copy count and any cut lines.
- **FR-076**: *(P-21)* The print-type catalogue MUST record, for each label, its template revision, whether a native layout is ready, whether the LABELVIEW fallback is still offered, and which verification fixture proves it.
- **FR-077**: *(P-21)* A label's LABELVIEW fallback MUST stay available until that label passes its data, visual and physical checks and its owner signs it off, and MUST be retired per label rather than for all labels at once.
- **FR-078**: *(P-11)* The preview and the printer MUST share the same layout code and the same printer-aware page calculations, including the printable area used to fit a label, so the page shown and the page printed cannot differ in clipping, scale or orientation.
- **FR-079**: *(P-04)* The misleading storage remark on the overlay settings model MUST be corrected as part of the removal, so no future reader is told the values live in a file when they live in the settings store.

## Key Entities

- **Print Type** *(new)*: one entry in the single catalogue. Carries a stable key, the display name the operator sees (`normal labels`, `mini labels`, `normal print paper` at minimum), whether it is label-shaped or table-shaped, its default paper and orientation, and whether it uses a printer tray. Every surface names one print type when it prints.
- **Print Setup** *(reshaped from the per-label setup)*: the printer, tray, paper, orientation, copies, and the printer's own settings block for one print type and one operator. Held in the settings core and mirrored to a local JSON copy. It describes a printer; it never writes the printer's saved defaults.
- **Print Document** *(new)*: the body a screen hands to the preview. Carries the title and an ordered list of blocks — text lines, images and tables — each able to start a new page; a table block carries its own page footer. Tables and labels are the two common shapes, but a report may be a chart and a summary rather than a table. The preview and the printer both read this one shape, so what the operator approves and what prints cannot disagree.
- **Print Block** *(new)*: one entry in a print document's body: a text line, an image, or a table. Only a table block is shaped by the column list, the sort and the corrections option; a document whose body holds no table block shows none of those controls and offers no export.
- **Print Options** *(new)*: the operator's choices layered over a print document. Carries the visible columns in order, the sorted rows, whether the corrections column is added and how wide it is, colour or grayscale, orientation, and the page range. Absent choices mean the document's own, so a print with no options is exactly what the surface produced before.
- **Print Preview** *(new)*: the one window and view model, shaped like the MTM_WIP preview. Holds the printer list, the page shown, the zoom, the page range, the orientation, the colour mode, and the table shaping controls when the print type allows them. It owns the `Print`, `Print setup`, `Export to Excel` and close actions.
- **Print Settings** *(new, in the settings area)*: the `Printing` page, one row per print type, with the saved device setup, the page and orientation defaults, and `Test print`.
- **Label Layout** *(existing, extended)*: the millimetre-exact drawing of one label. The receiving tag exists; the mini receiving, master, dunnage, mini dunnage and Volvo layouts are added beside it, each read from its decoded LABELVIEW definition.
- **Label Overlay** *(existing, removed)*: the lot-marking screen and cut-out card sheet, its services and settings, and its shell action-bar entries in every module that sets one. Nothing takes its place; the tag already draws its own mark.
- **Operator** *(existing)*: the signed-in user whose print setups are read, saved and shown.

## Success Criteria

### Measurable Outcomes

- **SC-001**: All 18 surfaces listed in FR-002 reach the preview, with no surface left on LABELVIEW, a browser tab, or a separate preview window.
- **SC-002**: On the ordinary `Print` path, zero printer dialogs appear after the preview is open, checked on every one of the 18 surfaces.
- **SC-003**: A printed receiving tag matches the verified tag on all six named attributes, and its rendering is identical element for element to the pre-change rendering.
- **SC-004**: The column list, sort, corrections and export appear on 0% of label print types, and on a table-shaped print type only when the document being sent holds at least one table block, checked across the whole catalogue.
- **SC-005**: Exactly one preview window and one preview view model exist in the codebase, and all 18 surfaces open that one.
- **SC-006**: A saved setup reads back identically for every print type after reopening, for the operator who saved it, and a second operator signing in on the same PC sees their own.
- **SC-007**: An exported workbook matches the preview in 100% of checked cases for visible columns, their order, and the rows shown.
- **SC-008**: After the removal, zero source files, tests, settings keys or manifest entries mention the Label Overlay, and the lot mark still prints on the tag.
- **SC-009**: This change makes zero MySQL schema or stored-procedure drops or alterations.
- **SC-010**: `Test print` produces exactly one page for the selected print type and reports the outcome without leaving the settings page.
- **SC-011**: Reaching the preview takes one action from every surface, with no modifier key and no second action.
- **SC-012**: The solution and the test project both build with zero errors, and the unit test suite is green.
- **SC-013**: Every surface in FR-002 reaches the preview through one print control, with zero modifier-key paths and zero second buttons left beside it.
- **SC-014**: `Print again` after a job of *n* labels produces exactly *n* labels on the same printer with the same setup, and the single-label replacement produces exactly one, in 100% of checked cases.
- **SC-015**: A job whose saved printer, driver block, paper or tray no longer applies is refused with the failing setting named, in 100% of the checked cases, and never prints on a different printer without the operator choosing it.
- **SC-016**: Two activations of the print action during one slow job produce exactly one submitted job.
- **SC-017**: Every job result names the printer, the count and a job identifier that also appears in the log, and no result claims a page physically printed.
- **SC-018**: Every label layout has a sample payload, an automated rendered-output check and a recorded physical acceptance result before its LABELVIEW fallback is retired; zero labels are retired without one.
- **SC-019**: Print preparation never blocks the UI thread for longer than the measured baseline of the existing preview, and closing the preview during preparation leaves no job behind.

## Recommendation register (P-01 … P-21)

Every recommendation from the expanded review, with the requirements that carry it. `Effort` and `Risk` are the review's estimates (S ≤ 1 day, M 1–2 days, L ≥ 3 days; Low, Medium, High).

| ID | Recommendation | Carried by | Effort | Risk | Depends on |
| --- | --- | --- | --- | --- | --- |
| P-01 | Quick Print extends the existing direct-print path | FR-056, FR-039 | S | Medium | — |
| P-02 | One print control instead of two buttons and Shift-click | FR-014, FR-016, FR-054, FR-055 | S | Low | P-01 |
| P-03 | Print this job again | FR-057, FR-058, FR-059 | S–M | Medium | P-01 |
| P-04 | Unified print profiles; verify storage first | FR-036, FR-037, FR-038, FR-044, FR-045, FR-079 | M | Medium | — |
| P-05 | `Printing` settings page | FR-041, FR-042, FR-043 | M | Low | P-04, P-07 |
| P-06 | Native layouts for all six labels | FR-020, FR-021, FR-023, FR-025 | L | Medium | P-07, P-20 |
| P-07 | One label and print-type catalogue | FR-033, FR-034, FR-035, FR-076 | M | Low | — |
| P-08 | Move the card-sheet output | FR-050 (retired, not moved), FR-024 | M | Medium | P-04, P-07 |
| P-09 | Queue panel showing scope and count | FR-067, FR-068 | M | Medium | P-01, P-16 |
| P-10 | Consistent job feedback | FR-059, FR-072 | S | Low | P-01, P-03, P-19 |
| P-11 | Themed in-app preview with exact parity | FR-001, FR-003, FR-005, FR-015, FR-078 | M–L | Medium | P-13, P-20 |
| P-12 | Ctrl+P and printing help | FR-060 | S | Low | P-02 |
| P-13 | Shared printer capabilities and setup | FR-061 | M | Medium | P-04 |
| P-14 | Printer-profile health checks | FR-062, FR-063 | M | Medium | P-04, P-13 |
| P-15 | Pre-print validation and job summary | FR-064, FR-065, FR-066 | M | Medium | P-07, P-13 |
| P-16 | Queue scope and batch isolation | FR-067, FR-068 | S–M | Medium | P-09 |
| P-17 | Non-blocking print execution | FR-069 | M | Medium | P-01 |
| P-18 | Duplicate-job protection | FR-070, FR-071 | S | Low | P-01, P-17 |
| P-19 | Honest job status and traceability | FR-072, FR-073 | M; L for durable history | Medium | P-10 |
| P-20 | Print regression pack | FR-074, FR-075 | M | Low | P-06, P-08, P-11 |
| P-21 | Template lifecycle and fallback retirement | FR-076, FR-077 | M | Medium | P-06, P-07, P-20 |

## Open decisions

Recorded here so they are settled before the plan commits to an approach, not discovered during implementation.

1. **Printer-profile ownership.** Should a setup belong to the operator, the workstation, or the operator on a workstation? The review found the comments and the service APIs inconsistent for the overlay settings. The amendment's working answer, and the one the requirements assume, is per operator *and* per print type, with the local JSON mirror giving each PC its last-used copy; a shared shop PC with several operators then keeps each operator's own choice. Verification of the deployed overlay rows is recorded under Assumptions.
2. **What `Print again` repeats.** The requirement (FR-057) settles the default: the same labels and the same setup. Whether a one-label replacement is part of `Print again` or a separate choice beside it is a presentation decision for the plan; both are required, their wording is not.
3. **Queue panel content.** Whether the panel shows the shared queue, the current operator's rows, or both as separate counts. FR-067 requires the scope to be named and counted; which counts are shown together is a plan decision.
4. **Persistent print history.** The job identifier and structured log are required (FR-073); a durable, searchable history screen backed by new database objects is explicitly out of scope until the owner approves that storage work.
5. **The printers that must be physically verified.** The physical acceptance checklist (FR-075) needs the real list: printer models, drivers, label stock, tray names and paper sizes for the receiving printer, the Zebra mini-label printer, and the office paper printers. This list does not exist in the repository and must come from the owner before P-21 can retire any fallback.

## Recommended sequence

The order the review recommends, kept here so the task list can follow it. It puts the shared pieces in place before every label is converted, and it front-loads the operator-visible friction.

- **Phase 0 — Confirm the current behaviour.** Resolve the storage question behind P-04 and correct the contradictory remarks before any migration is written.
- **Phase 1 — Remove friction safely.** P-01, P-02, P-03, P-17, P-18, P-10.
- **Phase 2 — Build the shared foundation.** P-07, P-04, P-13, P-14, P-15.
- **Phase 3 — Make printing discoverable and consistent.** P-05, P-11, P-12.
- **Phase 4 — Consolidate queue and card-sheet workflows.** P-16, P-09, P-08.
- **Phase 5 — Finish the native label migration.** P-06, P-20, P-21, with P-19's durable history only if the need justifies the storage work.

Native label conversion order, chosen so the receiving workflow loses its LABELVIEW dependencies first: mini receiving label, then the receiving master label, then the dunnage label and the mini dunnage label together, then the Volvo label.

## Definition of done

- An operator can print the receiving label with one obvious action, and no hidden modifier key is needed anywhere.
- The direct print path uses the saved printer, paper, tray, orientation, driver settings and copy count for that print type.
- Changing one print type's setup leaves every other type's setup and the printer's own defaults untouched.
- The preview and the printed page share one layout and the same printable-area rules.
- The finish page, the reprint pages and the shared queue each show and print only their own records.
- A submitted job is described as sent to the printer, and a failure names the setting or printer that failed.
- A slow printer does not freeze the application, and the same job cannot be submitted twice while it is active.
- Every native label has sample-data tests and a physical acceptance record before its LABELVIEW fallback is removed.
- The work stays inside the repository's architecture: View → ViewModel → Service → DAO → Database, `x:Bind`, stored procedures for MySQL writes, Infor Visual read-only.

## Non-goals

- Changing the fields, values or wording of any label or report beyond drawing the six labels from the application instead of LABELVIEW.
- Redesigning queued label data, reprint history, or batch behaviour. Print scope is named and respected (FR-067, FR-068); the queue model itself is untouched.
- Bringing the MainWindow footer label buttons into the preview. They open user-chosen LABELVIEW files and have no layout the application knows.
- Changing LABELVIEW installation, its executable path setting, or any label path setting.
- Dropping or altering overlay MySQL tables, columns or stored procedures.
- Replacing `System.Drawing.Printing.PrintDocument` with `Microsoft.UI.Xaml.Printing.PrintDocument` and the `PrintManager` model. They are two different printing models, and the review's correction is that the WinUI model brings its own print UI, which is the second dialog this change removes. The deliberate choice is recorded in the plan's research notes.
- A durable, searchable print-history screen backed by new database objects. The job or correlation identifier and the structured log entry are in scope (FR-073); durable history may follow if the operational need justifies the storage work.
- Printing from a service, a scheduled job, or with no operator signed in.
- Preserving the cut-out card sheet.
- A second spreadsheet library beside ClosedXML.
- Any change to application source code, database objects, printer configuration or label templates **in this run**: this amendment is a specification and planning update. Implementation work is recorded in `tasks.md` and stays unbuilt until it is started.

## Change-level rules

- One catalogue, one preview, one setup store. No module keeps its own copy of any of them.
- The settings core is the only persistence for a print setup. The JSON mirror is a local cache, not a second source. No other file store is introduced.
- MySQL writes go through stored procedures. A new procedure is proposed in the plan, not created by ad hoc SQL.
- Labels keep the existing millimetre-exact GDI+ drawing. Table pages are produced by the application's own paginated page renderer, not by a control that brings its own print dialog, because that dialog is the second printer dialog the owner ruled out.
- The view, view model, service and data access layering holds. No data access object is called from a view model, and no business logic lives in `.xaml.cs`.
- Bindings are `x:Bind` only. File-scoped namespaces, `_camelCase` and `s_camelCase` fields, `Async` suffixes, no `async void` view-model methods, and no implicit usings.
- Type sizes come from `TypeRamp.xaml`, spacing from `Spacing.xaml`, and colours from theme or palette resources only.
- Tests use xUnit and FluentAssertions, are named `MethodName_ShouldResult_WhenCondition`, and prefix test data with `TEST-`.
- The test project is not in the solution file, so it is built and run on its own.
- The only new dependency is `ClosedXML`. `QuestPDF` stays only until the saved PDF output can be produced from the shared document without losing its content.
- Every surface lands in one change, built and verified in dependency-ordered waves.
- One active job per surface: the primary action is disabled or changed while a job is prepared or sent, and an uncertain submission is never retried without the operator asking.
- No WinUI control or dialog is created or shown on a worker thread; only rendering and spooling move off the UI thread, and every UI update is marshalled back.
- A saved setup is applied whole or not at all. A partial application, or a silent switch to another printer, is a defect.
- Every label reaches the catalogue with a template revision, a readiness state, a fallback state and a verification fixture; a label is retired from LABELVIEW only after its own sign-off.
- Each touched module's `Documentation/Changes-and-Decisions/Change-Log.md` gets a fresh Last Updated line.
- The work stays on the working tree of `020-unified-print-preview`.

## Verification plan

1. Confirm the removal precondition: search the source for overlay references outside the feature and confirm that the tag's lot mark comes from the load's shape and colour code through `Helper_ReceivingLabelContent`.
2. Build the solution and the test project, then run the unit suite. Both builds and the suite must be clean.
3. Print one receiving tag through the preview and check the six named attributes against the verified tag, plus a render comparison against the pre-change renderer.
4. Walk the 18 surfaces one at a time and confirm each opens the one preview and that no browser, temporary file, or LABELVIEW process appears.
5. Save a setup for each print type, print from a surface of that type with no dialog, then reopen the `Printing` page and confirm the values persisted; use `Test print` on one type.
6. On one table surface, hide a column, move a column, sort, add corrections, set a custom page range, print, and export; check the workbook against the window.
7. Print each of the five new label layouts and compare field for field against its existing LABELVIEW output.
8. Confirm the Overlay action is gone from every shell action bar that set one, the five overlay settings keys are gone from the manifest and the store, and no test refers to the feature.
9. Update the change log for every touched module.
10. On each surface, confirm there is one print control with its choices, that no modifier key reaches anything, and that Ctrl+P runs the same control on the finish page and the reprint pages.
11. Send a job, then use `Print again` and confirm it repeats that job exactly on the same printer; then use the single-label replacement and confirm exactly one label prints.
12. Point a print type at a printer that has been removed or renamed, print, and confirm the failing setting is named, the saved values are kept and no other printer is used silently.
13. Hold a slow job open, activate print twice, and confirm one job is submitted, the action shows a busy state and the UI stays responsive; close the preview mid-preparation and confirm no job is sent.
14. Queue rows for two operators and confirm the finish page and the reprint page each send only their named scope, with counts shown, and that the queue is unchanged afterwards.
15. Refuse a job for each pre-print check — missing required field, unencodable barcode, unsupported paper or tray, page that does not fit — and confirm each is named before anything is sent.
16. Confirm every job result carries a printer, a count and a job identifier that also appears in the structured log entry, and that no result claims a physical print.
17. Run the label regression pack and confirm each label's sample payload produces a page of the expected size, orientation, element bounds and barcode output matching its stored reference rendering; record the physical acceptance result for each printer, driver and media combination that has been checked.

## Assumptions

- **P-04 storage, verified rather than assumed.** The overlay's settings are per-user rows in the settings store, not a per-PC file. `Module_Receiving/Services/Service_ReceivingLabelOverlaySettings.cs` reads and writes the `Receiving.LabelOverlay.*` keys through `IService_SettingsCoreFacade`, taking an optional `userId`, while `Model_LabelOverlayPrintSettings`'s remark still says the values are kept in a local file. The remark is wrong; the code is the evidence. Removing the feature means clearing those rows and keys, and FR-079 corrects the remark. No PC file exists in this repository to delete, and no new table or file migration is written on the strength of the old comment.
- **P-01 extends a path that already exists.** `Service_LabelPrinting.PrintReceivingLabelsAsync` already creates a `PrintDocument` and calls `Print()` synchronously. The change is to apply the complete saved setup on that path and return the shared result model; it is not a new print engine.
- **P-17 is a real defect on that path, not a hypothetical.** The same method calls `document.Print()` before returning its completed task, so the caller's thread carries the spooling. FR-069 addresses that method specifically.
- **P-11 parity is measured against the existing renderer.** The current preview displays the actual `PrintDocument` pages. The replacement must use the same layout and the same printer-aware page calculations as the job, so a rendered page and a printed page cannot diverge in clipping, scale or orientation (FR-078).
- **Two `PrintDocument` APIs are in play and must not be conflated.** The renderer here is `System.Drawing.Printing.PrintDocument`; the WinUI 3 sample model is `Microsoft.UI.Xaml.Printing.PrintDocument` with `Windows.Graphics.Printing` and `PrintManager`. The plan records the deliberate choice between them; this spec does not change the drawing stack.
- The overlay's card sheet is retired rather than moved, because the owner chose removal and no other screen produces it.
- The end-of-day report keeps its saved PDF output. The preview adds the page review and printing; it does not remove the file the operators already collect.
- Table pages are shared between the preview and the printer through one page renderer. A control that shows HTML and prints through its own dialog would reintroduce the second dialog the owner ruled out.
- The storage keys for print types are chosen in the plan. The three display names are fixed.
- Existing per-label setups migrate to the print type of that label, and a label with no obvious type takes `normal labels`.
- Table print types have no stored values today, so they open on the machine's default printer, Letter, portrait, and one copy.
- `MaximumCopies` stays 50, matching the existing label setup.
- Receiving and Dunnage both set the shell action bar's Overlay slot today: Receiving offers the action and Dunnage assigns it as hidden. Both assignments go with the feature, and the shared slot goes with them once nothing sets it.
- The receiving label is the parity anchor. The other five label layouts are new templates built from the decoded definitions already held under `docs/labelview/`.
- The master label keeps its save-then-print order; only the print step changes.
- `IService_LabelPrinting.RenderReceivingLabel` already exists with no caller. The preview is its intended caller.
- The edit-mode report and the receiving batch report are the same output reached from two places, so one change covers both.
- A print type's saved printer wins even when it is not the machine default. When it is missing from the machine, the default is used and the operator is told.

## Verbatim Constraints

- Print type display names, exactly: `normal labels`, `mini labels`, `normal print paper`.
- Preview actions, exactly: `Print`, `Print setup`, `Export to Excel`, `Test print`, `Move up`, `Move down`.
- Page range choices, exactly: all pages, current page, custom range.
- Colour choices, exactly: colour, grayscale.
- Orientation choices, exactly: portrait, landscape.
- Settings page name, exactly: `Printing`.
- Settings area entry point: `Module_Settings.Core/Views/View_Settings_CoreNavigationHub.xaml`, with the header mapping in `View_Settings_CoreWindow.xaml.cs`.
- Settings defaults manifest: `Module_Settings.Core/Defaults/settings.manifest.json`.
- Settings facade: `IService_SettingsCoreFacade` in `Module_Settings.Core/Interfaces`.
- Existing print settings category: `LabelPrinting`, with per-label keys of the shape `<LabelKey>.PrintSetup`.
- Existing label key and name: `Label_ReceivingTemplate.LabelKey` is `Receiving`; `Label_ReceivingTemplate.LabelName` is `Expo - Receiving Label App ver 1.1`.
- Existing shared print types to keep: `Model_PrintSetup`, `Model_PrintDialogChoice`, `Model_PrintPreviewOutcome`, `Helper_PrintDialog`, `Helper_PrinterDevMode`. `Helper_PrintPreview` is the WinForms host that FR-014 replaces, so it is removed with the window it belongs to.
- Existing label renderer: `Helper_LabelPageRenderer`, in `Module_LabelPrinting/Services`.
- Existing label settings contract: `IService_LabelPrintSettings`.
- Overlay settings keys to remove: `Receiving.LabelOverlay.Overlay.PrintProfile`, `Receiving.LabelOverlay.CardSheet.PrintProfile`, `Receiving.LabelOverlay.Overlay.ListFilter`, `Receiving.LabelOverlay.CardSheet.ListFilter`, `Receiving.LabelOverlay.CardSheet.PartId`.
- Overlay settings class: `ReceivingSettingsKeys.LabelOverlay`.
- Overlay shell text setting: `Receiving.UiText.Shell.Overlay`, default `Overlay`.
- Label Overlay surfaces to remove: `View_Receiving_LabelOverlayWindow`, `View_Receiving_LabelOverlayDialog`, `View_Receiving_LabelOverlayAdvancedWindow`, `View_Receiving_LabelOverlayAdvancedDialog`, `ViewModel_Receiving_LabelOverlay`, `Service_ReceivingLabelOverlay`, `Service_ReceivingLabelOverlaySettings`, `Helper_LabelOverlayPrinter`, `Helper_LabelOverlayPrintPreview`, `Helper_LabelOverlayPrintDialog`, and the `Model_LabelOverlay*` and `Model_ReceivingLabelOverlayItem` models.
- Action labels that must keep working unchanged: `Print Label`, `Print Mini Label`, `Print Master Label`.
- Print surfaces in scope: exactly the eighteen named in FR-002, which is the only list that decides scope.
- Reporting service: `Module_Reporting/Services/Service_ReportingPdf.cs`, currently `QuestPDF` 2025.7.1.
- Spreadsheet package approved: `ClosedXML`. It is not referenced today.
- Existing copies cap: `Model_PrintSetup.MaximumCopies` is 50.
- Theme resources: `TypeRamp.xaml` for type sizes, `Spacing.xaml` for spacing.
- Service registration file: `Infrastructure/DependencyInjection/ModuleServicesExtensions.cs`.
- Decoded label definitions: `docs/labelview/`.
- Change logs: `<module>/Documentation/Changes-and-Decisions/Change-Log.md`.
- Build commands: `dotnet build MTM_Receiving_Application.slnx` and `dotnet build MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj`.
- Test command: `dotnet test MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj --filter "FullyQualifiedName~Tests.Unit."`.
- Test naming and data conventions: `MethodName_ShouldResult_WhenCondition`, data prefixed `TEST-`.
- Print-control actions, exactly: `Print`, `Preview`, `Print again`, `Details`, `Reconfigure`, `Use printer defaults`.
- Scope names, exactly: `This receipt`, `Selected reprint batch`, `Shared receiving queue`.
- Result wording, exactly: sent-to-printer phrasing such as `Sent 12 labels to Receiving Printer`, never a claim that paper printed.
- Keyboard shortcut: Ctrl+P runs the surface's print control.
- Help topic: the printing help topic is reachable from the print surfaces and from the `Printing` settings page.
